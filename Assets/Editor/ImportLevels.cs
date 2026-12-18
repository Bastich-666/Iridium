// --------------------------------------------------------------------------------------------------------------
// Iridium > Import Levels (refactor Phase 3)
//
// Reads the original data/levels.txt and data/levels/*.tmx (read only) with the original parsers and makes:
//   - Tile sprites "tile <n>" on each tileset texture (a 64 pixel grid; the sprite sheet slices on the same
//     textures are kept), a Tile asset per tile in Assets/Tiles/<tileset>, and a Tile Palette per tileset.
//   - A prefab per level in Assets/Levels: a Grid with a Tilemap per TMX tile layer and the object groups with
//     their objects (Level_Map, Map_Tile_Layer, Map_Object_Layer, Map_Object).
//   - Assets/Tables/Levels.asset (LevelTable) with what levels.txt held, registered in GameData.
//
// After the first import the prefabs and the table are the master copy: importing again replaces them.
// Editor/LevelCheck.cs compares the game's view of every prefab with a fresh parse of its TMX file.
//
// Batch: -executeMethod Iridium.EditorTools.ImportLevels.Import
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Iridium.EditorTools
{
	public static class ImportLevels
	{
		public const string LEVEL_FOLDER = "Assets/Levels";
		public const string TILE_FOLDER  = "Assets/Tiles";
		public const string TABLE_PATH   = "Assets/Tables/Levels.asset";
		public const string TILE_PREFIX  = "tile ";

		public const uint MAX_TLAYERS = 64;		// Level_Data.Load: m_data.Load( jwin, tmx, 64, 8 )
		public const uint MAX_OLAYERS = 8;

		// ----------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Import Levels" )]
		public static void Import_Menu()
		{
			if( AssetDatabase.IsValidFolder( LEVEL_FOLDER ) )
			{
				if( !EditorUtility.DisplayDialog( "Import Levels",
				                                  "The level prefabs and the level table are the master copy. Importing again replaces them with the original levels.txt and .tmx files and loses any edits made in Unity.\n\nImport anyway?",
				                                  "Import", "Cancel" ) )
					return;
			}

			Import();
		}

		// ----------------------------------------------------------------------------------------------------------
		// The original parsers, reading the original files
		public static T With_Originals<T>( Func<T> f )
		{
			uint flags = TMX.TMX_flags;

			JEng.Load_Index();
			JEng.s_import_root = ImportDataTables.ORIGINAL_ROOT;
			TMX.TMX_flags      = TMX.TMX_Textures;		// as App sets it

			try
			{
				return( f() );
			}
			finally
			{
				JEng.s_import_root = null;
				TMX.TMX_flags      = flags;
			}
		}

		public static TMX_Map Parse_Map( string filename )
		{
			return( With_Originals( () =>
			{
				TMX_Map tmx = new TMX_Map();

				return( tmx.Load( null, filename, MAX_TLAYERS, MAX_OLAYERS ) ? tmx : null );
			} ) );
		}

		// levels.txt, read as Level.Init and Level_Data.Load read it (without loading the maps)
		public static LevelTable Parse_Table()
		{
			return( With_Originals( () =>
			{
				CFile f = new CFile();

				if( !f.Load( "data/levels.txt" ) )
					return( null );

				LevelTable table = ScriptableObject.CreateInstance<LevelTable>();
				string     line;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					table.m_count = (uint)CRT.atoi( line );

					f.Get_Line( out line, 256 );
					table.m_tutorials = (uint)CRT.atoi( line );

					table.m_levels = new LevelTable.Entry[ table.m_count + table.m_tutorials ];

					for( int i=0; i<table.m_levels.Length; i++ )
						table.m_levels[ i ] = Parse_Entry( f );

					break;
				}

				return( table );
			} ) );
		}

		static LevelTable.Entry Parse_Entry( CFile f )
		{
			LevelTable.Entry e = new LevelTable.Entry();
			string           buf;

			// Level intro text
			LevelUtil.Get_Line( f, out buf, 256 );
			e.m_desc = new string[ (uint)CRT.atoi( buf ) ];

			for( int i=0; i<e.m_desc.Length; i++ )
			{
				LevelUtil.Get_Line( f, out buf, 256 );
				e.m_desc[ i ] = buf;
			}

			// Preview sprite
			LevelUtil.Get_Line( f, out buf, 256 );
			e.m_preview = buf;

			// Map file
			LevelUtil.Get_Line( f, out buf, 256 );
			e.m_name = buf;

			LevelUtil.Get_Line( f, out buf, 256 );  e.m_seed      = (uint)CRT.atoi( buf );
			LevelUtil.Get_Line( f, out buf, 256 );  e.m_stars     = string.Equals( buf, "true", StringComparison.OrdinalIgnoreCase );
			LevelUtil.Get_Line( f, out buf, 256 );  e.m_stars_spd = (float)CRT.atof( buf );
			LevelUtil.Get_Line( f, out buf, 256 );  e.m_blobs     = (uint)CRT.atoi( buf );

			// Background objects
			f.Get_u32( out uint count );

			if( count > 16 )
				Debug.LogError( "IMPORT: more than 16 background objects in " + e.m_name );

			e.m_objects = new LevelTable.Background_Object[ count ];

			for( int i=0; i<count; i++ )
			{
				Level_Object o = new Level_Object();
				o.Load( f );

				e.m_objects[ i ] = new LevelTable.Background_Object
				{
					m_index = o.m_index,
					m_pos   = new Vector3( o.m_pos.x, o.m_pos.y, o.m_pos.z ),
					m_size  = new Vector2( o.m_size.x, o.m_size.y ),
				};
			}

			// Overrides
			LevelUtil.Get_Line( f, out buf, 256 );

			Level_Overrides lo = new Level_Overrides();
			lo.Setup( buf );

			e.m_health          = lo.m_health;
			e.m_shield          = lo.m_shield;
			e.m_detection_range = lo.m_detection_range;
			e.m_fire_rate       = lo.m_fire_rate;
			e.m_shot_speed      = lo.m_shot_speed;
			e.m_damage          = lo.m_damage;
			e.m_regeneration    = lo.m_regeneration;
			e.m_score           = lo.m_score;

			// Tasks
			LevelUtil.Get_Line( f, out buf, 256 );
			e.m_tasks = new LevelTable.Task[ (uint)CRT.atoi( buf ) ];

			for( int i=0; i<e.m_tasks.Length; i++ )
			{
				LevelUtil.Get_Line( f, out buf, 256 );

				Level_Task t = new Level_Task();
				t.Setup( buf );

				e.m_tasks[ i ] = new LevelTable.Task { m_message = t.m_message, m_display = t.m_display, m_ids = t.m_ids };
			}

			// Custom layers (always 0, see LevelTable)
			LevelUtil.Get_Line( f, out buf, 256 );

			if( CRT.atoi( buf ) != 0 )
				Debug.LogError( "IMPORT: " + e.m_name + " has custom layers, which the game cannot load" );

			return( e );
		}

		// ----------------------------------------------------------------------------------------------------------
		public static void Import()
		{
			LevelTable parsed = Parse_Table();

			if( parsed == null )
			{
				Debug.LogError( "IMPORT: unable to read data/levels.txt" );
				return;
			}

			GameData gd = AssetDatabase.LoadAssetAtPath<GameData>( ImportDataTables.GAMEDATA_PATH );

			if( gd == null )
			{
				Debug.LogError( "IMPORT: " + ImportDataTables.GAMEDATA_PATH + " not found (run Iridium > Import Data Tables first)" );
				return;
			}

			Make_Folder( LEVEL_FOLDER );
			Make_Folder( TILE_FOLDER );

			Dictionary<string, TileBase[]> tilesets = new Dictionary<string, TileBase[]>();
			int                            layers   = 0, tiles = 0, cells = 0, objects = 0;

			try
			{
				for( int i=0; i<parsed.m_levels.Length; i++ )
				{
					LevelTable.Entry e = parsed.m_levels[ i ];

					EditorUtility.DisplayProgressBar( "Importing levels", e.m_name, (float)i / parsed.m_levels.Length );

					TMX_Map tmx = Parse_Map( e.m_name );

					if( tmx == null )
					{
						Debug.LogError( "IMPORT: unable to read " + e.m_name );
						continue;
					}

					TMX_Tileset ts = tmx.m_tileset[ 0 ];

					if( (ts.m_gfx == null) || (ts.m_gfx.Get_Texture( 0 ) == null) )
					{
						Debug.LogError( "IMPORT: " + e.m_name + " has no texture for its first tileset" );
						continue;
					}

					if( !tilesets.TryGetValue( ts.m_gfx.Get_Name(), out TileBase[] set ) )
					{
						set = Make_Tiles( ts );
						tilesets.Add( ts.m_gfx.Get_Name(), set );
					}

					e.m_map = Make_Level( e.m_name, tmx, set, ref layers, ref tiles, ref cells, ref objects );

					if( e.m_map != null )
						e.m_grids = BakeLevelGrids.Bake( e.m_map );
				}
			}
			finally
			{
				EditorUtility.ClearProgressBar();
			}

			// The table (copied into the existing asset to keep references to it)
			LevelTable table = AssetDatabase.LoadAssetAtPath<LevelTable>( TABLE_PATH );

			if( table == null )
			{
				AssetDatabase.CreateAsset( parsed, TABLE_PATH );
				table = parsed;
			}
			else
			{
				EditorUtility.CopySerialized( parsed, table );
				EditorUtility.SetDirty( table );
			}

			gd.m_levels = table;
			EditorUtility.SetDirty( gd );
			AssetDatabase.SaveAssets();

			Debug.Log( "IMPORT: " + table.m_levels.Length + " levels (" + table.m_count + " game, " + table.m_tutorials + " tutorial) written to " + LEVEL_FOLDER + ": " +
			           layers + " tile layers, " + tiles + " tiles in Tilemaps, " + cells + " other cells, " + objects + " objects; " + tilesets.Count + " tilesets in " + TILE_FOLDER );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Tiles of a tileset: "tile <n>" sprites on its texture (the grid the C++ TMX_TLayer_Ex::Generate_Buffers drew with:
		// the texture width over the tileset's columns), a Tile asset each, and a palette. Index = TMX tile id - 1.
		static TileBase[] Make_Tiles( TMX_Tileset ts )
		{
			string    name  = ts.m_gfx.Get_Name();
			Texture2D tex   = ts.m_gfx.Get_Texture( 0 ).Get_Texture() as Texture2D;
			string    path  = AssetDatabase.GetAssetPath( tex );
			int       px    = tex.width / (int)ts.m_columns;
			int       tw    = tex.width  / px;
			int       th    = tex.height / px;
			int       count = tw * th;

			// Sprites
			List<SpriteRect> rects = new List<SpriteRect>();

			for( int i=0; i<count; i++ )
			{
				int x = i % tw, y = i / tw;

				rects.Add( new SpriteRect
				{
					name      = TILE_PREFIX + i,
					rect      = new Rect( x * px, tex.height - ((y + 1) * px), px, px ),
					alignment = SpriteAlignment.Center,
					pivot     = new Vector2( 0.5f, 0.5f ),
				} );
			}

			Set_Slices( path, rects, r => r.name.StartsWith( TILE_PREFIX, StringComparison.Ordinal ) );

			Dictionary<string, UnityEngine.Sprite> sprites = new Dictionary<string, UnityEngine.Sprite>();

			foreach( UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath( path ) )
			{
				if( o is UnityEngine.Sprite s )
					sprites[ s.name ] = s;
			}

			// Tile assets
			string folder = TILE_FOLDER + "/" + name;
			Make_Folder( folder );

			TileBase[] tiles = new TileBase[ count ];

			try
			{
				AssetDatabase.StartAssetEditing();

				for( int i=0; i<count; i++ )
				{
					string tpath = folder + "/" + TILE_PREFIX + i + ".asset";
					Tile   tile  = AssetDatabase.LoadAssetAtPath<Tile>( tpath );
					bool   make  = (tile == null);

					if( make )
						tile = ScriptableObject.CreateInstance<Tile>();

					tile.sprite       = sprites[ TILE_PREFIX + i ];
					tile.color        = Color.white;
					tile.colliderType = Tile.ColliderType.None;
					tile.flags        = TileFlags.LockColor;

					if( make )
						AssetDatabase.CreateAsset( tile, tpath );
					else
						EditorUtility.SetDirty( tile );

					tiles[ i ] = tile;
				}
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
			}

			AssetDatabase.SaveAssets();

			for( int i=0; i<count; i++ )
				tiles[ i ] = AssetDatabase.LoadAssetAtPath<Tile>( folder + "/" + TILE_PREFIX + i + ".asset" );

			Make_Palette( name, folder, tiles, tw, tex, px );

			return( tiles );
		}

		// A Tile Palette laid out as the texture is
		static void Make_Palette( string name, string folder, TileBase[] tiles, int tw, Texture2D tex, int px )
		{
			string     path    = folder + "/" + name + " Palette.prefab";
			GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>( path );

			if( palette == null )
			{
				float cell = px / Texture_PPU( tex );

				palette = GridPaletteUtility.CreateNewPalette( folder, name + " Palette", GridLayout.CellLayout.Rectangle,
				                                               GridPalette.CellSizing.Manual, new Vector3( cell, cell, 0.0f ),
				                                               GridLayout.CellSwizzle.XYZ );
				path    = AssetDatabase.GetAssetPath( palette );
			}

			GameObject root = PrefabUtility.LoadPrefabContents( path );

			try
			{
				Tilemap tm = root.GetComponentInChildren<Tilemap>();

				tm.ClearAllTiles();

				Vector3Int[] pos = new Vector3Int[ tiles.Length ];

				for( int i=0; i<tiles.Length; i++ )
					pos[ i ] = new Vector3Int( i % tw, -(i / tw) - 1, 0 );

				tm.SetTiles( pos, tiles );

				PrefabUtility.SaveAsPrefabAsset( root, path );
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents( root );
			}
		}

		static float Texture_PPU( Texture2D tex )
		{
			TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath( AssetDatabase.GetAssetPath( tex ) );

			return( ti.spritePixelsPerUnit );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Sets a texture's slices that match owned, keeping its other slices (sprite IDs are kept by name)
		public static void Set_Slices( string path, List<SpriteRect> mine, Func<SpriteRect, bool> owned )
		{
			TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath( path );

			ti.textureType      = TextureImporterType.Sprite;
			ti.spriteImportMode = SpriteImportMode.Multiple;

			SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
			factories.Init();

			ISpriteEditorDataProvider dp = factories.GetSpriteEditorDataProviderFromObject( ti );
			dp.InitSpriteEditorDataProvider();

			Dictionary<string, GUID> ids  = new Dictionary<string, GUID>();
			List<SpriteRect>         keep = new List<SpriteRect>();

			foreach( SpriteRect r in dp.GetSpriteRects() )
			{
				ids[ r.name ] = r.spriteID;

				if( !owned( r ) )
					keep.Add( r );
			}

			foreach( SpriteRect r in mine )
				r.spriteID = ids.TryGetValue( r.name, out GUID id ) ? id : GUID.Generate();

			keep.AddRange( mine );

			List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();

			foreach( SpriteRect r in keep )
				pairs.Add( new SpriteNameFileIdPair( r.name, r.spriteID ) );

			dp.SetSpriteRects( keep.ToArray() );
			dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs( pairs );
			dp.Apply();

			ti.SaveAndReimport();
		}

		// ----------------------------------------------------------------------------------------------------------
		// A level prefab from a parsed map
		static Level_Map Make_Level( string filename, TMX_Map tmx, TileBase[] tiles, ref int layers, ref int tile_count, ref int cell_count, ref int objects )
		{
			string name = Disk_Name( filename );
			string path = LEVEL_FOLDER + "/" + name + ".prefab";

			Texture2D tex  = tmx.m_tileset[ 0 ].m_gfx.Get_Texture( 0 ).Get_Texture() as Texture2D;
			float     cell = (tex.width / (int)tmx.m_tileset[ 0 ].m_columns) / Texture_PPU( tex );

			GameObject root = new GameObject( name );

			try
			{
				Grid grid = root.AddComponent<Grid>();
				grid.cellSize = new Vector3( cell, cell, 0.0f );

				Level_Map lm = root.AddComponent<Level_Map>();

				lm.m_filename     = tmx.m_filename;
				lm.m_version      = tmx.m_version;
				lm.m_orientation  = tmx.m_orientation;
				lm.m_render_order = tmx.m_render_order;
				lm.m_width        = tmx.m_width;
				lm.m_height       = tmx.m_height;
				lm.m_tile_width   = tmx.m_tile_width;
				lm.m_tile_height  = tmx.m_tile_height;
				lm.m_pixel_width  = tmx.m_pixel_width;
				lm.m_pixel_height = tmx.m_pixel_height;
				lm.m_max_tlayers  = tmx.m_max_tlayers;
				lm.m_max_olayers  = tmx.m_max_olayers;
				lm.m_tiles        = tiles;

				// Tilesets
				lm.m_tilesets = new Map_Tileset[ TMX_Base.MAX_TILESET ];

				for( int i=0; i<TMX_Base.MAX_TILESET; i++ )
				{
					TMX_Tileset t = tmx.m_tileset[ i ];

					if( (t.m_tile != null) && Array.Exists( t.m_tile, x => x != null ) )
						Debug.LogError( "IMPORT: " + name + " tileset " + i + " has per tile data, which the level prefabs do not keep" );

					lm.m_tilesets[ i ] = new Map_Tileset
					{
						m_base_index   = t.m_base_index,
						m_name         = t.m_name,
						m_tile_width   = t.m_tile_width,
						m_tile_height  = t.m_tile_height,
						m_total        = t.m_total,
						m_columns      = t.m_columns,
						m_filename     = t.m_filename,
						m_image_width  = t.m_image_width,
						m_image_height = t.m_image_height,
						m_has_tiles    = (t.m_tile != null),
						m_gfx          = (t.m_gfx != null) ? t.m_gfx.Get_Name() : null,
					};
				}

				// Tile layers
				List<Map_Tile_Layer> tl = new List<Map_Tile_Layer>();

				for( uint i=0; i<tmx.m_num_tlayers; i++ )
				{
					TMX_TLayer_Ex l  = (TMX_TLayer_Ex)tmx.m_tlayers[ i ];
					GameObject    go = new GameObject( l.m_name ?? ("Layer " + i) );

					go.transform.SetParent( root.transform, false );

					Tilemap         tm = go.AddComponent<Tilemap>();
					TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
					Map_Tile_Layer  m  = go.AddComponent<Map_Tile_Layer>();

					tm.color        = new Color( l.m_colour.x, l.m_colour.y, l.m_colour.z, l.m_colour.w );
					tr.sortingOrder = (int)i;
					tr.enabled      = l.m_visible;

					m.m_name           = l.m_name;
					m.m_colour         = new Vector4( l.m_colour.x, l.m_colour.y, l.m_colour.z, l.m_colour.w );
					m.m_offset         = new Vector2( ((TMX_Layer)l).m_offset.x, ((TMX_Layer)l).m_offset.y );
					m.m_type           = l.m_type;
					m.m_has_properties = (l.m_properties != null);
					m.m_properties     = Map_Property.From( l );
					m.m_visible        = l.m_visible;
					m.m_width          = l.m_width;
					m.m_height         = l.m_height;
					m.m_sz             = l.m_sz;
					m.m_scale          = l.m_scale;
					m.m_add            = l.m_add;
					m.m_glow           = l.m_glow;
					m.m_freq1          = new Vector2( l.m_freq1.x, l.m_freq1.y );
					m.m_freq2          = new Vector2( l.m_freq2.x, l.m_freq2.y );
					m.m_offset_ex      = l.m_offset;
					m.m_distort        = l.m_distort;
					m.m_amp1           = l.m_amp1;
					m.m_amp2           = l.m_amp2;
					m.m_speed1         = l.m_speed1;
					m.m_speed2         = l.m_speed2;

					List<TileChangeData> changes = new List<TileChangeData>();
					List<Map_Cell>       other   = new List<Map_Cell>();

					for( uint o=0; o<l.m_sz; o++ )
					{
						uint v = l.m_data[ o ];

						if( v == 0 )
							continue;

						uint id = v & ~Map_Tiles.FLIP_MASK;

						if( (id >= 1) && (id <= tiles.Length) )
						{
							int x = (int)(o % l.m_width), y = (int)(o / l.m_width);

							changes.Add( new TileChangeData( new Vector3Int( x, -y - 1, 0 ), tiles[ id - 1 ], Color.white, Map_Tiles.Matrix( v & Map_Tiles.FLIP_MASK ) ) );
						}
						else
						{
							other.Add( new Map_Cell { m_index = (int)o, m_value = v } );
						}
					}

					tm.SetTiles( changes.ToArray(), true );
					m.m_cells = other.ToArray();

					tile_count += changes.Count;
					cell_count += other.Count;
					layers++;

					tl.Add( m );
				}

				lm.m_tile_layers = tl.ToArray();

				// Object layers
				List<Map_Object_Layer> ol = new List<Map_Object_Layer>();

				for( uint i=0; i<tmx.m_num_olayers; i++ )
				{
					TMX_OLayer l  = tmx.m_olayers[ i ];
					GameObject go = new GameObject( "Objects - " + (l.m_name ?? ("Layer " + i)) );

					go.transform.SetParent( root.transform, false );

					Map_Object_Layer m = go.AddComponent<Map_Object_Layer>();

					m.m_name           = l.m_name;
					m.m_colour         = new Vector4( l.m_colour.x, l.m_colour.y, l.m_colour.z, l.m_colour.w );
					m.m_offset         = new Vector2( l.m_offset.x, l.m_offset.y );
					m.m_type           = l.m_type;
					m.m_has_properties = (l.m_properties != null);
					m.m_properties     = Map_Property.From( l );

					for( TMX_Object_Ex o = (TMX_Object_Ex)l.m_objects; o != null; o = (TMX_Object_Ex)o.m_next )
					{
						GameObject og = new GameObject( o.m_id + " " + (o.m_name ?? "") );

						og.transform.SetParent( go.transform, false );
						og.transform.localPosition = lm.Pixel_To_Local( o.m_pos.x, o.m_pos.y );

						Map_Object mo = og.AddComponent<Map_Object>();

						mo.m_id             = o.m_id;
						mo.m_name           = o.m_name;
						mo.m_type           = o.m_type;
						mo.m_pos            = new Vector2( o.m_pos.x,  o.m_pos.y );
						mo.m_size           = new Vector2( o.m_size.x, o.m_size.y );
						mo.m_rot            = o.m_rot;
						mo.m_points         = new Vector3[ o.m_poly.m_count ];
						mo.m_has_properties = (o.m_properties != null);
						mo.m_properties     = Map_Property.From( o );
						mo.m_scale          = o.m_scale;
						mo.m_colour_ex      = new Vector4( o.m_colour.x, o.m_colour.y, o.m_colour.z, o.m_colour.w );
						mo.m_drop_credits   = o.m_drop_credits;

						for( uint p=0; p<o.m_poly.m_count; p++ )
							mo.m_points[ p ] = new Vector3( o.m_poly.m_points[ p ].x, o.m_poly.m_points[ p ].y, o.m_poly.m_points[ p ].z );

						objects++;
					}

					ol.Add( m );
				}

				lm.m_object_layers = ol.ToArray();

				GameObject prefab = PrefabUtility.SaveAsPrefabAsset( root, path );

				return( prefab.GetComponent<Level_Map>() );
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate( root );
			}
		}

		// The map file's name as it is on disk (levels.txt writes some in lower case)
		static string Disk_Name( string filename )
		{
			string want = Path.GetFileNameWithoutExtension( filename );
			string dir  = ImportDataTables.ORIGINAL_ROOT + "data/levels";

			foreach( string f in Directory.GetFiles( dir, "*.tmx" ) )
			{
				string n = Path.GetFileNameWithoutExtension( f );

				if( string.Equals( n, want, StringComparison.OrdinalIgnoreCase ) )
					return( n );
			}

			return( want );
		}

		public static void Make_Folder( string folder )
		{
			if( AssetDatabase.IsValidFolder( folder ) )
				return;

			string parent = Path.GetDirectoryName( folder ).Replace( '\\', '/' );

			Make_Folder( parent );
			AssetDatabase.CreateFolder( parent, Path.GetFileName( folder ) );
		}
	}
}
