// --------------------------------------------------------------------------------------------------------------
// The window's glow buffers and render target stack (from JEng5 JEng_Window and D3D_SwapChain).
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.SpriteDefs;

namespace Iridium
{
	public partial class Game_Window
	{
		// Render target stack. The targets are m_buffer and the two glow buffers (Render_Backend.T_*).
		int   m_current_render_target = Render_Backend.T_Buffer;
		int[] m_rt_stack = new int[ 8 ];
		int   m_rts_index;

		public void Reset_Render_Target()
		{
			m_current_render_target = Render_Backend.T_Buffer;
			m_rts_index             = 0;
		}

		public void Set_Render_Target( int target )
		{
			m_current_render_target = target;

			Render_Backend.Set_Target( target );
		}

		public void Push_Render_Target()
		{
			m_rt_stack[ m_rts_index++ ] = m_current_render_target;
		}

		public void Pop_Render_Target( bool restore )
		{
			if( m_rts_index == 0 )
			{
				App.Error( true, "Render Target stack is empty!!!" );
				return;
			}

			int rt = m_rt_stack[ --m_rts_index ];

			if( restore )
				Set_Render_Target( rt );
			else
				m_current_render_target = rt;
		}

		// --------------------------------------------------------------------------------------------------------------
		// Glow buffers (JEng_Window::Initialize). "Quarter size" in the comments, but the C++ makes them an eighth
		// of the screen size (>> 3). Render_Backend makes the render textures (one pair per glow sequence in a frame);
		// here the two buffers are markers in the draw list, and the size follows the output size.
		// --------------------------------------------------------------------------------------------------------------
		Sprite        m_gfx;
		Texture[]     m_glow = new Texture[ 2 ];
		int           m_glow_w, m_glow_h;

		void Setup_Glow_Buffers()
		{
			v2d sz = Get_Size();
			int hw = Math.Max( 1, (int)sz.x >> 2 );		// refactor: quarter size (was an eighth) for the glow outline
			int hh = Math.Max( 1, (int)sz.y >> 2 );

			if( (m_gfx != null) && (hw == m_glow_w) && (hh == m_glow_h) )
				return;

			m_glow_w = hw;
			m_glow_h = hh;

			Render_Backend.Set_Glow_Size( hw, hh );

			for( int i=0; i<2; i++ )
			{
				if( m_glow[ i ] == null )
					m_glow[ i ] = new Texture( i );
			}

			// Setup a sprite so offscreen rendering (Glow effect) can be draw back to screen. Texture 0 is m_buffer,
			// which Iridium never draws through this sprite (the port has no handle to it here).
			if( m_gfx == null )
			{
				m_gfx = new Sprite( this );
				m_gfx.Allocate_Textures( 3 );
				m_gfx.Allocate_Frames( 8 );
				m_gfx.Allocate_Cells( 1 );
				m_gfx.Set_Cell( 0, new v2d(0,0), new v2d(1,1) );
			}

			m_gfx.Set_Texture( 0, null );
			m_gfx.Set_Texture( 1, m_glow[0] );
			m_gfx.Set_Texture( 2, m_glow[1] );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Glow_Setup()
		{
			Push_Render_Target();

			Set_Render_Target( Render_Backend.T_Glow_0 );

			Render_Backend.Clear_Colour( new RGBA(0,0,0,0) );
			Render_Backend.Clear_Depth( 1.0f );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Refactor (James): the tile layer glow as a soft outline just outside the layer drawn into the glow buffer
		// (after Glow_Setup), in place of the original's blur (Glow_Render). After Thrusters 2's sprite outline glow (Sprites/Outline
		// Glow); the colour and the fade in near the player are the original glow's.
		public const float OUTLINE_WIDTH    = 56.0f / 1080.0f;		// halo width, of the screen height
		public const float OUTLINE_SOFTNESS = 1.0f;					// 0 hard edge, 1 fades to nothing at the outer edge

		public void Glow_Outline( RGBA colour, v2d position )
		{
			v2d sz = Get_Size();

			Sprite_Shader.Clear_Textures();

			Pop_Render_Target( true );

			m_gfx.Clear_Frames();
			m_gfx.Set_Frame( -1, 0, new v2d(0,0), new v2d(1,1), 0.0f, RGBA.WHITE, S_Top_Left );

			Sprite_Shader.Set_Vertex_Shader( Spr_VShaders.SVS_Normal );
			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Outline );
			Sprite_Shader.Set_Size( sz.x, sz.y );
			Sprite_Shader.Set_Position( position );
			Sprite_Shader.Set_Values( new v2d( OUTLINE_WIDTH * (sz.y / sz.x), OUTLINE_WIDTH ), new v2d( OUTLINE_SOFTNESS, 0.0f ), new v2d(0,0), new v2d(0,0) );

			m_gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, 1, S_Top_Left|S_Addition|S_Filter|S_Clamp, colour );

			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Normal );
		}
	}
}
