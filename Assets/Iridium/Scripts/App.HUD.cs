// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: Stat_Bars, Render_Bar, edge radar, HUD, task info, level intro and game over
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
//
// Refactor Phase 6 steps 1 and 2: the stat bars, the rest of the HUD and radar, the level intro's text and game
// over are drawn on the UI Toolkit panel (UI_Screen).
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.IMode;
using static Iridium.GMode;
using static Iridium.FState;
using static Iridium.OType;
using static Iridium.GFX_Types;
using static Iridium.ZType;

namespace Iridium
{
	// ==============================================================================================================
	// Health / shield / overload / ammo bars along the top of the screen
	// ==============================================================================================================
	public class Stat_Bars
	{
		public Sprite m_gfx;
		public float  m_health, m_shields, m_overload, m_ammo;
		public bool   m_generate;

		SpriteSet m_set;			// refactor Phase 6: the bar graphics
		UI_View   m_view;			// and their view on the UI

		public Stat_Bars()
		{
			m_gfx      = null;
			m_health   =
			m_shields  =
			m_overload =
			m_ammo     = 0.0f;
			m_generate = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init( Sprite gfx )
		{
			m_gfx = gfx;
			m_set = GameData.Get().Find_Sprite_Set( JEng.Get_Texture_Path() + gfx.Name + ".spr" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Reset()
		{
			m_health   =
			m_shields  =
			m_overload =
			m_ammo     = 0.0f;
			m_generate = true;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Health( float percentage )
		{
			m_health   = percentage;
			m_generate = true;
		}

		public void Set_Shields( float percentage )
		{
			m_shields  = percentage;
			m_generate = true;
		}

		public void Set_Overload( float percentage )
		{
			m_overload = percentage;
			m_generate = true;
		}

		public void Set_Ammo( float percentage )
		{
			m_ammo     = percentage;
			m_generate = true;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		const float SB_Height   = 32.0f / 1080.0f;
		const float SB_Middle   = 180.0f / 1920.0f;
		const float SB_HMiddle  = SB_Middle / 2.0f;
		const float SB_Edge     = 84.0f / 1920.0f;
		const float SB_Icon     = 48.0f / 1920.0f;
		const float SB_ECentreX = SB_Edge / 2.8f;
		const float SB_ECentreY = SB_Height / 2.3f;
		const float SB_Bar      = ((1.0f - (SB_Middle + (SB_Edge * 2.0f))) / 4.0f) * 0.9f;
		const float SB_BarY     = SB_Height * 0.05f;
		const float SB_BarH     = SB_Height * 0.5f;
		const float SB_Hilite   = SB_Bar * 0.1f;

		public void Generate( float alpha )
		{
			App app = App.app;

			m_generate = false;

			if( (m_view == null) || (m_view.panel == null) )
			{
				m_view = new UI_View();

				UI_Screen.Add( m_view );
			}

			m_view.Show();

			float w;
			RGBA  clr;

			clr = new RGBA( 1.0f, 1.0f, 1.0f, alpha );

			Set_Health( app.m_player.m_health );
			Set_Shields( app.m_player.m_shield / app.m_player.m_shield_max);
			Set_Overload( app.m_player.Get_Overload_Level() );
			Set_Ammo( app.m_player.Get_2nd_Level() );

			// Health
			w = SB_Bar * m_health;
			Frame( 7, new v2d(SB_Edge,SB_BarY), new v2d( w, SB_BarH), clr, S_Left|S_Top );
			Frame( 8, new v2d(SB_Edge+w-SB_Hilite,SB_BarY), new v2d( SB_Hilite, SB_BarH), clr, S_Left|S_Top );

			// Shields
			w = SB_Bar * m_shields;
			Frame( 9, new v2d(0.5f-SB_HMiddle,SB_BarY), new v2d( w, SB_BarH), clr, S_Right|S_Top );
			Frame( 10, new v2d(0.5f-SB_HMiddle-w,SB_BarY), new v2d( SB_Hilite, SB_BarH), clr, S_Left|S_Top );

			// Overload
			bool show = true;

			if( app.m_charged_notification_type > 0 )
				if( app.m_controls.m_overload_value >= 1.0f )
					show = ((App.timeGetTime() >> 8) & 1) != 0;

			if( show )
			{
				w = SB_Bar * m_overload;
				Frame( 11, new v2d(0.5f+SB_HMiddle,SB_BarY), new v2d( w, SB_BarH), clr, S_Left|S_Top );
				Frame( 12, new v2d(0.5f+SB_HMiddle+w,SB_BarY), new v2d( SB_Hilite, SB_BarH), clr, S_Right|S_Top );
			}

			// Ammo
			w = SB_Bar * m_ammo;
			Frame( 13, new v2d(1.0f-SB_Edge,SB_BarY), new v2d( w, SB_BarH), clr, S_Right|S_Top );
			Frame( 14, new v2d(1.0f-SB_Edge-w,SB_BarY), new v2d( SB_Hilite, SB_BarH), clr, S_Right|S_Top );

			// Middle section - Shield & Overload
			Frame( 0, new v2d(0.5f,0.0f), new v2d( SB_Middle, SB_Height), clr, S_Centre|S_Top );

			Frame( 6, new v2d(0.5f-SB_ECentreX,SB_ECentreY), new v2d( SB_Icon, -1), clr, S_Centre );

			Frame( 3, new v2d(0.5f+SB_ECentreX,SB_ECentreY), new v2d( SB_Icon, -1), clr, S_Centre );

			// Left section - Health
			Frame( 2, new v2d(0.0f,0.0f), new v2d( SB_Edge, SB_Height), clr, S_Left|S_Top );

			Frame( 4, new v2d(SB_ECentreX,SB_ECentreY), new v2d( SB_Icon, -1), clr, S_Centre );

			// Right section - Ammo
			Frame( 1, new v2d(1.0f,0.0f), new v2d( SB_Edge, SB_Height), clr, S_Right|S_Top );

			// NOTE: the ammo icon uses WHITE, so it does not fade with the rest (as the original)
			Frame( 5, new v2d(1.0f-SB_ECentreX,SB_ECentreY), new v2d( SB_Icon, -1), RGBA.WHITE, S_Centre );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 6: shows this frame's bars. opacity: under a screen fading in over them
		public void Render( float opacity = 1.0f )
		{
			if( m_view != null )
			{
				m_view.style.opacity = opacity;
				m_view.BringToFront();		// over the rest of the HUD
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Frame( int cell, v2d pos, v2d size, RGBA clr, uint flags )
		{
			m_view.Next_Image().Place( m_set.m_sprites[ cell ], pos, size, clr, flags );
		}
	}

	// ==============================================================================================================
	public partial class App
	{
		// timeGetTime(): milliseconds since boot
		public static uint timeGetTime()
		{
			return( unchecked( (uint)Environment.TickCount ) );
		}

		// ==========================================================================================================
		// NOTE: not called anywhere in the game
		public void Render_Bar( uint spr1, uint spr2, v2d pos, v2d size, float p, RGBA colour1, RGBA colour2, bool reverse, bool solid )
		{
			float       t1, t2;
			Sprite      g1, g2;
			int         f,c;
			Sprite_Cell cell;

			// Empty bar
			g1 = (spr1 < (uint)MAX_GFX_Types) ? m_gfx[ (GFX_Types)spr1 ] : null;
			g2 = (spr2 < (uint)MAX_GFX_Types) ? m_gfx[ (GFX_Types)spr2 ] : null;

			if( p <= 0.0f )
			{
				if( g2 != null )
				{
					f = g2.Add_Frame();
					g2.Set_Frame( f, 0, pos, size, 0.0f, colour2, S_Top_Left );
				}
			}

			// Full bar
			else if( p >= 1.0f )
			{
				if( g1 != null )
				{
					c = g1.Get_Num_Cells();
					c = (c == 1) ? 0 : rand()%c;

					// Set cell uv to full
					if( !solid )
					{
						cell = g1.Get_Cell( 0 );

						if( reverse )
						{
							cell.pos  = new v2d(0,0);
							cell.size = new v2d(1,1);
						}
						else
						{
							cell.pos  = new v2d(1,0);
							cell.size = new v2d(-1,1);
						}
					}

					// Add and setup frame
					f = g1.Add_Frame();
					g1.Set_Frame( f, c, pos, size, 0.0f, colour1, S_Top_Left );
				}
			}

			// Partial bar
			else
			{
				// Set index (ORIGINAL BUG: g1 is used before the NULL check)
				c = g1.Get_Num_Cells();
				c = (c == 1) ? 0 : rand()%c;

				// Set cell uv to full
				if( !solid )
				{
					if( g1 != null )
					{
						cell = g1.Get_Cell( 0 );

						if( reverse )
						{
							cell.pos  = new v2d(0,0);
							cell.size = new v2d(p,1);
						}
						else
						{
							cell.pos  = new v2d(p,0);
							cell.size = new v2d(-p,1);
						}
					}
				}

				t1 = size.x * p;
				t2 = size.x - t1;

				if( reverse )
				{
					if( g1 != null )
					{
						f = g1.Add_Frame();
						g1.Set_Frame( f, c, pos, new v2d(t1, size.y), 0.0f, colour1, S_Top_Left );
					}

					if( g2 != null )
					{
						f = g2.Add_Frame();
						g2.Set_Frame( f, 0, new v2d(pos.x+t1, pos.y), new v2d(t2, size.y), 0.0f, colour2, S_Top_Left );
					}
				}
				else
				{
					if( g1 != null )
					{
						f = g1.Add_Frame();
						g1.Set_Frame( f, c, new v2d(pos.x+t2, pos.y), new v2d(t1, size.y), 0.0f, colour1, S_Top_Left );
					}

					if( g2 != null )
					{
						f = g2.Add_Frame();
						g2.Set_Frame( f, 0, pos, new v2d(t2, size.y), 0.0f, colour2, S_Top_Left );
					}
				}
			}
		}

		// ==========================================================================================================
		// Edge radar
		// ==========================================================================================================
		static v2d Rel_OS_Position( v2d p, ref float angle, bool want_angle = true )
		{
			v2d off, rel;

			off = app.m_player.m_osp - new v2d(0.5f,0.5f);
			rel = p - app.m_player.m_osp + off;

			if( want_angle )
				angle = Calc_Angle( rel.x, rel.y );

			return( rel );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// NOTE: p is passed by reference and is clamped to the screen edge (the caller draws at the clamped point)
		static float Overlay_Alpha( ref v2d p, v2d edge, v2d range )
		{
			v2d   ts, al, fedge;
			float a;

			fedge = new v2d(1,1) - edge;

			p.x = Clamp_Value( p.x + 0.5f, edge.x, fedge.x );
			p.y = Clamp_Value( p.y + 0.5f, edge.y, fedge.y );

			al = new v2d(0,0);
			ts = edge + range;

			fedge -= range;

			if( p.x <= ts.x )
				al.x = 1.0f - ((p.x - edge.x) / range.x);
			if( p.x >= fedge.x )
				al.x = (p.x - fedge.x) / range.x;

			if( p.y <= ts.y )
				al.y = 1.0f - ((p.y - edge.y) / range.y);
			if( p.y >= fedge.y )
				al.y = (p.y - fedge.y) / range.y;

			a = al.x + al.y;
			if( a > 1.0f )
				a = 1.0f;

			return( a );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Radar()
		{
			Sprite         g;
			RGBA           clr, fclr;
			int            f, i, c;
			float          s, a, ang, dmin, drng, balpha, d;
			NME            n;
			v2d            r, sz, p;
			bool           flash, check, edge;
			Zap            z;
			Level_Task     tsk;
			NME_Silo       silo;
			NME_Asm        ass;
			NME_Structure  stru;

			ang = 0.0f;

			a = m_jwin.Get_Swap_Chain().Get_Aspect();

			// Flash colour
			flash = ((timeGetTime() >> 9) & 1) != 0;
			fclr  = flash ? RGBA.RED : RGBA.YELLOW;

			// Task
			tsk = m_level.m_current.m_tasks.Current_Task();

			// Homing missiles
			g   = m_gfx[ GFX_Overlay_Edge ];
			clr = fclr;

			for( i=0; i<Zap.MAX_Zap; i++ )
			{
				z = m_weapons.m_zap[ i ];

				if( (z.m_gfx != null) && (z.m_type == Z_Homing) )
				{
					r     = Rel_OS_Position( z.m_osp, ref ang );
					clr.w = Overlay_Alpha( ref r, new v2d(0.0155f,0.0225f), new v2d(0.12f, 0.2f) );

					if( clr.w > 0.0f )
					{
						f = g.Add_Frame();

						g.Set_Frame( f, 4, r, new v2d(0.03f, -1.0f), 0.0f, clr, S_Centre );
					}
				}
			}

			// NME types
			g = m_gfx[ GFX_Overlay_Edge ];

			for( i=0; i<MAX_NME; i++ )
			{
				n = m_spawner.m_nme[ i ];

				// Alive ???
				if( n == null )
					continue;

				if( n.m_health <= 0.0f)
					continue;

				// No sub parts from an assembly that is clipped / disabled
				Object np = ((Object)n).m_parent;
				if( (np != null) && (np.m_disable || np.m_clipped) )
					continue;

				// Worth showing ???
				if( n.m_type == O_NME_Engine )
					continue;

				if( n.m_type == O_NME_Pusher )
					continue;

				if( n.m_type == O_NME_Greeble )
					continue;

				if( n.m_type == O_NME_Asm )
				{
					ass = (NME_Asm)n;

					if( ass.m_max_health == 0 )
						continue;
				}

				if( n.m_type == O_NME_Asm_Object )
					continue;

				if( n.m_type == O_NME_Structure )
				{
					stru = (NME_Structure)n;

					if( !stru.m_sub_type.m_power_source )
						continue;
				}

				// Relative position
				r = Rel_OS_Position( n.m_osp, ref ang );

				switch( n.m_type )
				{
					// Launchers
					case O_NME_Launcher:
					case O_NME_Rocket:
						dmin = 1.0f;
						drng = 2.0f;
						break;

					// Structures
					case O_NME_Structure:
						dmin = 1.0f;
						drng = 1.25f;
						break;

					// Turret
					case O_NME_Turret:
						dmin = 1.0f;
						drng = 1.25f;
						break;

					// Normal range
					default:
						dmin = 0.5f;
						drng = 1.0f;
						break;
				}

				// Out of range ???
				d = r.Magnitude();

				if( d > drng )
					continue;

				balpha = Overlay_Alpha( ref r, new v2d(0.017f,0.03f), new v2d(0.06f, 0.1f) );

				g    = m_gfx[ GFX_Overlay_Edge ];
				clr  = RGBA.CYAN;
				edge = true;

				switch( n.m_type )
				{
					case O_NME_Silo:
						s    = 0.03f;
						silo = (NME_Silo)n;

						if( silo.m_silo_type == Silo_Type.ST_Homer)
							c = 5;
						else
							c = 4;
						break;

					case O_NME_Turret:
						c = 0;
						s = 0.03f;
						break;

					case O_NME_Mine:
						c = 7;
						s = 0.03f;
						break;

					case O_NME_Launcher:
					case O_NME_Rocket:
						c = 5;
						s = 0.05f;
						clr = fclr;
						break;

					case O_NME_Structure:
						c = 1;
						s = 0.03f;
						break;

					case O_NME_Asteroid:
						c = 6;
						s = 0.03f;
						break;

					default:
						c = 2;
						s = 0.03f;
						break;
				}

				// Clip within screen limits ???
				check  = true;

				// Do not display edge radar for objects that are on the current task list
				if( check )
				{
					bool skip = false;

					switch( n.m_type )
					{
						// Extra obvious overlay
						case O_NME_Launcher:
						case O_NME_Rocket:
						case O_NME_Structure:
							// Not being used in the task overlay???
							if( (tsk != null) && tsk.Using( (int)n.m_id ) )
							{
								skip = true;
							}
							break;
					}

					if( skip )
						continue;
				}

				// Valid graphic?
				if( g != null )
				{
					if( d < dmin )
					{
						clr.w = balpha;
					}
					else
					{
						clr.w = balpha - ((d - dmin) / (drng - dmin));
					}

					f = g.Add_Frame();

					if( edge )
					{
						if( c != 2 )
						{
							ang = 0.0f;
						}
					}

					g.Set_Frame( f, c, r, new v2d(s, -1.0f), ang, clr, S_Centre );
				}
			}

			// End of level edge hi-light
			if( m_level.m_current.m_tasks.Exit_Level() )
			{
				g = m_gfx[ GFX_Overlay_Edge ];
				p = new v2d( 1.0f, 0.0f );

				for( i=0; i<=20; i++ )
				{
					f = g.Add_Frame();
					s = m_timer.Elapsed_Seconds();
					a = s - (float)i * 0.035f;

					clr.x = (((float)Math.Sin( a * 4.0f ) + 1.0f) * 0.5f) * 0.75f + 0.25f;
					clr.y = (((float)Math.Sin( a * 3.0f ) + 1.0f) * 0.5f) * 0.75f + 0.25f;
					clr.z = (((float)Math.Sin( a * 7.0f ) + 1.0f) * 0.5f) * 0.75f + 0.25f;
					clr.w = 1.0f;

					a  = s - (float)i * 0.2f;
					d  = ((float)Math.Sin( a * 4.0f ) + 1.0f) * 0.5f;
					sz = new v2d(0.02f + (d * 0.02f), -1.0f);

					ang = 0.0f;

					p.x = 1.0f - (sz.x * 0.5f);

					g.Set_Frame( f, 8, p, sz, ang, clr, S_Centre );

					p.y += 0.05f;
				}
			}

			// Tasks still to do
			else
			{
				// Not all tasaks are marked with a star
				if( (tsk != null) && tsk.m_display )
				{
					flash = ((timeGetTime() >> 8) & 1) != 0;
					fclr  = flash ? RGBA.RED : RGBA.YELLOW;

					for( i=0; i<tsk.m_count; i++ )
					{
						n = tsk.m_obs[ i ] as NME;

						if( (n != null) && (n.m_health > 0.0f) )
						{
							// Edge icon
							float na = 0.0f;
							p = r  = Rel_OS_Position( tsk.m_obs[ i ].m_osp, ref na, false );
							balpha = Overlay_Alpha( ref r, new v2d(0.0225f,0.04f), new v2d(0.15f, 0.25f) );

							clr = fclr;
							clr.w = balpha;

							sz  = new v2d(0.08f, -1.0f);
							ang = m_timer.Elapsed_Seconds() * D45;
							g   = m_gfx[ GFX_Overlay_Edge ];
							f   = g.Add_Frame();
							g.Set_Frame( f, 3, r, sz, ang, clr, S_Centre );

							// On screen EXTRA obvious icon
							if( n.m_type != O_NME_Asm )
							{
								p  = tsk.m_obs[ i ].m_osp;
								sz = new v2d( 0.2f, -1.0f );

								if( (p.x > -sz.x) && (p.x < (1.0f + sz.x)) )
								{
									if( (p.y > -sz.x) && (p.y < (1.0f + sz.x)) )
									{
										ang = app.m_game_timer.Elapsed_Seconds() * 0.75f;
										g   = m_gfx[ GFX_Overlay_Highlight ];
										f   = g.Add_Frame();
										g.Set_Frame( f, 0, p, sz, ang, fclr, S_Centre );
									}
								}
							}
						}
					}
				}
			}


			// Assembly critical systems highlight
			g   = m_gfx[ GFX_Overlay_Highlight ];
			ang = app.m_game_timer.Elapsed_Seconds() * 0.75f;

			for( i=0; i<MAX_NME; i++ )
			{
				n = m_spawner.m_nme[ i ];

				// Alive ???
				if( n == null )
					continue;

				if( n.m_health == 0.0f )
					continue;

				if( n.m_clipped )
					continue;

				Object np = ((Object)n).m_parent;
				if( (np != null) && np.m_clipped )
					continue;

				if( !n.m_critical )
					continue;

				p  = n.m_osp;
				sz = n.m_size * 1.5f;

				if( (p.x > -sz.x) && (p.x < (1.0f + sz.x)) )
				{
					if( (p.y > -sz.x) && (p.y < (1.0f + sz.x)) )
					{
						f   = g.Add_Frame();
						g.Set_Frame( f, 0, p, sz, ang, fclr, S_Centre );
					}
				}
			}
		}

		// ==========================================================================================================
		// Refactor Phase 6: the HUD, the level intro's text and game over on the UI
		// ==========================================================================================================
		UI_View m_hud_view, m_intro_view, m_over_view;

		// The view for this frame, emptied and put over those shown before it
		static UI_View Show_View( ref UI_View view )
		{
			if( (view == null) || (view.panel == null) )
			{
				view = new UI_View();

				UI_Screen.Add( view );
			}

			view.Show();
			view.BringToFront();

			return( view );
		}

		// A HUD batch, on the UI. The pause menu is still drawn to the screen, which is under the UI, so while it
		// is up the HUD is drawn there too (until step 3)
		void Draw_HUD_Batch( Sprite gfx, uint flags )
		{
			if( m_mode == C_Quit )
				gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, flags );
			else
				m_hud_view.Next_Batch().Set( gfx, flags );
		}

		// ==========================================================================================================
		// HUD
		// ==========================================================================================================
		public void Render_HUD()
		{
			float tfade, bfade;

			if( m_player.m_osp.y < 0.1f )
				tfade = 0.0f;
			else if( m_player.m_osp.y < 0.25f )
				tfade = (m_player.m_osp.y - 0.1f) / 0.15f;
			else
				tfade = 1.0f;

			if( m_player.m_osp.y > 0.9f )
				bfade = 0.0f;
			else if( m_player.m_osp.y > 0.75f )
				bfade = 1.0f - ((m_player.m_osp.y - 0.75f) / 0.15f);
			else
				bfade = 1.0f;


			if( (m_cheats & Cheat_No_GUI) != 0 )
			{
				m_player.m_upgrades.Generate( 0, bfade );

				m_gfx[ GFX_Ugd_Cash     ].Clear_Frames();
				m_gfx[ GFX_Ugd_Bkg      ].Clear_Frames();
				m_gfx[ GFX_Ugd_Progress ].Clear_Frames();
				m_gfx[ GFX_Ugd_Panel    ].Clear_Frames();
				m_gfx[ GFX_Ugd_Level    ].Clear_Frames();
				m_gfx[ GFX_Ugd_Icons    ].Clear_Frames();
				m_gfx[ GFX_Ugd_Hilight  ].Clear_Frames();
				m_gfx[ GFX_Ugd_Flash    ].Clear_Frames();

				m_font.Clear_Frames();
				return;
			}

			if( m_mode != C_Quit )
				Show_View( ref m_hud_view );

			RGBA  clr, bclr;
			v2d   p;

			// Buffer text
			string txt = "";

			m_font.Clear_Frames();

			p.x = 0.0f;
			p.y = 0.9325f;

			Sprite spr;

			// Score background
			bclr = new RGBA( 1.0f, 1.0f, 1.0f, bfade );
			spr = app.m_gfx[ GFX_Score ];
			spr.Add_Frame();
			spr.Set_Frame( 0, 0, new v2d(0,p.y+0.03f), new v2d(0.152f,0.08f), 0.0f, bclr, S_Left );

			// Current multiplier
			clr = new RGBA( 1.0f, 1.0f, 0.0f, bfade );
			txt = m_player.m_multiplier.ToString( "F1", System.Globalization.CultureInfo.InvariantCulture );
			m_font.String( new v2d(0.002f,p.y), new v2d(0.028f, 0.06f), 0.02f, clr, S_Centre, txt );

			// Time
			if( m_gmode == GM_Speed )
			{
				float v;
				uint  h,m,s,t,l;

				l = (uint)(m_player.m_level >> 2);

				// NOTE: txt keeps the multiplier text when l >= MAX_SPEED_TABLES (as the original)
				if( l < MAX_SPEED_TABLES )
				{
					v  = m_player.m_level_timer.Elapsed_Seconds();

					h  = (uint)(v / 3600.0f);
					v -= (float)h * 3600.0f;

					m  = (uint)(v / 60.0f);
					v -= (float)m * 60.0f;

					s  = (uint)v;
					v -= (float)s;

					t  = (uint)(v / 0.1f);

					if( h > 0 )
						txt = h + ":" + m.ToString( "D2" ) + ":" + s.ToString( "D2" ) + ":" + t;
					else
						if( m > 0 )
							txt = m + ":" + s.ToString( "D2" ) + ":" + t;
						else
							txt = s + ":" + t;
				}
			}
			// Score
			else
			{
				txt = ((int)m_player.m_score).ToString();
			}

			clr = new RGBA( 0.0f, 1.0f, 1.0f, bfade );
			m_font.String( new v2d(0.035f,p.y), new v2d(0.1f,0.06f), 0.03f, clr, S_Right|S_Centre|S_Fixed_Width, txt );

			// Lives background
			spr = app.m_gfx[ GFX_Lives ];
			if( m_controls.m_ttimer.Expired() )
			{
				if( m_turbo_anim.Elapsed_Seconds() > 0.33f )
				{
					m_turbo_cell++;

					if( m_turbo_cell >= spr.Get_Num_Cells() )
						m_turbo_cell = 1;
				}
			}
			else
			{
				m_turbo_cell = 0;
			}
			spr.Add_Frame();
			spr.Set_Frame( 0, (int)m_turbo_cell, new v2d(1,p.y+0.03f), new v2d(0.065f,0.08f), 0.0f, bclr, S_Right );

			// Lives
			clr = new RGBA( 1.0f, 1.0f, 1.0f, bfade );
			txt = m_player.m_lives.ToString();
			m_font.String( new v2d(0.98f,p.y), new v2d(0.02f, 0.06f), 0.05f, clr, S_Centre, txt );

			// Upgrades
			p.y += 0.03f;

			m_player.m_upgrades.Generate( p.y, bfade );


			// Edge radar and the highlights over assembly systems and task targets.
			// ORIGINAL BUG (fixed, James 2026-12-20): the C++ drew these before Render_Radar added this frame's
			// frames, so every highlight showed the last frame's positions and slipped off moving assemblies.
			// Render_Radar only adds frames (it draws nothing and uses no rand()), so it now runs first.
			Render_Radar();

			Draw_HUD_Batch( m_gfx[ GFX_Overlay_Highlight ], S_Alpha|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Overlay_Edge      ], S_Alpha|S_Filter|S_Clear );


			Render_Task_Info( tfade );
			m_stat_bars.Generate( tfade );

			Draw_HUD_Batch( m_gfx[ GFX_Score        ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Lives        ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Cash     ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Bkg      ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Progress ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Panel    ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Level    ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Icons    ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Hilight  ], S_Alpha|S_Clamp|S_Filter|S_Clear );
			Draw_HUD_Batch( m_gfx[ GFX_Ugd_Flash    ], S_Alpha|S_Clamp|S_Filter|S_Clear );

			Draw_HUD_Batch( m_font, S_Alpha|S_Filter|S_Clear );


			m_stat_bars.Render();
		}

		// ==========================================================================================================
		// Task info (type writer text top left)
		// ==========================================================================================================
		public void Refresh_Task_Info( bool fresh )
		{
			uint   l;
			string msg;

			if( fresh )
			{
				m_task_text.Reset();
				m_task_pos = 0;
			}

			if( m_task_text.Expired() )
			{
				m_task_pos++;

				msg = app.m_level.m_current.m_tasks.Current_Message();
				l   = (uint)msg.Length;

				if( m_task_pos > l )
				{
					m_task_pos = 0;
				}
				else
				{
					if( m_task_pos < l )
						m_task_text.Set_Seconds( 0.075f );
					else
						m_task_text.Set_Seconds( 5.0f );
				}

				// strcpy_s( m_task_buffer, 128, msg ); m_task_buffer[m_task_pos] = 0;
				m_task_buffer = msg.Substring( 0, (int)Math.Min( m_task_pos, l ) );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Task_Info( float alpha )
		{
			RGBA  clr;
			float tl, t, d, a;

			Refresh_Task_Info( false );

			d = m_task_text.Duration_Seconds();

			// Fade out?
			if( d > 4.0f )
			{
				t = m_task_text.Elapsed_Seconds();

				if( t < 4.0f )
				{
					clr = RGBA.WHITE;
				}
				else
				{
					a   = 1.0f - ((t - 4.0f) / (d - 4.0f));
					clr = new RGBA( 1.0f, 1.0f, 1.0f, a );
				}
			}
			else
			{
				clr = RGBA.WHITE;
			}

			clr.w *= alpha;

			// Add text
			m_task_font.String( new v2d(0.01f,0.03f), new v2d(1.0f,0.05f), 0.04f, clr, S_Left, m_task_buffer );

			// Add flashing cursor?
			if( m_task_flash.Expired() )
			{
				m_task_flash.Set_Seconds( 0.1f );
				m_task_cursor = m_task_cursor ? false : true;
			}

			if( m_task_cursor )
			{
				tl = m_task_font.Length( m_task_buffer, 0.04f, false );
				m_task_font.String( new v2d(0.01f+tl,0.02f), new v2d(1.0f,0.05f), 0.04f, clr, S_Left, "_" );
			}

			// Render
			Draw_HUD_Batch( m_task_font, S_Alpha|S_Filter|S_Clear );
		}

		// ==========================================================================================================
		// Level intro (preview map scroll)
		// ==========================================================================================================
		public void Render_Level_Intro()
		{
			string txt;
			uint   l, s, i, j;
			float  x, y, a, alpha, yo;
			Sprite spr;
			int    f;
			v2d    sz, p, msz;
			RGBA   clr;

			clr   = RGBA.WHITE;
			alpha = 1.0f;

			if( m_fade_state != Fade_Finished )
			{
				if( m_fade_state == Fade_Out )
					clr.w = alpha = m_fade_timer.Percent_Remaining();
				else
					clr.w = alpha = m_fade_timer.Percent_Elapsed();

				Render_Game( m_jwin );
				Render_HUD();

				// Refactor Phase 6: the UI is over everything, so it fades as the background comes in over it
				m_stat_bars.Render( 1.0f - clr.w );

				if( m_hud_view != null )
					m_hud_view.style.opacity = 1.0f - clr.w;
			}

			// Background
			m_gfx[ GFX_Preview_Bkg ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter, clr );

			// Setup level info
			l = (uint)app.m_player.m_level / 4;
			s = (uint)app.m_player.m_level - (l * 4);

			// Level
			txt = m_level.m_current.m_desc[ 0 ];
			m_font.String( new v2d(0.021f, 0.046f), 0.05f, clr, S_Left|S_Base|S_Format, txt );

			// Mission
			txt = m_level.m_current.m_desc[ 2 ];
			m_font.String( new v2d(0.41f, 0.046f), 0.05f, clr, S_Left|S_Base|S_Format, txt );

			// System
			txt = m_level.m_current.m_desc[ 1 ];
			m_font.String( new v2d(0.355f, 0.796f), 0.038f, clr, S_Left|S_Base|S_Format, txt );

			// Stage
			txt = m_level.m_current.m_desc[ 3 ];
			m_font.String( new v2d(0.66f, 0.796f), 0.038f, clr, S_Left|S_Base|S_Format, txt );

			j = m_level.m_current.m_desc_lines - 5;
			yo = 0.145f / (float)j;

			if( yo > 0.055f )
			{
				yo = 0.055f;
				y = 0.86f;
			}
			else
			{
				y = 0.845f;
			}

			for( i=4; i<m_level.m_current.m_desc_lines; i++ )
			{
				txt = m_level.m_current.m_desc[ i ];
				m_font.String( new v2d(0.03f, y), 0.034f, clr, S_Left|S_Base|S_Format, txt );
				y += yo;
			}

			// Display / scroll level mini map
			if( m_timer.Expired() )
				m_timer.Restart();

			spr = m_level.m_current.m_preview;
			f   = spr.Add_Frame();
			x   = (float)Math.Sin( (m_timer.Percent_Elapsed() * D360) + D90 );
			sz  = new v2d( spr.Get_Texture(0).Get_Width(), spr.Get_Texture(0).Get_Height() );
			a   = sz.x / sz.y;

			sz.y = 1.0f;
			sz.x = sz.y * a;

			a = app.m_jwin.Get_Swap_Chain().Get_Aspect();
			sz.x *= a;

			x *= (sz.x-1.0f) * 0.5f;
			x += 0.5f;

			p = new v2d(x, 0.5f);

			spr.Set_Frame( f, 0, p, sz, 0.0f, clr, S_Centre|S_Alpha );
			spr.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

			// Add task locations
			// Flash colour
			i   = (timeGetTime() >> 9) & 1;
			clr = (i != 0) ? RGBA.RED : RGBA.YELLOW;

			clr.w = alpha;

			Level_Tasks tasks = m_level.m_current.m_tasks;
			Level_Task  task;

			spr = m_gfx[ GFX_Overlay_Highlight ];

			msz.x = (m_level.m_map_width  * m_level.m_tile_pixel_width ) / (float)m_level.m_pos_h;
			msz.y = (m_level.m_map_height * m_level.m_tile_pixel_height) / (float)m_level.m_pos_h;

			for( i=0; i<tasks.m_count; i++ )
			{
				task = tasks.m_tasks[ i ];

				for( j=0; j<task.m_count; j++ )
				{
					f = spr.Add_Frame();

					// screen size relative
					// NOTE: a task with no object leaves an unset frame (as the original)
					if( task.m_obs[ j ] != null )
					{
						p = task.m_obs[ j ].m_ipos + (new v2d(0.5f,0.5f) * m_level.m_tile_width);

						// %
						p /= msz;

						p.x -= 0.5f;

						// scale
						p *= sz;

						// offset
						p.x += x;

						spr.Set_Frame( f, 0, p, new v2d( 0.08f, -1 ), 0.0f, clr, S_Centre|S_Alpha );
					}
				}
			}
			spr.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

			// Text background
			clr   = RGBA.WHITE;
			clr.w = alpha;

			spr = m_gfx[ GFX_Preview_Bottom ];
			spr.Add_Frame();
			spr.Set_Frame( 0, 0, new v2d(0.0f,0.0f), new v2d(1.0f, -1), 0.0f, RGBA.WHITE, S_Top_Left );
			spr.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear, clr );

			spr = m_gfx[ GFX_Preview_Top ];
			spr.Add_Frame();
			spr.Set_Frame( 0, 0, new v2d(0.0f,1.0f), new v2d(1.0f, -1), 0.0f, RGBA.WHITE, S_Bottom_Left );
			spr.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear, clr );


			// Render text
			Show_View( ref m_intro_view ).Next_Batch().Set( m_font, S_Alpha|S_Filter|S_Clear );

			Render_Logo( new v2d(0.5f, 0.4f), clr );
		}

		// ==========================================================================================================
		// Game over
		// ==========================================================================================================
		public void Render_Game_Over()
		{
			int    f, i;
			Sprite s = null;
			float  t, sz, a;
			RGBA   clr;

			for( i=0, clr=RGBA.WHITE; i<16; i++ )
			{
				t = m_timer.Percent_Remaining() + ((float)(15-i) * 0.025f);
				if( t > 1.0f )
				{
					t = 1.0f;
				}
				else if( t < 0.25f )
				{
					t = 0.0f;
				}
				else
				{
					t -= 0.25f;
					t /= 0.75f;
				}

				sz = 0.75f - (t * 0.75f);

				clr.w = (float)i / 15.0f;

				s = m_gfx[ GFX_Game_Over ];
				f = s.Add_Frame();
				a = (float)Math.Sin((t * D90) - D90) * D360;

				s.Set_Frame( f, 0, new v2d(0.5f,0.5f), new v2d(sz,-1), a, clr, S_Centre );
			}

			Show_View( ref m_over_view ).Next_Batch().Set( s, S_Alpha|S_Filter|S_Clear );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Game_Over()
		{
			// Get time scale
			float tscale = m_jwin.Get_Time_Scale();

			m_explosions.Update( tscale );
			m_smoke.Update( tscale );

			// Update position
			m_nme.Update( tscale );

			// The objects update themselves from here
			Game_Clock.Run( tscale );

			// The rest of the frame follows the objects (Late_Update)
			m_after_objects = After_Objects.Game_Over;
			m_after_tscale  = tscale;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Late_Game_Over( float tscale )
		{
			m_weapons.Update( tscale );
			m_awards.Update( tscale );
			m_shields.Update( tscale );
			m_shockwaves.Update( tscale );

			// Update position
			v2d v = m_vec * 0.25f;

			m_background.Update( v, tscale );

			Update_Explosions();

			// Hiscore??
			if( m_timer.Expired() )
				Game_Finished();
		}
	}
}
