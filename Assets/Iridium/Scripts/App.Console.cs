// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: console hooks. Con_Catch_All (easter eggs and the public cheats, typed as an unknown command)
// and Con_Cheat (the hidden "dev" command plus the Shift + Ctrl + number key upgrade cheat).
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// --------------------------------------------------------------------------------------------------------------

using static Iridium.AppDefs;
using static Iridium.UTypes;
using static Iridium.ZType;
using static Iridium.SFX_Types;
using static Iridium.DIK;

namespace Iridium
{
	// ==============================================================================================================
	public class Con_Catch_All : Con_Cmd
	{
		public Con_Catch_All()
		{
			cmd = "";
		}

		static bool Is( string a, string b )
		{
			return( CRT._strcmpi( a, b ) == 0 );
		}

		public override void Process( string buffer, Console parent )
		{
			App    app = App.app;
			Player p;

			if( Is( buffer, "bastich" ) )
			{
				parent.Print( "|c255255000The Amiga gave me coding" );
				parent.Print( "|c2552550002000AD / Judge Dread spawned my handle (James)" );
			}

			if( Is( buffer, "iridium" ) )
			{
				parent.Print( "|c255255000Development in this form started late 2016." );
				parent.Print( "|c255255000Started as a game I just wanted to make and evolved" );
				parent.Print( "|c255255000to what you see today (James)" );
			}

			if( Is( buffer, "c++" ) )
				parent.Print( "|c255255000The best kanguage!!!" );

			if( Is( buffer, "Uridium" ) )
				parent.Print( "|c255255000Great on all 8bit system but best on the C64" );

			if( Is( buffer, "atari st" ) )
				parent.Print( "|c255255000Great system but no Amiga :p" );

			if( Is( buffer, "Xenon2" ) )
				parent.Print( "|c255255000Its a Megablast!!!" );

			if( Is( buffer, "Nemesis" ) )
				parent.Print( "|c255255000Gradious by another name" );

			if( Is( buffer, "cyberpunk 2077" ) )
			{
				parent.Print( "|c255255000I need this game!" );
				parent.Print( "|c255255000Send me a key (James)" );
			}

			if( Is( buffer, "hyper sentinel" ) )
				parent.Print( "|c255255000A fun Uridium 1 update" );

			if( Is( buffer, "david pleasence" ) )
				parent.Print( "|c255255000A top bloke who tried his best to save the Amiga" );

			if( Is( buffer, "commodore" ) )
				parent.Print( "|c255255000Incompetent US management killed the dream :(" );

			if( Is( buffer, "god mode" ) )
				parent.Print( "|c255255000title owned by \"John O'Connell\"" );

			if( Is( buffer, "switch" ) )
				parent.Print( "|c255255000This port is in the very capable hands of \"Daniel Stephens\"" );

			if( Is( buffer, "sisters of mercy" ) )
				parent.Print( "|c255255000Top goth band!" );

			if( Is( buffer, "Nattt" ) )
				parent.Print( "|c255255000One of the best testers, many thanks (Dev Team)" );

			if( Is( buffer, "Erik" ) )
				parent.Print( "|c255255000One of the best testers, many thanks (Dev Team)" );

			if( Is( buffer, "Invent" ) )
				parent.Print( "|c255255000A very talented artist and great friend (James)" );

			if( Is( buffer, "deathboy" ) )
				parent.Print( "|c255255000A very talented musician I have known for along time (James)" );

			if( Is( buffer, "nova" ) )
				parent.Print( "|c255255000A Our next game!!! (James)" );

			if( Is( buffer, "fusion" ) )
			{
				app.Give_Upgrade( UT_Extra_Shield, 3, 0 );
				parent.Print( "|c000255000Extra shields awarded!" );
			}

			// "xenomorph" (Max_Loadout) is _DEBUG only in the original, so it is not in the shipped game

			if( Is( buffer, "mikey" ) )
			{
				app.Give_Upgrade( UT_Rear_Fire, 3, 0 );
				app.Give_Upgrade( UT_Angled_Fire, 3, 0 );
				app.Give_Upgrade( UT_Extra_Shield, 3, 0 );
				app.Give_Upgrade( UT_Missiles, 3, 20 );

				p = app.m_player;

				p.m_fire_rear_rate   = p.m_upgrades.m_main_weapons[ (int)Z_Plasma ].rear[ 2 ];
				p.m_fire_angled_rate = p.m_upgrades.m_main_weapons[ (int)Z_Plasma ].angled[ 2 ];
				parent.Print( "|c000255000Mikey mode!" );
			}

			if( Is( buffer, "kerching" ) )
			{
				if( (app.m_cheats & Cheat_Cash) != 0 )
				{
					parent.Print( "|c255000000Only once per game." );
				}
				else
				{
					app.m_cheats |= Cheat_Cash;

					app.m_player.Set_Cash( 50000 );
					parent.Print( "|c000255000Money money money!" );
				}
			}

			if( Is( buffer, "plazma" ) )
			{
				p = app.m_player;
				p.m_upgrades.Del_Option( UT_Forward_Fire );
				p.m_upgrades.Del_Option( UT_Lasers );
				app.Give_Upgrade( UT_Plasma, 3, 0 );
				p.m_weapon    = Z_Plasma;
				p.m_fire_rate = p.m_upgrades.m_main_weapons[ (int)Z_Plasma ].forward[ 2 ];
				parent.Print( "|c000255000Level 3 plasma awarded!" );
			}


			// John O'Connell - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
			if( Is( buffer, "Jarvis" ) )
			{
				app.Give_Upgrade( UT_Rockets, 3, 20 );
				parent.Print( "|c000255000Level 3 rockets awarded!" );
			}

			if( Is( buffer, "vonkarman" ) )
				parent.Print( "|c255255000\"Scientists discover the world that exists; Engineers create the world that never was.\"" );


			// Amiga Bill - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
			if( Is( buffer, "WAUG" ) )
			{
				parent.Print( "|c255255000Westchester Amiga User Group meeting on the first Thursday" );
				parent.Print( "|c255255000of every month in White Plains, NY since 1988. Never stopped, never will!" );
			}

			if( Is( buffer, "AmigaBill" ) )
				parent.Print( "|c255255000AmigaBill streams Amiga live on Twitch.tv AMIGA4EVER!!!!!!!" );

			if( Is( buffer, "amiga" ) )
				parent.Print( "|c255255000AmigaBill says \"AMMMIGGAAAAAAA!!!!!!!\"" );

			parent.Print( "" );
		}
	}

