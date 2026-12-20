// --------------------------------------------------------------------------------------------------------------
// Placed variants (refactor Phase 5 step 4b): an enemy placed in a level prefab becomes an instance of its type's
// variant (Assets/Prefabs/Enemies/<Family>/<type>, Enemy_Type) in place of the red-box marker from
// Assets/Prefabs/Spawns, with the marker's spawn component added (id, position, size, rotation, scale, credits,
// 'h' / 'n') and the type name taken from the variant.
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

namespace Iridium.EditorTools
{
	public static class PlaceVariants
	{
		// The kinds placed as variants: the spawn class, its variants and its type name field
		struct Kind
		{
			public Func<GameData, Enemy_Type_Base[]> m_variants;
			public Func<Level_Spawn, string>         m_get;			// the marker's type name
			public Action<Level_Spawn, string>       m_set;
		}

		static readonly Dictionary<Type, Kind> s_kinds = new Dictionary<Type, Kind>
		{
			{ typeof( Spawn_Mine ), new Kind {
				m_variants = gd => gd.m_mine_variants,
				m_get      = s => ((Spawn_Mine)s).m_mine,
				m_set      = (s, v) => ((Spawn_Mine)s).m_mine = v } },
			{ typeof( Spawn_Launcher ), new Kind {
				m_variants = gd => gd.m_launcher_variants,
				m_get      = s => ((Spawn_Launcher)s).m_launcher,
				m_set      = (s, v) => ((Spawn_Launcher)s).m_launcher = v } },
			{ typeof( Spawn_Rocket ), new Kind {
				m_variants = gd => gd.m_rocket_variants,
				m_get      = s => ((Spawn_Rocket)s).m_rocket,
				m_set      = (s, v) => ((Spawn_Rocket)s).m_rocket = v } },
			{ typeof( Spawn_Turret ), new Kind {
				m_variants = gd => gd.m_turret_variants,
				m_get      = s => ((Spawn_Turret)s).m_turret,
				m_set      = (s, v) => ((Spawn_Turret)s).m_turret = v } },
			{ typeof( Spawn_Structure ), new Kind {
				m_variants = gd => gd.m_structure_variants,
				m_get      = s => ((Spawn_Structure)s).m_structure,
				m_set      = (s, v) => ((Spawn_Structure)s).m_structure = v } },
		};

		public static int s_swapped, s_unmatched;

		// ----------------------------------------------------------------------------------------------------------
		// The placed object as its variant's instance (the marker is destroyed), or the marker as it was
		public static Level_Placed Swap( Level_Placed p )
		{
			if( !(p is Level_Spawn marker) || !s_kinds.TryGetValue( p.GetType(), out Kind kind ) )
				return( p );

			string          name    = kind.m_get( marker );
			Enemy_Type_Base variant = null;

			// Already a variant instance (its type name is the variant's)
			if( string.IsNullOrEmpty( name ) && (p.GetComponent<Enemy_Type_Base>() != null) )
				return( p );

			// Matched as the game matches it (NME_Handler.Find_*_Index: the first, ignoring case)
			foreach( Enemy_Type_Base c in kind.m_variants( GameData.Get() ) )
			{
				if( (c != null) && (name != null) && (_strcmpi( name, c.Row_Name() ) == 0) )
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

			Transform  t  = p.transform;
			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab( variant.gameObject, t.parent );

			go.name = t.name;
			go.transform.SetSiblingIndex( t.GetSiblingIndex() );
			go.transform.localPosition = t.localPosition;
			go.transform.localRotation = t.localRotation;
			go.transform.localScale    = t.localScale;

			Level_Spawn spawn = (Level_Spawn)go.AddComponent( p.GetType() );

			EditorUtility.CopySerialized( marker, spawn );
			kind.m_set( spawn, null );							// the type is the variant's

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
		// variant instances. Objects already placed as variants are left as they are.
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

			Debug.Log( "VARIANTS: " + levels + " levels, " + s_swapped + " markers swapped for variants, " + s_unmatched + " left (no variant)" );
		}
	}
}
