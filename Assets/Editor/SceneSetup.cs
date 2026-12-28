// --------------------------------------------------------------------------------------------------------------
// Iridium > Setup Scene
//
// Puts the single App driver, the three cameras (Game_Cameras) and the front end's pictures (Screen_Pictures) into
// the Main scene. The checks that run the game open that scene first (Open_Main).
// Batch entry point (Unity editor closed):
//   Unity.exe -batchmode -nographics -projectPath <project> -executeMethod Iridium.EditorTools.SceneSetup.Batch_All -quit
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Iridium.EditorTools
{
	public static class SceneSetup
	{
		const string Scene_Path    = "Assets/Scenes/Main.unity";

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
		// The scene the game runs in, for the checks that run it outside play mode
		public static void Open_Main()
		{
			EditorSceneManager.OpenScene( Scene_Path, OpenSceneMode.Single );
		}

		// --------------------------------------------------------------------------------------------------------------
		static void Setup_Cameras()
		{
			Game_Cameras cameras = UnityEngine.Object.FindFirstObjectByType<Game_Cameras>();

			if( cameras == null )
				cameras = new GameObject( "Game Cameras" ).AddComponent<Game_Cameras>();

			Camera screen = Camera.main;

			if( screen == null )
			{
				GameObject go = new GameObject( "Main Camera" );

				go.tag = "MainCamera";
				screen = go.AddComponent<Camera>();
			}

			Camera world     = Child_Camera( cameras.transform, "World Camera" );
			Camera letterbox = Child_Camera( cameras.transform, "Letterbox Camera" );
			int    layer     = LayerMask.NameToLayer( Game_World.WORLD_LAYER );

			// The screen: SCREEN_W x SCREEN_H units about the origin; everything but the world
			screen.orthographic     = true;
			screen.orthographicSize = Game_Cameras.SCREEN_H * 0.5f;
			screen.nearClipPlane    = 0.1f;
			screen.farClipPlane     = 100.0f;
			screen.clearFlags       = CameraClearFlags.SolidColor;
			screen.backgroundColor  = new Color( 0, 0, 0, 0 );		// m_buffer->Clear( RGBA(0,0,0,0), 1.0f )
			screen.cullingMask      = ~(1 << layer);
			screen.depth            = 0.0f;
			screen.transform.SetPositionAndRotation( new Vector3( 0.0f, 0.0f, -10.0f ), Quaternion.identity );
			screen.GetUniversalAdditionalCameraData();

			// The world: cleared as the screen is, off until a level draws
			world.orthographic    = false;
			world.nearClipPlane   = 0.01f;
			world.farClipPlane    = 100000.0f;
			world.clearFlags      = CameraClearFlags.SolidColor;
			world.backgroundColor = new Color( 0, 0, 0, 0 );
			world.cullingMask     = 1 << layer;
			world.depth           = -0.5f;
			world.enabled         = false;

			// Enhancement (James, 2026-12-23): bloom over the game's picture. Only this camera post processes, so the
			// HUD and the menus stay sharp
			UniversalAdditionalCameraData data = world.GetUniversalAdditionalCameraData();
			GameData                      game = GameData.Get();

			if( (game != null) && (game.m_bloom != null) )
			{
				data.renderPostProcessing = true;

				if( !world.TryGetComponent( out Volume volume ) )
					volume = world.gameObject.AddComponent<Volume>();

				volume.isGlobal      = true;
				volume.sharedProfile = game.m_bloom;
			}

			// The bars round the picture
			letterbox.cullingMask     = 0;
			letterbox.orthographic    = true;
			letterbox.clearFlags      = CameraClearFlags.SolidColor;
			letterbox.backgroundColor = Color.black;
			letterbox.depth           = -1.0f;
			letterbox.GetUniversalAdditionalCameraData();

			cameras.Set_Up( world, screen, letterbox );
			EditorUtility.SetDirty( cameras );
		}

		static Camera Child_Camera( Transform parent, string name )
		{
			Transform t = parent.Find( name );

			if( t == null )
			{
				t = new GameObject( name ).transform;
				t.SetParent( parent, false );
			}

			if( !t.TryGetComponent( out Camera camera ) )
				camera = t.gameObject.AddComponent<Camera>();

			return( camera );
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

			Setup_Cameras();

			if( UnityEngine.Object.FindFirstObjectByType<Screen_Pictures>() == null )
				Screen_Pictures.Make();

			EditorSceneManager.MarkSceneDirty( scene );
			EditorSceneManager.SaveScene( scene );

			// Main scene first in the build list
			EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene( Scene_Path, true ) };

			Debug.Log( "Iridium: Main scene set up" );
		}
	}
}
