// --------------------------------------------------------------------------------------------------------------
// Iridium > Add Enemy Previews (refactor Phase 5 step 4, previews): puts an Enemy_Preview on each family prefab that
// has a Scene view preview, so its variants and the enemies placed in the levels draw their frame in place of the
// red-box gizmo. Idempotent: a prefab that has one is left alone. Add a family to FAMILIES when its spawn or type
// gives a frame (Level_Spawn.Preview, Enemy_Type_Base.Preview).
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class EnemyPreviews
	{
		const string FOLDER = "Assets/Prefabs/Enemies/";

		static readonly string[] FAMILIES =
		{
			"Mine", "Launcher", "Rocket", "Turret", "Structure",
		};

		[MenuItem( "Iridium/Add Enemy Previews" )]
		public static void Add()
		{
			int added = 0;

			foreach( string family in FAMILIES )
			{
				string     path   = FOLDER + family + ".prefab";
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>( path );

				if( prefab == null )
				{
					Debug.LogWarning( "Add Enemy Previews: no prefab " + path );
					continue;
				}

				if( prefab.GetComponent<Enemy_Preview>() != null )
					continue;

				GameObject root = PrefabUtility.LoadPrefabContents( path );

				root.AddComponent<Enemy_Preview>();
				PrefabUtility.SaveAsPrefabAsset( root, path );
				PrefabUtility.UnloadPrefabContents( root );

				added++;
			}

			AssetDatabase.SaveAssets();

			Debug.Log( "Add Enemy Previews: added to " + added + " prefabs" );
		}
	}
}
