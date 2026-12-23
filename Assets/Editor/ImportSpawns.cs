// --------------------------------------------------------------------------------------------------------------
// Iridium > Import Level Spawns (refactor Phase 3e)
//
// Places what the TMX map objects were into the level prefabs: an instance of a spawn prefab (Assets/Prefabs/
// Spawns, one per kind: Turret, Path, Silo_Mine, ...) per enemy object, and the level markers (Coll, Check, Exit),
// each with the settings parsed once from the object's type string (Level_Spawn.Parse) and its path as a Bezier
// Solution spline (PathSplines.Set_Path). Reads the original .tmx files (read only) with the original parser.
//
// Each object layer of a level prefab gets a "Spawns" child holding them, in the order of the TMX objects (the
// order the game sets them up). Its scale maps the TMX pixels onto the Tilemaps, so an object's local position is
// its pixel position (x, -y). Only the Spawns children are replaced; the rest of the prefab is not touched.
//
// Refactor Phase 5 step 4b: the typed enemies are then swapped for instances of their type's variant
// (PlaceVariants.Swap).
//
// Checks while placing: every object's position and polygon rebuilt from the prefab (Level_Placed.Make_Poly) must
// equal the parse bit for bit. SpawnCheck compared the game's setup from them with the old setup from the TMX
// objects (0 differences in all 81 level setups, refactor Phase 3e) until the old setup was removed in 3f.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Iridium.Silo_Type;

namespace Iridium.EditorTools
{
	public static class ImportSpawns
	{
		public const string PREFAB_FOLDER = "Assets/Prefabs/Spawns";
		public const string SPAWNS_NAME   = "Spawns";

		// The map object names the game set up (NME_Handler::Setup, Coll_Handler::Setup, the checkpoints and the
		// exit; compared ignoring case), and the prefab each becomes
		struct Kind
		{
			public string m_prefab;
			public Type   m_component;
			public Action<Level_Placed> m_init;		// prefab defaults
			public string m_settings;				// settings to parse instead of the object's type string

			public Kind( string prefab, Type component, Action<Level_Placed> init = null, string settings = null )
			{
				m_prefab    = prefab;
				m_component = component;
				m_init      = init;
				m_settings  = settings;
			}
		}

		static readonly Dictionary<string, Kind> s_kinds = new Dictionary<string, Kind>( StringComparer.OrdinalIgnoreCase )
		{
			{ "Launcher",      new Kind( "Launcher",      typeof( Spawn_Launcher ) ) },
			{ "Turret",        new Kind( "Turret",        typeof( Spawn_Turret ) ) },
			{ "Mine",          new Kind( "Mine",          typeof( Spawn_Mine ) ) },
			{ "Engine",        new Kind( "Engine",        typeof( Spawn_Engine ) ) },
			{ "Pusher",        new Kind( "Pusher",        typeof( Spawn_Pusher ) ) },
			{ "Silo_Launcher", new Kind( "Silo_Launcher", typeof( Spawn_Silo ), p => ((Spawn_Silo)p).m_silo_type = ST_Homer ) },
			{ "Silo_Turret",   new Kind( "Silo_Turret",   typeof( Spawn_Silo ), p => ((Spawn_Silo)p).m_silo_type = ST_Turret ) },
			{ "Silo_Mine",     new Kind( "Silo_Mine",     typeof( Spawn_Silo ), p => ((Spawn_Silo)p).m_silo_type = ST_Mine ) },
			{ "Silo_Rocket",   new Kind( "Silo_Rocket",   typeof( Spawn_Silo ), p => ((Spawn_Silo)p).m_silo_type = ST_Rocket ) },
			{ "Path",          new Kind( "Path",          typeof( Spawn_Path ) ) },
			{ "Formation",     new Kind( "Formation",     typeof( Spawn_Formation ) ) },
			{ "Laser_Wall",    new Kind( "Laser_Wall",    typeof( Spawn_Laser_Wall ) ) },
			{ "Greeble",       new Kind( "Greeble",       typeof( Spawn_Greeble ) ) },
			{ "Assembly",      new Kind( "Assembly",      typeof( Spawn_Assembly ) ) },
			{ "Asteroids",     new Kind( "Asteroids",     typeof( Spawn_Asteroids ) ) },
			{ "Radar",         new Kind( "Radar",         typeof( Spawn_Structure ), p => ((Spawn_Structure)p).m_structure = "Radar",   "Radar" ) },
			{ "Reactor",       new Kind( "Reactor",       typeof( Spawn_Structure ), p => ((Spawn_Structure)p).m_structure = "Reactor", "Reactor" ) },
			{ "Structure",     new Kind( "Structure",     typeof( Spawn_Structure ) ) },
			{ "Rocket",        new Kind( "Rocket",        typeof( Spawn_Rocket ) ) },
			{ "Coll",          new Kind( "Coll",          typeof( Level_Coll ) ) },
			{ "Check",         new Kind( "Checkpoint",    typeof( Level_Checkpoint ) ) },
			{ "Exit",          new Kind( "Exit",          typeof( Level_Exit ) ) },
		};

