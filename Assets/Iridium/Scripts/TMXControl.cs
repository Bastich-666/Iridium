// --------------------------------------------------------------------------------------------------------------
// Port of TMX Control.h / TMX Control.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: TMX (Tiled) map loader and setup controller
//
// NOTE: the C++ class "TMX" is named TMX_Map here, as the static class Iridium.TMX already holds the
// JEng TMX parser constants and flags (TMX_flags, TMX_Textures, ...).
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.Spr_PShaders;

namespace Iridium
{
	// ==============================================================================================================
	public class TMX_TLayer_Ex : TMX_TLayer
	{
		public uint     m_num_h_sections, m_num_v_sections;
		public Sprite[] m_sections;
		public float    m_section_width, m_section_height;
		public float    m_scale;
		public bool     m_add;
		public bool     m_glow;
		public v2d      m_freq1, m_freq2;
		// m_offset hides TMX_Layer::m_offset (v2d) exactly as in the C++
		public new float m_offset;
		public float    m_distort, m_amp1, m_amp2, m_speed1, m_speed2;

		public TMX_TLayer_Ex()
		{
			m_num_h_sections =
			m_num_v_sections = 0;
			m_sections       = null;
			m_section_width  = 0.0f;
			m_section_height = 0.0f;
			m_scale          = 1.0f;
			m_add            = false;
			m_glow           = false;
			m_distort        = 0.0f;
			m_freq1          = new v2d(0.1f, 0.4f);
			m_freq2          = new v2d(0.0f, 0.0f);
			m_amp1           = 1.0f;
			m_amp2           = 1.0f;
			m_speed1         = 10.0f;
			m_speed2         = 10.0f;
			m_offset         = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		const uint FLIPPED_HORIZONTALLY = 0x80000000;
		const uint FLIPPED_VERTICALLY   = 0x40000000;
		const uint FLIPPED_DIAGONALLY   = 0x20000000;

		public bool Generate_Buffers( TMX_Map tmx )
		{
			App app = App.app;

			if( m_sections != null )
				return( false );

			uint        nq, x, y, o, d, i, s, osw, flags;
			int         x1, x2, margin, pixels;
			Texture     t;
			int         tw, th, nf, tx, ty, f;
			float       tu, tv, tuw, tvh, rot;
			v2d         sp, sz;
			Sprite      section;
			TMX_Tileset ts;

			// Cell setup info
			ts  = tmx.m_tileset[0];
			t   = ts.m_gfx.Get_Texture(0);

			pixels = (int)t.Get_Width() / (int)ts.m_columns;

			tw  = (int)t.Get_Width() / pixels;
			tuw = 1.0f / (float)tw;

			th  = (int)t.Get_Height() / pixels;
			tvh = 1.0f / (float)th;

			nf  = tw * th;

			// Sub sections
			osw              = app.m_level.m_tos_h;
			margin           = (int)osw;
			m_section_width  = (float)osw * tuw;
			m_num_h_sections = m_width / osw;
			m_sections       = new Sprite[ m_num_h_sections ];

			// Allocate and build
			for( s=0; s<m_num_h_sections; s++ )
			{
				section = null;

				// Calculate quad usage in this section
				x1 = (int)(s * osw);
				x2 = x1 + (int)osw;

				x1 -= margin;
				x2 += margin;

				if( x1 < 0              )    x1 = 0;
				if( x2 > (int)m_width   )    x2 = (int)m_width;

				nq = Count_Quads( (uint)x1, 0, (uint)x2, m_height );

				if( nq == 0 )
				{
					continue;
				}

				// Allocate sprite and quad space if there is data
				section = m_sections[ s ] = new Sprite( app.m_jwin );
				section.Allocate_Frames( (int)nq );

				// Allocate Texture
				t = tmx.m_tileset[0].m_gfx.Get_Texture(0);
				section.Allocate_Textures(1);
				section.Set_Texture(0,t);

				// Allocate cells
				section.Allocate_Cells( nf );

				for( ty=0; ty<th; ty++ )
				{
					tv = (float)ty * tvh;

					for( tx=0; tx<tw; tx++ )
					{
						i  = (uint)((ty * tw) + tx);
						tu = (float)tx * tuw;

						section.Set_Cell( (int)i, new v2d(tu, tv), new v2d(tuw, tvh) );
					}
				}

				// Buffer
				section.Clear_Frames();

				sz.x = app.m_level.m_tile_width;
				sz.y = app.m_level.m_tile_height;

				for( x=(uint)x1; x<(uint)x2; x++ )
				{
					for( y=0; y<m_height; y++ )
					{
						o = (y * m_width) + x;

						if( o < m_sz )
						{
							d = m_data[ o ];

							if( d > 0 )
							{
								// Default flags
								flags = 0;
								rot   = 0.0f;

								// Extended flags
								if( d > nf )
								{
									bool fd, fh, fv, fb;

									fd = (d & FLIPPED_DIAGONALLY)   != 0;
									fh = (d & FLIPPED_HORIZONTALLY) != 0;
									fv = (d & FLIPPED_VERTICALLY)   != 0;
									fb = fh & fv;

									// Rotation
									if( fd )
									{
										if( fb )
										{
											rot = D90;
											flags |= S_Mirror_Y;
										}
										else if( fh )
										{
											rot = -D90;
										}
										else if( fv )
										{
											rot = D270;
											flags |= S_Mirror_X;
											flags |= S_Mirror_Y;
										}
										else
										{
											rot = D90;
											flags |= S_Mirror_X;
										}
									}

									// Mirrors
									else
									{
										if( fh )    flags |= S_Mirror_X;
										if( fv )    flags |= S_Mirror_Y;
									}

									// Clear
									d &= ~(FLIPPED_HORIZONTALLY | FLIPPED_VERTICALLY | FLIPPED_DIAGONALLY);
								}

								// Decrement tile index as Tiled starts from 1 where as my tiles start at 0
								d--;

								// Valid ???
								if( d < nf )
								{
									sp = new v2d(x,y) * sz;
									f  = section.Add_Frame();

									// rotated 90 270 tiles sale fractionaly differnt and cause artifact overal lines
									if( (rot == 0.0f) || (rot == D180) )
										section.Set_Frame( f, (int)d, sp, sz, rot, m_colour, flags );
									else
										section.Set_Frame( f, (int)d, sp, new v2d( sz.x, -1 ), rot, m_colour, flags );
								}
							}
						}
					}
				}
			}

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render( float scale, bool add, bool glow )
		{
			App app = App.app;

			if( !m_visible )
				return;

			Sprite section;
			uint   idx;
			float  t;
			v2d    sp, v1, v2, v3, v4, sz;
			RGBA   clr;

			// 1.0 boundies are also screen boundries
			idx = (uint)app.m_pos.x;

			if( idx == m_num_h_sections )
				idx = m_num_h_sections - 1;

			if( idx < m_num_h_sections )
			{
				section = m_sections[ idx ];

				if( section != null )
				{
					// Distort
					if( m_distort > 0.0f )
					{
						t  = app.m_stimer.Elapsed_Seconds() + m_offset;
						v1 = m_freq1;
						v2 = m_freq2;
						v3 = new v2d(m_speed1,m_speed2);
						v4 = new v2d(m_amp1, m_amp2);
						sz = new v2d(0.005f, 0.005f) * m_distort;

						Sprite_Shader.Set_Time( t );
						Sprite_Shader.Set_Pixel_Parameters();
						Sprite_Shader.Set_Pixel_Shader( SPS_Heat );
						Sprite_Shader.Set_Size( sz.x, sz.y );
						Sprite_Shader.Set_Values( v1, v2, v3, v4 );
					}

					sp    = app.m_pos;
					sp   *= scale;
					sp.y /= app.m_jwin.Get_Swap_Chain().Get_Aspect();
					sp   -= new v2d(0.5f,0.5f);

					// JSR - DEBUG - GLITCH - gap along the bottom and right edges
					sp -= (new v2d(app.m_level.m_tile_width, app.m_level.m_tile_height) * 0.5f);

					// Outer glow ???
					if( glow && m_glow )
					{
						clr = RGBA.RED;

						// STUB: Phase 5 - Glow_Setup / Glow_Render render target blur. The quarter size glow
						// source render and the blurred composite are skipped until then.
						//
						// app.m_jwin.Glow_Setup();
						// section.Render( -sp, new v2d(scale, scale)*0.125f, 0.0f, 0, S_Alpha|S_Filter|S_Reverse_Z|S_Clamp, RGBA.WHITE, 1.0f );
						// app.m_jwin.Glow_Render( 1, clr, app.m_player.m_osp );
					}

					// Addition
					if( add )
						section.Render( -sp, new v2d(scale, scale), 0.0f, 0, S_Addition|S_Filter|S_Clamp, RGBA.WHITE, 1.0f );

					// Normal
					else
						section.Render( -sp, new v2d(scale, scale), 0.0f, 0, S_Alpha|S_Filter|S_Reverse_Z|S_Clamp, RGBA.WHITE, 1.0f );

					// Distorted
					if( m_distort > 0.0f )
						Sprite_Shader.Set_Pixel_Shader( SPS_Normal );
				}
			}
		}
	}

	// ==============================================================================================================
	public class TMX_Object_Ex : TMX_Object
	{
		public float m_scale;
		public RGBA  m_colour;
		public uint  m_drop_credits;

		public TMX_Object_Ex()
		{
			m_scale        = 1.0f;
			m_colour       = RGBA.WHITE;
			m_drop_credits = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override v2d Get_Centre()
		{
			if( m_poly.m_count > 0 )
			{
				uint i;
				v2d  c;
				v3d  d;

				for( i=0, c=new v2d(0,0); i<m_poly.m_count; i++ )
				{
					d  = m_poly.Get_Point( i );
					c += new v2d( d.x, d.z );
				}

				c /= (float)m_poly.m_count;

				return( c );
			}

			return( m_pos );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Poly Make_Poly()
		{
			Poly poly;
			uint i;

			poly = m_poly.Clone();
			poly.m_bounds.Reset();

			// Convert poly pixel location into a % screen size
			for( i=0; i<poly.m_count; i++ )
			{
				poly.m_points[ i ] /= (float)App.app.m_level.m_pos_h;
				poly.m_bounds.Expand( poly.m_points[ i ] );
			}

			poly.m_bounds.m_xyz1 -= new v3d(0, 1, 0 );
			poly.m_bounds.m_xyz2 += new v3d(0, 1, 0 );
			poly.m_bounds.Update();

			return( poly );
		}
	}

	// ==============================================================================================================
	// C++ class TMX
	public class TMX_Map : TMX_Base
	{
		public TMX_TLayer_Ex m_coll_player;	// Worth checking shortcut
		public TMX_TLayer_Ex m_coll_nme;	// Worth checking shortcut

		public float         m_bottom_offset;

		public TMX_Map()
		{
			m_coll_player   = null;
			m_coll_nme      = null;
			m_bottom_offset = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual bool Load( JEng_Window jwin, string filename, uint max_tlayers, uint max_olayers )
		{
			uint          i;
			TMX_TLayer_Ex bottom;

			if( base.Load( jwin, filename, max_tlayers, max_olayers, 0 ) )
			{
				// Find paths layer if any
				for( i=0; i<m_num_tlayers; i++ )
				{
					if( (m_tlayers[i] != null) && string.Equals( m_tlayers[i].m_name, "Coll_Player", StringComparison.OrdinalIgnoreCase ) )
						m_coll_player = (TMX_TLayer_Ex)m_tlayers[i];

					if( (m_tlayers[i] != null) && string.Equals( m_tlayers[i].m_name, "Coll_NME", StringComparison.OrdinalIgnoreCase ) )
						m_coll_nme = (TMX_TLayer_Ex)m_tlayers[i];
				}

				// Bottom offset
				bottom          = (TMX_TLayer_Ex)m_tlayers[0];
				m_bottom_offset = 1.01f - bottom.m_scale;

				return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override TMX_Object Alloc_Object()
		{
			return( new TMX_Object_Ex() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override TMX_TLayer Alloc_TLayer()
		{
			return( new TMX_TLayer_Ex() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		protected override void Callback_Object_Properties( TMX_Object obj_in )
		{
			TMX_Object_Ex obj;
			TMX_Property  p;

			obj = (TMX_Object_Ex)obj_in;

			p = obj_in.Find_Property( "scale" );
			if( p != null )
				obj.m_scale = p.Get_Float();

			p = obj_in.Find_Property( "rgb" );
			if( p != null )
				obj.m_colour = p.Get_Colour();

			p = obj_in.Find_Property( "rgba" );
			if( p != null )
				obj.m_colour = p.Get_Colour();

			p = obj_in.Find_Property( "credits" );
			if( p != null )
				obj.m_drop_credits = (uint)p.Get_s32();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		const uint Tmp_Buffer_Sz = 64;

		static string Get_Str( string s, uint l, int index )
		{
			CFile.Get_Str( CFile.s_enc.GetBytes( s ), 0, l, index, out string tmp, Tmp_Buffer_Sz );
			return( tmp ?? "" );
		}

		protected override void Callback_Tile_Layer_Properties( TMX_TLayer layer )
		{
			TMX_TLayer_Ex lay;
			TMX_Property  p;
			uint          l;
			string        s;

			lay = (TMX_TLayer_Ex)layer;

			p = layer.Find_Property( "scale" );
			if( p != null )
				lay.m_scale = p.Get_Float();

			p = layer.Find_Property( "add" );
			if( p != null )
				lay.m_add = true;

			p = layer.Find_Property( "glow" );
			if( p != null )
				lay.m_glow = true;

			p = layer.Find_Property( "rgb" );
			if( p != null )
				lay.m_colour = p.Get_Colour();

			p = layer.Find_Property( "rgba" );
			if( p != null )
				lay.m_colour = p.Get_Colour();

			p = layer.Find_Property( "red" );
			if( p != null )
				lay.m_colour.x = p.Get_Float();

			p = layer.Find_Property( "green" );
			if( p != null )
				lay.m_colour.y = p.Get_Float();

			p = layer.Find_Property( "blue" );
			if( p != null )
				lay.m_colour.z = p.Get_Float();

			p = layer.Find_Property( "alpha" );
			if( p != null )
				lay.m_colour.w = p.Get_Float();

			// C++ assigns "true" to the float m_distort, so it becomes 1.0
			p = layer.Find_Property( "distort" );
			if( p != null )
				lay.m_distort = 1.0f;

			p = layer.Find_Property( "freq" );
			if( p != null )
			{
				s = p.Get_String();
				l = (uint)s.Length;

				lay.m_freq1.x = (float)CRT.atof( Get_Str( s, l, 0 ) );
				lay.m_freq1.y = (float)CRT.atof( Get_Str( s, l, 1 ) );
				lay.m_freq2.x = (float)CRT.atof( Get_Str( s, l, 2 ) );
				lay.m_freq2.y = (float)CRT.atof( Get_Str( s, l, 3 ) );
			}

			p = layer.Find_Property( "amp" );
			if( p != null )
			{
				s = p.Get_String();
				l = (uint)s.Length;

				lay.m_amp1 = (float)CRT.atof( Get_Str( s, l, 0 ) );
				lay.m_amp2 = (float)CRT.atof( Get_Str( s, l, 1 ) );
			}

			p = layer.Find_Property( "speed" );
			if( p != null )
			{
				s = p.Get_String();
				l = (uint)s.Length;

				lay.m_speed1 = (float)CRT.atof( Get_Str( s, l, 0 ) );
				lay.m_speed2 = (float)CRT.atof( Get_Str( s, l, 1 ) );
			}

			p = layer.Find_Property( "offset" );
			if( p != null )
				lay.m_offset = p.Get_Float();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Layer( uint layer, float scale, bool add, bool glow )
		{
			scale += m_bottom_offset;

			if( layer < m_num_tlayers )
			{
				TMX_TLayer_Ex l = (TMX_TLayer_Ex)m_tlayers[ layer ];

				l.Render( scale, add, glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Background()
		{
			uint          i;
			TMX_TLayer_Ex l;

			for( i=0; i<m_num_tlayers; i++ )
			{
				l = (TMX_TLayer_Ex)m_tlayers[ i ];

				if( (l != null) && (l.m_scale < 1.0f) )
					Render_Layer( i, l.m_scale, l.m_add, l.m_glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Middle_First()
		{
			uint          i;
			TMX_TLayer_Ex l;

			for( i=0; i<m_num_tlayers; i++ )
			{
				l = (TMX_TLayer_Ex)m_tlayers[ i ];

				if( (l != null) && (l.m_scale == 1.0f) )
					Render_Layer( i, l.m_scale, l.m_add, l.m_glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Middle_Remaining()
		{
			uint          i;
			TMX_TLayer_Ex l;

			for( i=0; i<m_num_tlayers; i++ )
			{
				l = (TMX_TLayer_Ex)m_tlayers[ i ];

				if( (l != null) && (l.m_scale > 1.0f) && (l.m_scale <= 1.04f) )
					Render_Layer( i, l.m_scale, l.m_add, l.m_glow );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Foreground()
		{
			App           app = App.app;
			uint          i, glow;
			TMX_TLayer_Ex l;

			if( app.m_proximity == 0 )
				glow = m_num_tlayers;
			else if( app.m_proximity == 1 )
				glow = 1;
			else
				glow = 0;

			for( i=0; i<m_num_tlayers; i++ )
			{
				l = (TMX_TLayer_Ex)m_tlayers[ i ];

				if( (l != null) && (l.m_scale > 1.04f) )
				{
					if( glow > 0 )
					{
						if( l.m_glow )
						{
							glow--;
							Render_Layer( i, l.m_scale, l.m_add, true );
						}
						else
						{
							Render_Layer( i, l.m_scale, l.m_add, false );
						}
					}
					else
					{
						Render_Layer( i, l.m_scale, l.m_add, false );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll( TMX_TLayer_Ex layer, v2d pos )
		{
			if( layer != null )
			{
				App app = App.app;

				if( pos.x < 0.0f ) pos.x = 0.0f;
				if( pos.y < 0.0f ) pos.y = 0.0f;

				v2d sz = new v2d( m_width * app.m_level.m_tile_width, m_height * app.m_level.m_tile_width );

				if( pos.x >= sz.x ) pos.x = sz.x-0.01f;
				if( pos.y >= sz.y ) pos.y = sz.y-0.01f;

				v2d  p  = pos / sz;
				uint ix = (uint)(p.x * (float)m_width);
				uint iy = (uint)(p.y * (float)m_height);

				uint offset = (iy * m_width) + ix;
				uint id     = layer.m_data[ offset ];

				return( id );
			}

			return( 0 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll_Player( v2d pos )
		{
			return( Check_Coll( m_coll_player, pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll_NME( v2d pos )
		{
			return( Check_Coll( m_coll_nme, pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Find_Scale( uint ix, uint iy )
		{
			uint          l, offset;
			TMX_TLayer_Ex lyr;
			float         scale;

			offset = (iy * m_width) + ix;

			lyr   = (TMX_TLayer_Ex)m_tlayers[ 0 ];
			scale = lyr.m_scale;

			for( l=1; l<m_num_tlayers; l++ )
			{
				lyr = (TMX_TLayer_Ex)m_tlayers[ l ];

				if( lyr.m_data[ offset ] > 0 )
				{
					scale = lyr.m_scale;
				}
			}

			return( scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Find_Scale( v2d pos )
		{
			App app = App.app;

			if( pos.x < 0.0f ) pos.x = 0.0f;
			if( pos.y < 0.0f ) pos.y = 0.0f;

			v2d sz = new v2d( m_width * app.m_level.m_tile_width, m_height * app.m_level.m_tile_width );

			if( pos.x >= sz.x ) pos.x = sz.x-0.01f;
			if( pos.y >= sz.y ) pos.y = sz.y-0.01f;

			v2d  p  = pos / sz;
			uint ix = (uint)(p.x * (float)m_width);
			uint iy = (uint)(p.y * (float)m_height);

			float scale = Find_Scale( ix, iy );

			return( scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Generate buffers
		public void Generate_Buffers()
		{
			uint          i;
			TMX_TLayer_Ex l;

			for( i=0; i<m_num_tlayers; i++ )
				if( (m_tlayers[i] != null) && m_tlayers[i].m_visible )
				{
					l = (TMX_TLayer_Ex)m_tlayers[i];
					l.Generate_Buffers( this );
				}
		}
	}
}
