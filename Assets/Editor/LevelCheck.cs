// --------------------------------------------------------------------------------------------------------------
// Level check (refactor Phase 3): for every level in the LevelTable, builds the game's TMX_Map from the level
// prefab (Level_Map.Build_TMX, from the Tilemaps and the map objects) and parses the original .tmx file into a second
// one (the original parser), then compares every field of the two. Floats bit for bit, textures by reference,
// sprites by sheet name; the parent links are not followed. Also compares the LevelTable with a fresh read of the
// original levels.txt, and each level's Level_Tiles (what the game plays with, refactor Phase 3d: built from the
// prefab asset and its baked grids as the game builds it) with the same values worked out from the parsed map (the
// collision values, Find_Scale's layer per cell and the columns with a value, with the original loops, 3f).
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
		static bool s_skip_tiles;		// Check_Game: the file reading does not build Level_Tiles (Check compares them per map)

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
						TMX_Map built = instance.Build_TMX( null );

						Compare( e.m_name, "", parsed, built, typeof( TMX_Map ) );
					}
					finally
					{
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

			Level original = new Level();

			original.m_tos_h       = app.m_level.m_tos_h;
			original.m_pos_h       = app.m_level.m_pos_h;
			original.m_tile_width  = app.m_level.m_tile_width;
			original.m_tile_height = app.m_level.m_tile_height;

			ImportLevels.With_Originals( () => { original.Init_From_File(); return( true ); } );

			s_skip_tiles = true;

			try
			{
				Compare( "levels", "", original, app.m_level, typeof( Level ) );
			}
			finally
			{
				s_skip_tiles = false;
			}

			Debug.Log( "CHECK: game levels vs original levels.txt and .tmx files: " + s_differences + " differences in " + s_compared + " values" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Compare( string level, string path, object a, object b, Type type )
		{
			// Back links, and what is not map data
			if( path.EndsWith( ".m_parent", StringComparison.Ordinal ) || path.EndsWith( ".m_map", StringComparison.Ordinal ) ||
			    path.EndsWith( ".m_grids", StringComparison.Ordinal ) ||
			    (s_skip_tiles && path.EndsWith( ".m_tiles", StringComparison.Ordinal )) )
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
