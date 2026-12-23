// --------------------------------------------------------------------------------------------------------------
// Placed variants (refactor Phase 5 step 4b): an enemy placed in a level prefab becomes an instance of a prefab
// from Assets/Prefabs/Enemies in place of the red-box marker from Assets/Prefabs/Spawns, with the marker's spawn
// component added (id, position, size, rotation, scale, credits, 'h' / 'n'):
//   - typed enemies (mines, launchers, rockets, turrets, structures): an instance of their type's variant
//     (Assets/Prefabs/Enemies/<Family>/<type>, Enemy_Type); the type name is the variant's.
//   - silos: an instance of Silo.prefab, referring to their child's variant (Spawn_Silo.m_child).
//   - paths: an instance of Path.prefab, referring to their craft's variant (Spawn_Path.m_craft_variant).
//   - the kinds with no type (greebles, engines, pushers, ...): an instance of their class's prefab.
//   - laser walls: an instance of LaserWall.prefab with a handle per point (Spawn_Laser_Wall.Make_Handles).
//   - assemblies: an instance of Assembly.prefab with their assembly prefab nested (Spawn_Assembly.Asm_Name).
// The marker's other components (a path's spline) are copied across.
//
// Swap keeps the object's place among its siblings (the order the game sets them up in) and its transform. An
// object whose type name no variant has stays a marker (the game refuses it, as the C++ did).
// Import Level Spawns calls Swap for each object it places.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Iridium.CRT;
using static Iridium.Silo_Type;

namespace Iridium.EditorTools
{
	public static class PlaceVariants
	{
		// The kinds placed from Assets/Prefabs/Enemies: the spawn class, the variants its type name is found in,
		// and the name field
		struct Kind
		{
			public Func<Level_Spawn, Enemy_Type_Base[]> m_variants;
			public Func<Level_Spawn, string>            m_get;			// the marker's type name
			public Action<Level_Spawn, string>          m_set;

			// Kinds that refer to the variant (the object is an instance of its class's prefab)
			public Type                                 m_enemy;		// null: the object is the variant's instance
			public Action<Level_Spawn, Enemy_Type_Base> m_refer;

			public Action<Level_Spawn>                  m_after;		// after the swap (laser wall handles)
		}

		static readonly Dictionary<Type, Kind> s_kinds = new Dictionary<Type, Kind>
		{
			{ typeof( Spawn_Mine ), new Kind {
				m_variants = s => GameData.Get().m_mine_variants,
				m_get      = s => ((Spawn_Mine)s).m_mine,
				m_set      = (s, v) => ((Spawn_Mine)s).m_mine = v } },
			{ typeof( Spawn_Launcher ), new Kind {
				m_variants = s => GameData.Get().m_launcher_variants,
				m_get      = s => ((Spawn_Launcher)s).m_launcher,
				m_set      = (s, v) => ((Spawn_Launcher)s).m_launcher = v } },
			{ typeof( Spawn_Rocket ), new Kind {
				m_variants = s => GameData.Get().m_rocket_variants,
				m_get      = s => ((Spawn_Rocket)s).m_rocket,
				m_set      = (s, v) => ((Spawn_Rocket)s).m_rocket = v } },
			{ typeof( Spawn_Turret ), new Kind {
				m_variants = s => GameData.Get().m_turret_variants,
				m_get      = s => ((Spawn_Turret)s).m_turret,
				m_set      = (s, v) => ((Spawn_Turret)s).m_turret = v } },
			{ typeof( Spawn_Structure ), new Kind {
				m_variants = s => GameData.Get().m_structure_variants,
				m_get      = s => ((Spawn_Structure)s).m_structure,
				m_set      = (s, v) => ((Spawn_Structure)s).m_structure = v } },
			{ typeof( Spawn_Silo ), new Kind {
				m_variants = s => Silo_Children( (Spawn_Silo)s ),
				m_get      = s => ((Spawn_Silo)s).m_sub_type,
				m_set      = (s, v) => ((Spawn_Silo)s).m_sub_type = v,
				m_enemy    = typeof( NME_Silo ),
				m_refer    = (s, v) => ((Spawn_Silo)s).m_child = v } },
			{ typeof( Spawn_Path ), new Kind {
				m_variants = s => GameData.Get().m_craft_variants,
				m_get      = s => ((Spawn_Path)s).m_craft,
				m_set      = (s, v) => ((Spawn_Path)s).m_craft = v,
				m_enemy    = typeof( NME_Path ),
				m_refer    = (s, v) => ((Spawn_Path)s).m_craft_variant = (Craft_Type)v } },

			// Plain: an instance of the class's prefab
			{ typeof( Spawn_Greeble ), new Kind { m_enemy = typeof( NME_Greeble ) } },
			{ typeof( Spawn_Engine ),  new Kind { m_enemy = typeof( NME_Engine )  } },
			{ typeof( Spawn_Pusher ),  new Kind { m_enemy = typeof( NME_Pusher )  } },
			{ typeof( Spawn_Formation ), new Kind { m_enemy = typeof( NME_Path ) } },				// the craft are the formation's
			{ typeof( Spawn_Asteroids ), new Kind { m_enemy = typeof( NME_Asteroid_Spawner ) } },
			{ typeof( Spawn_Laser_Wall ), new Kind { m_enemy = typeof( NME_Laser_Wall ), m_after = s => ((Spawn_Laser_Wall)s).Make_Handles() } },
			{ typeof( Spawn_Assembly ),   new Kind { m_enemy = typeof( NME_Asm ),        m_after = s => Nest_Assembly( (Spawn_Assembly)s ) } },
		};