	// ==============================================================================================================
	public class Con_Cheat : Con_Cmd
	{
		public Con_Cheat()
		{
			cmd    = "dev";
			m_hide = true;
		}

		public override void Process( string buffer, Console parent )
		{
			App    app = App.app;
			string buf1, buf2;
			uint   i, l, n;
			float  f;

			i = 1;
			l = (uint)buffer.Length;

			if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
			{
				if( (app.m_cheats & Cheat_Unlocked) != 0 )
				{
					// "ed" opens the in-game level editor (IEditor), which is out of scope for the port

					if( buf1 == "damage" )
					{
						app.m_cheats |= Cheat_No_Score;
						app.m_cheats = ((app.m_cheats & Cheat_Damage) != 0) ? app.m_cheats & ~Cheat_Damage : app.m_cheats | Cheat_Damage;
					}

					else if( buf1 == "credit" )
					{
						app.m_cheats |= Cheat_No_Score;
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							uint v = (uint)CRT.atoi( buf1 );
							app.m_player.Set_Cash( (int)v );
						}
						else
						{
							app.m_cheats = ((app.m_cheats & Cheat_Credits) != 0) ? app.m_cheats & ~Cheat_Credits : app.m_cheats | Cheat_Credits;
						}
					}

					else if( buf1 == "lives" )
					{
						app.m_cheats |= Cheat_No_Score;
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							app.m_player.m_lives = CRT.atoi( buf1 );
						}
						else
						{
							app.m_cheats = ((app.m_cheats & Cheat_Lives) != 0) ? app.m_cheats & ~Cheat_Lives : app.m_cheats | Cheat_Lives;
						}
					}

					else if( buf1 == "void" )
					{
						app.m_cheats |= Cheat_No_Score;
					}

					else if( buf1 == "level" )
					{
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							if( CFile.Get_String( buffer, l, (int)i++, out buf2, 256, CF_Mode.CFM_Standard ) != 0 )
								l = (uint)(((CRT.atoi(buf1)-1) * 4) + (CRT.atoi(buf2)-1));
							else
								l = (uint)CRT.atoi(buf1);

							app.m_player.m_level = (int)l;

							if( !app.Setup_Level( l ) )
								app.Complete();
						}
					}

