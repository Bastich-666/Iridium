// --------------------------------------------------------------------------------------------------------------
// Iridium > Add Tile Materials: the materials the levels' tile layers are drawn with (Assets/Materials/Tiles), set
// in GameData. Safe to run again.
//
// Alpha layers write depth, which the objects' shadows are cast onto (the original's reverse Z draw); additive
// layers leave it alone.
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium.EditorTools
{
	public static class AddTileMaterials
	{
		const string FOLDER = "Assets/Materials/Tiles";

		[MenuItem( "Iridium/Add Tile Materials" )]
		public static void Run()
		{
			if( !AssetDatabase.IsValidFolder( FOLDER ) )
				AssetDatabase.CreateFolder( "Assets/Materials", "Tiles" );

			Material tile = Get_Material( "Tile", "Iridium/Tile" );

			Set_Blend( tile, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha );
			tile.SetFloat( "_ZTest",  (float)CompareFunction.LessEqual );
			tile.SetFloat( "_ZWrite", 1.0f );

			Material add = Get_Material( "Tile Additive", "Iridium/Tile" );

			Set_Blend( add, BlendMode.SrcAlpha, BlendMode.One, BlendMode.One, BlendMode.One );
			add.SetFloat( "_ZTest",  (float)CompareFunction.Always );
			add.SetFloat( "_ZWrite", 0.0f );

			Material glow = Get_Material( "Tile Glow",      "Iridium/Tile Glow" );
			Material bake = Get_Material( "Tile Glow Bake", "Hidden/Iridium/Tile Glow Bake" );

			GameData data = AssetDatabase.LoadAssetAtPath<GameData>( "Assets/Resources/GameData.asset" );

			data.m_tile           = tile;
			data.m_tile_add       = add;
			data.m_tile_glow      = glow;
			data.m_tile_glow_bake = bake;

			EditorUtility.SetDirty( data );
			AssetDatabase.SaveAssets();

			Debug.Log( "TILES: materials in " + FOLDER );
		}

		static Material Get_Material( string name, string shader )
		{
			string   path = FOLDER + "/" + name + ".mat";
			Material m    = AssetDatabase.LoadAssetAtPath<Material>( path );

			if( m == null )
			{
				m = new Material( Shader.Find( shader ) );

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