		// The family a silo's child is looked up in (NME_Silo.Init_*)
		static Enemy_Type_Base[] Silo_Children( Spawn_Silo s )
		{
			GameData gd = GameData.Get();

			switch( s.m_silo_type )
			{
				case ST_Homer:  return( gd.m_launcher_variants );
				case ST_Turret: return( gd.m_turret_variants );
				case ST_Mine:   return( gd.m_mine_variants );
				case ST_Rocket: return( gd.m_rocket_variants );
			}

			return( new Enemy_Type_Base[ 0 ] );
		}

		// An assembly's prefab nested as a child of the placed object (Spawn_Assembly.Asm_Name reads it)
		static void Nest_Assembly( Spawn_Assembly s )
		{
			if( s.GetComponentInChildren<Asm_Def>( true ) != null )
				return;

			Asm_Def d = GameData.Get().Find_Assembly( s.m_assembly );

			if( d == null )
			{
				Debug.LogWarning( "VARIANTS: " + Path_Of( s.transform ) + ": no assembly prefab named \"" + s.m_assembly + "\" (nothing nested)" );
				return;
			}

			PrefabUtility.InstantiatePrefab( d.gameObject, s.transform );
		}

		public static int s_swapped, s_unmatched;

		// ----------------------------------------------------------------------------------------------------------
		// The placed object from Assets/Prefabs/Enemies (the marker is destroyed), or the marker as it was
		public static Level_Placed Swap( Level_Placed p )
		{
			if( !(p is Level_Spawn marker) || !s_kinds.TryGetValue( p.GetType(), out Kind kind ) )
				return( p );

			Enemy_Type_Base variant = null;
			GameObject      source  = null;

			if( kind.m_get == null )
			{
				// Plain: already placed if it is not a marker
				string from = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot( p.gameObject );

				if( (from == null) || !from.StartsWith( ImportSpawns.PREFAB_FOLDER + "/" ) )
					return( p );
			}
			else
			{
				string name = kind.m_get( marker );

				// Already placed (the type is the variant's) or nothing to find
				if( string.IsNullOrEmpty( name ) )
					return( p );

				// Matched as the game matches it (NME_Handler.Find_*_Index: the first, ignoring case)
				foreach( Enemy_Type_Base c in kind.m_variants( marker ) )
				{
					if( (c != null) && (_strcmpi( name, c.Row_Name() ) == 0) )
					{
						variant = c;
						break;
					}
				}

				if( variant == null )
				{
					s_unmatched++;
					Debug.LogWarning( "VARIANTS: " + Path_Of( p.transform ) + ": no " + p.GetType().Name + " variant named \"" + name + "\" (left a marker)" );
					return( p );
				}

				source = variant.gameObject;
			}

			if( kind.m_enemy != null )
			{
				Component enemy = GameData.Get().Find_Enemy( kind.m_enemy );

				if( enemy == null )
					throw new Exception( "VARIANTS: no prefab for " + kind.m_enemy.Name + " (Iridium > Make Enemy Prefabs)" );

				source = enemy.gameObject;
			}

			Transform  t  = p.transform;
			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab( source, t.parent );

			go.name = t.name;
			go.transform.SetSiblingIndex( t.GetSiblingIndex() );
			go.transform.localPosition = t.localPosition;
			go.transform.localRotation = t.localRotation;
			go.transform.localScale    = t.localScale;

			Level_Spawn spawn = (Level_Spawn)go.AddComponent( p.GetType() );

			EditorUtility.CopySerialized( marker, spawn );

			// The marker's other components (a path's spline), into the one the spawn required or a new one
			foreach( Component c in p.GetComponents<Component>() )
			{
				if( (c is Transform) || (c == marker) )
					continue;

				Component to = go.GetComponent( c.GetType() );

				if( to == null )
					to = go.AddComponent( c.GetType() );

				EditorUtility.CopySerialized( c, to );
			}

			// Refactor Phase 5: a path's Bezier Solution points (child objects) move across, in their order. The
			// BezierSpline the added spawn required made two points of its own (its Reset): they go first.
			if( spawn is Level_Path_Spawn )
			{
				PathSplines.Strip_Points( go );

				foreach( BezierSolution.BezierPoint bp in p.GetComponentsInChildren<BezierSolution.BezierPoint>( true ) )
					bp.transform.SetParent( go.transform, false );

				go.GetComponent<BezierSolution.BezierSpline>().Refresh();
			}

			if( kind.m_set != null )
				kind.m_set( spawn, null );						// the type is the variant's

			if( kind.m_refer != null )
				kind.m_refer( spawn, variant );

			if( kind.m_after != null )
				kind.m_after( spawn );

			UnityEngine.Object.DestroyImmediate( p.gameObject );
			s_swapped++;

			return( spawn );
		}

