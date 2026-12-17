// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Sprite.cpp / Sprite.h (sprite rendering interface)
//
// The D3D11 dynamic vertex buffer is a CPU array (m_vbuffer). Render() does not draw straight away:
// it records a draw (matrix, texture, states and the first m_count quads) into SpriteBatch, which a
// URP render pass replays in the same order later in the frame.
//
// Note: the C++ Lock() maps the vertex buffer with D3D11_MAP_WRITE_DISCARD, so frames written before
// an earlier Render() are formally undefined after the next Lock(). The CPU array here keeps them,
// which is what drivers normally gave in practice.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Runtime.InteropServices;
using UnityEngine;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	// Sprite control flags (Sprite.h)
	// ==============================================================================================================
	public static class SpriteDefs
	{
		// Centreing flags
		public const uint S_Centre       = 0x1;
		public const uint S_Base         = 0x2;

		public const uint S_Left         = 0x4;
		public const uint S_Right        = 0x8;
		public const uint S_Top          = 0x10;
		public const uint S_Bottom       = 0x20;

		public const uint S_Top_Left     = S_Left|S_Top;
		public const uint S_Top_Right    = S_Right|S_Top;
		public const uint S_Bottom_Left  = S_Left|S_Bottom;
		public const uint S_Bottom_Right = S_Right|S_Bottom;

		// Rendering flags
		public const uint S_Clamp        = 0x40;
		public const uint S_Filter       = 0x80;
		public const uint S_Pixels       = 0x100;

		public const uint S_Alpha        = 0X200;
		public const uint S_Addition     = 0X400;
		public const uint S_Subtraction  = 0X800;
		public const uint S_Lightmap     = 0X1000;

		public const uint S_Clear        = 0X4000;
		public const uint S_Use_Z        = 0X8000;
		public const uint S_Reverse_Z    = 0X10000;
		public const uint S_Mirror_X     = 0X20000;
		public const uint S_Mirror_Y     = 0X40000;
		public const uint S_Mirror       = 0X60000;

		public const uint S_Format       = 0x2000;
		public const uint S_Fixed_Width  = 0X80000;

		public const float S_Tab         = 0.03f;
	}

	// ==============================================================================================================
	public class Sprite_Cell
	{
		public v2d   pos;

		public v2d   size;     // UV size
		public float aspect;   // Aspect ratio

		public v2d   psize;    // Pixel size
		public float paspect;  // Pixel Aspect ratio

		public bool  mirror_u,
		             mirror_v;

		public void Copy_From( Sprite_Cell c )
		{
			pos      = c.pos;
			size     = c.size;
			aspect   = c.aspect;
			psize    = c.psize;
			paspect  = c.paspect;
			mirror_u = c.mirror_u;
			mirror_v = c.mirror_v;
		}
	}

	// GPU vertex layout (matches the JEngSprite shader's structured buffer)
	[StructLayout( LayoutKind.Sequential )]
	public struct Sprite_VType
	{
		public float px, py, pz;
		public float u, v;
		public float r, g, b, a;

		public const int Stride = 9 * 4;
	}

	// ==============================================================================================================
	public class Sprite
	{
		JEng_Window     m_jwin;

		string          m_sprite_name;
		int             m_count, m_max_frame;

		internal Sprite_VType[] m_vbuffer;

		int             m_num_textures;
		Texture[]       m_textures;

		int             m_num_cells;
		Sprite_Cell[]   m_cells;

		float           m_base_line,
		                m_centre_line,
		                m_top_line,
		                m_bottom_line,
		                m_widest,
		                m_fixed_width;

		int             m_cb_max, m_cb_count;

		v3d[]           m_rect = new v3d[ 4 ];

		uint            m_flags;

		// Batch bookkeeping (vertex data version, see SpriteBatch)
		internal uint           m_version;
		internal uint           m_last_render_version = 0xffffffff;
		internal uint           m_gpu_version         = 0xffffffff;
		internal int            m_gpu_frame           = -1;
		internal GraphicsBuffer m_gpu_buffer;

		// --------------------------------------------------------------------------------------------------------------
		public Sprite( JEng_Window jwin )
		{
			m_jwin            = jwin;

			m_sprite_name     = null;

			m_max_frame       = 0;
			m_count           = 0;

			m_vbuffer         = null;

			m_num_textures    = 0;
			m_textures        = null;

			m_num_cells       = 0;
			m_cells           = null;

			m_base_line       =
			m_centre_line     =
			m_top_line        =
			m_bottom_line     =
			m_widest          = 0.0f;
			m_fixed_width     = -1.0f;

			m_cb_max          =
			m_cb_count        = 0;
		}

		public void Release()
		{
			if( m_gpu_buffer != null )
			{
				m_gpu_buffer.Release();
				m_gpu_buffer = null;
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		// Alloc
		// --------------------------------------------------------------------------------------------------------------
		public bool Allocate_Frames( int num )
		{
			Release();

			m_max_frame = num;

			// Initialize vertex array to zeros at first.
			m_vbuffer = new Sprite_VType[ num * 4 ];

			m_version++;

			return( true );
		}

		public bool Allocate_Cells( int num )
		{
			// Store old
			Sprite_Cell[] old   = m_cells;
			int           count = m_num_cells;

			// Setup cell storage
			m_num_cells = num;
			m_cells     = new Sprite_Cell[ m_num_cells ];

			for( int i=0; i<m_num_cells; i++ )
				m_cells[ i ] = new Sprite_Cell();

			// Add exisiting if any
			if( old != null )
			{
				int copy = (m_num_cells > count) ? count : m_num_cells;

				for( int i=0; i<copy; i++ )
					m_cells[ i ].Copy_From( old[ i ] );
			}

			return( true );
		}

		public bool Allocate_Textures( int num )
		{
			// Store old
			Texture[] old   = m_textures;
			int       count = m_num_textures;

			m_num_textures = num;
			m_textures     = new Texture[ m_num_textures ];

			// Add exisiting if any
			if( old != null )
			{
				int i, copy = (m_num_textures > count) ? count : m_num_textures;

				for( i=0; i<copy; i++ )
				{
					m_textures[i] = old[i];
				}
			}

			return( true );
		}

		// CBuffer instancing is not used by Iridium (no .spr sets cbi_size)
		public bool Allocate_CBInstance( int num )
		{
			m_cb_max   = num;
			m_cb_count = 0;

			return( true );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Setup
		// --------------------------------------------------------------------------------------------------------------
		public void Set_Texture( int index, Texture texture )
		{
			if( (m_textures != null) && (index < m_num_textures) )
				m_textures[ index ] = texture;
		}

		public void Set_Lightmap( Texture texture )
		{
			if( texture != null )
			{
				Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Lightmap );
				Sprite_Shader.Set_Lightmap( texture );
			}
			else
			{
				Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Normal );
				Sprite_Shader.Set_Lightmap( null );
			}
		}

		public void Set_Mask( Texture texture )
		{
			Sprite_Shader.Set_Mask( texture );
		}

		public bool Load_Texture( int index, string filename )
		{
			if( (m_textures != null) && (index < m_num_textures) )
			{
				Texture tex = Texture_Manager.Load( filename );

				if( tex == null )
				{
					return( false );
				}

				m_textures[ index ] = tex;
			}

			return( true );
		}

		public Texture Get_Texture( int index )
		{
			if( (m_textures != null) && (index < m_num_textures) )
			{
				return( m_textures[ index ] );
			}

			return( null );
		}

		public int Get_Num_Textures()
		{
			return( m_num_textures );
		}

		public void Set_Cell( int index, v2d pos, v2d size )
		{
			if( index < m_num_cells )
			{
				Sprite_Cell c = m_cells[ index ];

				if( size.x < 0.0f )
				{
					size.x = -size.x;
					c.mirror_u = true;
				}

				if( size.y < 0.0f )
				{
					size.y = -size.y;
					c.mirror_v = true;
				}

				c.pos  = pos;
				c.size = size;

				Texture t = Get_Texture( 0 );

				if( t != null )
					c.psize = size * t.Get_Size();

				c.aspect  = size.x / size.y;
				c.paspect = c.psize.x / c.psize.y;

				if( c.psize.x > m_widest )
					m_widest = c.psize.x;
			}
		}

		public Sprite_Cell Get_Cell( int index )
		{
			if( index < m_num_cells )
			{
				return( m_cells[ index ] );
			}

			return( null );
		}

		public int Get_Num_Cells()
		{
			return( m_num_cells );
		}

		// --------------------------------------------------------------------------------------------------------------
		public v2d Get_Pixel_Size( uint texture, uint cell )
		{
			Texture     t = Get_Texture( (int)texture );
			Sprite_Cell c = Get_Cell( (int)cell );

			if( (t != null) && (c != null) )
			{
				v2d tsz = t.Get_Size();
				v2d psz = tsz * c.size;

				return( psz );
			}

			return( new v2d(0,0) );
		}

		public v2d Get_Screen_Size( uint texture, uint cell )
		{
			D3D_SwapChain sc = m_jwin.Get_Swap_Chain();
			Texture       t  = Get_Texture( (int)texture );
			Sprite_Cell   c  = Get_Cell( (int)cell );

			if( (t != null) && (c != null) )
			{
				v2d ssz = new v2d(1,1) / sc.Get_Size();
				v2d tsz = t.Get_Size();
				v2d psz = ssz * tsz * c.size;

				return( psz );
			}

			return( new v2d(0,0) );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Disk
		// --------------------------------------------------------------------------------------------------------------
		const uint T_COMMENT_BEGIN = 0;
		const uint T_COMMENT_END   = 1;
		const uint T_FRAMES        = 2;
		const uint T_TEXTURES      = 3;
		const uint T_TEXTURE       = 4;
		const uint T_CELLS         = 5;
		const uint T_CELL          = 6;
		const uint T_CELLP         = 7;
		const uint T_GRID          = 8;
		const uint T_WIDTH         = 9;
		const uint T_WIDTHP        = 10;
		const uint T_DEF_FPS       = 11;
		const uint T_BASE_LINE     = 12;
		const uint T_CENTRE_LINE   = 13;
		const uint T_TOP_LINE      = 14;
		const uint T_BOTTOM_LINE   = 15;
		const uint T_CBI_SIZE      = 16;
		const uint T_OFFSET        = 17;
		const uint T_PIXEL_OFFSET  = 18;

		public bool Load( string filename )
		{
			IOToken tokens = new IOToken();

			new IOTokenData( tokens, "/*",          T_COMMENT_BEGIN );
			new IOTokenData( tokens, "*/",          T_COMMENT_END   );

			new IOTokenData( tokens, "frames",      T_FRAMES        );

			new IOTokenData( tokens, "textures",    T_TEXTURES      );
			new IOTokenData( tokens, "texture",     T_TEXTURE       );

			new IOTokenData( tokens, "cells",       T_CELLS         );
			new IOTokenData( tokens, "cell",        T_CELL          );
			new IOTokenData( tokens, "cellp",       T_CELLP         );
			new IOTokenData( tokens, "grid",        T_GRID          );
			new IOTokenData( tokens, "width",       T_WIDTH         );
			new IOTokenData( tokens, "widthp",      T_WIDTHP        );

			new IOTokenData( tokens, "base_line",   T_BASE_LINE     );
			new IOTokenData( tokens, "centre_line", T_CENTRE_LINE   );
			new IOTokenData( tokens, "top_line",    T_TOP_LINE      );
			new IOTokenData( tokens, "bottom_line", T_BOTTOM_LINE   );

			new IOTokenData( tokens, "cbi_size",    T_CBI_SIZE      );
			new IOTokenData( tokens, "offset",      T_OFFSET        );
			new IOTokenData( tokens, "offsetp",     T_PIXEL_OFFSET  );

			// Note: "def_fps" is in the enum but never registered, so it hits the unrecognised token error.

			CFile  f = new CFile();
			string buf;

			buf = JEng.Get_Texture_Path() + filename + ".spr";

			if( !f.Load( buf ) )
			{
				return( false );
			}

			m_sprite_name = filename;

			uint  token, fp;
			int   ignore;

			uint  n, x, xc, y, yc, gi;
			v2d   t, s, bs, tps, off;
			Texture tx;

			ignore = 0;
			gi     = 0;
			tps    = new v2d(0,0);
			off    = new v2d(0,0);
			t      = new v2d(0,0);
			s      = new v2d(0,0);
			bs     = new v2d(0,0);
			xc     = 0;
			yc     = 0;
			n      = 0;

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
				{
					break;
				}

				// Skip comments
				if( (buf.Length >= 2) && (buf[0] == '/') && (buf[1] == '/') )
				{
					f.Set_Position( fp );

					f.Get_Line( out buf, 512 );
					continue;
				}

				// Match token
				token = tokens.Match( buf );

				// Handle block comments
				switch( token )
				{
					case T_COMMENT_BEGIN:    ignore++;    break;
					case T_COMMENT_END:      ignore--;    break;
				}

				if( ignore != 0 )
				{
					continue;
				}

				switch( token )
				{
					case T_COMMENT_BEGIN:
					case T_COMMENT_END:
						// ORIGINAL: the C++ falls into the default case here too (the second switch
						// has no case for them), logging an "Unrecognised token" error that is harmless.
						App.Error( false, "Sprite::Initialize - Unrecognised script token \"" + buf + "\" (" + f.Get_Filename() + ")\n" );
						break;

					case T_FRAMES:
						f.Get_u32( out n );

						Allocate_Frames( (int)n );
						break;

					case T_TEXTURES:
						f.Get_u32( out n );

						Allocate_Textures( (int)n );
						break;

					case T_TEXTURE:
						f.Get_u32( out n );

						f.Get_String( out buf, 512 );

						if( Load_Texture( (int)n, buf ) )
						{
							tx  = m_textures[ n ];
							tps = tx.Get_Size();
						}
						break;

					case T_CELLS:
						f.Get_u32( out n );

						Allocate_Cells( (int)n );
						break;

					case T_CELL:
						f.Get_u32  ( out n );
						f.Get_Float( out t.x );
						f.Get_Float( out t.y );
						f.Get_Float( out s.x );
						f.Get_Float( out s.y );

						t += off;

						if( n < m_num_cells )
							Set_Cell( (int)n, t, s );
						else
							App.Error( false, "Sprite \"" + filename + "\" cell reference out of range!!!" );
						break;

					case T_CELLP:
						f.Get_u32  ( out n );
						f.Get_Float( out t.x );
						f.Get_Float( out t.y );
						f.Get_Float( out s.x );
						f.Get_Float( out s.y );

						t /= tps;
						s /= tps;

						t += off;

						if( n < m_num_cells )
							Set_Cell( (int)n, t, s );
						else
							App.Error( false, "Sprite \"" + filename + "\" cell reference out of range!!!" );
						break;

					case T_GRID:
						f.Get_u32( out xc );
						f.Get_u32( out yc );

						if( m_num_cells == 0 )
						{
							n = xc * yc;
							Allocate_Cells( (int)n );
						}

						f.Get_v2d( ref bs );

						bs /= tps;

						for( y=0; y<yc; y++ )
						{
							for( x=0; x<xc; x++ )
							{
								n = (y * xc) + x + gi;

								if( n < m_num_cells )
								{
									t.x = bs.x * (float)x;
									t.y = bs.y * (float)y;
									s.x = bs.x;
									s.y = bs.y;
									Set_Cell( (int)n, t, s );
								}
							}
						}

						gi += xc * yc;
						break;

					case T_WIDTH:
						f.Get_Float( out m_fixed_width );
						m_fixed_width *= tps.x;
						break;

					case T_WIDTHP:
						f.Get_Float( out m_fixed_width );
						break;

					case T_BASE_LINE:
						f.Get_Float( out m_base_line );

						if( m_base_line <= 1.0f )
						{
							m_base_line *= tps.y;
						}
						break;

					case T_CENTRE_LINE:
						f.Get_Float( out m_centre_line );

						if( m_centre_line <= 1.0f )
						{
							m_centre_line *= tps.y;
						}
						break;

					case T_TOP_LINE:
						f.Get_Float( out m_top_line );

						if( m_top_line <= 1.0f )
						{
							m_top_line *= tps.y;
						}
						break;

					case T_BOTTOM_LINE:
						f.Get_Float( out m_bottom_line );

						if( m_bottom_line <= 1.0f )
						{
							m_bottom_line *= tps.y;
						}
						break;

					case T_CBI_SIZE:
						f.Get_u32( out n );

						Allocate_CBInstance( (int)n );
						break;

					case T_OFFSET:
						f.Get_v2d( ref off );
						break;

					case T_PIXEL_OFFSET:
						f.Get_v2d( ref off );
						off /= tps;
						break;

					default:
						App.Error( false, "Sprite::Initialize - Unrecognised script token \"" + buf + "\" (" + f.Get_Filename() + ")\n" );
						break;
				}
			}

			if( m_bottom_line == 0.0f )
			{
				if( m_cells != null )
					m_bottom_line = m_cells[0].psize.y;
				else
					m_bottom_line = 1.0f;
			}

			if( m_base_line == 0.0f )
			{
				m_base_line = m_bottom_line;
			}

			if( m_centre_line == 0.0f )
			{
				m_centre_line = (m_top_line + m_bottom_line) * 0.5f;
			}

			return( true );
		}

		public bool Save( string filename )
		{
			return( false );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Building functions
		// --------------------------------------------------------------------------------------------------------------
		public void Clear_Frames()
		{
			m_count    = 0;
			m_cb_count = 0;
		}

		public int Add_Frame()
		{
			if( m_count < m_max_frame )
			{
				int frame = m_count++;

				return( frame );
			}

			Texture t0 = Get_Texture( 0 );

			App.Log( "No free frames in Sprite \"" + ((t0 != null) ? t0.Get_Filename() : "") + "\"!!!\n" );

			return( -1 );
		}

		public float Calculate_Width( float height, uint texture = 0 )
		{
			Texture       tex    = Get_Texture( (int)texture );
			JEng_Viewport vport  = m_jwin.Get_Viewport( 0xffffffff );
			float         aspect = (vport != null) ? vport.Get_Aspect() : 1.0f;

			float width = aspect * (height / (tex.Get_Height() / tex.Get_Width()) );

			return( width );
		}

		// auto height generation
		public float Calculate_Height( float width, uint texture = 0 )
		{
			Texture       tex    = Get_Texture( (int)texture );
			JEng_Viewport vport  = m_jwin.Get_Viewport( 0xffffffff );
			float         aspect = (vport != null) ? vport.Get_Aspect() : 1.0f;

			float height = aspect * (width / (tex.Get_Width() / tex.Get_Height() ) );

			return( height );
		}

		// --------------------------------------------------------------------------------------------------------------
		// frame  - frame to write to
		// cell   - cell to use
		// pos    - in pixels
		// size   - 0-1 percentage
		public void Set_Frame_Ex( int frame, Sprite_Cell cell, v2d pos, v2d size, float angle, RGBA[] clr, uint flags = S_Centre )
		{
			if( frame < 0 )
				return;

			if( cell == null )
			{
				if( m_cells != null )
					cell = m_cells[ 0 ];
				else
					return;
			}

			// The C++ writes past the mapped buffer here if frame >= m_max_frame (undefined behaviour)
			if( (m_vbuffer == null) || ((frame * 4) + 3 >= m_vbuffer.Length) )
				return;

			D3D_SwapChain swap   = m_jwin.Get_Swap_Chain();
			JEng_Viewport vport  = m_jwin.Get_Viewport( 0xffffffff );
			float         aspect = (vport != null) ? vport.Get_Aspect() : 1.0f;

			// auto height generation
			if( size.y < 0.0f )
			{
				// Cell aspsect
				size.y = size.x / cell.paspect;

				size.y *= aspect;
			}

			// Mirror y to make the top left 0,0
			pos.y = -pos.y;

			// Lock/Map buffer for writing
			Lock();

			float  hw, hh;
			v2d[]  uv = new v2d[ 4 ];

			// Setup vertex coords
			// Default position is centred
			hw = size.x * 0.5f;
			hh = size.y * 0.5f;

			m_rect[0] = new v3d( -hw,  hh, 0.0f );
			m_rect[1] = new v3d(  hw,  hh, 0.0f );
			m_rect[2] = new v3d(  hw, -hh, 0.0f );
			m_rect[3] = new v3d( -hw, -hh, 0.0f );

			// Set handle
			if( (flags & S_Top) != 0 )
			{
				m_rect[0].y -= hh;
				m_rect[1].y -= hh;
				m_rect[2].y -= hh;
				m_rect[3].y -= hh;
			}

			if( (flags & S_Bottom) != 0 )
			{
				m_rect[0].y += hh;
				m_rect[1].y += hh;
				m_rect[2].y += hh;
				m_rect[3].y += hh;
			}

			if( (flags & S_Left) != 0 )
			{
				m_rect[0].x += hw;
				m_rect[1].x += hw;
				m_rect[2].x += hw;
				m_rect[3].x += hw;
			}

			if( (flags & S_Right) != 0 )
			{
				m_rect[0].x -= hw;
				m_rect[1].x -= hw;
				m_rect[2].x -= hw;
				m_rect[3].x -= hw;
			}

			v2d sz, offset;

			if( (flags & S_Pixels) != 0 )
			{
				sz     = new v2d(1,1);
				offset = pos;
			}
			else
			{
				sz     = swap.Get_Size();
				offset = pos * sz;

				m_rect[0].Mul( sz );
				m_rect[1].Mul( sz );
				m_rect[2].Mul( sz );
				m_rect[3].Mul( sz );
			}

			// Rotate on Z
			if( angle != 0.0f )
			{
				m_rect[0].Rotate( angle );
				m_rect[1].Rotate( angle );
				m_rect[2].Rotate( angle );
				m_rect[3].Rotate( angle );
			}

			// Offset into position
			m_rect[0].Add( offset );
			m_rect[1].Add( offset );
			m_rect[2].Add( offset );
			m_rect[3].Add( offset );

			// Setup UV coords
			uv[ 0 ] = new v2d( cell.pos.x,               cell.pos.y               );
			uv[ 1 ] = new v2d( cell.pos.x + cell.size.x, cell.pos.y               );
			uv[ 2 ] = new v2d( cell.pos.x + cell.size.x, cell.pos.y + cell.size.y );
			uv[ 3 ] = new v2d( cell.pos.x,               cell.pos.y + cell.size.y );

			// cell based Mirrors
			if( cell.mirror_u )
				flags |= S_Mirror_X;

			if( cell.mirror_v )
				flags |= S_Mirror_Y;

			// Mirror cell uvs
			float tuv;

			if( (flags & S_Mirror_X) != 0 )
			{
				tuv = uv[0].x;    uv[0].x = uv[1].x;    uv[1].x = tuv;
				tuv = uv[2].x;    uv[2].x = uv[3].x;    uv[3].x = tuv;
			}

			if( (flags & S_Mirror_Y) != 0 )
			{
				tuv = uv[0].y;    uv[0].y = uv[3].y;    uv[3].y = tuv;
				tuv = uv[1].y;    uv[1].y = uv[2].y;    uv[2].y = tuv;
			}

			// Setup quad
			int index = 4 * frame;

			for( int i=0; i<4; i++ )
			{
				ref Sprite_VType vt = ref m_vbuffer[ index + i ];

				vt.px = m_rect[ i ].x;
				vt.py = m_rect[ i ].y;
				vt.pz = m_rect[ i ].z;
				vt.u  = uv[ i ].x;
				vt.v  = uv[ i ].y;
				vt.r  = clr[ i ].x;
				vt.g  = clr[ i ].y;
				vt.b  = clr[ i ].z;
				vt.a  = clr[ i ].w;
			}

			m_version++;
		}

		public void Set_Frame( int frame, int cell, v2d pos, v2d size, float angle, RGBA clr, uint flags = S_Centre )
		{
			if( m_cells == null )
				return;

			if( frame < 0 )
				frame = Add_Frame();

			if( frame < m_count )
			{
				if( cell < 0 )
				{
					cell = 0;
				}

				if( cell >= m_num_cells )
				{
					cell = m_num_cells-1;
				}

				Sprite_Cell c = m_cells[ cell ];

				Set_Frame( frame, c, pos, size, angle, clr, flags );
			}
		}

		readonly RGBA[] m_clrs = new RGBA[ 4 ];

		public void Set_Frame( int frame, Sprite_Cell cell, v2d pos, v2d size, float angle, RGBA clr, uint flags = S_Centre )
		{
			m_clrs[0] = clr;
			m_clrs[1] = clr;
			m_clrs[2] = clr;
			m_clrs[3] = clr;

			Set_Frame_Ex( frame, cell, pos, size, angle, m_clrs, flags );
		}

		public int Get_Num_Frames()
		{
			return( m_max_frame );
		}

		// --------------------------------------------------------------------------------------------------------------
		public uint Weld( float threshold )
		{
			Lock();

			uint   i, j, m, c, count;
			uint[] idx = new uint[ 32 ];
			v3d    d, t;
			float  r;
			byte[] done;

			count = 0;
			m     = (uint)m_count * 4;

			done = new byte[ m ];

			for( i=0; i<m; i++ )
			{
				if( done[ i ] > 0 )
					continue;

				c = 0;
				t = new v3d(0,0,0);

				for( j=0; j<m; j++ )
				{
					// Position close enough???
					d = Pos( i ) - Pos( j );
					r = d.Magnitude();

					if( r < threshold )
					{
						idx[ c++ ] = j;
						t += Pos( j );

						if( c == 32 )
						{
							App.Log( "Warning - Sptite::Weld out of buffer space!\n" );
							break;
						}

						count++;
					}
				}

				if( c > 1 )
				{
					t /= (float)c;

					for( j=0; j<c; j++ )
					{
						done[ idx[ j ] ] = 1;

						m_vbuffer[ idx[ j ] ].px = t.x;
						m_vbuffer[ idx[ j ] ].py = t.y;
						m_vbuffer[ idx[ j ] ].pz = t.z;
					}
				}
			}

			m_version++;

			Unlock();

			return( count );
		}

		v3d Pos( uint i )
		{
			return( new v3d( m_vbuffer[ i ].px, m_vbuffer[ i ].py, m_vbuffer[ i ].pz ) );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Bas_Relief( bool @in, v2d pos, v2d size, v2d tile, RGBA clr )
		{
			int   bf;
			v2d   p, s;
			int   f;
			uint  flags;

			bf    = @in ? 9 : 0;
			s     = size - (tile * 2.0f);
			flags = S_Top_Left;

			// Top left
			p = pos;
			f = Add_Frame();
			Set_Frame( f, bf, p, tile, 0.0f, clr, flags );

			// Top middle
			p.x = pos.x + tile.x;
			f = Add_Frame();
			Set_Frame( f, bf+1, p, new v2d(s.x, tile.y), 0.0f, clr, flags );

			// Top Right
			p.x = pos.x + tile.x + s.x;
			f = Add_Frame();
			Set_Frame( f, bf+2, p, tile, 0.0f, clr, flags );

			// Middle Left
			p.x = pos.x;
			p.y = pos.y + tile.y;
			f = Add_Frame();
			Set_Frame( f, bf+3, p, new v2d(tile.x, s.y), 0.0f, clr, flags );

			// Middle
			p.x = pos.x + tile.x;
			f = Add_Frame();
			Set_Frame( f, bf+4, p, s, 0.0f, clr, flags );

			// Middle Right
			p.x = pos.x + tile.x + s.x;
			f = Add_Frame();
			Set_Frame( f, bf+5, p, new v2d(tile.x, s.y), 0.0f, clr, flags );

			// Bottom Left
			p.x = pos.x;
			p.y = pos.y + tile.y + s.y;
			f = Add_Frame();
			Set_Frame( f, bf+6, p, tile, 0.0f, clr, flags );

			// Bottom middle
			p.x = pos.x + tile.x;
			f = Add_Frame();
			Set_Frame( f, bf+7, p, new v2d(s.x, tile.y), 0.0f, clr, flags );

			// Bottom Right
			p.x = pos.x + tile.x + s.x;
			f = Add_Frame();
			Set_Frame( f, bf+8, p, tile, 0.0f, clr, flags );
		}

		// --------------------------------------------------------------------------------------------------------------
		// String helpers: C string access (0 past the end, as the terminator), as u8 and as signed char
		static byte Ch( string s, uint i )
		{
			return( (i < (uint)s.Length) ? (byte)s[ (int)i ] : (byte)0 );
		}

		static int SCh( string s, uint i )
		{
			return( (int)(sbyte)Ch( s, i ) );
		}

		// Returns scaled length in pixels
		public float Length( string str, float scale, bool pixels, bool fixed_width = false )
		{
			uint  l, i, ti;
			float len, ts, st, w;
			byte  c;
			v2d   sz;

			l   = (uint)str.Length;
			i   = 0;
			len = 0.0f;
			sz  = m_jwin.Get_Swap_Chain().Get_Size();

			{
				// Adjust scale so 1.0 give a full screen height letter
				// which also effects width due to aspect
				scale *= sz.y / ((m_bottom_line - m_top_line) * 1.25f);

				st = S_Tab;
				if( pixels )
				{
					st *= sz.x;
				}

				while( i < l )
				{
					c = Ch( str, i++ );

					switch( c )
					{
						case (byte)'|':
							c = Ch( str, i++ );

							switch( c )
							{
								case (byte)'C':
								case (byte)'c':
									i++;	// Red
									i++;	// Red
									i++;	// Red
									i++;	// Green
									i++;	// Green
									i++;	// Green
									i++;	// Blue
									i++;	// Blue
									i++;	// Blue
									break;

								case (byte)'T':
								case (byte)'t':
									ts = len / st;
									ti = (uint)ts + 1;

									len += (((float)ti * st) - len);
									break;

								// ORIGINAL BUG: "|A" (alpha) is not skipped here, so its three digits
								// are counted as characters.
							}
							break;

						case (byte)'\r':
						case (byte)'\n':
							break;

						default:
							if( c >= 32 )
							{
								if( fixed_width )
								{
									w = (m_fixed_width > 0) ? m_fixed_width : m_widest;
									len += (w * scale);
								}
								else
								{
									c -= 32;

									if( c < m_num_cells )
										len += (scale * m_cells[ c ].psize.x);
								}
							}
							break;
					}
				}
			}

			// Convert to % width from pixels
			if( !pixels )
			{
				len /= sz.x;
			}

			return( len );
		}

		// pos   - percentage or pixels (or flags with S_Use_Pixels for pixel coordinates) also altered later accordingh to centring mode
		// scale - of 1.0 gives a font that is the height of the screen indepenant of resolution
		// clr   - is the RGBA colour value
		// flags - S_Base, S_Centre, S_Top, S_Bottom only refer to vertical positioning for horizontal positioning use S_Left, S_Right or neather for horizonal centring
		public void String( v2d pos, float scale, RGBA clr, uint flags, string str )
		{
			uint  i, l, v, ti;
			v2d   sz;
			byte  c;
			int   f;
			float sx, len, ts, w;

			// justify right positioning
			bool fixed_width = ((flags & S_Fixed_Width) != 0) ? true : false;

			len = Length( str, scale, true, fixed_width );

			// Adjust scale so 1.0 give a full screen height letter
			sz     = m_jwin.Get_Swap_Chain().Get_Size();
			scale *= sz.y / ((m_bottom_line - m_top_line) * 1.25f);

			// Convert % to pixels
			if( (flags & S_Pixels) == 0 )
				pos *= sz;

			// Use font base line
			if( (flags & S_Base) != 0 )
				pos.y -= m_base_line * scale;

			// Use font top line
			if( (flags & S_Top) != 0 )
				pos.y -= m_top_line * scale;

			// Use font bottom line
			else if( (flags & S_Bottom) != 0 )
				pos.y -= m_bottom_line * scale;

			// Use font centre line
			else if( (flags & S_Centre) != 0 )
				pos.y -= m_centre_line * scale;

			if( (flags & S_Right) != 0 )
				pos.x -= len;
			else
				// horizontally centred
				if( (flags & S_Left) == 0 )
					pos.x -= (len * 0.5f);

			// Tab size in % or pixels
			float st = S_Tab;

			st *= m_jwin.Get_Swap_Chain().Get_Size().x;

			// Store start X
			sx = pos.x;

			// Length of string
			l = (uint)str.Length;

			unchecked
			{
				for( i=0; i<l; i++ )
				{
					c = Ch( str, i );

					if( (flags & S_Format) != 0 )
					{
						if( c == (byte)'|' )
						{
							i++;
							c = Ch( str, i++ );

							switch( c )
							{
								case (byte)'C':
								case (byte)'c':
									v  = (uint)((SCh( str, i++ ) - '0') * 100);
									v += (uint)((SCh( str, i++ ) - '0') * 10);
									v += (uint)(SCh( str, i++ ) - '0');

									clr.x = (float)v / 255.0f;

									v  = (uint)((SCh( str, i++ ) - '0') * 100);
									v += (uint)((SCh( str, i++ ) - '0') * 10);
									v += (uint)(SCh( str, i++ ) - '0');

									clr.y = (float)v / 255.0f;

									v  = (uint)((SCh( str, i++ ) - '0') * 100);
									v += (uint)((SCh( str, i++ ) - '0') * 10);
									v += (uint)(SCh( str, i++ ) - '0');

									clr.z = (float)v / 255.0f;
									break;

								case (byte)'A':
								case (byte)'a':
									v  = (uint)((SCh( str, i++ ) - '0') * 100);
									v += (uint)((SCh( str, i++ ) - '0') * 10);
									v += (uint)(SCh( str, i++ ) - '0');
									clr.w = (float)v / 255.0f;
									break;

								case (byte)'T':
								case (byte)'t':
									ts = (pos.x - sx) / st;
									ti = (uint)ts + 1;

									pos.x = sx + ((float)ti * st);
									break;
							}

							i--;
							continue;
						}

						if( c == (byte)'\r' )
						{
							pos.x = sx;
							continue;
						}

						if( c == (byte)'\n' )
						{
							pos.y += scale;
							continue;
						}
					}

					if( c >= 32 )
					{
						c -= 32;

						if( c < m_num_cells )
						{
							f = Add_Frame();

							sz = m_cells[ c ].psize * scale;

							if( (flags & S_Fixed_Width) != 0 )
							{
								Set_Frame( f, (int)c, pos, sz, 0.0f, clr, S_Centre|S_Top|S_Pixels );
								w = (m_fixed_width > 0) ? m_fixed_width : m_widest;
								pos.x += (w * scale);
							}
							else
							{
								Set_Frame( f, (int)c, pos, sz, 0.0f, clr, S_Top_Left|S_Pixels );
								pos.x += sz.x;
							}
						}
					}
				}
			}
		}

		// pos   - percentage or pixel coord (adjusted by flags for centring)
		// size  - percentage or pixel coord
		// scale - of 1.0 gives a font that is the height of the screen indepenant of resolution
		// clr   - Colour to use
		// flags - S_Base is NOT used
		public void String( v2d pos, v2d size, float scale, RGBA clr, uint flags, string str )
		{
			v2d p = pos;

			if( (flags & S_Centre) != 0 )		p   += size * 0.5f;
			if( (flags & S_Left  ) != 0 )		p.x  = pos.x;
			if( (flags & S_Right ) != 0 )		p.x  = pos.x + size.x;
			if( (flags & S_Top   ) != 0 )		p.y  = pos.y;
			if( (flags & S_Bottom) != 0 )		p.y  = pos.y + size.y;

			String( p, scale, clr, flags, str );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Render
		// --------------------------------------------------------------------------------------------------------------
		public void Set_Shaders( Spr_VShaders vshader, Spr_PShaders pshader )
		{
			Sprite_Shader.Set_Vertex_Shader( vshader );
			Sprite_Shader.Set_Pixel_Shader( pshader );
		}

		// pos    - in pixels
		// size   - in pixels
		// angle  - rads
		// texure - texture index to use
		// mode   - S_Normal, S_Alpha, S_Addition
		public bool Render( v2d pos, v2d size, float angle = 0.0f, uint texture = 0, uint flags = S_Top_Left )
		{
			return( Render( pos, size, angle, texture, flags, RGBA.WHITE, 1.0f, new v2d(0,0) ) );
		}

		public bool Render()
		{
			return( Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Top_Left, RGBA.WHITE, 1.0f, new v2d(0,0) ) );
		}

		public bool Render( v2d pos, v2d size, float angle, uint texture, uint flags, RGBA colour, float depth = 1.0f )
		{
			return( Render( pos, size, angle, texture, flags, colour, depth, new v2d(0,0) ) );
		}

		public bool Render( v2d pos, v2d size, float angle, uint texture, uint flags, RGBA colour, float depth, v2d uv_offset )
		{
			if( m_count == 0 )
			{
				return( false );
			}

			Unlock();

			D3D_SwapChain swap = m_jwin.Get_Swap_Chain();
			v2d           sz   = swap.Get_Size();

			int zmode;
			int blend;

			if( (flags & S_Reverse_Z) != 0 )
				zmode = SpriteBatch.Z_Reverse;
			else if( (flags & S_Use_Z) == 0 )
				zmode = SpriteBatch.Z_Off;
			else
				zmode = SpriteBatch.Z_On;		// Left on by the previous Render (Turn_ZBuffer_On)

			if( (flags & S_Alpha) != 0 )
				blend = SpriteBatch.B_Alpha;
			else if( (flags & S_Addition) != 0 )
				blend = SpriteBatch.B_Add;
			else if( (flags & S_Subtraction) != 0 )
				blend = SpriteBatch.B_Sub;
			else
				blend = SpriteBatch.B_Opaque;

			bool filter = ((flags & S_Filter) != 0) ? true : false;
			int  mode   = ((flags & S_Clamp) != 0) ? SpriteBatch.SPR_Clamp : ((flags & S_Mirror) != 0) ? SpriteBatch.SPR_Miror : SpriteBatch.SPR_Wrap;

			// Convert % to pixels unless already in pixels
			if( (flags & S_Pixels) == 0 )
				pos *= sz;

			// Offset to top left
			pos -= (sz * 0.5f);

			// Create shader vertex matrix
			// CMatrix::Setup( world, v3d(pos.x, -pos.y, depth), v3d(0.0f, 0.0f, angle), v3d(size.x, size.y, 1.0f), XYZ )
			// world = S * Rz * T (row vectors). Stored here in column vector form for the shader.
			float s = 0.0f, c = 1.0f;

			if( angle != 0.0f )
			{
				s = MathF.Sin( angle );
				c = MathF.Cos( angle );
			}

			Matrix4x4 world = Matrix4x4.identity;

			world.m00 = size.x * c;     world.m01 = -size.y * s;    world.m02 = 0.0f;    world.m03 = pos.x;
			world.m10 = size.x * s;     world.m11 =  size.y * c;    world.m12 = 0.0f;    world.m13 = -pos.y;
			world.m20 = 0.0f;           world.m21 = 0.0f;           world.m22 = 1.0f;    world.m23 = depth;
			world.m30 = 0.0f;           world.m31 = 0.0f;           world.m32 = 0.0f;    world.m33 = 1.0f;

			Texture   tex = (m_textures != null) && (texture < m_num_textures) ? m_textures[ texture ] : null;
			UnityEngine.Texture t2d = (tex != null) ? tex.Get_Texture() : null;

			// Render
			SpriteBatch.Draw( this, m_count, world, t2d, colour, uv_offset, blend, zmode, filter, mode );

			// Lazy frame clearing
			if( (flags & S_Clear) != 0 )
				m_count = 0;

			return( true );
		}

		// CBuffer instancing is not used by Iridium
		public bool Render_CBInstance( uint texture, uint flags, RGBA colour, float depth = 1.0f )
		{
			return( false );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Clipping
		// --------------------------------------------------------------------------------------------------------------
		// x1, y2, x2, y2 - in pixels
		public void Clip_Rectangle( float x1, float y1, float x2, float y2 )
		{
			Sprite_Shader.Clip_Rectangle( x1, y1, x2, y2 );
		}

		public void Clip_Alpha( float alpha )
		{
			Sprite_Shader.Clip_Alpha( alpha );
		}

		public void Clip_Disable()
		{
			Sprite_Shader.Clip_Disable();
		}

		// --------------------------------------------------------------------------------------------------------------
		// Misc
		// --------------------------------------------------------------------------------------------------------------
		public JEng_Window Get_Window()       { return( m_jwin ); }
		public v3d[]       Get_Rectangle()    { return( m_rect ); }
		public string      Get_Name()         { return( m_sprite_name ); }
		public void        Set_Name( string name ) { m_sprite_name = name; }

		public int         Get_Count()        { return( m_count ); }

		// Lock / Unlock are no-ops on the CPU array (kept for structure)
		bool Lock()
		{
			return( m_vbuffer != null );
		}

		void Unlock()
		{
		}
	}
}
