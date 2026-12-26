// --------------------------------------------------------------------------------------------------------------
// Iridium > Add Object Pictures: gives the object prefabs their own SpriteRenderers (Object_Picture), and makes
// their materials in Assets/Materials/Objects. Safe to run again: renderers are made once.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium.EditorTools
{
	public static class AddObjectPictures
	{
		const string FOLDER = "Assets/Materials/Objects";

		// Prefab, and how many things it usually shows at once (bodies), with whether they drop shadows
		static readonly (string prefab, int bodies, int shadows)[] s_prefabs =
		{
			( "Assets/Prefabs/Enemies/Engine.prefab",     2, 0 ),
			( "Assets/Prefabs/Enemies/Pusher.prefab",     2, 0 ),
			( "Assets/Prefabs/Enemies/Structure.prefab",  2, 0 ),
			( "Assets/Prefabs/Enemies/Turret.prefab",     1, 0 ),
			( "Assets/Prefabs/Enemies/Silo.prefab",       1, 0 ),
			( "Assets/Prefabs/Enemies/Mine.prefab",       1, 1 ),
			( "Assets/Prefabs/Enemies/Launcher.prefab",   3, 0 ),
			( "Assets/Prefabs/Enemies/Greeble.prefab",    2, 0 ),
			( "Assets/Prefabs/Enemies/PathWalker.prefab", 2, 2 ),
			( "Assets/Prefabs/Enemies/Asteroid.prefab",   2, 2 ),
			( "Assets/Prefabs/Enemies/Rocket.prefab",     2, 2 ),
			( "Assets/Prefabs/Enemies/LaserWall.prefab",  6, 0 ),
			( "Assets/Prefabs/Player.prefab",             2, 2 ),
		};

		[MenuItem( "Iridium/Add Object Pictures" )]
		public static void Run()
		{
			// Body materials in the order Object_Picture picks them: alpha, alpha clamped, additive, additive clamped
			Material[] bodies_materials =
			{
				Get_Material( "Object Alpha",          false, false, CompareFunction.Always, false, 0.0f, 0.0f ),
				Get_Material( "Object Alpha Clamp",    false, true,  CompareFunction.Always, false, 0.0f, 0.0f ),
				Get_Material( "Object Additive",       true,  false, CompareFunction.Always, false, 0.0f, 0.0f ),
				Get_Material( "Object Additive Clamp", true,  true,  CompareFunction.Always, false, 0.0f, 0.0f ),
			};

			Material shadow = Get_Material( "Object Shadow", false, false, CompareFunction.Greater, true, 0.05f, 0.8f );

			foreach( (string path, int body_count, int shadow_count) in s_prefabs )
			{
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				if( !root.TryGetComponent( out Object_Picture picture ) )
					picture = root.AddComponent<Object_Picture>();

				List<SpriteRenderer> bodies  = Make_Renderers( root, "Body",   body_count,   bodies_materials[0] );
				List<SpriteRenderer> shadows = Make_Renderers( root, "Shadow", shadow_count, shadow );

				// A shadow to copy from, should one of these ever need it
				if( shadows.Count == 0 )
					shadows = Make_Renderers( root, "Shadow", 1, shadow );

				picture.Set_Up( bodies_materials, bodies, shadows );

				PrefabUtility.SaveAsPrefabAsset( root, path );
				PrefabUtility.UnloadPrefabContents( root );

				Debug.Log( "PICTURES: " + path );
			}

			Add_Assembly_Picture( bodies_materials );
			Add_Effect_Picture( bodies_materials, shadow );

			AssetDatabase.SaveAssets();
		}

		// What the effects need only: the picture Effect_Looks copies for each kind of effect, and the stars' material
		[MenuItem( "Iridium/Add Effect Picture" )]
		public static void Run_Effects()
		{
			Material[] bodies_materials =
			{
				Get_Material( "Object Alpha",          false, false, CompareFunction.Always, false, 0.0f, 0.0f ),
				Get_Material( "Object Alpha Clamp",    false, true,  CompareFunction.Always, false, 0.0f, 0.0f ),
				Get_Material( "Object Additive",       true,  false, CompareFunction.Always, false, 0.0f, 0.0f ),
				Get_Material( "Object Additive Clamp", true,  true,  CompareFunction.Always, false, 0.0f, 0.0f ),
			};

			Add_Effect_Picture( bodies_materials, Get_Material( "Object Shadow", false, false, CompareFunction.Greater, true, 0.05f, 0.8f ) );

			AssetDatabase.SaveAssets();
		}

		static void Add_Effect_Picture( Material[] materials, Material shadow )
		{
			const string PREFAB = "Assets/Prefabs/Effects/Effect Picture.prefab";
			const string STARS  = "Assets/Materials/Effects/Stars.mat";

			if( !AssetDatabase.IsValidFolder( "Assets/Prefabs/Effects" ) )
				AssetDatabase.CreateFolder( "Assets/Prefabs", "Effects" );

			GameObject root = new GameObject( "Effect Picture" );

			root.layer = LayerMask.NameToLayer( Game_World.WORLD_LAYER );

			Object_Picture picture = root.AddComponent<Object_Picture>();

			picture.Set_Up( materials, Make_Renderers( root, "Body", 1, materials[0] ), Make_Renderers( root, "Shadow", 1, shadow ),
			                false, true );

			GameObject saved = PrefabUtility.SaveAsPrefabAsset( root, PREFAB );

			UnityEngine.Object.DestroyImmediate( root );

			Material stars = AssetDatabase.LoadAssetAtPath<Material>( STARS );

			if( stars == null )
			{
				stars = new Material( Shader.Find( "Iridium/Stars" ) );

				AssetDatabase.CreateAsset( stars, STARS );
			}

			GameData data = AssetDatabase.LoadAssetAtPath<GameData>( "Assets/Resources/GameData.asset" );

			data.m_effect_picture = saved.GetComponent<Object_Picture>();
			data.m_stars          = stars;

			EditorUtility.SetDirty( data );

			Debug.Log( "PICTURES: " + PREFAB );
		}

		// An assembly's parts: one body for each, one over another, writing depth (object shadows fall on them), and
		// their own shadow, which lies under the other objects' shadows
		static void Add_Assembly_Picture( Material[] object_materials )
		{
			const string PATH = "Assets/Prefabs/Enemies/Assembly.prefab";

			Material[] materials = (Material[])object_materials.Clone();

			materials[ 1 ] = Get_Material( "Object Assembly", false, true, CompareFunction.Always, true, 0.0f, 0.0f );

			Material shadow = Get_Material( "Object Shadow Assembly", false, false, CompareFunction.Greater, true, 0.0f, 0.9f );

			GameObject root = PrefabUtility.LoadPrefabContents( PATH );

			if( !root.TryGetComponent( out Object_Picture picture ) )
				picture = root.AddComponent<Object_Picture>();

			picture.Set_Up( materials, Make_Renderers( root, "Body", 1, materials[ 1 ] ),
			                Make_Renderers( root, "Shadow", 1, shadow ), true );

			PrefabUtility.SaveAsPrefabAsset( root, PATH );
			PrefabUtility.UnloadPrefabContents( root );

			Debug.Log( "PICTURES: " + PATH );
		}

		// The renderers called "name 0", "name 1"..., made if they are not there
		static List<SpriteRenderer> Make_Renderers( GameObject root, string name, int count, Material material )
		{
			List<SpriteRenderer> list = new List<SpriteRenderer>();

			for( int i=0; ; i++ )
			{
				Transform child = root.transform.Find( name + " " + i );

				if( child != null )
					list.Add( child.GetComponent<SpriteRenderer>() );
				else if( i < count )
					list.Add( Make_Renderer( root, name + " " + i, material ) );
				else
					break;
			}

			return( list );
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

		// The blending of the sprite backend's alpha or additive draws
		static Material Get_Material( string name, bool additive, bool clamp, CompareFunction test, bool write,
		                              float min_alpha, float shadow_depth )
		{
			string   path = FOLDER + "/" + name + ".mat";
			Material m    = AssetDatabase.LoadAssetAtPath<Material>( path );

			if( m == null )
			{
				if( !AssetDatabase.IsValidFolder( FOLDER ) )
					AssetDatabase.CreateFolder( "Assets/Materials", "Objects" );

				m = new Material( Shader.Find( "Iridium/Object" ) );

				AssetDatabase.CreateAsset( m, path );
			}

			m.SetFloat( "_SrcBlend",    (float)BlendMode.SrcAlpha );
			m.SetFloat( "_DstBlend",    (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha) );
			m.SetFloat( "_SrcBlendA",   (float)(additive ? BlendMode.One : BlendMode.SrcAlpha) );
			m.SetFloat( "_DstBlendA",   (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha) );
			m.SetFloat( "_ZTest",       (float)test );
			m.SetFloat( "_ZWrite",      write ? 1.0f : 0.0f );
			m.SetFloat( "_MinAlpha",    min_alpha );
			m.SetFloat( "_ShadowDepth", shadow_depth );
			m.SetFloat( "_Clamp",       clamp ? 1.0f : 0.0f );
			m.enableInstancing = false;

			EditorUtility.SetDirty( m );

			return( m );
		}
	}
}
