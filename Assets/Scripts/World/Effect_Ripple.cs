// --------------------------------------------------------------------------------------------------------------
// Effects upgrade: the screen ripple one shockwave shows in the game world (Iridium/Shock Ripple), from
// Thrusters 2. A quad on the Ripple sorting layer, so it bends the picture of everything on Default (the level,
// ships, effects) and not the HUD. The shockwave is still the game's (Shockwave: where, how big, how long); this
// only draws over its ring. Off with the Distortion option. The screen copy it reads (the 2D renderer's Camera
// Sorting Layer Texture) is only taken on a frame with a ripple showing, so it costs nothing the rest of the time.
//
// Made and pooled by Effect_Looks, under "Iridium Effects" (World layer).
// --------------------------------------------------------------------------------------------------------------

using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Iridium
{
	public class Effect_Ripple : MonoBehaviour
	{
		const float SIZE  = 1.2f;		// the quad's width over the shockwave sprite's full width
		const string LAYER = "Ripple";

		static readonly int ID_Progress = Shader.PropertyToID( "_Progress" );

		static Mesh          s_quad;
		static Renderer2DData s_data;
		static FieldInfo     s_use;

		MeshRenderer          m_renderer;
		MaterialPropertyBlock m_props;

		// ----------------------------------------------------------------------------------------------------------
		public static Effect_Ripple Make( Material material, Transform parent )
		{
			if( material == null )
				return( null );

			GameObject go = new GameObject( "Shock Ripple" );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( parent, false );

			if( Game_World.World_Layer() >= 0 )
				go.layer = Game_World.World_Layer();

			go.AddComponent<MeshFilter>().sharedMesh = Quad();

			Effect_Ripple r = go.AddComponent<Effect_Ripple>();

			r.m_props                         = new MaterialPropertyBlock();
			r.m_renderer                      = go.AddComponent<MeshRenderer>();
			r.m_renderer.sharedMaterial       = material;
			r.m_renderer.sortingLayerName     = LAYER;
			r.m_renderer.shadowCastingMode    = ShadowCastingMode.Off;
			r.m_renderer.receiveShadows       = false;
			r.m_renderer.lightProbeUsage      = LightProbeUsage.Off;
			r.m_renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

			return( r );
		}

		// progress 0..1 of the shockwave; at screen position osp and depth k; size: its full width in screen widths
		public void Show( float progress, v2d osp, float k, float size )
		{
			k *= Game_World.OVER;		// never lost to an assembly's depth

			float width = size * SIZE * Game_World.Units() / k;

			transform.position   = Game_World.From_Screen( osp, k );
			transform.localScale = new Vector3( width, width, 1.0f );

			m_props.SetFloat( ID_Progress, Mathf.Clamp01( progress ) );
			m_renderer.SetPropertyBlock( m_props );
		}

		// A 1 x 1 quad about its centre
		static Mesh Quad()
		{
			if( s_quad != null )
				return( s_quad );

			s_quad           = new Mesh();
			s_quad.name      = "Iridium Ripple Quad";
			s_quad.hideFlags = HideFlags.DontSave;
			s_quad.vertices  = new[] { new Vector3( -0.5f, -0.5f ), new Vector3( -0.5f, 0.5f ), new Vector3( 0.5f, 0.5f ), new Vector3( 0.5f, -0.5f ) };
			s_quad.uv        = new[] { new Vector2( 0, 0 ), new Vector2( 0, 1 ), new Vector2( 1, 1 ), new Vector2( 1, 0 ) };
			s_quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };

			return( s_quad );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The 2D renderer takes its copy of the picture only while on (the asset has it on). URP has no public
		// setting for it.
		public static void Screen_Copy( bool on )
		{
			if( s_data == null )
			{
				UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

				if( urp == null )
					return;

				foreach( ScriptableRendererData d in urp.rendererDataList )
				{
					if( d is Renderer2DData r )
					{
						s_data = r;
						break;
					}
				}

				s_use = typeof( Renderer2DData ).GetField( "m_UseCameraSortingLayersTexture", BindingFlags.Instance | BindingFlags.NonPublic );
			}

			if( (s_data != null) && (s_use != null) && ((bool)s_use.GetValue( s_data ) != on) )
				s_use.SetValue( s_data, on );
		}
	}
}