		static int s_placed, s_skipped, s_unknown, s_inexact;

		// ----------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Import Level Spawns" )]
		public static void Import_Menu()
		{
			if( !EditorUtility.DisplayDialog( "Import Level Spawns",
			                                  "Replaces the enemies, paths, collision polygons, checkpoints and exits placed in every level prefab with the original .tmx objects, losing any edits made to them in Unity.\n\nImport anyway?",
			                                  "Import", "Cancel" ) )
				return;

			Import();
		}

		// Batch mode: -executeMethod Iridium.EditorTools.ImportSpawns.Import
		public static void Import()
		{
			s_placed = s_skipped = s_unknown = s_inexact = 0;
			PlaceVariants.s_swapped = PlaceVariants.s_unmatched = 0;

			Dictionary<string, GameObject> prefabs = Make_Prefabs();
			LevelTable                     table   = GameData.Get().m_levels;
			int                            levels  = 0;

			try
			{
				foreach( LevelTable.Entry e in table.m_levels )
				{
					if( e.m_map == null )
					{
						Debug.LogError( "SPAWNS: " + e.m_name + ": no level prefab" );
						continue;
					}

					EditorUtility.DisplayProgressBar( "Import Level Spawns", e.m_name, (float)levels / table.m_levels.Length );

					Import_Level( e, prefabs );
					levels++;
				}
			}
			finally
			{
				EditorUtility.ClearProgressBar();
			}

			AssetDatabase.SaveAssets();

			Debug.Log( "SPAWNS: " + levels + " levels, " + s_placed + " objects placed, " + s_skipped + " skipped (refused by their setup), " +
			           s_unknown + " not set up by the game, " + s_inexact + " positions or points not exact; " +
			           PlaceVariants.s_swapped + " as type variants, " + PlaceVariants.s_unmatched + " markers with no variant" );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One prefab per kind (made if missing; an existing one is kept, with any edits)
		static Dictionary<string, GameObject> Make_Prefabs()
		{
			Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

			if( !AssetDatabase.IsValidFolder( "Assets/Prefabs" ) )
				AssetDatabase.CreateFolder( "Assets", "Prefabs" );

			if( !AssetDatabase.IsValidFolder( PREFAB_FOLDER ) )
				AssetDatabase.CreateFolder( "Assets/Prefabs", "Spawns" );

			foreach( Kind k in s_kinds.Values )
			{
				string     path   = PREFAB_FOLDER + "/" + k.m_prefab + ".prefab";
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>( path );

				if( prefab == null )
				{
					GameObject go = new GameObject( k.m_prefab );

					try
					{
						Level_Placed p = (Level_Placed)go.AddComponent( k.m_component );

						k.m_init?.Invoke( p );

						// A path's BezierSpline (required) makes two points of its own: the prefab has none
						PathSplines.Strip_Points( go );

						prefab = PrefabUtility.SaveAsPrefabAsset( go, path );
					}
					finally
					{
						UnityEngine.Object.DestroyImmediate( go );
					}
				}

				prefabs[ k.m_prefab ] = prefab;
			}

			return( prefabs );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The map with its object polygons relative to the objects (the values in the file)
		static TMX_Map Parse_Map_Relative( string filename )
		{
			return( ImportLevels.With_Originals( () =>
			{
				TMX.TMX_flags = TMX.TMX_Poly_Relative;

				TMX_Map tmx = new TMX_Map();

				return( tmx.Load( null, filename, ImportLevels.MAX_TLAYERS, ImportLevels.MAX_OLAYERS ) ? tmx : null );
			} ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Import_Level( LevelTable.Entry e, Dictionary<string, GameObject> prefabs )
		{
			TMX_Map parsed   = ImportLevels.Parse_Map( e.m_name );
			TMX_Map relative = Parse_Map_Relative( e.m_name );

			if( (parsed == null) || (relative == null) )
			{
				Debug.LogError( "SPAWNS: " + e.m_name + ": original not readable" );
				return;
			}

			string     path = AssetDatabase.GetAssetPath( e.m_map );
			GameObject root = PrefabUtility.LoadPrefabContents( path );

			try
			{
				Level_Map map  = root.GetComponent<Level_Map>();
				Vector3   cell = root.GetComponent<Grid>().cellSize;

				if( map.m_object_layers.Length != parsed.m_num_olayers )
				{
					Debug.LogError( "SPAWNS: " + e.m_name + ": " + map.m_object_layers.Length + " object layers in the prefab, " + parsed.m_num_olayers + " in the map" );
					return;
				}

				for( int l=0; l<map.m_object_layers.Length; l++ )
				{
					Transform layer = map.m_object_layers[ l ].transform;
					Transform old   = layer.Find( SPAWNS_NAME );

					if( old != null )
						UnityEngine.Object.DestroyImmediate( old.gameObject );

					GameObject spawns = new GameObject( SPAWNS_NAME );

					spawns.transform.SetParent( layer, false );
					spawns.transform.localScale = new Vector3( cell.x / map.m_tile_width, cell.y / map.m_tile_height, 1.0f );

					TMX_Object_Ex o = (TMX_Object_Ex)parsed.m_olayers[ l ].m_objects;
					TMX_Object_Ex r = (TMX_Object_Ex)relative.m_olayers[ l ].m_objects;

					for( ; o != null; o = (TMX_Object_Ex)o.m_next, r = (TMX_Object_Ex)r.m_next )
					{
						if( (r == null) || (r.m_id != o.m_id) )
						{
							Debug.LogError( "SPAWNS: " + e.m_name + ": the two parses differ at object " + o.m_id );
							return;
						}

						Place( e.m_name, o, r, spawns.transform, prefabs );
					}
				}

				PrefabUtility.SaveAsPrefabAsset( root, path );
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents( root );
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// One map object (o: as the game parsed it, r: the same with its polygon relative to it)
		static void Place( string level, TMX_Object_Ex o, TMX_Object_Ex r, Transform parent, Dictionary<string, GameObject> prefabs )
		{
			if( (o.m_name == null) || !s_kinds.TryGetValue( o.m_name, out Kind kind ) )
			{
				s_unknown++;
				return;
			}

			GameObject   go = (GameObject)PrefabUtility.InstantiatePrefab( prefabs[ kind.m_prefab ], parent );
			Level_Placed p  = go.GetComponent<Level_Placed>();

			go.name = o.m_id + " " + o.m_name;

			p.m_id           = o.m_id;
			p.m_size         = new Vector2( o.m_size.x, o.m_size.y );
			p.m_rot          = o.m_rot;
			p.m_scale        = o.m_scale;
			p.m_drop_credits = o.m_drop_credits;
			p.Set_Pixel_Pos( o.m_pos.x, o.m_pos.y );

			Vector2[] points = new Vector2[ r.m_poly.m_count ];

			for( uint i=0; i<r.m_poly.m_count; i++ )
				points[ i ] = new Vector2( r.m_poly.m_points[ i ].x, r.m_poly.m_points[ i ].z );

			p.m_points = points;

			// Settings
			string settings = kind.m_settings ?? o.m_type;

			if( p is Level_Spawn spawn )
			{
				if( !spawn.Parse( settings, out string error ) )
				{
					Debug.LogWarning( "SPAWNS: " + level + ": object " + o.m_id + " (" + o.m_name + ", \"" + o.m_type + "\") left out: " + error );
					UnityEngine.Object.DestroyImmediate( go );
					s_skipped++;
					return;
				}

				if( error != null )
					Debug.LogWarning( "SPAWNS: " + level + ": object " + o.m_id + " (" + o.m_name + ", \"" + o.m_type + "\"): " + error );
			}
			else if( p is Level_Checkpoint check )
			{
				check.Parse( o.m_type );
			}

			// Refactor Phase 5 step 4b: typed enemies as instances of their type's variant
			p = PlaceVariants.Swap( p );

			// Paths as smooth Bezier Solution splines (a loop for a looping circuit: PathSplines.Set_Path)
			if( p is Level_Path_Spawn path )
				PathSplines.Set_Path( path, points, path.Is_Loop() );

			// Exact?
			if( !Exact( p, o ) )
			{
				s_inexact++;
				Debug.LogError( "SPAWNS: " + level + ": object " + o.m_id + " (" + o.m_name + ") position or points not exact" );
			}

			s_placed++;
		}

		// The position and polygon from the prefab against the parse, bit for bit. A spline loops only for a circuit,
		// a looping path that repeats its first point at the end, and leaves the repeat out (PathSplines.Set_Path), so
		// that last point is not looked for; the bounds are the same without it.
		static bool Exact( Level_Placed p, TMX_Object_Ex o )
		{
			v2d  pos   = p.Pixel_Pos();
			Poly poly  = p.Make_Poly();
			uint count = o.m_poly.m_count;

			if( !Same( pos.x, o.m_pos.x ) || !Same( pos.y, o.m_pos.y ) )
				return( false );

			if( (p is Level_Path_Spawn path) && path.Path_Loops() )
			{
				if( (count <= 2) || !Same( o.m_poly.m_points[ 0 ], o.m_poly.m_points[ count - 1 ] ) )
					return( false );

				count--;
			}

			if( poly.m_count != count )
				return( false );

			for( uint i=0; i<poly.m_count; i++ )
			{
				v3d a = poly.m_points[ i ], b = o.m_poly.m_points[ i ];

				if( !Same( a.x, b.x ) || !Same( a.y, b.y ) || !Same( a.z, b.z ) )
					return( false );
			}

			return( Same( poly.m_bounds.m_xyz1.x, o.m_poly.m_bounds.m_xyz1.x ) && Same( poly.m_bounds.m_xyz1.z, o.m_poly.m_bounds.m_xyz1.z ) &&
			        Same( poly.m_bounds.m_xyz2.x, o.m_poly.m_bounds.m_xyz2.x ) && Same( poly.m_bounds.m_xyz2.z, o.m_poly.m_bounds.m_xyz2.z ) );
		}

		static bool Same( float a, float b )
		{
			return( BitConverter.SingleToInt32Bits( a ) == BitConverter.SingleToInt32Bits( b ) );
		}

		static bool Same( v3d a, v3d b )
		{
			return( Same( a.x, b.x ) && Same( a.y, b.y ) && Same( a.z, b.z ) );
		}
	}
}
