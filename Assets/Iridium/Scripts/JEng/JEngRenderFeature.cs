// --------------------------------------------------------------------------------------------------------------
// URP renderer feature that replays the SpriteBatch command list.
//
// Mirrors JEng_Window::Update: everything is rendered into an offscreen buffer the size of the swap
// chain (m_buffer), which is then drawn into the viewport rectangle (top left origin, 0-1 of the
// swap chain) with filtering, as the C++ does with m_gfx->Render( ..., S_Filter ).
//
// Set_Target commands (Glow_Setup / Glow_Render) switch between m_buffer and the two eighth size glow
// buffers. Each run of commands between switches becomes its own raster pass with that target attached,
// so the glow buffers can be drawn into and then sampled by later passes in the same frame.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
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
			m_pass?.Release();
			SpriteBatch.Release();
		}

		// ==============================================================================================================
		class JEngPass : ScriptableRenderPass
		{
			Material              m_material;
			MaterialPropertyBlock m_props = new MaterialPropertyBlock();

			// RTHandles wrapping the glow render textures (re-made when the textures change)
			RenderTexture[]       m_glow_rt     = new RenderTexture[ 4 ];
			RTHandle[]            m_glow_handle = new RTHandle[ 4 ];

			static readonly int ID_Verts      = Shader.PropertyToID( "_Verts" );
			static readonly int ID_BaseVertex = Shader.PropertyToID( "_BaseVertex" );
			static readonly int ID_World      = Shader.PropertyToID( "_World" );
			static readonly int ID_ScreenSize = Shader.PropertyToID( "_ScreenSize" );
			static readonly int ID_TargetSize = Shader.PropertyToID( "_TargetSize" );
			static readonly int ID_UVOffset   = Shader.PropertyToID( "_UVOffset" );
			static readonly int ID_Colour     = Shader.PropertyToID( "_Colour" );
			static readonly int ID_MinAlpha   = Shader.PropertyToID( "_MinAlpha" );
			static readonly int ID_Sampler    = Shader.PropertyToID( "_Sampler" );
			static readonly int ID_MainTex    = Shader.PropertyToID( "_MainTex" );
			static readonly int ID_Lightmap   = Shader.PropertyToID( "_Lightmap" );
			static readonly int ID_VShader    = Shader.PropertyToID( "_VShader" );
			static readonly int ID_PShader    = Shader.PropertyToID( "_PShader" );
			static readonly int ID_Clip       = Shader.PropertyToID( "_Clip" );
			static readonly int ID_JTime      = Shader.PropertyToID( "_JTime" );
			static readonly int ID_PosSize    = Shader.PropertyToID( "_PosSize" );
			static readonly int ID_V12        = Shader.PropertyToID( "_V12" );
			static readonly int ID_V34        = Shader.PropertyToID( "_V34" );
			static readonly int ID_Flags      = Shader.PropertyToID( "_Flags" );
			static readonly int ID_Data       = Shader.PropertyToID( "_Data" );

			class DrawData
			{
				public Material              material;
				public MaterialPropertyBlock props;
				public GraphicsBuffer        transient;
				public Vector2               screen;
				public Vector2               target;
				public int                   start, end;
			}

			class BlitData
			{
				public TextureHandle source;
				public Rect          viewport;
			}

			struct Segment
			{
				public int target, start, end;
			}

			List<Segment> m_segments = new List<Segment>();

			public JEngPass( Material material )
			{
				m_material = material;
			}

			public void Release()
			{
				for( int i=0; i<m_glow_handle.Length; i++ )
				{
					m_glow_handle[ i ]?.Release();
					m_glow_handle[ i ] = null;
					m_glow_rt[ i ]     = null;
				}
			}

			// 0, 1: glow colour buffers, 2, 3: their depth buffers
			RTHandle Glow_Handle( int index, RenderTexture rt )
			{
				if( m_glow_rt[ index ] != rt )
				{
					m_glow_handle[ index ]?.Release();
					m_glow_handle[ index ] = (rt != null) ? RTHandles.Alloc( rt ) : null;
					m_glow_rt[ index ]     = rt;
				}

				return( m_glow_handle[ index ] );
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

				TextureHandle[] colour = new TextureHandle[ 3 ];
				TextureHandle[] depth  = new TextureHandle[ 3 ];
				Vector2[]       size   = new Vector2[ 3 ];
				bool[]          valid  = new bool[ 3 ];
				bool[]          used   = new bool[ 3 ];

				colour[ SpriteBatch.T_Buffer ] = renderGraph.CreateTexture( cdesc );
				depth [ SpriteBatch.T_Buffer ] = renderGraph.CreateTexture( ddesc );
				size  [ SpriteBatch.T_Buffer ] = new Vector2( w, h );
				valid [ SpriteBatch.T_Buffer ] = true;

				// Glow buffers (JEng_Window::m_glow[0..1])
				for( int g=0; g<2; g++ )
				{
					RenderTexture crt = SpriteBatch.s_glow_colour[ g ];
					RenderTexture drt = SpriteBatch.s_glow_depth [ g ];
					RTHandle      ch  = Glow_Handle( g,     crt );
					RTHandle      dh  = Glow_Handle( g + 2, drt );

					if( (ch != null) && (dh != null) )
					{
						colour[ g+1 ] = renderGraph.ImportTexture( ch );
						depth [ g+1 ] = renderGraph.ImportTexture( dh );
						size  [ g+1 ] = new Vector2( crt.width, crt.height );
						valid [ g+1 ] = true;
					}
				}

				// Split the commands into runs per render target
				var commands = SpriteBatch.Commands;

				m_segments.Clear();

				Segment seg = new Segment { target = SpriteBatch.T_Buffer, start = 0 };

				for( int i=0; i<commands.Count; i++ )
				{
					if( commands[ i ].type == SpriteBatch.Cmd_Type.Set_Target )
					{
						seg.end = i;
						m_segments.Add( seg );

						seg = new Segment { target = commands[ i ].target, start = i + 1 };
					}
				}

				seg.end = commands.Count;
				m_segments.Add( seg );

				GraphicsBuffer transient = SpriteBatch.Get_Transient_Buffer();
				Vector2        screen    = new Vector2( w, h );

				// Replay the sprite commands
				for( int s=0; s<m_segments.Count; s++ )
				{
					Segment sg = m_segments[ s ];

					if( (sg.target < 0) || (sg.target > 2) || !valid[ sg.target ] )
						continue;

					// Always give m_buffer its first pass, it is read by the viewport pass
					if( (sg.end <= sg.start) && ((sg.target != SpriteBatch.T_Buffer) || used[ SpriteBatch.T_Buffer ]) )
						continue;

					using( var builder = renderGraph.AddRasterRenderPass<DrawData>( "JEng Sprites " + sg.target, out DrawData data ) )
					{
						data.material  = m_material;
						data.props     = m_props;
						data.transient = transient;
						data.screen    = screen;
						data.target    = size[ sg.target ];
						data.start     = sg.start;
						data.end       = sg.end;

						AccessFlags access = used[ sg.target ] ? AccessFlags.ReadWrite : AccessFlags.Write;

						builder.SetRenderAttachment( colour[ sg.target ], 0, access );
						builder.SetRenderAttachmentDepth( depth[ sg.target ], access );

						// Glow buffers sampled by this run
						for( int g=0; g<2; g++ )
						{
							if( (g+1 == sg.target) || !valid[ g+1 ] )
								continue;

							RenderTexture rt = SpriteBatch.s_glow_colour[ g ];

							for( int i=sg.start; i<sg.end; i++ )
							{
								if( (commands[ i ].type == SpriteBatch.Cmd_Type.Draw) && (commands[ i ].texture == rt) )
								{
									builder.UseTexture( colour[ g+1 ], AccessFlags.Read );
									break;
								}
							}
						}

						builder.AllowPassCulling( false );
						builder.AllowGlobalStateModification( false );

						builder.SetRenderFunc( (DrawData d, RasterGraphContext ctx) => Execute( d, ctx.cmd ) );
					}

					used[ sg.target ] = true;
				}

				// Draw the buffer into the viewport
				using( var builder = renderGraph.AddRasterRenderPass<BlitData>( "JEng Viewport", out BlitData data ) )
				{
					Vector2 vp = SpriteBatch.s_viewport_pos;
					Vector2 vs = SpriteBatch.s_viewport_size;

					// Top left origin to Unity's bottom left
					float vw = vs.x * w;
					float vh = vs.y * h;

					data.source   = colour[ SpriteBatch.T_Buffer ];
					data.viewport = new Rect( vp.x * w, h - (vp.y * h) - vh, vw, vh );

					builder.UseTexture( colour[ SpriteBatch.T_Buffer ], AccessFlags.Read );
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

				for( int i=d.start; i<d.end; i++ )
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
							p.SetVector ( ID_ScreenSize, d.screen );
							p.SetVector ( ID_TargetSize, d.target );
							p.SetVector ( ID_UVOffset,   c.uv_offset );
							p.SetVector ( ID_Colour,     c.colour );
							p.SetFloat  ( ID_MinAlpha,   c.min_alpha );
							p.SetInteger( ID_Sampler,    c.sampler );
							p.SetTexture( ID_MainTex,    (c.texture  != null) ? c.texture  : Texture2D.blackTexture );
							p.SetTexture( ID_Lightmap,   (c.lightmap != null) ? c.lightmap : Texture2D.blackTexture );
							p.SetInteger( ID_VShader,    c.vshader );
							p.SetInteger( ID_PShader,    c.pshader );
							p.SetVector ( ID_Clip,       c.clip );
							p.SetFloat  ( ID_JTime,      c.time );
							p.SetVector ( ID_PosSize,    c.pos_size );
							p.SetVector ( ID_V12,        c.v12 );
							p.SetVector ( ID_V34,        c.v34 );
							p.SetInteger( ID_Flags,      c.flags );
							p.SetInteger( ID_Data,       c.data );

							cmd.DrawProcedural( Matrix4x4.identity, d.material, c.pass, MeshTopology.Triangles, c.quads * 6, 1, p );
							break;
						}
					}
				}
			}
		}
	}
}
