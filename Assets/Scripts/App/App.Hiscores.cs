// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: hiscore tables, Game_Finished (hiscore check) and name entry
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.AppDefs;
using static Iridium.HiscoreDefs;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.IMode;
using static Iridium.GMode;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.MId;

namespace Iridium
{
	public partial class App
	{
		// Refactor Phase 6: the hiscore table and the name entry on the UI
		UI_View m_table_view, m_entry_view;

		// The foot of the header art (HiScore_Top, 180 of 1080 lines), 0..1 down the screen
		const float HISCORE_HEADER_FOOT = 180.0f / 1080.0f;

		// ==========================================================================================================
		// Hiscore tables
		// ==========================================================================================================
		public void Render_Table()
		{
			float tscale;

			tscale      = app.m_window.Get_Time_Scale();
			m_hisc_spd += (app.m_controls.m_vertical * 0.0008f * tscale);
			m_hisc_y   -= m_hisc_spd;

			// Prevent timeout during scrolling
			if( Math.Abs(m_hisc_spd) > 0.00005f )
				m_timer.Set_Seconds( 10.0f );

			// Slow down
			m_hisc_spd *= 0.95f;

			// Top of the list
			if( m_hisc_y > 0.0f )
			{
				m_hisc_y   = 0.0f;
				m_hisc_spd = 0.0f;
			}

			// Stop at 90 to display bottom 10 scores
			if( m_hisc_y < -7.2125f )
			{
				m_hisc_y   = -7.2125f;
				m_hisc_spd = 0.0f;
			}


			// Background
			m_video.Render();

			Render_Logo( new v2d(0.5f, 0.5f), RGBA.WHITE );

			Sprite gfx = m_gfx[ GFX_Black ];
			int    f   = gfx.Add_Frame();
			RGBA   clr = new RGBA(1,1,1,0.75f);
			gfx.Set_Frame( f, 0, new v2d(0.0f,0.0f), new v2d( 1.0f, 1.0f), 0.0f, clr, S_Left|S_Top );

			// Refactor Phase 6: the dim and the table on the UI, over the video and logo
			UI_View view = Show_View( ref m_table_view );

			view.Next_Batch().Set( m_gfx[ GFX_Black ], S_Alpha|S_Filter|S_Clear );


			// Foreground
			int     i,l;
			uint    m, s, t, v;
			string  txt;
			float   y, scl, h;
			HTable  tid;
			HSdata  data;
			RGBA    sclr = RGBA.WHITE;

			scl = 0.06f;
			clr = RGBA.WHITE;

			Sparkle( ref sclr );

			// NOTE: tid is uninitialised in the original for other modes (only the hiscore pages call here)
			tid = HTable.HT_Easy;

			// mode type
			switch( m_mode )
			{
				case C_Hiscores_Normal:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Normal mode" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Scores" );
					tid = HTable.HT_Easy;
					break;

				case C_Hiscores_Hard:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Hard mode" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Scores" );
					tid = HTable.HT_Normal;
					break;

				case C_Hiscores_Nightmare:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Nightmare mode" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Scores" );
					tid = HTable.HT_Hard;
					break;

