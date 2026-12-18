// --------------------------------------------------------------------------------------------------------------
// Sprite shader state (global in JEng: one sprite shader shared by every sprite). Port of Shader/Sprite
// Shader.cpp. The pixel / vertex parameters are captured by each draw when it is recorded
// (Render_Backend.Draw), which is when the C++ uploads them (Sprite::Render -> Set_Parameters).
// --------------------------------------------------------------------------------------------------------------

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
		SPS_Outline,			// refactor: tile layer glow outline (JEng_Window.Glow_Outline)
	}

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
}
