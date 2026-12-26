// --------------------------------------------------------------------------------------------------------------
// Iridium > Add Object Pictures: gives the object prefabs their own SpriteRenderers (Object_Picture), and makes
// their materials in Assets/Materials/Objects. Safe to run again: renderers are made once.
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium.EditorTools
{
	public static class AddObjectPictures
	{
		const string FOLDER = "Assets/Materials/Objects";

		// Prefab, and the most copies it shows in a frame
		static readonly (string prefab, int copies)[] s_prefabs =
		{
			( "Assets/Prefabs/Enemies/Rocket.prefab", 2 ),
		};

		[MenuItem( "Iridium/Add Object Pictures" )]
		public static void Run()
		{
			Material body   = Get_Material( "Object Alpha",  CompareFunction.Always,  false, 0.0f,  0.0f );
			Material shadow = Get_Material( "Object Shadow", CompareFunction.Greater, true,  0.05f, 0.8f );

			foreach( (string path, int copies) in s_prefabs )
			{
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				if( !root.TryGetComponent( out Object_Picture picture ) )
				{
					SpriteRenderer[] bodies  = new SpriteRenderer[ copies ];
					SpriteRenderer[] shadows = new SpriteRenderer[ copies ];

					for( int i=0; i<copies; i++ )
					{
						bodies[ i ]  = Make_Renderer( root, "Body " + i, body );
						shadows[ i ] = Make_Renderer( root, "Shadow " + i, shadow );
					}

					picture = root.AddComponent<Object_Picture>();
					picture.Set_Renderers( bodies, shadows );

					PrefabUtility.SaveAsPrefabAsset( root, path );
					Debug.Log( "PICTURES: added to " + path );
				}

				PrefabUtility.UnloadPrefabContents( root );
			}

			AssetDatabase.SaveAssets();
		}

		static SpriteRenderer Make_Renderer( GameObject root, string name, Material material )
		{
			GameObject go = new GameObject( name );

			go.layer = LayerMask.NameToLayer( Game_World.WORLD_LAYER );
			go.transform.SetParent( root.transform, false );

			SpriteRenderer r = go.AddComponent<SpriteRenderer>();

			r.sharedMaterial = material;
			r.enabled        = false;

			return( r );
		}

		// Alpha blending, as the sprite backend's
		static Material Get_Material( string name, CompareFunction test, bool write, float min_alpha, float shadow_depth )
		{
			string   path = FOLDER + "/" + name + ".mat";
			Material m    = AssetDatabase.LoadAssetAtPath<Material>( path );

			if( m != null )
				return( m );

			if( !AssetDatabase.IsValidFolder( FOLDER ) )
				AssetDatabase.CreateFolder( "Assets/Materials", "Objects" );

			m = new Material( Shader.Find( "Iridium/Object" ) );

			m.SetFloat( "_SrcBlend",    (float)BlendMode.SrcAlpha );
			m.SetFloat( "_DstBlend",    (float)BlendMode.OneMinusSrcAlpha );
			m.SetFloat( "_SrcBlendA",   (float)BlendMode.SrcAlpha );
			m.SetFloat( "_DstBlendA",   (float)BlendMode.OneMinusSrcAlpha );
			m.SetFloat( "_ZTest",       (float)test );
			m.SetFloat( "_ZWrite",      write ? 1.0f : 0.0f );
			m.SetFloat( "_MinAlpha",    min_alpha );
			m.SetFloat( "_ShadowDepth", shadow_depth );
			m.enableInstancing = false;

			AssetDatabase.CreateAsset( m, path );

			return( m );
		}
	}
}
