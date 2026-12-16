// --------------------------------------------------------------------------------------------------------------
// Iridium > Setup Scene
//
// Adds the JEng render feature to the URP 2D renderer and puts the single App driver into the Main scene.
// Batch entry point (Unity editor closed):
//   Unity.exe -batchmode -nographics -projectPath <project> -executeMethod Iridium.EditorTools.SceneSetup.Batch_All -quit
// --------------------------------------------------------------------------------------------------------------

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iridium.EditorTools
{
	public static class SceneSetup
	{
		const string Renderer_Path = "Assets/Iridium/Settings/URP2D_Renderer.asset";
		const string Scene_Path    = "Assets/Iridium/Scenes/Main.unity";

		// --------------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Setup Scene" )]
		public static void Run()
		{
			Setup_Renderer();
			Setup_Scene();
		}

		// --------------------------------------------------------------------------------------------------------------
		public static void Batch_All()
		{
			ImportOriginalData.Run();
			Run();
		}

		// --------------------------------------------------------------------------------------------------------------
		static void Setup_Renderer()
		{
			ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>( Renderer_Path );

			if( data == null )
			{
				Debug.LogError( "Renderer not found: " + Renderer_Path );
				return;
			}

			if( data.rendererFeatures.Any( f => f is JEngRenderFeature ) )
				return;

			JEngRenderFeature feature = ScriptableObject.CreateInstance<JEngRenderFeature>();

			feature.name     = "JEng Render Feature";
			feature.m_shader = Shader.Find( "Iridium/JEngSprite" );

			AssetDatabase.AddObjectToAsset( feature, data );

			data.rendererFeatures.Add( feature );

			// Keep the feature map (local file ids) in step with the feature list
			SerializedObject so  = new SerializedObject( data );
			SerializedProperty map = so.FindProperty( "m_RendererFeatureMap" );

			AssetDatabase.TryGetGUIDAndLocalFileIdentifier( feature, out string _, out long local_id );

			map.arraySize++;
			map.GetArrayElementAtIndex( map.arraySize - 1 ).longValue = local_id;
			so.ApplyModifiedPropertiesWithoutUndo();

			data.SetDirty();
			EditorUtility.SetDirty( data );
			AssetDatabase.SaveAssets();

			Debug.Log( "Iridium: JEng render feature added to " + Renderer_Path );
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
