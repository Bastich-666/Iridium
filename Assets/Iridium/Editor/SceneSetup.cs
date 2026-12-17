// --------------------------------------------------------------------------------------------------------------
// Iridium > Setup Scene
//
// Puts the single App driver into the Main scene. (Render_Backend sets the camera up at run time.)
// Batch entry point (Unity editor closed):
//   Unity.exe -batchmode -nographics -projectPath <project> -executeMethod Iridium.EditorTools.SceneSetup.Batch_All -quit
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class SceneSetup
	{
		const string Scene_Path    = "Assets/Iridium/Scenes/Main.unity";

		// --------------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Setup Scene" )]
		public static void Run()
		{
			Setup_Scene();
		}

		// --------------------------------------------------------------------------------------------------------------
		public static void Batch_All()
		{
			ImportOriginalData.Run();
			Run();
		}

		// --------------------------------------------------------------------------------------------------------------
		static void Setup_Scene()
		{
			var scene = EditorSceneManager.OpenScene( Scene_Path, OpenSceneMode.Single );

			if( UnityEngine.Object.FindFirstObjectByType<App>() == null )
			{
				GameObject go = new GameObject( "App" );
				go.AddComponent<App>();
			}

			Camera cam = Camera.main;

			if( cam != null )
			{
				cam.clearFlags      = CameraClearFlags.SolidColor;
				cam.backgroundColor = Color.black;
			}

			EditorSceneManager.MarkSceneDirty( scene );
			EditorSceneManager.SaveScene( scene );

			// Main scene first in the build list
			EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene( Scene_Path, true ) };

			Debug.Log( "Iridium: Main scene set up" );
		}
	}
}
