// --------------------------------------------------------------------------------------------------------------
// Iridium > Add Screen Materials: the materials the front end's pictures are drawn with (Assets/Materials/Screen),
// set in GameData. Safe to run again.
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium.EditorTools
{
	public static class AddScreenMaterials
	{
		const string FOLDER = "Assets/Materials/Screen";

		[MenuItem( "Iridium/Add Screen Materials" )]
		public static void Run()
		{
			if( !AssetDatabase.IsValidFolder( FOLDER ) )
				AssetDatabase.CreateFolder( "Assets/Materials", "Screen" );

			Material alpha = Get_Material( "Screen" );

			Set_Blend( alpha, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha );

			Material add = Get_Material( "Screen Additive" );

			Set_Blend( add, BlendMode.SrcAlpha, BlendMode.One, BlendMode.One, BlendMode.One );

			GameData data = AssetDatabase.LoadAssetAtPath<GameData>( "Assets/Resources/GameData.asset" );

			data.m_screen     = alpha;
			data.m_screen_add = add;

			EditorUtility.SetDirty( data );
			AssetDatabase.SaveAssets();

			Debug.Log( "SCREEN: materials in " + FOLDER );
		}

		static Material Get_Material( string name )
		{
			string   path = FOLDER + "/" + name + ".mat";
			Material m    = AssetDatabase.LoadAssetAtPath<Material>( path );

			if( m == null )
			{
				m = new Material( Shader.Find( "Iridium/Screen" ) );

				AssetDatabase.CreateAsset( m, path );
			}

			EditorUtility.SetDirty( m );

			return( m );
		}

		static void Set_Blend( Material m, BlendMode src, BlendMode dst, BlendMode src_alpha, BlendMode dst_alpha )
		{
			m.SetFloat( "_SrcBlend",  (float)src );
			m.SetFloat( "_DstBlend",  (float)dst );
			m.SetFloat( "_SrcBlendA", (float)src_alpha );
			m.SetFloat( "_DstBlendA", (float)dst_alpha );
		}
	}
}
