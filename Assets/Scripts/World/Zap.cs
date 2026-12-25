// --------------------------------------------------------------------------------------------------------------
// Port of Zap.h / Zap.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Projectile / Missile allocation and controller
//
// Refactor Phase 5 step 2: each live shot also has a look in the game world (Effect_Looks), set every frame from
// Update_Look with the frames Render adds; Render keeps the sizes it picked with frand for the look.
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.GFX_Types;
using static Iridium.ZMode;
using static Iridium.ZType;

namespace Iridium
{
	// ==============================================================================================================
	// Object types
	// ==============================================================================================================
	public enum ZMode
	{
		Z_Player,
		Z_NME,

		Z_Invalid
	}

	public enum ZType
	{
		Z_Blaster,
		Z_Plasma,
		Z_Laser,
		Z_Beam,

		Z_Enemy,

		Z_Rocket,
		Z_Missile,
		Z_Bomb,
		Z_Homing,

		Z_Unknown
	}

	// ==============================================================================================================
	// Base object class
	// ==============================================================================================================
	public class Zap
	{
		public const int MAX_Zap = 512;

		public ZMode  m_mode;
		public ZType  m_type;

		public Sprite m_gfx;
		public RGBA   m_clr;
		public float  m_duration, m_damage, m_ltime;
		public int    m_frame;
		public v2d    m_pos, m_isize, m_size, m_vec, m_in;
		public float  m_rot, m_damp, m_spd, m_scale;

		public v2d    m_osp;
		public Timer  m_timer = new Timer();
		public Object m_target;

		public Object_Look m_look;			// refactor Phase 5: its look in the game world while live
		public bool        m_hot;			// enhancement: allocated while the main weapon was overloaded
		public bool        m_drawn;			// refactor Phase 5: Render has drawn this shot, the sizes below are what it drew
		public float       m_drawn_w,		// the shot's width (enemy shots sparkle with frand)
		                   m_drawn_g1,		// the glow size (the first glow of a rocket or missile)
		                   m_drawn_g2;		// the second glow size of a rocket or missile

		public Zap()
		{
			m_mode     = Z_Invalid;
			m_type     = Z_Unknown;

			m_gfx      = null;
			m_clr      = RGBA.WHITE;
			m_frame    = 0;
			m_pos      =
			m_size     =
			m_vec      =
			m_in       =
			m_osp      = new v2d(0,0);
			m_rot      = 0.0f;
			m_damp     = 0.975f;
			m_spd      = 0.0004f;
			m_scale    = 1.0f;

			m_duration = 0.0f;
			m_damage   = 0.05f;

			m_target   = null;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Destroy( float damage, bool explosion, v2d vec )
		{
			App app = App.app;
			v2d v,s;

			v = new v2d(-vec.x, vec.y) * 0.9f;
			s = m_size.x > 0.035f ? new v2d(0.035f,-1) : m_size;

			switch( m_type )
			{
				case Z_Rocket:
				case Z_Missile:
					if( explosion )
					{
						app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, v, 3, new v2d(0.8f, 1.0f), 0.05f, 0.0f, new v2d(0.00025f, 0.001f), s, 1.0f);
						app.Play_Explosion( 0.5f );
					}
					break;

				case Z_Laser:
				case Z_Beam:
					if( m_mode == Z_Player )
					{
						m_damage -= damage;

						if( m_damage > 0.0f )
							return;

						if( explosion )
							app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, v, 2, new v2d(0.9f, 1.1f), 0.02f, 0.01f, new v2d(0, 0), s, 1.0f);
					}
					break;

				case Z_Homing:
					if( explosion )
					{
						s *= 2.0f;
						app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, v, 6, new v2d(0.9f, 1.1f), 0.08f, 0.01f, new v2d(0.00025f, 0.00125f), s, 1.0f);
						app.Play_Explosion( 0.8f );
					}
					break;