		static string Path_Of( Transform t )
		{
			string s = t.name;

			for( t = t.parent; t != null; t = t.parent )
				s = t.name + "/" + s;

			return( s );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Iridium > Place Type Variants: swaps the markers in the level prefabs (the master copy, so edits stay) for
		// variant instances. Objects already placed are left as they are.
		// Batch mode: -executeMethod Iridium.EditorTools.PlaceVariants.Migrate
		[MenuItem( "Iridium/Place Type Variants" )]
		public static void Migrate()
		{
			s_swapped = s_unmatched = 0;

			int levels = 0;

			foreach( LevelTable.Entry e in GameData.Get().m_levels.m_levels )
			{
				if( e.m_map == null )
					continue;

				string     path = AssetDatabase.GetAssetPath( e.m_map );
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				try
				{
					List<Level_Spawn> list = new List<Level_Spawn>( root.GetComponentsInChildren<Level_Spawn>( true ) );
					int               was  = s_swapped;

					foreach( Level_Spawn s in list )
						Swap( s );

					if( s_swapped != was )
						PrefabUtility.SaveAsPrefabAsset( root, path );
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents( root );
				}

				levels++;
			}

			AssetDatabase.SaveAssets();

			Debug.Log( "VARIANTS: " + levels + " levels, " + s_swapped + " markers swapped, " + s_unmatched + " left (no variant)" );
		}
	}
}
