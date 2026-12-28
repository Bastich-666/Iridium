// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: shop (upgrades and save progress) and game completion
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// --------------------------------------------------------------------------------------------------------------

using static Iridium.AppDefs;
using static Iridium.SpriteDefs;
using static Iridium.GMode;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.VFX_Types;
using static Iridium.UTypes;
using static Iridium.ZType;
using static Iridium.App.MI;

namespace Iridium
{
	public partial class App
	{
		// ==========================================================================================================
		// Shop
		// ==========================================================================================================
		UI_Sheets m_shop_view;

		public void Render_Shop( Game_Window window )
		{
			float   yp, h;
			uint    j, cost, i, lp, lu, ul;
			string  buf = "";
			Upgrade u;
			UOption o;
			RGBA    clr;
			SData   sd;


			// The menu, the upgrade or save details and their text are on the UI, a sheet's frames over those of
			// the ones before it
			UI_Sheets ui = Show_View( ref m_shop_view );

			ui.Layers( m_gfx[ GFX_Ugd_Icons ], m_gfx[ GFX_Menu_Background ], m_gfx[ GFX_Menu_Buttons ],
			           m_gfx[ GFX_Shop_Levels ], m_gfx[ GFX_Menu_Value ], m_font, m_menu_font );

			// Menu
			m_menu.Render( ui );

			// Background
			Screen_Pictures.Shop_Background.Show( m_gfx[ GFX_Shop_Bkg ], 0, new v2d(0.5f,0.5f), new v2d(1.0f,1.0f), 0.0f, RGBA.WHITE, Anchor.Centre );
			Render_Logo( new v2d(0.5f, 0.2f), RGBA.WHITE );

			// Colour
			clr = RGBA.WHITE;

			// Fade if menu is moving
			if( m_menu.m_moving )
				if( m_menu.m_sin < 0.0f )
					clr.w = m_menu.m_timer.Percent_Elapsed();
				else
					clr.w = m_menu.m_timer.Percent_Remaining();

			// Shop menu
			if( m_menu.m_index == g_shop.m_id )
			{
				// Upgrade title and graphic
				u  = m_player.m_upgrades.m_upgrade[ m_shop_sel ];

				ui.Image( m_gfx[ GFX_Ugd_Icons ], (int)m_shop_sel, new v2d(0.6f,0.59f), new v2d(0.35f,-1.0f), 0.0f, clr );
				ui.Text( m_font, new v2d(0.44f, 0.4f), new v2d(0.56f, 0.1f), 0.065f, clr, S_Base|S_Left, u.m_name );

				// Cost for next level of upgrade
				lp   = (uint)(m_player.m_level >> 2);
				u    = m_player.m_upgrades.m_upgrade[ m_shop_sel ];
				o    = m_player.m_upgrades.Get_Option( u.m_type );
				lu   = (o != null) ? o.m_max : 0;
				// ORIGINAL BUG: m_price and m_level hold m_max entries, so a fully upgraded option (lu == m_max) is read
				// past the end. C++ read whatever followed; every value leads to "Fully Loaded", so read nothing (C# throws)
				cost = (lu < u.m_max) ? u.m_price[ lu ] : 0;
				h    = 0.06f;
				ul   = (lu < u.m_max) ? u.m_level[ lu ] : 0;

				// Ignore Lower level main weapons
				bool plasma = (m_player.m_upgrades.Get_Option( UT_Plasma ) != null) ? true : false;
				bool lasers = (m_player.m_upgrades.Get_Option( UT_Lasers ) != null) ? true : false;

				if( (u.m_type == UT_Forward_Fire) && (plasma || lasers) )
				{
					ui.Text( m_font, new v2d(0.7f, 0.625f), new v2d(0.3f, 0.1f), 0.15f, clr, S_Base|S_Centre|S_Format, "|c000255000Na" );
				}
				else if( (u.m_type == UT_Plasma) && lasers )
				{
					ui.Text( m_font, new v2d(0.7f, 0.625f), new v2d(0.3f, 0.1f), 0.15f, clr, S_Base|S_Centre|S_Format, "|c000255000Na" );
				}
				else
				{
					// Upgrade available at current level
					if( lp >= ul )
					{
						// Can be upgraded
						if( lu < u.m_max )
						{
							// Can afford it
							if( cost <= m_player.Get_Cash() )
							{
								if( ((timeGetTime()>>3)&1) != 0 )
									lu++;

								buf = "|c050255050" + (int)cost;
							}

							// Not enough cash
							else
							{
								buf = "|c255050050" + (int)cost;
							}

							ui.Text( m_font, new v2d(0.7f, 0.49f), new v2d(0.3f, 0.1f), 0.05f, clr, S_Base|S_Centre|S_Format, "Upgrade Cost" );

							buf = "|c" + ((cost<=m_player.Get_Cash())?"050255050":"255050050") + (int)cost;
							ui.Text( m_font, new v2d(0.7f, 0.55f), new v2d(0.3f, 0.1f), 0.05f, clr, S_Base|S_Centre|S_Format, buf );

							ui.Image( m_gfx[ GFX_Shop_Levels ], (int)lu, new v2d(0.85f,0.65f), new v2d(0.15f,-1.0f), 0.0f, clr );
						}

						// Full power
						else
						{
							buf = "Fully Loaded";
							ui.Text( m_font, new v2d(0.7f, 0.52f), new v2d(0.3f, 0.1f), 0.05f, clr, S_Base|S_Centre, buf );

							ui.Image( m_gfx[ GFX_Shop_Levels ], 3, new v2d(0.85f,0.6f), new v2d(0.15f,-1.0f), 0.0f, clr );
						}
					}
					else
					{
						if( lu == u.m_max )
						{
							buf = "Fully Loaded";
							ui.Text( m_font, new v2d(0.7f, 0.52f), new v2d(0.3f, 0.1f), 0.05f, clr, S_Base|S_Centre, buf );

							ui.Image( m_gfx[ GFX_Shop_Levels ], 3, new v2d(0.85f,0.6f), new v2d(0.15f,-1.0f), 0.0f, clr );
						}
						else
						{
							ui.Text( m_font, new v2d(0.7f, 0.49f), new v2d(0.3f, 0.1f), 0.05f, clr, S_Base|S_Centre|S_Format, "Unavailable" );

							buf = "|c255050000Current Level";
							ui.Text( m_font, new v2d(0.7f, 0.55f), new v2d(0.3f, 0.1f), 0.05f, clr, S_Base|S_Centre|S_Format, buf );

							ui.Image( m_gfx[ GFX_Shop_Levels ], (int)lu, new v2d(0.85f,0.65f), new v2d(0.15f,-1.0f), 0.0f, clr );
						}
					}
				}

				// Description
				ui.Text( m_font, new v2d(0.44f, 0.8f), new v2d(0.56f, 0.05f), 0.06f, clr, S_Base|S_Left, "Description" );
				yp = 0.85f;
				h  = 0.045f;
				for( j=0; j<u.m_desc_count; j++ )
				{
					ui.Text( m_font, new v2d(0.44f, yp),  new v2d(1.0f, h), 0.04f, clr,  S_Base|S_Left, u.m_desc[j] );
					yp+=h;
				}
			}

			// Save progress info
			else
			{
				ui.Text( m_font, new v2d(0.44f, 0.4f), new v2d(0.56f, 0.1f), 0.065f, clr, S_Base|S_Left, "Save Details" );

				i = m_menu.m_groups[ m_menu.m_index ].m_index;


				if( i < MAX_Save_States )
				{
					Save_State ss = m_states.m_state[ i ];

					if( (ss != null) && (ss.m_data != null) )
					{
						sd = ss.m_data;

						if( sd.flags == (byte)GM_Speed )
						{
							yp = 0.5f;
							h  = 0.0675f;
							ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "Mode" );
							buf = "|c255255000" + "Speed run";
							ui.Text( m_font, new v2d(0.64f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, buf );
						}
						else
						{
							yp = 0.485f;
							h  = 0.045f;

							ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "Mode" );
							buf = "|c255255000" + "High score";
							ui.Text( m_font, new v2d(0.64f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, buf );
							yp+=h;

							ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "Dificulty" );
							switch( (GMode)sd.flags )
							{
								case GM_Easy:      buf = "|c255255000Normal";       break;
								case GM_Normal:    buf = "|c255255000Hard";         break;
								case GM_Hard:      buf = "|c255255000Nightmare";    break;
							}
							ui.Text( m_font, new v2d(0.64f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, buf );
						}
						yp+=h;

						ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "Level" );
						buf = "|c255255000" + (((sd.level & 0xff)/4)+1);
						ui.Text( m_font, new v2d(0.64f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, buf );
						yp+=h;

						ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "Lives" );
						buf = "|c255255000" + sd.lives;
						ui.Text( m_font, new v2d(0.64f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, buf );
						yp+=h;

						ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "Cash" );
						buf = "|c255255000" + (int)sd.cash;
						ui.Text( m_font, new v2d(0.64f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, buf );
						yp+=h;

						if( sd.flags != (byte)GM_Speed )
						{
							ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "Score" );
							buf = "|c255255000" + (int)sd.score;
							ui.Text( m_font, new v2d(0.64f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, buf );
						}
					}
					else
					{
						yp = 0.505f;
						h = 0.08f;
						ui.Text( m_font, new v2d(0.44f, yp), new v2d(0.56f, h), h, clr,  S_Base|S_Left|S_Format, "|c000255000Empty" );
					}
				}

				ui.Text( m_font, new v2d(0.44f, 0.8f), new v2d(0.56f, 0.05f), 0.06f, clr, S_Base|S_Left, "Description" );
				yp = 0.85f;
				h  = 0.045f;
				ui.Text( m_font, new v2d(0.44f, yp),  new v2d(1.0f, h), 0.04f, clr,  S_Base|S_Left, "Save your game progress" );
				yp+=h;
				ui.Text( m_font, new v2d(0.44f, yp),  new v2d(1.0f, h), 0.04f, clr,  S_Base|S_Left, "This including score, lives, money," );
				yp+=h;
				ui.Text( m_font, new v2d(0.44f, yp),  new v2d(1.0f, h), 0.04f, clr,  S_Base|S_Left, "credits and weapon configuration settings" );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Shop()
		{
			uint      id, ul, lp, lu;
			int       c;
			UOption   o;
			Upgrade   u;
			Menu_Item itm;
			bool      plasma, lasers;

			g_shop.m_title = "Cash |c255255000" + (int)m_player.Get_Cash();

			id = m_menu.Update( m_window, m_controls.m_simple );

			switch( (MI)id )
			{
				case MI_Progress:
					break;

				case MI_Save_Slot_1:
				case MI_Save_Slot_2:
				case MI_Save_Slot_3:
				case MI_Save_Slot_4:
				case MI_Save_Slot_5:
				case MI_Save_Slot_6:
					Play_Voice( VFX_Game_Saved );

					id -= (uint)MI_Save_Slot_1;
					m_states.Save( id );
					break;

				case MI_Item:
					itm = m_menu.Get( (uint)MI_Item );
					m_shop_sel = itm.Get_Value();
					Play( SFX_Menu_Move, 1.0f );
					break;

				case MI_Buy:
					u = m_player.m_upgrades.m_upgrade[ m_shop_sel ];

					plasma = (m_player.m_upgrades.Get_Option( UT_Plasma ) == null) ? false : true;
					lasers = (m_player.m_upgrades.Get_Option( UT_Lasers ) == null) ? false : true;

					if( (u.m_type == UT_Forward_Fire) && (plasma || lasers) )
						break;

					if( (u.m_type == UT_Plasma) && lasers )
						break;

					lp = (uint)(m_player.m_level >> 2);
					o  = m_player.m_upgrades.Get_Option( u.m_type );
					lu = (o != null) ? o.m_max : 0;
					ul = (lu < u.m_max) ? u.m_level[ lu ] : 0;		// ORIGINAL BUG: read past the end when fully upgraded (see Render_Shop); nothing is bought either way

					// Upgrade available at current level
					if( lp >= ul )
					{
						// Can be upgraded
						if( lu < u.m_max )
						{
							// Can player afford it
							if( o != null )
							{
								if( u.m_type == UT_Orb )
									c = (int)u.Upgrade_Cost( o.m_max >> 1 );
								else
									c = (int)u.Upgrade_Cost( o.m_max );
							}
							else
							{
								c = (int)u.Upgrade_Cost( 0 );
							}

							// NOTE: Get_Cash() is unsigned in the original, so this is an unsigned compare
							if( m_player.Get_Cash() >= (uint)c )
							{
								// Upgrade what we have if already purchased
								if( o != null )
								{
									if( o.m_max < u.m_max )
									{
										o.m_max += 1;

										m_player.Add_Cash( -c );

										switch( u.m_type )
										{
											case UT_Speed_Up:
												Play_Voice( VFX_Speed_up_upgraded );
												break;

											case UT_Rear_Fire:
												Play_Voice( VFX_Rear_shot_upgraded );
												break;

											case UT_Angled_Fire:
												Play_Voice( VFX_Diagonal_shot_upgraded );
												break;

											case UT_Forward_Fire:
												Play_Voice( VFX_Blasters_upgraded );
												break;

											case UT_Extra_Shield:
												Play_Voice( VFX_Shields_upgraded );
												break;

											case UT_Rockets:
												Play_Voice( VFX_Rockets_upgraded );
												break;

											case UT_Plasma:
												Play_Voice( VFX_Plasma_upgraded );
												break;

											case UT_Missiles:
												Play_Voice( VFX_Misiles_upgraded );
												break;

											case UT_Lasers:
												Play_Voice( VFX_Lasers_upgraded );
												break;

											case UT_Orb:
												Play_Voice( VFX_Orb_upgraded );
												// Steam_Integration achievement is out of scope
												break;

											case UT_Pod_Beam:
												Play_Voice( VFX_Laser_cannon_upgraded );
												break;

											case UT_Pod_Rockets:
												Play_Voice( VFX_Rocket_pod_upgraded );
												break;

											case UT_Pod_Missiles:
												Play_Voice( VFX_Missile_pod_upgraded );
												break;
										}
									}
								}

								// Add a new option
								else
								{
									if( u.m_type == UT_Rockets )
									{
										m_player.m_upgrades.Add_Option( u.m_type, 0, 1, 20 );
									}
									else if( u.m_type == UT_Missiles )
									{
										// ORIGINAL BUG: o is NULL here, so UT_Missiles is added twice and the second call adds its 20 ammo again (40 in total)
										if( m_player.m_upgrades.Get_Option( UT_Missiles ) == null )
											m_player.m_upgrades.Add_Option( UT_Missiles, 0, 1, 20 );

										m_player.m_upgrades.Add_Option( u.m_type, 0, 1, 20 );
									}
									else
									{
										m_player.m_upgrades.Add_Option( u.m_type, 1, 1, 0 );
									}

									switch( u.m_type )
									{
										case UT_Speed_Up:
											Play_Voice( VFX_Speed_up_purchased );
											break;

										case UT_Rear_Fire:
											Play_Voice( VFX_Rear_shot_purchased );
											break;

										case UT_Angled_Fire:
											Play_Voice( VFX_Diagonal_shot_purchased );
											break;

										case UT_Forward_Fire:
											Play_Voice( VFX_Blasters_purchased );
											break;

										case UT_Extra_Shield:
											Play_Voice( VFX_Shields_purchased );
											break;

										case UT_Rockets:
											Play_Voice( VFX_Rockets_purchased );
											break;

										case UT_Plasma:
											Play_Voice( VFX_Plasma_purchased );
											break;

										case UT_Missiles:
											Play_Voice( VFX_Misiles_purchased );
											break;

										case UT_Lasers:
											Play_Voice( VFX_Lasers_purchased );
											break;

										case UT_Orb:
											Play_Voice( VFX_Orb_purchased );
											break;

										case UT_Pod_Beam:
											Play_Voice( VFX_Laser_cannon_purchased );
											break;

										case UT_Pod_Rockets:
											Play_Voice( VFX_Rocket_pod_purchased );
											break;

										case UT_Pod_Missiles:
											Play_Voice( VFX_Missile_pod_purchased );
											break;
									}

									m_player.Add_Cash( -c );

									// Remove similar
									switch( u.m_type )
									{
										case UT_Forward_Fire:
											m_player.m_upgrades.Del_Option( UT_Plasma );
											m_player.m_upgrades.Del_Option( UT_Lasers );
											m_player.m_weapon    = Z_Blaster;
											m_player.m_fire_rate = m_player.m_upgrades.m_main_weapons[ (int)app.m_player.m_weapon ].forward[ 0 ];
											break;

										case UT_Plasma:
											m_player.m_upgrades.Del_Option( UT_Forward_Fire );
											m_player.m_upgrades.Del_Option( UT_Lasers );
											m_player.m_weapon    = Z_Plasma;
											m_player.m_fire_rate = m_player.m_upgrades.m_main_weapons[ (int)app.m_player.m_weapon ].forward[ 0 ];
											break;

										case UT_Lasers:
											m_player.m_upgrades.Del_Option( UT_Forward_Fire );
											m_player.m_upgrades.Del_Option( UT_Plasma );
											m_player.m_weapon    = Z_Laser;
											m_player.m_fire_rate = m_player.m_upgrades.m_main_weapons[ (int)app.m_player.m_weapon ].forward[ 0 ];
											break;
									}

									// Steam_Integration "fully loaded" achievement is out of scope
								}
							}
							else
							{
								app.Play_Voice( VFX_Not_enough_credits );
							}
						}
					}
					break;

				case MI_Exit:
					m_player.m_upgrades.Sort_Options();
					m_player.m_upgrades.m_credits = 0;
					Setup_Level( (uint)m_player.m_level );
					break;
			}
		}

		// ==========================================================================================================
		// Game complete (Demo_Version is not defined)
		// ==========================================================================================================
		public void Render_Complete( Game_Window window )
		{
			m_video.Render();

			m_completion.Render( false, false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Complete()
		{
			if( m_completion.Update() )
				m_completion.Start( -120.0f );

			if( m_controls.m_fire1 == 1 )
			{
				m_video.Play_Attract();

				Game_Finished();
			}
		}
	}
}