				case C_Hiscores_Speed_1:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Level 1" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Speed run" );
					tid = HTable.HT_Speedrun_1;
					break;

				case C_Hiscores_Speed_2:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Level 2" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Speed run" );
					tid = HTable.HT_Speedrun_2;
					break;

				case C_Hiscores_Speed_3:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Level 3" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Speed run" );
					tid = HTable.HT_Speedrun_3;
					break;

				case C_Hiscores_Speed_4:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Level 4" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Speed run" );
					tid = HTable.HT_Speedrun_4;
					break;

				case C_Hiscores_Speed_5:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Level 5" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Speed run" );
					tid = HTable.HT_Speedrun_5;
					break;

				case C_Hiscores_Speed_6:
					m_font.String( new v2d(0.0f,  0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Level 6" );
					m_font.String( new v2d(0.65f, 0.0f), new v2d(0.35f, 0.08f), scl, clr, S_Centre, "Speed run" );
					tid = HTable.HT_Speedrun_6;
					break;

				// C_Leaderboard_* (Steam_Integration) are out of scope
			}

			// Column titles
			y   = 0.105f;
			scl = 0.04f;

			switch( m_mode )
			{
				case C_Hiscores_Normal:
				case C_Hiscores_Hard:
				case C_Hiscores_Nightmare:
					txt = "Rank";
					m_font.String( new v2d(0.0f, y), new v2d(0.1f, 0.05f), scl, clr, S_Right|S_Centre|S_Fixed_Width, txt );

					txt = "Level";
					m_font.String( new v2d(0.15f, y), new v2d(0.1f, 0.05f), scl, clr, S_Right|S_Centre|S_Fixed_Width, txt );

					// Score
					txt = "Score";
					m_font.String( new v2d(0.35f, y), new v2d(0.25f, 0.05f), scl, clr, S_Right|S_Centre|S_Fixed_Width, txt );
					break;

				default:
					txt = "Rank";
					m_font.String( new v2d(0.0f, y), new v2d(0.1f, 0.05f), scl, clr, S_Right|S_Centre|S_Fixed_Width, txt );

					txt = "Time";
					m_font.String( new v2d(0.1f, y), new v2d(0.6f, 0.05f), scl, clr, S_Centre|S_Fixed_Width, txt );
					break;
			}

			txt = "Name";
			m_font.String( new v2d(0.65f, y), new v2d(0.3f, 0.05f), scl, clr, S_Left|S_Centre, txt );

			view.Next_Batch().Set( m_gfx[ GFX_High_Score_Top ], S_Alpha|S_Filter );
			view.Next_Batch().Set( m_font,                       S_Alpha|S_Filter|S_Clear );


			h   = 0.08f;
			scl = 0.07f;
			gfx = m_gfx[ GFX_High_Score_Hilight ];
			clr = RGBA.WHITE;

			for( i=0; i<MAX_HISCORES; i++ )
			{
				y = (float)i * h;

				y += 0.2f;
				y += m_hisc_y;

				data = m_hiscore.Get_Data( tid, (uint)i );
				if( data != null )
				{
					// Time based
					switch( m_mode )
					{
						case C_Hiscores_Normal:
						case C_Hiscores_Hard:
						case C_Hiscores_Nightmare:
							// Rank
							txt = (i+1).ToString();
							m_font.String( new v2d(0.0f, y), new v2d(0.12f, 0.05f), scl, clr, S_Centre, txt );

							// Level
							l = (int)(data.info & 255);
							if( l < 24)
							{
								t = (uint)(l / 4);
								txt = (t+1) + ":" + (l-(t*4)+1);
							}
							else if(l == 24)
							{
								txt = "End";
							}
							else
							{
								txt = "-:-";
							}
							m_font.String( new v2d(0.15f, y), new v2d(0.1f, 0.05f), scl, clr, S_Right|S_Centre|S_Fixed_Width, txt );

							// Score
							v  = data.value;
							m  = v / 1000000;
							v -= m * 1000000;

							if( m > 0 )
								txt = (int)m + "," + ((int)v).ToString( "D6" );
							else
								txt = ((int)v).ToString();

							m_font.String( new v2d(0.35f, y), new v2d(0.25f, 0.05f), scl, clr, S_Right|S_Centre|S_Fixed_Width, txt );
							break;

						default:
							// Rank
							txt = (i+1).ToString();
							m_font.String( new v2d(0.0f, y), new v2d(0.12f, 0.05f), scl, clr, S_Centre, txt );

							// Time
							v  = data.value;

							m  = v / 60000;
							v -= m * 60000;
							s  = v / 1000;
							v -= s * 1000;
							t  = v / 100;

							// "% 3d:%02d:%02d"
							txt = (" " + (int)m).PadLeft( 3 ) + ":" + ((int)s).ToString( "D2" ) + ":" + ((int)t).ToString( "D2" );
							m_font.String( new v2d(0.1f, y), new v2d(0.5f, 0.05f), scl, clr, S_Centre|S_Fixed_Width, txt );
							break;
					}

					// Name
					m_font.String( new v2d(0.63f, y), new v2d(0.3f, 0.05f), scl, clr, S_Left|S_Centre, data.name );
				}
			}

			// ORIGINAL BUG (fixed, James, 2026-12-25): the original sets a clip rectangle here to keep scrolled rows off
			// the header, but its sprite shader has the clip commented out, so they were drawn over it. The rows are cut
			// off at the foot of the header art
			view.Next_Batch().Set( m_font, S_Alpha|S_Filter|S_Clear, 0, RGBA.WHITE, HISCORE_HEADER_FOOT );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Hiscores()
		{
			Render_Table();

			Show_Directions( true, true, true, true );

			Render_Splash_Fade();
		}

		// ==========================================================================================================
		// Hiscore check at the end of a game (called by game over and completion)
		// ==========================================================================================================
		public void Game_Finished()
		{
			int    i, l, m, f, mask;
			HSdata data;
			uint   ms;

			// Valid game
			if( (m_cheats & Cheat_No_Score) != 0 )
			{
				m_hisc_index = -1;
			}

			// Proper game
			else
			{
				if( m_gmode == GM_Speed ) //    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
				{
					mask = -1;
					l = m_player.m_level >> 2;

					if( l > 0 )
					{
						for( i=0; i<l; i++ )
						{
							// ORIGINAL BUG: looks up table HT_Speedrun_1+l (the number of levels played) instead of
							// +i, and only uses it as a NULL check. With l == 6 (game complete) that is a Steam
							// table, which is NULL without Steam, so no speed run times are recorded.
							data = m_hiscore.Get_Data( (HTable)((int)HTable.HT_Speedrun_1+l), (uint)i );
							if( data != null )
							{
								if( m_player.m_level_times[ i ] > 1.0f )
								{
									ms = (uint)(m_player.m_level_times[ i ] * 1000.0f);
									f  = m_hiscore.Record_Time( ms, i );

									if( f >= 0 )
									{
										m = 1 << i;

										if( mask < 0 )
											mask = m;
										else
											mask |= m;
									}
								}
							}
						}

						m_hisc_index = mask;
					}
					else
					{
						m_hisc_index = -1;
					}
				}
				else //    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
				{
					if( m_continue_gid > 0 )
					{
						// Find previous entry
						int j = m_hiscore.Find_Hiscore( (int)m_gmode, (int)m_continue_gid );

						if( j >= 0 )
						{
							HSdata d = m_hiscore.Get_Hiscore( (int)m_gmode, j );

							// Is this a better score???
							if( (d != null) && (m_player.m_score > d.value) )
							{
								// Store previous name as name entry default
								m_hisc_name = d.name;
								m_hisc_col  = m_hisc_name.Length;

								// Remove old score
								m_hiscore.Delete_Hiscore( (int)m_gmode, j );

								// Insert a new entry to update
								m_hisc_index = m_hiscore.Hiscore_Index( (int)m_gmode, m_player.m_score );
							}
						}
					}
					else
					{
						m_hisc_index = m_hiscore.Hiscore_Index( (int)m_gmode, m_player.m_score );
					}
				}
			}

			if( m_hisc_index >= 0 )
			{
				Setup_Name_Entry();
			}
			else
			{
				if( m_gmode == GM_Speed )
				{
					uint lm = (uint)(m_player.m_level >> 2) + (uint)C_Hiscores_Speed_1;
					Setup_Frontend( (IMode)lm );
				}
				else
				{
					switch( m_gmode )
					{
						case GM_Easy:      Setup_Frontend( C_Hiscores_Normal    );    break;
						case GM_Normal:    Setup_Frontend( C_Hiscores_Hard      );    break;
						case GM_Hard:      Setup_Frontend( C_Hiscores_Nightmare );    break;
					}
				}
			}
		}

		// ==========================================================================================================
		// Name entry
		// ==========================================================================================================
		struct letter_def
		{
			public v2d  pos, size;
			public GFX_Types gidx;
			public uint dik;
			public int  code;

			public letter_def( v2d p, v2d s, GFX_Types g, uint d, int c )
			{
				pos  = p;
				size = s;
				gidx = g;
				dik  = d;
				code = c;
			}
		}

		const int   def_end    = 128;
		const int   def_delete = 129;
		const int   def_space  = 130;

		const int   grid_size  = 42;

		const float let_w      = 0.05138f;
		const float let_h      = 0.091f;

		static readonly v2d def_letter_size = new v2d(let_w,let_h);
		static readonly v2d big_letter_size = new v2d(let_w*3,let_h);

		static readonly v2d let_offset      = new v2d(0.173f,0.326f);

		static readonly letter_def[] lgrid =
		{
			new letter_def( new v2d( let_w*0,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_A,        'A'        ),
			new letter_def( new v2d( let_w*1,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_B,        'B'        ),
			new letter_def( new v2d( let_w*2,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_C,        'C'        ),
			new letter_def( new v2d( let_w*3,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_D,        'D'        ),
			new letter_def( new v2d( let_w*4,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_E,        'E'        ),
			new letter_def( new v2d( let_w*5,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_F,        'F'        ),
			new letter_def( new v2d( let_w*6,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_G,        'G'        ),
			new letter_def( new v2d( let_w*7,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_H,        'H'        ),
			new letter_def( new v2d( let_w*8,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_I,        'I'        ),
			new letter_def( new v2d( let_w*9,  let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_J,        'J'        ),
			new letter_def( new v2d( let_w*10, let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_K,        'K'        ),
			new letter_def( new v2d( let_w*11, let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_L,        'L'        ),
			new letter_def( new v2d( let_w*12, let_h*0), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_M,        'M'        ),

			new letter_def( new v2d( let_w*0,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_N,        'N'        ),
			new letter_def( new v2d( let_w*1,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_O,        'O'        ),
			new letter_def( new v2d( let_w*2,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_P,        'P'        ),
			new letter_def( new v2d( let_w*3,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_Q,        'Q'        ),
			new letter_def( new v2d( let_w*4,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_R,        'R'        ),
			new letter_def( new v2d( let_w*5,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_S,        'S'        ),
			new letter_def( new v2d( let_w*6,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_T,        'T'        ),
			new letter_def( new v2d( let_w*7,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_U,        'U'        ),
			new letter_def( new v2d( let_w*8,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_V,        'V'        ),
			new letter_def( new v2d( let_w*9,  let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_W,        'W'        ),
			new letter_def( new v2d( let_w*10, let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_X,        'X'        ),
			new letter_def( new v2d( let_w*11, let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_Y,        'Y'        ),
			new letter_def( new v2d( let_w*12, let_h*1), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_Z,        'Z'        ),

			new letter_def( new v2d( let_w*0,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_0,        '0'        ),
			new letter_def( new v2d( let_w*1,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_1,        '1'        ),
			new letter_def( new v2d( let_w*2,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_2,        '2'        ),
			new letter_def( new v2d( let_w*3,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_3,        '3'        ),
			new letter_def( new v2d( let_w*4,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_4,        '4'        ),
			new letter_def( new v2d( let_w*5,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_5,        '5'        ),
			new letter_def( new v2d( let_w*6,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_6,        '6'        ),
			new letter_def( new v2d( let_w*7,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_7,        '7'        ),
			new letter_def( new v2d( let_w*8,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_8,        '8'        ),
			new letter_def( new v2d( let_w*9,  let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_9,        '9'        ),
			new letter_def( new v2d( let_w*10, let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_MINUS,    '-'        ),
			new letter_def( new v2d( let_w*11, let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_COMMA,    '<'        ),
			new letter_def( new v2d( let_w*12, let_h*2), def_letter_size, GFX_Name_Entry_L1, DIK.DIK_PERIOD,   '>'        ),

			new letter_def( new v2d( let_w*0,  let_h*3), big_letter_size, GFX_Name_Entry_L3, 0,                def_delete ),
			new letter_def( new v2d( let_w*5,  let_h*3), big_letter_size, GFX_Name_Entry_L3, 0,                def_space  ),
			new letter_def( new v2d( let_w*10, let_h*3), big_letter_size, GFX_Name_Entry_L3, 0,                def_end    )
		};

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Name_Entry()
		{
			m_mode = C_Name_Entry;

			m_video.Play_Attract();

			Stop_All_Sounds();

			m_level.m_current = null;

			m_music.Play( MId_Name );

			m_hisc_idx = 0;

			if( (m_gmode == GM_Speed) || (m_continue_gid == 0) )
			{
				m_hisc_name = "";
				m_hisc_col  = 0;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Name_Entry()
		{
			Sprite     spr;
			string     txt, tmp;
			float      scl;
			RGBA       clr;
			uint       i, n, b, j, m, bc;
			v2d        p;
			letter_def l;
			int        f;

			// Background
			m_video.Render();

			Render_Logo( new v2d(0.5f, 0.5f), RGBA.WHITE );

			m_gfx[ GFX_Name_Entry_Background ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clamp );

			m_explosions.Render();
			m_shockwaves.Render();

			m_gfx[ GFX_Glow      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Explosion ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Shockwave ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );

			// Title
			scl = 0.065f;
			clr = RGBA.WHITE;

			m_font.String( new v2d(0.11f, 0.04f), new v2d(0.75f, 0.12f), scl, clr, S_Centre, "Congratulations" );

			if( m_gmode == GM_Speed )
			{
				bc = (uint)m_hisc_index;
				n  = Misc.Number_Of_Bits( bc );
				b  = Misc.Low_Bit( bc ) + 1;

				if( n == 1 )
				{
					txt = "NEW speed run record achieved on level " + b;
				}
				else
				{
					n--;

					txt = "NEW speed run record achieved on levels " + b;

					for( j=b; j<MAX_SPEED_TABLES; j++ )
					{
						m = 1u << (int)j;

						if( ((uint)m_hisc_index & m) != 0 )
						{
							if( n == 1)
								tmp = " and " + (j+1);
							else
								tmp = ", " + (j+1);

							n--;
							txt += tmp;
						}
					}
				}
			}
			else
			{
				switch( m_hisc_index )
				{
					case 0:     tmp = "1st";                         break;
					case 1:     tmp = "2nd";                         break;
					case 2:     tmp = "3rd";                         break;
					default:    tmp = (m_hisc_index+1) + "th";       break;
				}

				if( m_continue_gid == 0 )
					txt = "You ranked " + tmp + " on the high score table";
				else
					txt = "Improved rank to " + tmp;
			}

			scl = 0.04f;
			m_font.String( new v2d(0.11f, 0.1f), new v2d(0.75f, 0.12f), scl, clr, S_Centre, txt );

			// Letter grid
			scl = 0.065f;
			clr = RGBA.WHITE;

			for( i=0; i<grid_size; i++ )
			{
				l = lgrid[ i ];
				p = let_offset + l.pos;

				if( i == m_hisc_idx )
				{
					spr = app.m_gfx[ l.gidx ];

					f = spr.Add_Frame();
					spr.Set_Frame( f, 0, p + (l.size * 0.5f), (l.size * 1.25f), 0.0f, RGBA.WHITE, S_Centre );
				}

				txt = ((char)l.code).ToString();

				m_font.String( p, l.size, scl, clr, S_Centre, txt );
			}

			// Current name
			scl = 0.125f;
			clr = RGBA.WHITE;

			// Refactor Phase 6: the key highlight and the text on the UI
			UI_View view = Show_View( ref m_entry_view );

			view.Next_Batch().Set( m_gfx[ GFX_Name_Entry_L1 ], S_Alpha|S_Filter|S_Clear );
			view.Next_Batch().Set( m_gfx[ GFX_Name_Entry_L3 ], S_Alpha|S_Filter|S_Clear );

			m_font.String( new v2d(0.11f, 0.82f), new v2d(0.75f, 0.12f), scl, clr, S_Centre, m_hisc_name );

			view.Next_Batch().Set( m_font, S_Alpha|S_Filter|S_Clear );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		enum Direction
		{
			Up,
			Down,
			Left,
			Right,
			None
		}

		static uint LGrid_Move( Direction dir, uint from )
		{
			switch( dir )
			{
				case Direction.Left:
					if( from == 0 )
						return( 12 );
					if( from == 13 )
						return( 25 );
					if( from == 26 )
						return( 38 );
					if( from == 39 )
						return( 41 );

					return( from-1 );

				case Direction.Right:
					if( from == 12 )
						return( 0 );
					if( from == 25 )
						return( 13 );
					if( from == 38 )
						return( 26 );
					if( from == 41 )
						return( 39 );

					return( from+1 );

				case Direction.Up:
					// NOTE: 39 takes the first branch (39-13 = 26), so the "from == 39" test below is never reached
					if( from >= 13 )
					{
						if(from <= 39 )
							return( from-13 );
						else
						{
							if( from == 39 )
								return( 27 );
							if( from == 40)
								return( 32 );
							if( from == 41 )
								return( 37 );
						}
					}
					break;

				case Direction.Down:
					if( from <= 39 )
					{
						if(from <= 26 )
							return( from+13 );
						else
						{
							if( from <= 29 )
								return( 39 );
							else if( from >= 35)
								return( 41 );
							else
								return( 40 );
						}
					}
					break;
			}

			return( from );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// n[ m_hisc_col ] = 0 on the name buffer
		static string Name_Left( string s, int len )
		{
			return( (s.Length > len) ? s.Substring( 0, len ) : s );
		}

		public void Update_Name_Entry()
		{
			// Joypad cursor movment
			Direction dir = Direction.None;

			if( (m_controls.m_simple & Controls.MC_Up    ) != 0 )		dir = Direction.Up;
			if( (m_controls.m_simple & Controls.MC_Down  ) != 0 )		dir = Direction.Down;
			if( (m_controls.m_simple & Controls.MC_Left  ) != 0 )		dir = Direction.Left;
			if( (m_controls.m_simple & Controls.MC_Right ) != 0 )		dir = Direction.Right;

			if( dir != Direction.None )
			{
				uint fm = LGrid_Move( dir, m_hisc_idx );

				if( fm != 0xffffffff )
				{
					m_hisc_idx = fm;
				}
			}

			// Update the explsion effects
			float tscale = m_window.Get_Time_Scale();

			m_explosions.Update( tscale );
			m_shockwaves.Update( tscale );

			HSdata      rec;
			int         i, rnk;
			int         l;
			uint        m, ms;
			Key_States kb;
			bool        key, end, boom;
			v2d         osp, v;
			letter_def  let;
			float       t;

			l    = m_player.m_level >> 2;
			kb   = m_window.Get_Input().Get_Keyboard();
			key  = false;
			end  = false;

			// Keyboard input if any
			if( kb != null )
			{
				// NOTE: the last three grid entries have dik 0, so key 0 (unused) is tested for them
				for( i=0; i<grid_size; i++ )
				{
					let = lgrid[ i ];

					if( kb.m_key[ let.dik ].Pressed() )
					{
						m_hisc_idx = (uint)i;
						m_controls.m_simple |= Controls.MC_Select;
					}
				}

				if( kb.m_key[ DIK.DIK_RETURN ].Released() != 0 )
				{
					m_hisc_idx = 41;
					end = true;
				}

				// DIK_BACKSPACE is DIK_BACK
				if( kb.m_key[ DIK.DIK_BACK ].Pressed() )
				{
					m_hisc_idx = 39;
					m_controls.m_simple |= Controls.MC_Select;
				}

				if( kb.m_key[ DIK.DIK_SPACE ].Pressed() )
				{
					m_hisc_idx = 40;
					m_controls.m_simple |= Controls.MC_Select;
				}
			}

			// Joypad delete button
			if( (m_controls.m_simple & Controls.MC_Back) != 0 )
			{
				m_controls.m_simple |= Controls.MC_Select;
				m_hisc_idx = 39;
			}

			// Somthing was pressed
			if( (m_controls.m_simple & Controls.MC_Select) != 0 )
			{
				boom = false;
				let  = lgrid[ m_hisc_idx ];

				switch( m_hisc_idx )
				{
					case 39:
						if( m_hisc_col > 0 )
						{
							m_hisc_col--;
							boom = true;
						}
						break;

					case 40:
						if( m_hisc_col < (MAX_HISCORE_LEN - 1 ) )
						{
							m_hisc_name = Name_Left( m_hisc_name, m_hisc_col ) + ' ';
							m_hisc_col++;
							boom = true;
						}
						break;

					case 41:
						end = true;
						break;

					default:
						if( m_hisc_col < (MAX_HISCORE_LEN - 1 ) )
						{
							m_hisc_name = Name_Left( m_hisc_name, m_hisc_col ) + (char)let.code;
							m_hisc_col++;
							boom = true;
						}
						break;
				}

				m_hisc_name = Name_Left( m_hisc_name, m_hisc_col );

				if( boom )
				{
					Play( SFX_Menu_Select, 1.0f );

					osp = new v2d( 0.175f, 0.34f ) + let.pos + (let.size * 0.5f);

					for( i=0; i<8; i++ )
					{
						v = new v2d(0.0f,frand(0.0003f, 0.002f) );
						v.Rotate( frand() * D360 );

						t = frand( 0.9f, 1.1f ) / 60.0f;

						m_explosions.Add( GFX_Explosion, GFX_Glow, t, osp+v, new v2d(0.2f,-1), v, 1.0f, 0.0f, false );
					}

					m_shockwaves.Add( GFX_Shockwave, 0.6f, osp, new v2d(0,0), new v2d(1.0f,-1), 0.1f, false );
				}
			}


			// Finished
			if( end )
			{
				if( m_hisc_name.Length == 0 )
					m_hisc_name = m_hiscore.Random_Name();

				if( m_gmode == GM_Speed )
				{
					for( i=l-1; i>=0; i-- )
					{
						m = 1u << i;

						if( ((uint)m_hisc_index & m) != 0 )
						{
							ms  = (uint)(m_player.m_level_times[ i ] * 1000.0f);
							rnk = m_hiscore.Insert_Time( ms, i, (int)m_game_count, m_hisc_name );

							if( rnk >= 0 )
							{
								m_mode = (IMode)((int)C_Hiscores_Speed_1 + i);
								m_hiscore.Save();
							}

							// Steam_Integration upload is out of scope
						}
					}
				}
				else
				{
					if( m_continue_gid > 0 )
						m = m_continue_gid;
					else
						m = m_game_count;

					rec = null;

					switch( m_gmode )
					{
						case GM_Easy:
							m_mode = C_Hiscores_Normal;
							rec    = m_hiscore.Get_Data( HTable.HT_Easy, (uint)m_hisc_index );
							break;

						case GM_Normal:
							m_mode = C_Hiscores_Hard;
							rec    = m_hiscore.Get_Data( HTable.HT_Normal, (uint)m_hisc_index );
							break;

						case GM_Hard:
							m_mode = C_Hiscores_Nightmare;
							rec    = m_hiscore.Get_Data( HTable.HT_Hard, (uint)m_hisc_index );
							break;
					}

					if( rec != null )
					{
						rec.info = ((uint)m_player.m_level & 0xff) | ((m & 0xffffff) << 8);

						// strcpy_s into MAX_HISCORE_LEN (the name is at most 12 characters)
						rec.name = m_hisc_name;

						m_hiscore.Save();

						// Steam_Integration upload is out of scope
					}
				}

				// View hiscore table
				m_menu.Select( g_main.m_id, true );
				m_timer.Set_Seconds( 10.0f );
				m_music.Play( MId_Title );
			}
		}
	}
}
