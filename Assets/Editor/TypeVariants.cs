// --------------------------------------------------------------------------------------------------------------
// Type variants (refactor Phase 5 step 4a): writes an enemy type table as prefab variants of its family's prefab,
// one per row (Assets/Prefabs/Enemies/<Family>/<row name>.prefab, the row on the family's Enemy_Type component),
// and returns them in table order for GameData.
//
// A variant that exists is updated in place (its GUID, so every reference to it, stays); a missing one is made.
// Iridium > Import Data Tables calls this with a fresh parse of the original files.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class TypeVariants
	{
		const string ROOT = "Assets/Prefabs/Enemies";

		// ----------------------------------------------------------------------------------------------------------
		public static Mine_Type[] Write_Mines( NME_Mine_Types[] rows )
		{
			return( Write<Mine_Type, NME_Mine_Types>( "Mine", rows, r => r.m_name ) );
		}

		public static Launcher_Type[] Write_Launchers( NME_Launcher_Types[] rows )
		{
			return( Write<Launcher_Type, NME_Launcher_Types>( "Launcher", rows, r => r.m_name ) );
		}

		public static Rocket_Type[] Write_Rockets( NME_Rocket_Types[] rows )
		{
			return( Write<Rocket_Type, NME_Rocket_Types>( "Rocket", rows, r => r.m_name ) );
		}

		public static Turret_Type[] Write_Turrets( NME_Turret_Types[] rows )
		{
			return( Write<Turret_Type, NME_Turret_Types>( "Turret", rows, r => r.m_name ) );
		}

		public static Structure_Type[] Write_Structures( NME_Structure_Types[] rows )
		{
			return( Write<Structure_Type, NME_Structure_Types>( "Structure", rows, r => r.m_name ) );
		}

		// Craft are flown by path walkers: variants of PathWalker.prefab, in their own folder
		public static Craft_Type[] Write_Craft( NME_Craft_Types[] rows )
		{
			return( Write<Craft_Type, NME_Craft_Types>( "Craft", rows, r => r.m_name, "PathWalker" ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// family: the variants' folder (Assets/Prefabs/Enemies/<family>), and the base prefab's name
		// (Assets/Prefabs/Enemies/<base>.prefab) unless it is given apart
		static TC[] Write<TC, TR>( string family, TR[] rows, Func<TR, string> name, string base_name = null ) where TC : Enemy_Type<TR> where TR : class
		{
			string     base_path = ROOT + "/" + (base_name ?? family) + ".prefab";
			string     folder    = ROOT + "/" + family;
			GameObject basep     = AssetDatabase.LoadAssetAtPath<GameObject>( base_path );

			if( basep == null )
				throw new Exception( "TYPES: no base prefab " + base_path + " (Iridium > Make Enemy Prefabs)" );

			if( !AssetDatabase.IsValidFolder( folder ) )
				AssetDatabase.CreateFolder( ROOT, family );

			TC[]            list  = new TC[ rows.Length ];
			HashSet<string> names = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
			int             made  = 0;

			for( int i=0; i<rows.Length; i++ )
			{
				string file = File_Name( name( rows[ i ] ) );

				if( !names.Add( file ) )
					throw new Exception( "TYPES: two " + family + " rows named " + file );

				string     path = folder + "/" + file + ".prefab";
				GameObject go;

				if( AssetDatabase.LoadAssetAtPath<GameObject>( path ) != null )
				{
					go = PrefabUtility.LoadPrefabContents( path );
					Set( go, rows[ i ] );
					PrefabUtility.SaveAsPrefabAsset( go, path );
					PrefabUtility.UnloadPrefabContents( go );
				}
				else
				{
					go      = (GameObject)PrefabUtility.InstantiatePrefab( basep );
					go.name = file;
					Set( go, rows[ i ] );
					PrefabUtility.SaveAsPrefabAsset( go, path );		// an instance of the base saves as its variant
					UnityEngine.Object.DestroyImmediate( go );
					made++;
				}

				list[ i ] = AssetDatabase.LoadAssetAtPath<GameObject>( path ).GetComponent<TC>();
			}

			// Variants in the folder that no row names any more are left alone (references may still use them)
			foreach( string g in AssetDatabase.FindAssets( "t:Prefab", new[] { folder } ) )
			{
				string p = AssetDatabase.GUIDToAssetPath( g );

				if( !names.Contains( Path.GetFileNameWithoutExtension( p ) ) )
					Debug.LogWarning( "TYPES: " + p + " is not in the " + family + " table any more" );
			}

			Debug.Log( "TYPES: " + family + ": " + rows.Length + " variants in " + folder + " (" + made + " made)" );

			return( list );

			void Set( GameObject go, TR row )
			{
				TC tc = go.GetComponent<TC>();

				if( tc == null )
					tc = go.AddComponent<TC>();

				tc.m_type = row;
			}
		}

		// A row name as a file name (the names are plain words, but keep it safe)
		static string File_Name( string name )
		{
			if( string.IsNullOrEmpty( name ) )
				return( "Unnamed" );

			foreach( char c in Path.GetInvalidFileNameChars() )
				name = name.Replace( c, '_' );

			return( name );
		}
	}
}
