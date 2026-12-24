// --------------------------------------------------------------------------------------------------------------
// Port of Controls.h / Controls.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Wrapped joypad and keyboard controls
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine.InputSystem;
using System.IO;
using System.Text;
using static Iridium.DIK;
using static Iridium.IMode;
using static Iridium.SFX_Types;
using static Iridium.VFX_Types;

namespace Iridium
{
	public class Controls
	{
		// Simple control masks
		public const uint MC_Up     = 1;
		public const uint MC_Down   = 2;
		public const uint MC_Left   = 4;
		public const uint MC_Right  = 8;
		public const uint MC_Select = 16;
		public const uint MC_Buy    = 32;
		public const uint MC_Back   = 64;

		public const int  MAX_Ref_Axis    = 8;
		public const int  MAX_Ref_Buttons = 16;

		public const int KY_Left   = 0;
		public const int KY_Right  = 1;
		public const int KY_Up     = 2;
		public const int KY_Down   = 3;
		public const int KY_Flip   = 4;
		public const int KY_Buy    = 5;
		public const int KY_Fire1  = 6;
		public const int KY_Fire2  = 7;
		public const int KY_Turbo  = 8;
		public const int KY_Pause  = 9;
		public const int JP_Left   = 10;
		public const int JP_Right  = 11;
		public const int JP_Up     = 12;
		public const int JP_Down   = 13;
		public const int JP_Flip   = 14;
		public const int JP_Buy    = 15;
		public const int JP_Fire1  = 16;
		public const int JP_Fire2  = 17;
		public const int JP_Turbo  = 18;
		public const int JP_Pause  = 19;
		public const int MAX_INPUT = 20;

		public int           m_joypad_index;
		public Pad m_joypad;
		public float         m_horizontal, m_vertical;
		public int           m_flip, m_buy, m_fire1, m_fire2, m_turbo_raw, m_pause;
		public int           m_firing, m_overload;
		public int[]         m_map = new int[ MAX_INPUT ];
		public Timer         m_timer = new Timer();
		public uint          m_simple;
		public bool          m_turbo;
		public Timer         m_ttimer = new Timer();
		public bool          m_debounce;
		public float[]       m_ref_axis   = new float[ MAX_Ref_Axis    ];
		public bool[]        m_ref_button = new bool [ MAX_Ref_Buttons ];
		public float         m_auto_fire_repeat;
		public Timer         m_auto_fire = new Timer();
		public bool          m_overload_charging;
		public Timer         m_overload_timer = new Timer();
		public float         m_overload_charge_min;
		public float         m_overload_charge_max;
		public float         m_overload_active_t;
		public float         m_overload_value;

		readonly Game_Input m_input = new Game_Input();		// Refactor Phase 7: the Input System actions