				default:
					if( explosion )
						app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, v, 2, new v2d(0.9f, 1.1f), 0.02f, 0.01f, new v2d(0, 0), s, 1.0f);
					break;
			}

			m_gfx = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Check_Wall_Coll macro
		bool Check_Wall_Coll( ref v2d t )
		{
			App   app = App.app;
			float dam = 0.0f;   // Note: uninitialised in the C++, Collide only writes it
			bool  hit = false;

			if( m_mode == Z_Player )
			{
				if( (app.m_level.Check_Coll_Player( m_pos, t ) != 0) && app.m_coll.Collide( ref m_pos, ref t, ref dam, false ) )
					hit = true;
			}
			else
			{
				if( (app.m_level.Check_Coll_NME( m_pos ) != 0) && app.m_coll.Collide( ref m_pos, ref t, ref dam, false ) )
					hit = true;
			}

			return( hit );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Remove_Or_Move macro (returns true if the C++ would return)
		bool Remove_Or_Move( bool hit, v2d t )
		{
			if( hit )
			{
				m_vec = new v2d(0,0);
				Destroy( 1000.0f, true, new v2d(0,0) );
				return( true );
			}
			else
				m_pos += t;

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			App app = App.app;

			if( m_gfx == null )
			{
				return;
			}

			if( m_timer.Expired() )
			{
				// Clear
				m_gfx = null;

				if( m_type == Z_Homing )
				{
					v2d s = m_size.x > 0.035f ? new v2d(0.035f,-1) : m_size;
					v2d v = new v2d( -m_vec.x, m_vec.y );
					app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, v, 2, new v2d(0.9f, 1.1f), 0.02f, 0.01f, new v2d(0, 0), s, 1.0f);
				}
				return;
			}

			v2d   t;
			float f, vag, vs, vl, va, rng, vol;
			bool  hit;

			switch( m_type )
			{
				case Z_Rocket:
					vag    = 0.05f * tscale;
					vs     = 1.0f - vag;
					vl     = 1.0f + vag;
					m_in  *= new v2d(vs, vs);
					m_vec *= new v2d(vl, vs);

					t = (m_vec + m_in) * tscale;

					hit = Check_Wall_Coll( ref t );
					if( Remove_Or_Move( hit, t ) )
						return;
					break;

				case Z_Blaster:
				case Z_Plasma:
				case Z_Laser:
				case Z_Beam:
				case Z_Enemy:
					t = m_vec * tscale;
					hit = Check_Wall_Coll( ref t );
					if( Remove_Or_Move( hit, t ) )
						return;
					break;

				case Z_Missile:
					Find_Target();

					if( m_target != null )
					{
						m_vec *= 0.975f;

						t = m_pos - m_target.m_pos;

						f  = D1 * 2.0f;
						va = Calc_Angle( t.x, -t.y ) - D90;
						vs = Angle_Diff( m_rot, va );

						if( Math.Abs(vs) < f )
						{
							// ORIGINAL BUG: sets the angle to the difference rather than the target angle (va)
							m_rot = vs;
						}
						else
						{
							vs = Clamp_Value(vs, -f, f );
							m_rot += vs;
						}

						t = new v2d(1,0);
						t.Rotate( m_rot );

						t *= 0.0005f;

						m_vec += t;
					}
					else
					{
						if( m_vec.x > 0.0f )
							m_vec -= new v2d(0.01f, 0.0f);
						else
							m_vec += new v2d(0.01f, 0.0f);
					}

					t = m_vec * tscale;

					hit = Check_Wall_Coll( ref t );
					if( Remove_Or_Move( hit, t ) )
						return;
					break;

				case Z_Homing:
					f = m_timer.Elapsed_Seconds();
					if( f > m_ltime )
					{
						m_ltime = f + 0.016f;

						m_frame++;

						if( m_frame >= m_gfx.Get_Num_Cells() )
						{
							m_frame = 0;
						}
					}

					if( m_target != null )
					{
						m_vec *= m_damp;

						t    = m_pos - m_target.m_pos;
						rng  = t.Magnitude();
						t   /= rng;
						t   *= m_spd;

						m_vec -= t;

						// Range based sound
						vol = 0.0f;

						if( rng < 0.25f )
						{
							vol = 1.0f;
						}
						else
						{
							if( rng > 1.25f)
							{
								vol = 0.0f;
							}
							else
							{
								rng -= 0.25f;
								rng  = 1.0f - rng;

								vol = rng;
							}
						}

						app.m_nme.m_homing_mine_val += vol;
					}

					t = m_vec * tscale;

					hit = Check_Wall_Coll( ref t );
					if( Remove_Or_Move( hit, t ) )
						return;
					break;
			}

			m_osp = app.Rel( m_pos );

			m_osp *= (1.0f + app.m_level.m_bottom_offset);

			m_osp.y /= app.m_window.Get_Aspect();
			m_osp += new v2d(0.5f,0.5f);
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			App   app = App.app;
			int   f;
			v2d   sz;
			uint  cmode;
			float t, rot;

			if( m_gfx == null )
			{
				return;
			}

			if( (m_osp.x < -0.25f) || (m_osp.x > 1.25f) )
			{
				if( (m_osp.y < -0.25f) || (m_osp.y > 1.25f) )
				{
					return;
				}
			}

			// Standard graphic
			f     = m_gfx.Add_Frame();
			sz    = m_size;
			cmode = S_Centre;
			rot   = -m_rot;

			switch( m_type )
			{
				// Vary size of standard nme shots so they sparkle a little
				case Z_Enemy:
					sz.x *= frand( 0.9f, 1.1f );
					break;

				// Stretch out effect using 16 frames
				case Z_Beam:
					rot = 0.0f;
					t   = m_timer.Elapsed_Seconds();

					if( t < 0.25f )
						m_frame = (int)(uint)(60.0f * t);
					else
						m_frame = 15;
					break;
			}

			sz.y = sz.y;

			// Normal shot
			m_gfx.Set_Frame( f, m_frame, m_osp, sz, rot, m_clr, cmode );

			m_drawn   = true;		// refactor Phase 5: kept for the look
			m_drawn_w = sz.x;

			// Glow Effect
			Sprite s;
			float  r,d,xm;
			RGBA   clr;

			if( (m_type == Z_Rocket) || (m_type == Z_Missile) )
			{
				s = app.m_gfx[ GFX_Glow ];
				f = s.Add_Frame();
				r = m_size.x * frand(0.05f, 0.5f);
				m_drawn_g1 = r;

				s.Set_Frame( f, 0, m_osp, new v2d(r*2.0f,r), -m_rot, new RGBA(1,0.5f,0,1), S_Right|S_Centre );

				f = s.Add_Frame();
				r = m_size.x * frand(0.5f, 1.0f);
				m_drawn_g2 = r;

				s.Set_Frame( f, 0, m_osp, new v2d(r*2.0f,r), -m_rot, new RGBA(1,0.5f,0,1), S_Right|S_Centre );
			}
			else
			{
				xm = 1.0f;

				switch( m_type )
				{
					case Z_Enemy:
						d   = m_size.x * 20.0f;
						clr = new RGBA(1,0.2f,0.1f,0.5f);
						break;

					case Z_Blaster:
						clr = new RGBA(1,0,0,0.25f);
						d = 0.8f;
						break;

					case Z_Plasma:
						xm = 1.5f;
						clr = new RGBA(0,1,0,0.25f);
						d = 0.8f;
						break;

					case Z_Laser:
						xm = 2.0f;
						clr = new RGBA(0,0.5f,1,0.35f);
						d = 1.0f;
						break;

					case Z_Beam:
						xm = 0.5f + (m_frame * 0.225f);
						clr = new RGBA(0,0.5f,1,0.35f);
						d = 1.0f;
						break;

					default:
						d   = m_size.x * 80.0f;
						clr = new RGBA(1,0.2f,0.1f,0.75f);
						break;
				}

				if( d >= 0.2f )
				{
					s  = app.m_gfx[ GFX_Glow ];
					f  = s.Add_Frame();
					t  = d * 0.2f;
					r  = frand( 0.5f, 1.0f) * t;
					sz = new v2d( r*xm, r );
					m_drawn_g1 = r;

					s.Set_Frame( f, 0, m_osp, sz, -m_rot, clr, cmode );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5 step 2: the frames Render adds, at the screen position Update worked out (m_osp) and the
		// depth of game scale 1 (Update places a shot with 1 + m_bottom_offset), on the screen or not. The sizes
		// Render picks with frand are the ones it last drew (m_drawn_*); a shot Render has not drawn yet (made off
		// the screen) shows its own width and the middle of each glow's range. The beam's stretch frame is the one
		// Render keeps in m_frame. The batches they join: the shot's own (App.Render_Game, Batch_Flags) and
		// GFX_Glow, drawn S_Addition|S_Filter|S_Clear
		public void Update_Look( bool shown )
		{
			App app = App.app;

			if( (m_gfx == null) || !shown )
			{
				Release_Look();
				return;
			}

			if( m_look == null )
				m_look = Effect_Looks.Take( "Shot" );

			const uint GLOW = S_Addition|S_Filter|S_Clear;

			Sprite s   = app.m_gfx[ GFX_Glow ];
			v2d    sz  = m_size;
			float  rot = (m_type == Z_Beam) ? 0.0f : -m_rot;
			float  r, d, xm;
			RGBA   clr;

			sz.x = m_drawn ? m_drawn_w : m_size.x;

			m_look.Begin_Effect( 1.0f, m_osp );

			// Normal shot
			m_look.Frame( m_gfx, m_frame, m_osp, sz, rot, m_clr, S_Centre, Batch_Flags() );

			// Glow Effect, as Render
			if( (m_type == Z_Rocket) || (m_type == Z_Missile) )
			{
				r = m_drawn ? m_drawn_g1 : (m_size.x * 0.275f);
				m_look.Frame( s, 0, m_osp, new v2d(r*2.0f,r), -m_rot, new RGBA(1,0.5f,0,1), S_Right|S_Centre, GLOW );

				r = m_drawn ? m_drawn_g2 : (m_size.x * 0.75f);
				m_look.Frame( s, 0, m_osp, new v2d(r*2.0f,r), -m_rot, new RGBA(1,0.5f,0,1), S_Right|S_Centre, GLOW );
			}
			else
			{
				xm = 1.0f;

				switch( m_type )
				{
					case Z_Enemy:
						d   = m_size.x * 20.0f;
						clr = new RGBA(1,0.2f,0.1f,0.5f);
						break;

					case Z_Blaster:
						clr = new RGBA(1,0,0,0.25f);
						d = 0.8f;
						break;

					case Z_Plasma:
						xm = 1.5f;
						clr = new RGBA(0,1,0,0.25f);
						d = 0.8f;
						break;

					case Z_Laser:
						xm = 2.0f;
						clr = new RGBA(0,0.5f,1,0.35f);
						d = 1.0f;
						break;

					case Z_Beam:
						xm = 0.5f + (m_frame * 0.225f);
						clr = new RGBA(0,0.5f,1,0.35f);
						d = 1.0f;
						break;

					default:
						d   = m_size.x * 80.0f;
						clr = new RGBA(1,0.2f,0.1f,0.75f);
						break;
				}

				if( d >= 0.2f )
				{
					r = m_drawn ? m_drawn_g1 : (0.75f * d * 0.2f);
					m_look.Frame( s, 0, m_osp, new v2d( r*xm, r ), -m_rot, clr, S_Centre, GLOW );
				}
			}

			// Enhancement (James, 2026-12-23): the player's overloaded shots burn hot, a copy of the shot and a wider
			// glow added over them
			if( m_hot && (m_mode == Z_Player) && ((m_type == Z_Blaster) || (m_type == Z_Plasma) || (m_type == Z_Laser) || (m_type == Z_Beam)) )
			{
				m_look.Frame( m_gfx, m_frame, m_osp, sz, rot, new RGBA(0.55f,0.9f,1,1.0f), S_Centre, Batch_Flags(), true );
				m_look.Frame( s, 0, m_osp, new v2d( sz.x * 2.1f, sz.x * 1.2f ), -m_rot, new RGBA(0.3f,0.75f,1,0.7f), S_Centre, GLOW );
				m_look.Frame( s, 0, m_osp, new v2d( sz.x * 0.9f, sz.x * 0.45f ), -m_rot, new RGBA(0.85f,0.95f,1,0.6f), S_Centre, GLOW );
			}

			m_look.End();
		}

		// The flags App.Render_Game draws this shot's sprite batch with
		uint Batch_Flags()
		{
			App app = App.app;

			if( (m_gfx == app.m_gfx[ GFX_Player_Beam ]) || (m_gfx == app.m_gfx[ GFX_NME_Shot ]) )
				return( S_Addition|S_Filter|S_Clear );

			return( S_Alpha|S_Filter|S_Clear );
		}

		void Release_Look()
		{
			if( m_look != null )
				Effect_Looks.Give_Back( m_look );

			m_look  = null;
			m_drawn = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Hit( v2d pos, float radius )
		{
			v2d   dif = pos - m_pos;
			float rng = dif.Magnitude2();

			if( rng < (radius * radius) )
			{
				return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// ORIGINAL BUG: compares m_type (ZType) against Z_Player (a ZMode, value 0 which is also Z_Blaster)
		public bool Can_Hit( OType type )
		{
			if( type == O_Player )
			{
				if( (int)m_type != (int)Z_Player )
				{
					return( true );
				}
			}
			else
			{
				if( (int)m_type == (int)Z_Player )
				{
					return( true );
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Find_Target()
		{
			App app = App.app;

			if( m_mode == Z_NME )
			{
				m_target = app.m_player;
			}
			else
			{
				Object obj, best;
				NME    nme;
				float  tmp, rng, dif;
				v2d    mv, tv;

				obj  = app.m_objects.m_first;
				best = null;
				dif  = float.MaxValue;
				mv   = m_vec + m_in;

				mv.Normalise();

				while( obj != null )
				{
					switch( obj.m_type )
					{
						case O_NME_Launcher:
						case O_NME_Turret:
						case O_NME_Silo:
						case O_NME_Path_Walker:
						case O_NME_Structure:
						case O_NME_Mine:
							nme = (NME)obj;

							if( nme.m_health > 0.0f )
							{
								tv  = obj.m_pos - m_pos;
								rng = tv.Magnitude();

								if( app.m_player.m_facing_left )
								{
									if( tv.x > 0.0f )
										break;
								}
								else
								{
									if( tv.x < 0.0f )
										break;
								}

								if( rng < dif )
								{
									tv.Normalise();
									tmp = mv.DotProduct( tv );

									if( tmp > 0.0f )
									{
										rng *= ((1.0f - tmp) * 25.0f) + 1.0f;

										dif  = rng;
										best = obj;
									}
								}
							}

							break;
					}

					obj = obj.m_next;
				}

				if( best != null )
				{
					m_target = best;
				}
			}
		}
	}

	// ==============================================================================================================
	// ==============================================================================================================
	public class Weapons
	{
		public Zap[] m_zap = new Zap[ Zap.MAX_Zap ];

		public Weapons()
		{
			for( int i=0; i<Zap.MAX_Zap; i++ )
				m_zap[ i ] = new Zap();

			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			for( int i=0; i<Zap.MAX_Zap; i++ )
			{
				if( m_zap[ i ].m_gfx != null )
				{
					m_zap[ i ].m_gfx.Clear_Frames();

					m_zap[ i ].m_gfx = null;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Zap Get()
		{
			for( int i=0; i<Zap.MAX_Zap; i++ )
			{
				if( m_zap[ i ].m_gfx == null )
				{
					m_zap[ i ].m_hot = App.app.m_controls.m_overload > 0;

					return( m_zap[ i ] );
				}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			int i;
			Zap z;

			for( i=0; i<Zap.MAX_Zap; i++ )
			{
				z = m_zap[ i ];

				if( z.m_gfx != null )
				{
					z.Update( tscale );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			int i;
			Zap z;

			for( i=0; i<Zap.MAX_Zap; i++ )
			{
				z = m_zap[ i ];

				if( z.m_gfx != null )
				{
					z.Render();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5 step 2: every shot's look in the game world (Effect_Looks.Update)
		public void Update_Look( bool shown )
		{
			for( int i=0; i<Zap.MAX_Zap; i++ )
			{
				m_zap[ i ].Update_Look( shown );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Checker()
		{
			App   app = App.app;
			uint  i, j, k;
			Zap   z;
			v2d   d;
			float r, c;
			NME   n;

			// Check every zap
			for( i=0; i<Zap.MAX_Zap; i++ )
			{
				z = m_zap[ i ];

				// Active???
				if( z.m_gfx != null )
				{
					// NME zap  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -
					if( z.m_mode == Z_NME )
					{
						// Player check
						d = app.m_player.m_pos - z.m_pos;

						if( Math.Abs( d.x ) < 0.1f )
						{
							if( Math.Abs( d.y ) < 0.1f )
							{
								r = d.Magnitude2();

								if( z.m_type == Z_Homing )
									c = app.m_player.m_size.x * 0.75f;
								else
									c = (app.m_player.m_size.x + z.m_size.x) * 0.25f;

								if( app.m_player.m_flipping )
									c *= 0.2f;

								if( r < (c * c) )
									app.m_player.Damage( z );
							}
						}

						// Check other NMEs like asteroids
						for( j=0; j<MAX_NME; j++ )
						{
							if( z.m_gfx != null )
							{
								n = app.m_spawner.m_nme[ j ];

								// Active???
								if( (n != null) && (!n.m_clipped) && (n.m_col_rad > 0.0f) && (n.m_health > 0.0f) )
								{
									switch( n.m_type )
									{
										case O_NME_Mine:
										case O_NME_Asteroid:
											d = n.m_pos - z.m_pos;

											if( Math.Abs( d.x ) < 0.1f )
											{
												if( Math.Abs( d.y ) < 0.1f )
												{
													r = d.Magnitude2();

													if( r < (n.m_col_rad * n.m_col_rad) )
														n.Damage( z );
												}
											}
											break;
									}
								}
							}
						}
					}
					// Players shot  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -  -
					else
					{
						v2d[] cp = new v2d[ 4 ];
						v2d   tv;
						uint  cc;
						float spd = z.m_vec.Magnitude();

						// Check points
						cp[0] = z.m_pos;

						if( spd > 0.01f )
						{
							cc = (uint)( spd / 0.01f );

							if( cc > 4 )
								cc = 4;

							tv = z.m_vec / (float)cc;

							for( j=1; j<cc; j++)
								cp[j] = z.m_pos + (tv * (float)j);
						}
						else
						{
							cc = 1;
						}

						// Check all NME
						for( j=0; j<MAX_NME; j++ )
						{
							if( z.m_gfx != null )
							{
								n = app.m_spawner.m_nme[ j ];

								// Active???
								if( (n != null) && (!n.m_clipped) )
								{
									switch( n.m_type )
									{
										case O_NME_Launcher:
										case O_NME_Turret:
										case O_NME_Path_Walker:
										case O_NME_Laser_Wall:
										case O_NME_Mine:
										case O_NME_Greeble:
										case O_NME_Asteroid:
										case O_NME_Structure:
										case O_NME_Rocket:
											if( (n.m_col_rad > 0.0f) && (n.m_health > 0.0f) )
											{
												for( k=0; k<cc; k++ )
												{
													d = n.m_pos - cp[k];

													if( Math.Abs( d.x ) < 0.1f )
													{
														if( Math.Abs( d.y ) < 0.1f )
														{
															r = d.Magnitude();

															if( r < n.m_col_rad )
															{
																n.Damage( z );

																switch( z.m_type )
																{
																	case Z_Rocket:
																	case Z_Missile:
																		app.Play_Explosion( 0.5f );
																		break;
																}

																// Drop out of the loop
																j = (uint)MAX_NME;
																break;
															}
														}
													}
												}
											}
											break;
									}
								}
							}
						}
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Pause()
		{
			for( uint i=0; i<Zap.MAX_Zap; i++ )
			{
				if( m_zap[ i ].m_gfx != null )
				{
					m_zap[ i ].m_timer.Pause();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resume()
		{
			for( uint i=0; i<Zap.MAX_Zap; i++ )
			{
				if( m_zap[ i ].m_gfx != null )
				{
					m_zap[ i ].m_timer.Resume();
				}
			}
		}
	}
}
