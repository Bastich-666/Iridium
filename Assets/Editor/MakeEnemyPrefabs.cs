// --------------------------------------------------------------------------------------------------------------
// Make Enemy Prefabs (refactor Phase 4c): one prefab per enemy class that has moved out of the port, in
// Assets/Prefabs/Enemies, registered in GameData.m_enemies (found there by the class of its component).
//
//   Iridium > Make Enemy Prefabs, or batch: -executeMethod Iridium.EditorTools.MakeEnemyPrefabs.Make
//
// A prefab is a GameObject with the class's component. Its values are the inspector's template only: the game
// puts a fresh component on each pooled instance (see Objects), so nothing is read from them in play. A prefab
// that already exists is kept as it is (edits and references stay); only missing ones are made. The list is
// written again every time.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class MakeEnemyPrefabs
	{
		const string FOLDER = "Assets/Prefabs/Enemies";

		// The classes with a prefab, and the prefab's name (one family per commit, simplest first)
		static readonly (Type type, string name)[] s_enemies =
		{
			( typeof( NME_Greeble ), "Greeble" ),
			( typeof( NME_Pusher ),  "Pusher"  ),
			( typeof( NME_Engine ),  "Engine"  ),
			( typeof( NME_Mine ),    "Mine"    ),
			( typeof( NME_Launcher ), "Launcher" ),
			( typeof( NME_Rocket ),  "Rocket"  ),
			( typeof( NME_Structure ), "Structure" ),
			( typeof( NME_Turret ),  "Turret"  ),
			( typeof( NME_Silo ),    "Silo"    ),
			( typeof( NME_Laser_Wall ), "LaserWall" ),
			( typeof( NME_Asteroid ), "Asteroid" ),
			( typeof( NME_Asteroid_Spawner ), "AsteroidSpawner" ),
			( typeof( NME_Path_Walker ), "PathWalker" ),
			( typeof( NME_Path ),   "Path"    ),
			( typeof( NME_Asm_Object ), "AssemblyObject" ),
			( typeof( NME_Asm ),    "Assembly" ),
		};

		[MenuItem( "Iridium/Make Enemy Prefabs" )]
		public static void Make()
		{
			Directory.CreateDirectory( FOLDER );

			List<Object> list = new List<Object>();
			int          made = 0;

			foreach( (Type type, string name) in s_enemies )
			{
				string     path   = FOLDER + "/" + name + ".prefab";
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>( path );

				if( prefab == null )
				{
					GameObject go = new GameObject( name );

					go.AddComponent( type );

					prefab = PrefabUtility.SaveAsPrefabAsset( go, path );

					UnityEngine.Object.DestroyImmediate( go );
					made++;
				}

				Object o = prefab.GetComponent( type ) as Object;

				if( ReferenceEquals( o, null ) )
				{
					Debug.LogError( "ENEMIES: " + path + " has no " + type.Name + " component" );
					continue;
				}

				list.Add( o );
			}

			GameData gd = GameData.Get();

			gd.m_enemies = list.ToArray();
			gd.Reset_Lookup();
			EditorUtility.SetDirty( gd );
			AssetDatabase.SaveAssets();

			Debug.Log( "ENEMIES: " + list.Count + " enemy prefabs in " + FOLDER + " (" + made + " made)" );
		}
	}
}
