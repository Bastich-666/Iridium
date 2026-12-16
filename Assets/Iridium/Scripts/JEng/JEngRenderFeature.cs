// --------------------------------------------------------------------------------------------------------------
// URP renderer feature that replays the SpriteBatch command list.
//
// Mirrors JEng_Window::Update: everything is rendered into an offscreen buffer the size of the swap
// chain (m_buffer), which is then drawn into the viewport rectangle (top left origin, 0-1 of the
// swap chain) with filtering, as the C++ does with m_gfx->Render( ..., S_Filter ).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Iridium
{
	public class JEngRenderFeature : ScriptableRendererFeature
	{
		public Shader m_shader;

		JEngPass m_pass;
		Material m_material;

		public override void Create()
		{
			if( m_shader == null )
				m_shader = Shader.Find( "Iridium/JEngSprite" );

			if( m_shader != null )
				m_material = CoreUtils.CreateEngineMaterial( m_shader );

			m_pass = new JEngPass( m_material );
			m_pass.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
		}

		public override void AddRenderPasses( ScriptableRenderer renderer, ref RenderingData renderingData )
		{
			if( m_material == null )
				return;

			if( renderingData.cameraData.cameraType != CameraType.Game )
				return;

			renderer.EnqueuePass( m_pass );
		}

		protected override void Dispose( bool disposing )
		{
			CoreUtils.Destroy( m_material );
			SpriteBatch.Release();
		}

		// ==============================================================================================================
		class JEngPass : ScriptableRenderPass
		{
			Material              m_material;
			MaterialPropertyBlock m_props = new MaterialPropertyBlock();

			static readonly int ID_Verts      = Shader.PropertyToID( "_Verts" );
			static readonly int ID_BaseVertex = Shader.PropertyToID( "_BaseVertex" );
			static readonly int ID_World      = Shader.PropertyToID( "_World" );
			static readonly int ID_ScreenSize = Shader.PropertyToID( "_ScreenSize" );
			static readonly int ID_UVOffset   = Shader.PropertyToID( "_UVOffset" );
			static readonly int ID_Colour     = Shader.PropertyToID( "_Colour" );
			static readonly int ID_MinAlpha   = Shader.PropertyToID( "_MinAlpha" );
			static readonly int ID_Sampler    = Shader.PropertyToID( "_Sampler" );
			static readonly int ID_MainTex    = Shader.PropertyToID( "_MainTex" );

			class DrawData
			{
				public Material              material;
				public MaterialPropertyBlock props;
				public GraphicsBuffer        transient;
				public Vector2               size;
			}

			class BlitData
			{
				public TextureHandle source;
				public Rect          viewport;
			}

			public JEngPass( Material material )
			{
				m_material = material;
			}

			public override void RecordRenderGraph( RenderGraph renderGraph, ContextContainer frameData )
			{
				UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
				UniversalCameraData   cameraData   = frameData.Get<UniversalCameraData>();

				int w = cameraData.cameraTargetDescriptor.width;
				int h = cameraData.cameraTargetDescriptor.height;

				if( (w <= 0) || (h <= 0) )
					return;

				// Offscreen buffer (JEng_Window::m_buffer)
				TextureDesc cdesc = new TextureDesc( w, h );
				cdesc.format      = GraphicsFormat.R8G8B8A8_UNorm;
				cdesc.name        = "JEng_Buffer";
				cdesc.clearBuffer = false;

				TextureDesc ddesc = new TextureDesc( w, h );
				ddesc.format      = GraphicsFormat.D32_SFloat_S8_UInt;
				ddesc.name        = "JEng_Depth";
				ddesc.clearBuffer = false;

				TextureHandle colour = renderGraph.CreateTexture( cdesc );
				TextureHandle depth  = renderGraph.CreateTexture( ddesc );

				// Replay the sprite commands
				using( var builder = renderGraph.AddRasterRenderPass<DrawData>( "JEng Sprites", out DrawData data ) )
				{
					data.material  = m_material;
					data.props     = m_props;
					data.transient = SpriteBatch.Get_Transient_Buffer();
					data.size      = new Vector2( w, h );

					builder.SetRenderAttachment( colour, 0, AccessFlags.Write );
					builder.SetRenderAttachmentDepth( depth, AccessFlags.Write );
					builder.AllowPassCulling( false );
					builder.AllowGlobalStateModification( false );

					builder.SetRenderFunc( (DrawData d, RasterGraphContext ctx) => Execute( d, ctx.cmd ) );
				}

				// Draw the buffer into the viewport
				using( var builder = renderGraph.AddRasterRenderPass<BlitData>( "JEng Viewport", out BlitData data ) )
				{
					Vector2 vp = SpriteBatch.s_viewport_pos;
					Vector2 vs = SpriteBatch.s_viewport_size;

					// Top left origin to Unity's bottom left
					float vw = vs.x * w;
					float vh = vs.y * h;

					data.source   = colour;
					data.viewport = new Rect( vp.x * w, h - (vp.y * h) - vh, vw, vh );

					builder.UseTexture( colour, AccessFlags.Read );
					builder.SetRenderAttachment( resourceData.activeColorTexture, 0, AccessFlags.Write );
					builder.AllowPassCulling( false );

					builder.SetRenderFunc( (BlitData d, RasterGraphContext ctx) =>
					{
						ctx.cmd.ClearRenderTarget( false, true, Color.black );
						ctx.cmd.SetViewport( d.viewport );
						Blitter.BlitTexture( ctx.cmd, d.source, new Vector4( 1, 1, 0, 0 ), 0, true );
					} );
				}
			}

			static void Execute( DrawData d, RasterCommandBuffer cmd )
			{
				var commands = SpriteBatch.Commands;

				for( int i=0; i<commands.Count; i++ )
				{
					SpriteBatch.Command c = commands[ i ];

					switch( c.type )
					{
						case SpriteBatch.Cmd_Type.Clear_Depth:
							cmd.ClearRenderTarget( RTClearFlags.DepthStencil, Color.black, c.depth, 0 );
							break;

						case SpriteBatch.Cmd_Type.Clear_Colour:
							cmd.ClearRenderTarget( RTClearFlags.Color, c.clear_colour, 1.0f, 0 );
							break;

						case SpriteBatch.Cmd_Type.Draw:
						{
							GraphicsBuffer buf = (c.buffer != null) ? c.buffer : d.transient;

							if( buf == null )
								break;

							MaterialPropertyBlock p = d.props;

							p.Clear();
							p.SetBuffer ( ID_Verts,      buf );
							p.SetInteger( ID_BaseVertex, c.base_vertex );
							p.SetMatrix ( ID_World,      c.world );
							p.SetVector ( ID_ScreenSize, d.size );
							p.SetVector ( ID_UVOffset,   c.uv_offset );
							p.SetVector ( ID_Colour,     c.colour );
							p.SetFloat  ( ID_MinAlpha,   c.min_alpha );
							p.SetInteger( ID_Sampler,    c.sampler );
							p.SetTexture( ID_MainTex,    (c.texture != null) ? (UnityEngine.Texture)c.texture : Texture2D.blackTexture );

							cmd.DrawProcedural( Matrix4x4.identity, d.material, c.pass, MeshTopology.Triangles, c.quads * 6, 1, p );
							break;
						}
					}
				}
			}
		}
	}
}