					else if( buf1 == "score" )
					{
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							app.m_player.m_score = (uint)CRT.atoi(buf1);
						}
					}

					else if( buf1 == "time" )
					{
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							f = (float)System.Math.Abs( CRT.atof( buf1 ) );
							app.m_player.m_level_timer.Reset();
							app.m_player.m_level_timer.Offset_Seconds( -f );
						}
					}

					else if( buf1 == "cash" )
					{
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							app.m_cheats |= Cheat_No_Score;
							app.m_player.Add_Cash( CRT.atoi(buf1) );
						}
					}

					else if( buf1 == "walls" )
					{
						app.m_cheats |= Cheat_No_Score;

						if( (app.m_cheats & Cheat_Walls) != 0 )
							app.m_cheats &= (~Cheat_Walls);
						else
							app.m_cheats |= Cheat_Walls;
					}
					else if( buf1 == "die" )
					{
						app.m_player.m_lives = 1;
						app.m_player.Die();
					}
					else if( buf1 == "save" )
					{
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							n = (uint)CRT.atoi(buf1);
							app.m_states.Save( n );
						}
					}
					else if( buf1 == "pads" )
					{
						Input_Devices inp = app.m_jwin.Get_Input();

						inp.Refresh();
					}
					else if( buf1 == "gui" )
					{
						if( (app.m_cheats & Cheat_No_GUI) != 0 )
							app.m_cheats &= ~Cheat_No_GUI;
						else
							app.m_cheats |= Cheat_No_GUI;
					}
					else if( buf1 == "sfx" )
					{
						float volume;
						uint  idx;
						SFX   s;

						// Modify
						if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
						{
							if( CRT._strcmpi( buf1, "play" ) == 0 )
							{
								if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
								{
									// ORIGINAL BUG: no range check, an index past MAX_SFX_Types reads past the array. Guarded here
									// so C# does not throw.
									i = (uint)CRT.atoi( buf1 );
									if( i < (uint)MAX_SFX_Types )
									{
										s = app.m_sounds.m_sfx[ i ];
										s.Play( 1.0f );
									}
									return;
								}
							}
							else if( CRT._strcmpi( buf1, "stop" ) == 0 )
							{
								app.m_sounds.Stop_All();
								return;
							}
							else if( CRT._strcmpi( buf1, "set" ) == 0 )
							{
								if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
								{
									idx    = (uint)CRT.atoi( buf1 );
									volume = -1;

									if( CFile.Get_String( buffer, l, (int)i++, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
									{
										volume = (float)CRT.atof( buf1 );
										if( idx < (uint)MAX_SFX_Types )
										{
											s = app.m_sounds.m_sfx[ idx ];
											if( s != null )
												s.m_base_volume = volume;
										}
										return;
									}
								}
							}
							else if( CRT._strcmpi( buf1, "list" ) == 0 )
							{
								// List all SFX
								for( i=0; i<(uint)MAX_SFX_Types; i++ )
								{
									s = app.m_sounds.m_sfx[ i ];
									if( (s != null) && (s.m_sound != null) )
										parent.Print( "|c255255255 " + i.ToString( "00" ) + " - " + s.m_base_volume.ToString( "0.00" ) + " - " + s.m_sound.Get_Filename() );
									else
										// ORIGINAL BUG: the format has %.2f with no argument for it
										parent.Print( "|c255255255 " + i.ToString( "00" ) + " - 0.00 - NULL" );
								}
								return;
							}
						}

						parent.Print( "|c255255000Usage:" );
						parent.Print( "|t|c000255255sfx play <index>" );
						parent.Print( "|t|c000255255sfx stop <index>" );
						parent.Print( "|t|c000255255sfx set <index> <volume 0-1>" );
						parent.Print( "|t|c000255255sfx list" );
					}
					else
					{
						parent.Print( "|c255127000So close :p" );
					}
				}
				else
				{
					if( buf1 == "5734" )
					{
						app.m_cheats |= Cheat_Unlocked;
						parent.Print( "|c000255000Developer options enabled" );
					}
					else
					{
						parent.Print( "|c255127000I wonder what you are lookiog for?" );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Add( Console console )
		{
			// The aliases are only added in _DEBUG builds
			console.Add_Command( this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Real_Time()
		{
			App app = App.app;

			if( (app.m_cheats & Cheat_Unlocked) != 0 )
			{
				Key_States kb = app.m_jwin.Get_Input().Get_Keyboard();

				if( kb != null )
				{
					if( (kb.m_key[ DIK_LSHIFT ].Held() != 0) && (kb.m_key[ DIK_LCONTROL ].Held() != 0) )
					{
						uint idx = 0xffffffff;

						if( kb.m_key[ DIK_1 ].Pressed() )   idx = 0;
						if( kb.m_key[ DIK_2 ].Pressed() )   idx = 1;
						if( kb.m_key[ DIK_3 ].Pressed() )   idx = 2;
						if( kb.m_key[ DIK_4 ].Pressed() )   idx = 3;
						if( kb.m_key[ DIK_5 ].Pressed() )   idx = 4;
						if( kb.m_key[ DIK_6 ].Pressed() )   idx = 5;
						if( kb.m_key[ DIK_7 ].Pressed() )   idx = 6;
						if( kb.m_key[ DIK_8 ].Pressed() )   idx = 7;
						if( kb.m_key[ DIK_9 ].Pressed() )   idx = 8;
						if( kb.m_key[ DIK_0 ].Pressed() )   idx = 9;


						if( idx < Upgrades.MAX_UOptions )
						{
							UOption o = app.m_player.m_upgrades.m_options[ idx ];

							if( (o.m_upgrade != null) && (o.m_upgrade.m_type != UT_Max) )
							{
								if( o.m_max < 3 )
									o.m_max++;

								uint lim = ( o.m_upgrade.m_type == UT_Orb ) ? 6u : 3u;

								if( o.m_lvl < lim )
									o.m_lvl++;

								Player p = app.m_player;
								WRate  w = p.m_upgrades.m_main_weapons[ (int)p.m_weapon ];

								switch( o.m_upgrade.m_type )
								{
									case UT_Rear_Fire:
										p.m_fire_rear_rate = w.rear[ o.m_lvl-1 ];
										break;

									case UT_Angled_Fire:
										p.m_fire_angled_rate = w.angled[ o.m_lvl-1 ];
										break;

									case UT_Forward_Fire:
										p.m_fire_rate = w.forward[ o.m_lvl-1 ];
										break;

									case UT_Plasma:
										p.m_fire_rate = w.forward[ o.m_lvl-1 ];
										break;

									case UT_Lasers:
										p.m_fire_rate = w.forward[ o.m_lvl-1 ];
										break;
								}
							}
						}
					}
				}
			}
		}
	}

	// ==============================================================================================================
	public partial class App
	{
		public static Con_Catch_All con_catch_all = new Con_Catch_All();
		public static Con_Cheat     con_cheat     = new Con_Cheat();
	}
}
