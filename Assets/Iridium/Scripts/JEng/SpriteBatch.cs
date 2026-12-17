// --------------------------------------------------------------------------------------------------------------
// Ordered draw list that stands in for JEng's immediate D3D11 sprite rendering.
//
// Sprite.Render(), D3D_SwapChain.Clear_Depth_Stencil() and Clear_Render_Target() append commands
// here during App.Update; JEngRenderFeature replays them in the same order into an offscreen buffer
// (JEng's m_buffer), which is then drawn into the viewport.
//
// Vertex data: a sprite whose vertices did not change since its last Render() is uploaded once to
// its own GraphicsBuffer and referenced directly (level sections, star fields...). Anything else is
// copied into this frame's transient buffer, so later edits in the same frame cannot affect draws
// already recorded.
//
// Also holds Sprite_Shader, the port of the JEng5 sprite shader state (Shader/Sprite Shader.cpp).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public enum Spr_VShaders
	{
		SVS_Normal,
		SVS_Blur_H,
		SVS_Blur_V,
	}

	public enum Spr_PShaders
	{
		SPS_Normal,
		SPS_Lightmap,
		SPS_Colour,
		SPS_Blur,
		SPS_Blur_More,
		SPS_Distort,
		SPS_Heat,
		SPS_Sine_V,
		SPS_Non_Zero,
		SPS_Liquid,
		SPS_Shockwave,
	}

	// ==============================================================================================================
	// Sprite shader state (global in JEng: one sprite shader shared by every sprite). Port of Shader/Sprite
	// Shader.cpp. The pixel / vertex parameters are captured by each draw command when it is recorded, which is
	// when the C++ uploads them (Sprite::Render -> Set_Parameters).
	// ==============================================================================================================
	public static class Sprite_Shader
	{
		// Pixel_Params
		public static float        m_x1 = -1, m_y1, m_x2, m_y2;
		public static float        m_min_alpha = 0.0f;
		public static float        m_time;
		public static v2d          m_pos, m_size;
		public static v2d          m_value1, m_value2, m_value3, m_value4;
		public static uint         m_flags;
		public static int          m_data;

		// Shaders and the second texture slot (lightmap or mask, t1 / s1 linear wrap)
		public static Spr_VShaders m_vshader = Spr_VShaders.SVS_Normal;
		public static Spr_PShaders m_pshader = Spr_PShaders.SPS_Normal;
		public static Texture      m_lightmap;

		public static void Clip_Rectangle( float x1, float y1, float x2, float y2 )
		{
			m_x1 = x1;
			m_y1 = y1;
			m_x2 = x2;
			m_y2 = y2;
		}

		public static void Clip_Alpha( float alpha )
		{
			m_min_alpha = alpha;
		}

		public static void Clip_Disable()
		{
			m_x1        = -1;
			m_min_alpha = 0.0f;
		}

		public static void Set_Vertex_Shader( Spr_VShaders s )  { m_vshader = s; }
		public static void Set_Pixel_Shader( Spr_PShaders s )   { m_pshader = s; }

		public static void Set_Lightmap( Texture t )            { m_lightmap = t; }
		public static void Set_Mask( Texture t )                { Set_Lightmap( t ); }

		public static void Set_Time( float t )                  { m_time = t; }
		public static void Set_Position( v2d p )                { m_pos  = p; }
		public static void Set_Size( float x, float y )         { m_size = new v2d( x, y ); }
		public static void Set_Values( v2d v1, v2d v2, v2d v3, v2d v4 ) { m_value1 = v1; m_value2 = v2; m_value3 = v3; m_value4 = v4; }
		public static void Set_Flags( uint flags, int data )    { m_flags = flags; m_data = data; }

		// Uploads the constant buffer in the C++. Sprite::Render uploads again before drawing, so here the
		// values are simply read when the draw is recorded.
		public static void Set_Pixel_Parameters()               { }

		// Unbinds the shader textures in the C++
		public static void Clear_Textures()                     { }
	}

	// ==============================================================================================================
	public static class SpriteBatch
	{
		// Z modes
		public const int Z_Off     = 0;
		public const int Z_On      = 1;
		public const int Z_Reverse = 2;

		// Render targets (JEng_Window m_buffer and the two glow buffers)
		public const int T_Buffer  = 0;
		public const int T_Glow_0  = 1;
		public const int T_Glow_1  = 2;

		// Blend modes
		public const int B_Opaque  = 0;
		public const int B_Alpha   = 1;
		public const int B_Add     = 2;
		public const int B_Sub     = 3;

		// Sampler address modes (Spr_Mode)
		public const int SPR_Wrap  = 0;
		public const int SPR_Clamp = 1;
		public const int SPR_Miror = 2;

		public enum Cmd_Type
		{
			Draw,
			Clear_Depth,
			Clear_Colour,
			Set_Target,
		}

		public struct Command
		{
			public Cmd_Type       type;

			// Draw
			public GraphicsBuffer buffer;     // null = transient buffer
			public int            base_vertex;
			public int            quads;
			public Matrix4x4      world;
			public UnityEngine.Texture texture;
			public Color          colour;
			public Vector2        uv_offset;
			public int            pass;       // blend * 3 + zmode
			public int            sampler;    // (filter ? 3 : 0) + mode
			public float          min_alpha;

			// Sprite_Shader state at the time of the draw
			public int            vshader;
			public int            pshader;
			public Vector4        clip;       // x1, y1, x2, y2 (pixels, x1 < 0 = off)
			public float          time;
			public Vector4        pos_size;   // pos.xy, size.xy
			public Vector4        v12;        // v1.xy, v2.xy
			public Vector4        v34;        // v3.xy, v4.xy
			public int            flags;
			public int            data;
			public UnityEngine.Texture lightmap;

			// Set_Target
			public int            target;     // T_Buffer, T_Glow_0, T_Glow_1

			// Clears
			public float          depth;
			public Color          clear_colour;
		}

		static List<Command>  s_commands  = new List<Command>( 4096 );
		static Sprite_VType[] s_transient = new Sprite_VType[ 65536 ];
		static int            s_transient_count;
		static GraphicsBuffer s_transient_buffer;
		static bool           s_transient_uploaded;
		static int            s_frame;

		public static List<Command> Commands     => s_commands;
		public static int           Frame         => s_frame;

		// JEng_Window glow buffers (colour and depth), made by JEng_Window.Setup_Glow_Buffers
		public static RenderTexture[] s_glow_colour = new RenderTexture[ 2 ];
		public static RenderTexture[] s_glow_depth  = new RenderTexture[ 2 ];

		// Viewport (JEng_Viewport position / size in 0-1 of the swap chain, top left origin)
		public static Vector2 s_viewport_pos  = new Vector2( 0, 0 );
		public static Vector2 s_viewport_size = new Vector2( 1, 1 );

		// --------------------------------------------------------------------------------------------------------------
		public static void Begin_Frame()
		{
			s_frame++;
			s_commands.Clear();
			s_transient_count    = 0;
			s_transient_uploaded = false;
		}

		public static void Clear_Depth( float depth )
		{
			Command c = new Command();

			c.type  = Cmd_Type.Clear_Depth;
			c.depth = depth;

			s_commands.Add( c );
		}

		public static void Set_Target( int target )
		{
			Command c = new Command();

			c.type   = Cmd_Type.Set_Target;
			c.target = target;

			s_commands.Add( c );
		}

		public static void Clear_Colour( RGBA colour )
		{
			Command c = new Command();

			c.type         = Cmd_Type.Clear_Colour;
			c.clear_colour = colour;

			s_commands.Add( c );
		}

		// --------------------------------------------------------------------------------------------------------------
		public static void Draw( Sprite spr, int quads, Matrix4x4 world, UnityEngine.Texture texture, RGBA colour, v2d uv_offset, int blend, int zmode, bool filter, int mode )
		{
			if( quads <= 0 )
				return;

			Command c = new Command();

			c.type      = Cmd_Type.Draw;
			c.quads     = quads;
			c.world     = world;
			c.texture   = texture;
			c.colour    = colour;
			c.uv_offset = uv_offset;
			c.pass      = (blend * 3) + zmode;
			c.sampler   = (filter ? 3 : 0) + mode;
			c.min_alpha = Sprite_Shader.m_min_alpha;
			c.vshader   = (int)Sprite_Shader.m_vshader;
			c.pshader   = (int)Sprite_Shader.m_pshader;
			c.clip      = new Vector4( Sprite_Shader.m_x1, Sprite_Shader.m_y1, Sprite_Shader.m_x2, Sprite_Shader.m_y2 );
			c.time      = Sprite_Shader.m_time;
			c.pos_size  = new Vector4( Sprite_Shader.m_pos.x, Sprite_Shader.m_pos.y, Sprite_Shader.m_size.x, Sprite_Shader.m_size.y );
			c.v12       = new Vector4( Sprite_Shader.m_value1.x, Sprite_Shader.m_value1.y, Sprite_Shader.m_value2.x, Sprite_Shader.m_value2.y );
			c.v34       = new Vector4( Sprite_Shader.m_value3.x, Sprite_Shader.m_value3.y, Sprite_Shader.m_value4.x, Sprite_Shader.m_value4.y );
			c.flags     = (int)Sprite_Shader.m_flags;
			c.data      = Sprite_Shader.m_data;
			c.lightmap  = (Sprite_Shader.m_lightmap != null) ? Sprite_Shader.m_lightmap.Get_Texture() : null;

			int verts = quads * 4;

			// Unchanged since its last render: use (and if needed update) the sprite's own buffer,
			// unless that buffer is already referenced this frame with different contents.
			bool use_own = (spr.m_version == spr.m_last_render_version);

			if( use_own )
			{
				bool up_to_date = (spr.m_gpu_buffer != null) && (spr.m_gpu_version == spr.m_version);

				if( !up_to_date )
				{
					if( spr.m_gpu_frame == s_frame )
					{
						use_own = false;
					}
					else
					{
						if( (spr.m_gpu_buffer == null) || (spr.m_gpu_buffer.count < spr.m_vbuffer.Length) )
						{
							if( spr.m_gpu_buffer != null )
								spr.m_gpu_buffer.Release();

							spr.m_gpu_buffer = new GraphicsBuffer( GraphicsBuffer.Target.Structured, Math.Max( 4, spr.m_vbuffer.Length ), Sprite_VType.Stride );
						}

						spr.m_gpu_buffer.SetData( spr.m_vbuffer );
						spr.m_gpu_version = spr.m_version;
					}
				}
			}

			spr.m_last_render_version = spr.m_version;

			if( use_own )
			{
				spr.m_gpu_frame = s_frame;

				c.buffer      = spr.m_gpu_buffer;
				c.base_vertex = 0;
			}
			else
			{
				if( s_transient_count + verts > s_transient.Length )
				{
					int sz = s_transient.Length;

					while( sz < s_transient_count + verts )
						sz *= 2;

					Array.Resize( ref s_transient, sz );
				}

				Array.Copy( spr.m_vbuffer, 0, s_transient, s_transient_count, verts );

				c.buffer           = null;
				c.base_vertex      = s_transient_count;
				s_transient_count += verts;
			}

			s_commands.Add( c );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Called by the render pass (main thread, while recording) before the commands are replayed
		public static GraphicsBuffer Get_Transient_Buffer()
		{
			if( !s_transient_uploaded )
			{
				int need = Math.Max( 4, s_transient_count );

				if( (s_transient_buffer == null) || (s_transient_buffer.count < need) )
				{
					if( s_transient_buffer != null )
						s_transient_buffer.Release();

					int sz = 65536;

					while( sz < need )
						sz *= 2;

					s_transient_buffer = new GraphicsBuffer( GraphicsBuffer.Target.Structured, sz, Sprite_VType.Stride );
				}

				if( s_transient_count > 0 )
					s_transient_buffer.SetData( s_transient, 0, 0, s_transient_count );

				s_transient_uploaded = true;
			}

			return( s_transient_buffer );
		}

		public static void Release()
		{
			if( s_transient_buffer != null )
			{
				s_transient_buffer.Release();
				s_transient_buffer = null;
			}
		}
	}
}
