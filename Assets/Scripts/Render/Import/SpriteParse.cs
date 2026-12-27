// --------------------------------------------------------------------------------------------------------------
// The JEng5 .spr parser (Sprite::Load), editor only since refactor Phase 2.
//
// Iridium > Import Sprite Sheets runs it on the original .spr files and stores the resulting sprite state in
// SpriteSheet assets, which Sprite.Load reads at run time (SpriteSheetLoad.cs). The parser is the port's,
// unchanged apart from collecting its error messages (the run time load logs them again, as the C++ did).
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System.Collections.Generic;

namespace Iridium
{
	public partial class Sprite
	{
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

		// The original tries "<texture path><name>" + .dds, .png, .jpg, .bmp in that order. DDS files were converted
		// to PNG on import and are looked up under their original .dds name, so the same priority applies.
		public static UnityEngine.Texture2D Find_Texture( string filename )
		{
			foreach( string ext in new[] { ".dds", ".png", ".jpg", ".bmp" } )
			{
				UnityEngine.Texture2D t = Game_Files.Get_Asset( Game_Files.Get_Texture_Path() + filename + ext ) as UnityEngine.Texture2D;

				if( t != null )
					return( t );
			}

			return( null );
		}

		public bool Parse( string filename, List<string> errors )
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

			buf = Game_Files.Get_Texture_Path() + filename + ".spr";

			if( !f.Load( buf ) )
			{
				return( false );
			}

			m_sprite_name = filename;

			uint  token, fp;
			int   ignore;

			uint  n, x, xc, y, yc, gi;
			v2d   t, s, bs, tps, off;
			UnityEngine.Texture2D tx;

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
						errors.Add( "Sprite::Initialize - Unrecognised script token \"" + buf + "\" (" + f.Get_Filename() + ")\n" );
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

						if( Load_Texture( (int)n, buf, Find_Texture( buf ) ) )
						{
							tx  = m_textures[ n ];
							tps = new v2d( tx.width, tx.height );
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
							errors.Add( "Sprite \"" + filename + "\" cell reference out of range!!!" );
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
							errors.Add( "Sprite \"" + filename + "\" cell reference out of range!!!" );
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
						errors.Add( "Sprite::Initialize - Unrecognised script token \"" + buf + "\" (" + f.Get_Filename() + ")\n" );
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
	}
}

#endif
