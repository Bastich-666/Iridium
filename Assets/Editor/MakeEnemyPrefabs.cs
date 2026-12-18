// --------------------------------------------------------------------------------------------------------------
// Make Enemy Prefabs (refactor Phase 4c): one prefab per object class (the enemies, in Assets/Prefabs/Enemies, and
// the player, Assets/Prefabs/Player.prefab), registered in GameData.m_enemies (found there by the class of its
// component).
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
		const string FOLDER = "Assets/Prefabs";

		// The classes with a prefab, and the prefab's path under Assets/Prefabs (one family per commit, simplest first)
		static readonly (Type type, string name)[] s_enemies =
		{
			( typeof( NME_Greeble ), "Enemies/Greeble" ),
			( typeof( NME_Pusher ),  "Enemies/Pusher"  ),
			( typeof( NME_Engine ),  "Enemies/Engine"  ),
			( typeof( NME_Mine ),    "Enemies/Mine"    ),
			( typeof( NME_Launcher ), "Enemies/Launcher" ),
			( typeof( NME_Rocket ),  "Enemies/Rocket"  ),
			( typeof( NME_Structure ), "Enemies/Structure" ),
			( typeof( NME_Turret ),  "Enemies/Turret"  ),
			( typeof( NME_Silo ),    "Enemies/Silo"    ),
			( typeof( NME_Laser_Wall ), "Enemies/LaserWall" ),
			( typeof( NME_Asteroid ), "Enemies/Asteroid" ),
			( typeof( NME_Asteroid_Spawner ), "Enemies/AsteroidSpawner" ),
			( typeof( NME_Path_Walker ), "Enemies/PathWalker" ),
			( typeof( NME_Path ),   "Enemies/Path"    ),
			( typeof( NME_Asm_Object ), "Enemies/AssemblyObject" ),
			( typeof( NME_Asm ),    "Enemies/Assembly" ),
			( typeof( Player ),     "Player"  ),
		};

		[MenuItem( "Iridium/Make Enemy Prefabs" )]
		public static void Make()
		{
			List<Object> list = new List<Object>();
			int          made = 0;

			foreach( (Type type, string name) in s_enemies )
			{
				string     path   = FOLDER + "/" + name + ".prefab";
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>( path );

				if( prefab == null )
				{
					Directory.CreateDirectory( Path.GetDirectoryName( path ) );

					GameObject go = new GameObject( Path.GetFileName( name ) );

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

			Debug.Log( "ENEMIES: " + list.Count + " object prefabs in " + FOLDER + " (" + made + " made)" );
		}
	}
}