		public Controls()
		{
			m_joypad_index = 0;
			m_joypad       = null;

			m_horizontal =
			m_vertical   = 0.0f;

			m_flip  =
			m_buy   =
			m_fire1 =
			m_fire2 =
			m_pause = 0;

			m_map[ KY_Left  ] = (int)DIK_A;
			m_map[ KY_Right ] = (int)DIK_D;
			m_map[ KY_Up    ] = (int)DIK_W;
			m_map[ KY_Down  ] = (int)DIK_S;
			m_map[ KY_Buy   ] = (int)DIK_SPACE;
			m_map[ KY_Flip  ] = (int)DIK_RCONTROL;
			m_map[ KY_Fire1 ] = (int)DIK_RSHIFT;
			m_map[ KY_Fire2 ] = (int)DIK_RETURN;
			m_map[ KY_Turbo ] = (int)DIK_LALT;
			m_map[ KY_Pause ] = (int)DIK_P;

			m_map[ JP_Left       ] =  -1000;
			m_map[ JP_Right      ] =   1000;
			m_map[ JP_Up         ] =  -1001;
			m_map[ JP_Down       ] =   1001;
			m_map[ JP_Buy        ] =  3;
			m_map[ JP_Flip       ] =  2;
			m_map[ JP_Fire1      ] =  0;
			m_map[ JP_Fire2      ] =  1;
			m_map[ JP_Turbo      ] =  5;
			m_map[ JP_Pause      ] =  7;

			m_timer.Reset();
			m_simple = 0;

			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			m_horizontal =
			m_vertical   = 0.0f;

			m_flip     =
			m_buy      =
			m_fire1    =
			m_fire2    =
			m_pause    =
			m_firing   =
			m_overload = 0;

			m_turbo    = false;

			m_turbo  = false;
			m_ttimer.Reset();

			m_auto_fire.Reset();
			m_auto_fire_repeat = 0.5f;

			m_overload_timer.Reset();
			m_overload_charging   = false;
			m_overload_charge_min = 0.75f;
			m_overload_charge_max = 2.0f;
			m_overload_active_t   = 0.0f;
			m_overload_value      = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load()
		{
			App    app = App.app;
			Config config = new Config();
			Param  p;
			string fname;

			// Global camera controls
			Game_Files.Data_Path( out fname, "controls.txt", true );

			if( config.Load( fname ) )
			{
				void Assign_Key( ref int a, string b ) { p = config.Find( b ); if( p != null ) a = (int)DIK.From_Name( p.m_data ); }
				void Assign_Pad( ref int a, string b ) { p = config.Find( b ); if( p != null ) a = CRT.atoi( p.m_data ); }

				Assign_Key( ref m_map[ KY_Left  ], "key_left"  );
				Assign_Key( ref m_map[ KY_Right ], "key_right" );
				Assign_Key( ref m_map[ KY_Up    ], "key_up"    );
				Assign_Key( ref m_map[ KY_Down  ], "key_down"  );
				Assign_Key( ref m_map[ KY_Flip  ], "key_flip"  );
				Assign_Key( ref m_map[ KY_Buy   ], "key_buy"   );
				Assign_Key( ref m_map[ KY_Fire1 ], "key_fire1" );
				Assign_Key( ref m_map[ KY_Fire2 ], "key_fire2" );
				Assign_Key( ref m_map[ KY_Turbo ], "key_turbo" );
				Assign_Key( ref m_map[ KY_Pause ], "key_pause" );

				p = config.Find( "pad_index" );
				if( (p != null) && (app.m_window != null) )
				{
					m_joypad_index   = (int)p.m_dword;
					m_joypad         = app.m_window.Get_Input().Get_Controller( m_joypad_index );

					if( m_joypad == null )
					{
						m_joypad_index = 0;
						m_joypad       = app.m_window.Get_Input().Get_Controller( m_joypad_index );
					}
				}

				Assign_Pad( ref m_map[ JP_Left       ], "pad_Left"       );
				Assign_Pad( ref m_map[ JP_Right      ], "pad_Right"      );
				Assign_Pad( ref m_map[ JP_Up         ], "pad_Up"         );
				Assign_Pad( ref m_map[ JP_Down       ], "pad_Down"       );

				Assign_Pad( ref m_map[ JP_Left       ], "pad_left"       );
				Assign_Pad( ref m_map[ JP_Right      ], "pad_right"      );
				Assign_Pad( ref m_map[ JP_Up         ], "pad_up"         );
				Assign_Pad( ref m_map[ JP_Down       ], "pad_down"       );
				Assign_Pad( ref m_map[ JP_Flip       ], "pad_flip"       );
				Assign_Pad( ref m_map[ JP_Buy        ], "pad_buy"        );
				Assign_Pad( ref m_map[ JP_Fire1      ], "pad_fire1"      );
				Assign_Pad( ref m_map[ JP_Fire2      ], "pad_fire2"      );
				Assign_Pad( ref m_map[ JP_Turbo      ], "pad_turbo"      );
				Assign_Pad( ref m_map[ JP_Pause      ], "pad_pause"      );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Save()
		{
			string fname;

			Game_Files.Data_Path( out fname, "controls.txt", false );

			try
			{
				StringBuilder f = new StringBuilder();
				string        buf;

				// Keyboard
				buf = "key_left         ";  ASCII( ref buf, KY_Left  );  f.Append( buf + "\n" );
				buf = "key_right        ";  ASCII( ref buf, KY_Right );  f.Append( buf + "\n" );
				buf = "key_up           ";  ASCII( ref buf, KY_Up    );  f.Append( buf + "\n" );
				buf = "key_down         ";  ASCII( ref buf, KY_Down  );  f.Append( buf + "\n" );
				buf = "key_flip         ";  ASCII( ref buf, KY_Flip  );  f.Append( buf + "\n" );
				buf = "key_buy          ";  ASCII( ref buf, KY_Buy   );  f.Append( buf + "\n" );
				buf = "key_fire1        ";  ASCII( ref buf, KY_Fire1 );  f.Append( buf + "\n" );
				buf = "key_fire2        ";  ASCII( ref buf, KY_Fire2 );  f.Append( buf + "\n" );
				buf = "key_turbo        ";  ASCII( ref buf, KY_Turbo );  f.Append( buf + "\n" );
				buf = "key_pause        ";  ASCII( ref buf, KY_Pause );  f.Append( buf + "\n" );

				f.Append( "\n" );

				// Joypad
				f.Append( "pad_index      " + m_joypad_index           + "\n" );
				f.Append( "pad_left       " + m_map[ JP_Left       ]   + "\n" );
				f.Append( "pad_right      " + m_map[ JP_Right      ]   + "\n" );
				f.Append( "pad_up         " + m_map[ JP_Up         ]   + "\n" );
				f.Append( "pad_down       " + m_map[ JP_Down       ]   + "\n" );
				f.Append( "pad_flip       " + m_map[ JP_Flip       ]   + "\n" );
				f.Append( "pad_buy        " + m_map[ JP_Buy        ]   + "\n" );
				f.Append( "pad_fire1      " + m_map[ JP_Fire1      ]   + "\n" );
				f.Append( "pad_fire2      " + m_map[ JP_Fire2      ]   + "\n" );
				f.Append( "pad_turbo      " + m_map[ JP_Turbo      ]   + "\n" );
				f.Append( "pad_pause      " + m_map[ JP_Pause      ]   + "\n" );

				f.Append( "\n" );

				string path = Game_Files.Disk_Path( fname );

				Directory.CreateDirectory( Path.GetDirectoryName( path ) );
				File.WriteAllBytes( path, CFile.s_enc.GetBytes( f.ToString() ) );
			}
			catch( Exception )
			{
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// #define but(a,b) if(a>0)(b<0)?b=1:b++;else(b>0)?b=-b:b=0;
		static void but( int a, ref int b )
		{
			if( a > 0 )
			{
				if( b < 0 ) b = 1; else b++;
			}
			else
			{
				if( b > 0 ) b = -b; else b = 0;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update()
		{
			App app = App.app;

			// Every frame, so the hold counts carry on while the game is not reading them
			m_input.Sample( m_map, m_joypad?.Get_Device() );

			if( app.m_mode != C_Active )
			{
				Console console = app.m_window.Get_Console();

				if( !console.Get_State() )
					return;
			}

			int   a, b, c, d, e, f;
			float t;

			// ORIGINAL BUG: t is only set when m_fire1 != 1 (auto fire below), which is always the case when it
			// is read by the overload release test. Initialised here only so C# compiles.
			t = 0.0f;

			m_horizontal =
			m_vertical   = 0.0f;

			// Axis
			if( app.m_mode != C_Name_Entry )
			{
				if( m_input.Key( KY_Left  ) ) m_horizontal = -1.0f;
				if( m_input.Key( KY_Right ) ) m_horizontal =  1.0f;

				if( m_input.Key( KY_Up    ) ) m_vertical = -1.0f;
				if( m_input.Key( KY_Down  ) ) m_vertical =  1.0f;
			}

			if( m_input.Arrow( KY_Left  ) ) m_horizontal = -1.0f;
			if( m_input.Arrow( KY_Right ) ) m_horizontal =  1.0f;

			if( m_input.Arrow( KY_Up   ) ) m_vertical = -1.0f;
			if( m_input.Arrow( KY_Down ) ) m_vertical =  1.0f;

			if( m_joypad != null )
			{
				if( m_input.Dpad( KY_Left  ) ) m_horizontal -= 1.0f;
				if( m_input.Dpad( KY_Right ) ) m_horizontal += 1.0f;

				if( m_input.Dpad( KY_Up   ) ) m_vertical -= 1.0f;
				if( m_input.Dpad( KY_Down ) ) m_vertical += 1.0f;

				m_horizontal -= m_input.Pad( JP_Left  );
				m_horizontal += m_input.Pad( JP_Right );

				m_vertical -= m_input.Pad( JP_Up   );
				m_vertical += m_input.Pad( JP_Down );
			}

			// Buttons
			a = b = c = d = e = f = 0;

			if( app.m_mode != C_Name_Entry )
			{
				if( m_input.Key( KY_Flip  ) ) a++;
				if( m_input.Key( KY_Buy   ) ) b++;
				if( m_input.Key( KY_Fire1 ) ) c++;
				if( m_input.Key( KY_Fire2 ) ) d++;
				if( m_input.Key( KY_Turbo ) ) e++;
				if( m_input.Key( KY_Pause ) ) f++;
			}

			if( m_joypad != null )
			{
				if( m_input.Pad( JP_Flip  ) > 0.1f ) a++;
				if( m_input.Pad( JP_Buy   ) > 0.1f ) b++;
				if( m_input.Pad( JP_Fire1 ) > 0.1f ) c++;
				if( m_input.Pad( JP_Fire2 ) > 0.1f ) d++;
				if( m_input.Pad( JP_Turbo ) > 0.1f ) e++;
				if( m_input.Pad( JP_Pause ) > 0.1f ) f++;
			}

			but( a, ref m_flip );
			but( b, ref m_buy );
			but( c, ref m_fire1 );
			but( d, ref m_fire2 );
			but( e, ref m_turbo_raw );
			but( f, ref m_pause );

			// Clear simple input data
			m_simple = 0;

			// Overide pause to prevent it happening in non game situations
			if( app.m_mode != C_Active)
			{
				m_pause = 0;
			}

			// Menu friendly simple inputs
			if( m_timer.Expired() )
			{
				if( m_horizontal < -0.5f )    m_simple |= MC_Left;
				if( m_horizontal >  0.5f )    m_simple |= MC_Right;
				if( m_vertical   < -0.5f )    m_simple |= MC_Up;
				if( m_vertical   >  0.5f )    m_simple |= MC_Down;
				if( m_fire1      >  0    )    m_simple |= MC_Select;
				if( m_buy        >  0    )    m_simple |= MC_Buy;

				if( m_simple != 0 )
				{
					m_timer.Set_Seconds( 0.2f );
				}
			}

			if( m_input.Click_Pressed() && app.m_window.Get_Console().Get_State() )
				m_simple |= MC_Select;

			if( m_input.Back_Released() )
				m_simple |= MC_Back;

			if( m_joypad != null )
				if( m_input.Pad_Released( JP_Fire2 ) )
					m_simple |= MC_Back;

			if( app.m_mode != C_Active )
			{
				if( m_input.Enter_Released() )    m_simple |= MC_Select;
				if( m_input.Space_Released() )    m_simple |= MC_Buy;
			}

			// Turbo
			m_turbo = false;

			if( m_ttimer.Expired() )
			{
				if( m_turbo_raw == 1 )
				{
					m_turbo = true;
					m_ttimer.Set_Seconds( 5.0f );
				}
			}

			// Normal fire
			if( m_fire1 == 1 )
			{
				m_firing = 1;
				m_auto_fire.Reset();
			}
			else
			{
				t = m_auto_fire.Elapsed_Seconds();

				if( t > m_auto_fire_repeat )
					m_firing = 0;
			}

			if( app.m_mode == C_Active )
			{
				// Overload!!! Charging
				if( m_overload_charging )
				{
					if( m_fire1 == 0 )
					{
						if( app.Playing( SFX_Player_Overload, 0 ) )
							app.Stop( SFX_Player_Overload, 0 );

						if( t > m_overload_charge_min )
						{
							m_overload_value    = (t - m_overload_charge_min) / (m_overload_charge_max - m_overload_charge_min) - 0.01f;
							m_overload          = 1;
							m_overload_charging = false;
							m_overload_active_t = t;

							if( m_overload_active_t > m_overload_charge_max )
								m_overload_active_t = m_overload_charge_max;

							float wscl = ((float)app.m_player.m_weapon / 2.0f) * 0.02f;
							m_overload_active_t *= 0.155f-wscl;

							m_overload_timer.Set_Seconds( m_overload_active_t );

							// Trigger fade out of loop?
						}
						else
						{
							m_overload_charging = false;
							m_overload          = 0;
							m_overload_timer.Reset();
						}
					}
					else
					{
						t = m_overload_timer.Elapsed_Seconds();

						if( t > m_overload_charge_max )
							t = m_overload_charge_max;

						if( t >= m_overload_charge_max )
						{
							if( m_overload_value < 1.0f )
								if( app.m_charged_notification_type < 2 )
									app.Play_Voice( VFX_Fully_charged );

							m_overload_value = 1.0f;
						}
						else if( t >= m_overload_charge_min )
						{
							m_overload_value = (t - m_overload_charge_min) / (m_overload_charge_max - m_overload_charge_min) - 0.01f;

							if( !app.Playing( SFX_Player_Overload, 0 ) )
								app.Loop( SFX_Player_Overload, 1.0f, 0 );

							uint freq = 25000 + (uint)((t / m_overload_charge_max) * 175000.0f);
							app.Set_Frequency( SFX_Player_Overload, freq, 0 );
						}
					}
				}

				// Overload!!! Firing
				else
				{
					if( m_overload_timer.Expired() )
					{
						m_overload_value    = 0.0f;
						m_overload          = 0;

						// Wait until fire is held before starting the charge up
						if( m_fire1 != 0 )
						{
							m_overload_charging = true;
							m_overload_timer.Reset();
						}
					}
					else
					{
						m_overload_value = m_overload_timer.Percent_Remaining() * ((m_overload_active_t * 4.0f) / m_overload_charge_max);
						m_overload++;
					}
				}
			}
			else
			{
				m_overload_timer.Reset();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void ASCII( ref string append, int input )
		{
			string txt;

			switch( (uint)m_map[ input ] )
			{
				// None ASCII displayable characters
				case DIK_F1:            txt = "\"F1\"";             break;
				case DIK_F2:            txt = "\"F2\"";             break;
				case DIK_F3:            txt = "\"F3\"";             break;
				case DIK_F4:            txt = "\"F4\"";             break;
				case DIK_F5:            txt = "\"F5\"";             break;
				case DIK_F6:            txt = "\"F6\"";             break;
				case DIK_F7:            txt = "\"F7\"";             break;
				case DIK_F8:            txt = "\"F8\"";             break;
				case DIK_F9:            txt = "\"F9\"";             break;
				case DIK_F10:           txt = "\"F10\"";            break;
				case DIK_RETURN:        txt = "\"Return\"";         break;
				case DIK_LCONTROL:      txt = "\"Left Control\"";   break;
				case DIK_RCONTROL:      txt = "\"Right Control\"";  break;
				case DIK_LSHIFT:        txt = "\"Left Shift\"";     break;
				case DIK_RSHIFT:        txt = "\"Right Shift\"";    break;
				case DIK_LALT:          txt = "\"Left Alt\"";       break;
				case DIK_RALT:          txt = "\"Right Alt\"";      break;
				case DIK_LWIN:          txt = "\"Left Windows\"";   break;
				case DIK_RWIN:          txt = "\"Right Windows\"";  break;
				case DIK_UP:            txt = "\"Up\"";             break;
				case DIK_DOWN:          txt = "\"Down\"";           break;
				case DIK_LEFT:          txt = "\"Left\"";           break;
				case DIK_RIGHT:         txt = "\"Right\"";          break;
				case DIK_TAB:           txt = "\"Tab\"";            break;
				case DIK_PGUP:          txt = "\"Page Up\"";        break;
				case DIK_PGDN:          txt = "\"Page Down\"";      break;
				case DIK_SPACE:         txt = "\"Space\"";          break;

				// Standard ASCII
				default:
					txt = "\"" + char.ToUpperInvariant( Key_Con.ASCII( (uint)m_map[ input ], false, false ) ) + "\"";
					break;
			}

			// Output
			append += txt;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Snap_Shot()
		{
			int i;

			if( m_joypad != null )
			{
				InputDevice pad = m_joypad.Get_Device();

				for( i=0; i<MAX_Ref_Axis; i++ )
					m_ref_axis[ i ] = Game_Input.Read_Axis( pad, i );

				for( i=0; i<MAX_Ref_Buttons; i++ )
					m_ref_button[ i ] = Game_Input.Read_Button( pad, i );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The pad code of the first axis or button that differs from the snap shot, or 1000000
		public int Change()
		{
			int   i;
			float d;

			if( m_joypad != null )
			{
				InputDevice pad = m_joypad.Get_Device();

				for( i=0; i<MAX_Ref_Axis; i++ )
				{
					d = m_ref_axis[ i ] - Game_Input.Read_Axis( pad, i );

					if( Math.Abs( d ) > 0.1f )
						return( (d < 0.0f) ? 1000 + i : -1000 - i );
				}

				for( i=0; i<MAX_Ref_Buttons; i++ )
				{
					if( m_ref_button[ i ] != Game_Input.Read_Button( pad, i ) )
						return( i );
				}
			}

			return( 1000000 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// For the rebinding screens. Buttons only: a command on an axis is never held
		public uint Released_Key( uint[] list )  { return( m_input.Released_Key( list ) ); }
		public bool Pad_Held( int jp )           { return( m_input.Pad_Held( jp ) ); }
		public bool Pad_Released( int jp )       { return( m_input.Pad_Released( jp ) ); }

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public string Description( int command )
		{
			string buf;
			int    val = m_map[ command ];

			// Button
			if( Math.Abs(val) < 1000 )
			{
				buf = "Button:" + val;
			}

			// Axis
			else
			{
				if( val > 0 )
					buf = "+Axis:" + (val-1000);
				else
					buf = "-Axis:" + (-val-1000);
			}

			return( buf );
		}
	}
}
