// --------------------------------------------------------------------------------------------------------------
// Level check (refactor Phase 3): for every level in the LevelTable, builds a TMX_Map from the level prefab
// (Build_TMX: the map, tilesets, tile layers from the Tilemaps and the object layers, without their objects) and
// parses the original .tmx file into a second one (the original parser), then compares every field of the two.
// Floats bit for bit, textures by reference, sprites by sheet name; the parent links are not followed. The map
// objects are what Import Level Spawns placed (checked bit for bit when it places them). Also compares the
// LevelTable with a fresh read of the original levels.txt, and each level's Level_Tiles (what the game plays with,
// refactor Phase 3d: built from the prefab asset and its baked grids as the game builds it) with the same values
// worked out from the parsed map (the collision values, Find_Scale's layer per cell and the columns with a value,
// with the original loops, 3f).
//
// Check_Game compares the booted game's levels with levels made from a fresh read of levels.txt, with the exit and
// the checkpoints set up from the parsed map objects as the original did (refactor Phase 3f).
//
// Returns the number of differences; the smoke test logs it.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class LevelCheck
	{
		static int s_compared;
		static int s_differences;
		static bool s_skip_tiles;		// Check_Game: Level_Tiles are compared per map by Check
		static bool s_skip_objects;		// Check: the prefab holds no map objects (they are the spawns)

		public static int Check()
		{
			s_compared    = 0;
			s_differences = 0;

			LevelTable table    = GameData.Get().m_levels;
			LevelTable original = ImportLevels.Parse_Table();
			int        levels   = 0;

			if( (table == null) || (original == null) )
			{
				Report( "levels.txt", (table == null) ? "no LevelTable in GameData" : "original not readable" );
			}
			else
			{
				// The table, except the prefab references
				Compare( "levels.txt", ".m_count",     original.m_count,     table.m_count,     typeof( uint ) );
				Compare( "levels.txt", ".m_tutorials", original.m_tutorials, table.m_tutorials, typeof( uint ) );
				Compare( "levels.txt", ".m_levels",    original.m_levels,    table.m_levels,    typeof( LevelTable.Entry[] ) );

				UnityEngine.Object.DestroyImmediate( original );

				// The maps
				foreach( LevelTable.Entry e in table.m_levels )
				{
					if( e.m_map == null )
					{
						Report( e.m_name, "no level prefab" );
						continue;
					}

					TMX_Map parsed = ImportLevels.Parse_Map( e.m_name );

					if( parsed == null )
					{
						Report( e.m_name, "original not readable" );
						continue;
					}

					Level_Map instance = UnityEngine.Object.Instantiate( e.m_map );

					try
					{
						TMX_Map built = Build_TMX( instance );

						s_skip_objects = true;
						Compare( e.m_name, "", parsed, built, typeof( TMX_Map ) );
					}
					finally
					{
						s_skip_objects = false;
						UnityEngine.Object.DestroyImmediate( instance.gameObject );
					}

					if( e.m_grids == null )
						Report( e.m_name, "no level grids" );
					else
						Compare( e.m_name, ".tiles", Tiles_From_TMX( parsed ), new Level_Tiles( e.m_map, e.m_grids, null ), typeof( Level_Tiles ) );

					levels++;
				}
			}

			Debug.Log( "CHECK: levels vs original levels.txt and .tmx files: " + s_differences + " differences in " + s_compared + " values (" + levels + " maps)" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A parsed map's tile layers as Level_Tiles, from what the C++ kept on its TMX layers (the property callback)
		static Level_Tiles Tiles_From_TMX( TMX_Map tmx )
		{
			Level_Tiles t = new Level_Tiles();

			t.m_width       = tmx.m_width;
			t.m_height      = tmx.m_height;
			t.m_tile_width  = tmx.m_tile_width;
			t.m_tile_height = tmx.m_tile_height;
			t.m_gfx         = tmx.m_tileset[ 0 ].m_gfx;
			t.m_num_layers  = tmx.m_num_tlayers;
			t.m_layers      = new Level_Tile_Layer[ t.m_num_layers ];

			for( uint i=0; i<t.m_num_layers; i++ )
			{
				TMX_TLayer_Ex    l = (TMX_TLayer_Ex)tmx.m_tlayers[ i ];
				Level_Tile_Layer o = new Level_Tile_Layer();

				o.m_name    = l.m_name;
				o.m_visible = l.m_visible;
				o.m_width   = l.m_width;
				o.m_height  = l.m_height;
				o.m_sz      = l.m_sz;
				o.m_data    = l.m_data;
				o.m_columns = new bool[ l.m_width ];
				o.m_scale   = l.m_scale;
				o.m_add     = l.m_add;
				o.m_glow    = l.m_glow;
				o.m_freq1   = l.m_freq1;
				o.m_freq2   = l.m_freq2;
				o.m_offset  = l.m_offset;
				o.m_distort = l.m_distort;
				o.m_amp1    = l.m_amp1;
				o.m_amp2    = l.m_amp2;
				o.m_speed1  = l.m_speed1;
				o.m_speed2  = l.m_speed2;

				// Columns with a value: TMX_TLayer::Count_Quads over one column, the whole height
				for( uint x=0; x<l.m_width; x++ )
				{
					for( uint y=0; y<l.m_height; y++ )
					{
						if( l.m_data[ (y * l.m_width) + x ] > 0 )
						{
							o.m_columns[ x ] = true;
							break;
						}
					}
				}

				t.m_layers[ i ] = o;
			}

			t.Find_Layers();

			// The game keeps the values of the collision layers only
			foreach( Level_Tile_Layer o in t.m_layers )
			{
				if( (o != t.m_coll_player) && (o != t.m_coll_nme) )
					o.m_data = null;
			}

			// Find_Scale's layer per cell, as the C++ walked the layers (TMX Control.cpp), at the map's offsets; past the
			// end of a narrower layer (an ORIGINAL BUG, undefined in the C++) counts as no value
			t.m_scale_layer = new byte[ t.m_width * t.m_height ];

			for( uint c=0; c<t.m_scale_layer.Length; c++ )
			{
				uint layer = 0;

				for( uint l=1; l<tmx.m_num_tlayers; l++ )
				{
					uint[] d = tmx.m_tlayers[ l ].m_data;

					if( (c < d.Length) && (d[ c ] > 0) )
						layer = l;
				}

				t.m_scale_layer[ c ] = (byte)layer;
			}

			// The C++ shortcuts, by layer
			if( Index_Of( t, t.m_coll_player ) != Index_Of_TMX( tmx, tmx.m_coll_player ) )
				Report( tmx.m_filename, ".tiles.m_coll_player is not the parse's layer" );

			if( Index_Of( t, t.m_coll_nme ) != Index_Of_TMX( tmx, tmx.m_coll_nme ) )
				Report( tmx.m_filename, ".tiles.m_coll_nme is not the parse's layer" );

			s_compared += 2;

			return( t );
		}

		static int Index_Of( Level_Tiles t, Level_Tile_Layer l )
		{
			return( (l == null) ? -1 : Array.IndexOf( t.m_layers, l ) );
		}

		static int Index_Of_TMX( TMX_Map tmx, TMX_TLayer_Ex l )
		{
			return( (l == null) ? -1 : Array.IndexOf( tmx.m_tlayers, l ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The game's levels (Level.Init: the table and prefabs) against the original Init's reading of levels.txt and
		// the .tmx files. Run before any level is played (tasks and checkpoints change during play).
		public static int Check_Game( App app )
		{
			s_compared    = 0;
			s_differences = 0;

			Level      game     = app.m_level;
			LevelTable table    = GameData.Get().m_levels;
			LevelTable original = ImportLevels.Parse_Table();

			if( original == null )
			{
				Report( "levels.txt", "original not readable" );
			}
			else
			{
				Compare( "levels", ".m_count",     original.m_count,                        game.m_count,     typeof( uint ) );
				Compare( "levels", ".m_tutorials", original.m_tutorials,                    game.m_tutorials, typeof( uint ) );
				Compare( "levels", ".m_total",     original.m_count + original.m_tutorials, game.m_total,     typeof( uint ) );

				s_skip_tiles = true;

				try
				{
					for( int i=0; (i<original.m_levels.Length) && (i<game.m_data.Length) && (i<table.m_levels.Length); i++ )
					{
						// The game's setup of the freshly read entry, with this level's prefab and grids
						LevelTable.Entry e = original.m_levels[ i ];

						e.m_map   = table.m_levels[ i ].m_map;
						e.m_grids = table.m_levels[ i ].m_grids;

						TMX_Map parsed = ImportLevels.Parse_Map( e.m_name );

						if( (e.m_map == null) || (parsed == null) )
						{
							Report( e.m_name, (e.m_map == null) ? "no level prefab" : "original not readable" );
							continue;
						}

						Level_Data expected = new Level_Data();

						expected.Setup( e );

						// The exit and the checkpoints from the parsed map objects, as the original set them up
						expected.m_tasks.m_exit = Exit_From_TMX( parsed );

						expected.m_num_check_points = 0;

						for( int c=0; c<Level_Data.MAX_CHECK_POINT; c++ )
							expected.m_check_data[ c ] = new Level_CP();

						Check_Points_From_TMX( parsed, expected );

						Compare( e.m_name, "", expected, game.m_data[ i ], typeof( Level_Data ) );
					}
				}
				finally
				{
					s_skip_tiles = false;
				}

				UnityEngine.Object.DestroyImmediate( original );
			}

			Debug.Log( "CHECK: game levels vs original levels.txt and .tmx files: " + s_differences + " differences in " + s_compared + " values" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The exit area as Level_Tasks::Set_Exit read it from the loaded TMX (the first object named "Exit")
		static Poly Exit_From_TMX( TMX_Map tmx )
		{
			TMX_Object_Ex obj = (TMX_Object_Ex)tmx.Find_Object_Name( "Exit" );

			return( (obj != null) ? obj.Make_Poly() : null );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The checkpoints as Level_Data::Setup_Check_Points and Level_CP::Setup read them from the loaded TMX
		static void Check_Points_From_TMX( TMX_Map tmx, Level_Data d )
		{
			App app = App.app;

			for( uint o=0; o<tmx.m_num_olayers; o++ )
			{
				for( TMX_Object_Ex obj = (TMX_Object_Ex)tmx.m_olayers[ o ].m_objects; obj != null; obj = (TMX_Object_Ex)obj.m_next )
				{
					if( (obj.m_name == null) || !string.Equals( obj.m_name, "Check", StringComparison.OrdinalIgnoreCase ) )
						continue;

					if( d.m_num_check_points >= Level_Data.MAX_CHECK_POINT )
						continue;

					Level_CP cp = d.m_check_data[ d.m_num_check_points ];
					v3d      v3;

					cp.m_pos = obj.Get_Centre() / (float)app.m_level.m_pos_h;

					v3 = obj.m_poly.m_bounds.m_xyz1 / (float)app.m_level.m_pos_h;
					cp.m_xz1 = new v2d( v3.x, v3.z );

					v3 = obj.m_poly.m_bounds.m_xyz2 / (float)app.m_level.m_pos_h;
					cp.m_xz2 = new v2d( v3.x, v3.z );

					if( obj.m_type != null )
					{
						uint   l     = (uint)obj.m_type.Length;
						string param = LevelUtil.Get_String( obj.m_type, l, 0, out uint r );

						if( (r > 0) && string.Equals( param, "dynamic", StringComparison.OrdinalIgnoreCase ) )
						{
							param = LevelUtil.Get_String( obj.m_type, l, 1, out _ );
							cp.m_dynamic_id = (uint)CRT.atoi( param );
						}
					}

					d.m_num_check_points++;
				}
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// The prefab as the game's TMX classes (what Level_Map.Build_TMX did until refactor Phase 3f), without the map
		// objects: they are the spawns now
		static TMX_Map Build_TMX( Level_Map map )
		{
			TMX_Map tmx = new TMX_Map();

			tmx.m_filename     = Level_Map.N( map.m_filename );
			tmx.m_version      = Level_Map.N( map.m_version );
			tmx.m_orientation  = Level_Map.N( map.m_orientation );
			tmx.m_render_order = Level_Map.N( map.m_render_order );
			tmx.m_width        = map.m_width;
			tmx.m_height       = map.m_height;
			tmx.m_tile_width   = map.m_tile_width;
			tmx.m_tile_height  = map.m_tile_height;
			tmx.m_pixel_width  = map.m_pixel_width;
			tmx.m_pixel_height = map.m_pixel_height;

			// Tilesets
			for( int i=0; i<map.m_tilesets.Length && i<TMX_Base.MAX_TILESET; i++ )
			{
				Map_Tileset s = map.m_tilesets[ i ];
				TMX_Tileset t = tmx.m_tileset[ i ];

				t.m_base_index   = s.m_base_index;
				t.m_name         = Level_Map.N( s.m_name );
				t.m_tile_width   = s.m_tile_width;
				t.m_tile_height  = s.m_tile_height;
				t.m_total        = s.m_total;
				t.m_columns      = s.m_columns;
				t.m_filename     = Level_Map.N( s.m_filename );
				t.m_image_width  = s.m_image_width;
				t.m_image_height = s.m_image_height;

				if( s.m_has_tiles )
					t.Allocate_Tiles( s.m_total );

				if( !string.IsNullOrEmpty( s.m_gfx ) )
				{
					t.m_gfx = new Sprite( null );

					if( !t.m_gfx.Load( s.m_gfx ) )
						Report( map.name, "unable to load tileset sprite " + s.m_gfx );
				}
			}

			// Tile layers
			Dictionary<UnityEngine.Tilemaps.TileBase, uint> ids = map.Tile_Ids();

			tmx.m_max_tlayers = map.m_max_tlayers;
			tmx.m_tlayers     = new TMX_TLayer[ map.m_max_tlayers ];

			foreach( Map_Tile_Layer m in map.m_tile_layers )
			{
				TMX_TLayer_Ex l = (TMX_TLayer_Ex)tmx.Alloc_TLayer();

				tmx.m_tlayers[ tmx.m_num_tlayers++ ] = l;

				l.m_parent  = tmx;
				l.m_name    = Level_Map.N( m.m_name );
				l.m_colour  = new RGBA( m.m_colour.x, m.m_colour.y, m.m_colour.z, m.m_colour.w );
				((TMX_Layer)l).m_offset = new v2d( m.m_offset.x, m.m_offset.y );
				l.m_type    = m.m_type;

				Properties_To( m.m_properties, m.m_has_properties, l );

				l.m_visible = m.m_visible;
				l.m_width   = m.m_width;
				l.m_height  = m.m_height;
				l.m_sz      = m.m_sz;
				l.m_data    = Level_Map.Layer_Data( m, ids );

				l.m_scale   = m.m_scale;
				l.m_add     = m.m_add;
				l.m_glow    = m.m_glow;
				l.m_freq1   = new v2d( m.m_freq1.x, m.m_freq1.y );
				l.m_freq2   = new v2d( m.m_freq2.x, m.m_freq2.y );
				l.m_offset  = m.m_offset_ex;
				l.m_distort = m.m_distort;
				l.m_amp1    = m.m_amp1;
				l.m_amp2    = m.m_amp2;
				l.m_speed1  = m.m_speed1;
				l.m_speed2  = m.m_speed2;
			}

			// Object layers (their objects are not compared: s_skip_objects)
			tmx.m_max_olayers = map.m_max_olayers;
			tmx.m_olayers     = new TMX_OLayer[ map.m_max_olayers ];

			foreach( Map_Object_Layer m in map.m_object_layers )
			{
				TMX_OLayer l = new TMX_OLayer();

				tmx.m_olayers[ tmx.m_num_olayers++ ] = l;

				l.m_parent = tmx;
				l.m_name   = Level_Map.N( m.m_name );
				l.m_colour = new RGBA( m.m_colour.x, m.m_colour.y, m.m_colour.z, m.m_colour.w );
				l.m_offset = new v2d( m.m_offset.x, m.m_offset.y );
				l.m_type   = m.m_type;

				Properties_To( m.m_properties, m.m_has_properties, l );
			}

			tmx.Finish_Load();

			return( tmx );
		}

		// A stored property list back into the parser's (has_array: whether the parse allocated the array)
		static void Properties_To( Map_Property[] list, bool has_array, TMX_Properties props )
		{
			if( !has_array )
				return;

			props.Allocate_Properties( (uint)list.Length );

			for( int i=0; i<list.Length; i++ )
			{
				Map_Property m = list[ i ];

				props.m_properties[ i ].Set_Raw( m.m_type, Level_Map.N( m.m_name ), m.m_string_null ? null : (m.m_string ?? ""), m.m_float, m.m_int,
				                                 new RGBA( m.m_colour.x, m.m_colour.y, m.m_colour.z, m.m_colour.w ), m.m_bool );
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Compare( string level, string path, object a, object b, Type type )
		{
			// Back links, and what is not map data
			if( path.EndsWith( ".m_parent", StringComparison.Ordinal ) || path.EndsWith( ".m_map", StringComparison.Ordinal ) ||
			    path.EndsWith( ".m_grids", StringComparison.Ordinal ) ||
			    (s_skip_tiles && path.EndsWith( ".m_tiles", StringComparison.Ordinal )) ||
			    (s_skip_objects && path.EndsWith( ".m_objects", StringComparison.Ordinal )) )
				return;

			if( (a == null) || (b == null) )
			{
				s_compared++;

				if( (a == null) != (b == null) )
					Report( level, path + " null vs not null" );

				return;
			}

			if( type == typeof( Sprite ) )
			{
				s_compared++;

				if( ((Sprite)a).Get_Name() != ((Sprite)b).Get_Name() )
					Report( level, path + " sprite " + ((Sprite)a).Get_Name() + " vs " + ((Sprite)b).Get_Name() );

				return;
			}

			if( typeof( UnityEngine.Object ).IsAssignableFrom( type ) || (type == typeof( Texture )) )
			{
				s_compared++;

				if( !ReferenceEquals( a, b ) )
					Report( level, path + " different object" );

				return;
			}

			if( type == typeof( float ) )
			{
				s_compared++;

				float fa = (float)a, fb = (float)b;

				if( float.IsNaN( fa ) && float.IsNaN( fb ) )
					return;

				if( BitConverter.SingleToInt32Bits( fa ) != BitConverter.SingleToInt32Bits( fb ) )
					Report( level, path + " " + fa.ToString( "R" ) + " vs " + fb.ToString( "R" ) );

				return;
			}

			if( type.IsPrimitive || type.IsEnum || (type == typeof( string )) )
			{
				s_compared++;

				if( !a.Equals( b ) )
					Report( level, path + " " + a + " vs " + b );

				return;
			}

			if( type.IsArray )
			{
				Array aa = (Array)a, ba = (Array)b;

				s_compared++;

				if( aa.Length != ba.Length )
				{
					Report( level, path + " length " + aa.Length + " vs " + ba.Length );
					return;
				}

				for( int i=0; i<aa.Length; i++ )
					Compare( level, path + "[" + i + "]", aa.GetValue( i ), ba.GetValue( i ), type.GetElementType() );

				return;
			}

			// Classes by their actual type (TMX_TLayer_Ex in a TMX_TLayer slot)
			if( !type.IsValueType )
			{
				if( a.GetType() != b.GetType() )
				{
					s_compared++;
					Report( level, path + " type " + a.GetType().Name + " vs " + b.GetType().Name );
					return;
				}

				type = a.GetType();
			}

			for( Type t = type; (t != null) && (t != typeof( object )); t = t.BaseType )
			{
				foreach( FieldInfo f in t.GetFields( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly ) )
					Compare( level, path + "." + f.Name, f.GetValue( a ), f.GetValue( b ), f.FieldType );
			}
		}

		static void Report( string level, string what )
		{
			if( s_differences++ < 20 )
				Debug.LogWarning( "CHECK: level " + level + ": " + what );
		}
	}
}
