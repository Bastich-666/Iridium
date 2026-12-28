// --------------------------------------------------------------------------------------------------------------
// Port of NME Engine.h / NME Engine.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Blue NME engine control
//
// Refactor Phase 4c: the component on the Engine prefab (Assets/Prefabs/Enemies/Engine.prefab, made by
// Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on a pooled instance of the prefab; App drives it.
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Engine : NME
	{
		public float         m_efficiency;
		public Smoke_Emitter m_emitter;

		public override void On_Make()
		{
			base.On_Make();

			m_picture = GetComponent<Object_Picture>();
			m_picture.Clear( this );

			m_type       = O_NME_Engine;
			m_max_health =
			m_health     = 1.0f;
			m_size.x     = 1.0f / (float)(App.app.m_level.m_tos_h >> 1);
			m_size.y     = -1.0f;
			m_col_rad    = m_size.x * 0.75f;
			m_efficiency = 1.0f;
			m_emitter    = null;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init( Object parent, v2d pos, float rot, v2d size, uint id, float scale, uint drop_credits )
		{
			m_parent       = parent;
			m_gfx          = App.app.m_gfx[ (m_parent != null) ? GFX_NME_Engine2 : GFX_NME_Engine ];
			m_ipos         =
			m_pos          = pos;
			m_irot         =
			m_rot          = rot;
			m_isize        =
			m_size         = size;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab
		public bool Setup( v2d p, v2d sz, Spawn_Engine s )
		{
			v2d coff;

			// Apply end centring only
			coff = new v2d(0.0f, sz.y * 0.5f);
			coff.Rotate( -s.m_rot );
			p += coff;

			Init( null, p, s.m_rot + D180, sz, s.m_id, s.m_scale, s.m_drop_credits );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Tick( float tscale )
		{
			App app = App.app;

			// Editor pause
			if( app.m_disable )
			{
				NME_OSP( tscale );
				return;
			}

			// Clipped by any parent?
			if( Clipped() )
			{
				m_clipped = true;
				return;
			}

			// Player position, position offset and box size
			float vol, rng, mxv;
			v2d   p = app.m_player.m_pos,
			      v = p - m_pos;

			// Range based engine sound
			if( m_efficiency > 0.0f )
			{
				rng = v.Magnitude();
				vol = 0.0f;

				if( rng < 0.25f )
				{
					vol = 1.0f;
				}
				else
				{
					if( rng > 1.0f)
					{
						vol = 0.0f;
					}
					else
					{
						rng -= 0.25f;
						rng /= 0.75f;
						rng  = 1.0f - rng;

						vol = rng;
					}
				}

				mxv = Math.Abs(m_size.x * m_size.y);
				mxv *= 3.0f;
				vol *= mxv;
				app.m_nme.m_engine_val += vol;
			}

			NME_OSP( tscale );

			// Off screen
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

			if( m_clipped )
				return;

			// Explosion FX
			if( (m_efficiency > 0.0f) && (m_efficiency < 1.0f) )
			{
				if( m_timer.Expired() )
				{
					float c = 1.0f - m_efficiency;

					if( frand() < c )
					{
						v2d ev = new v2d(-m_vec.x, m_vec.y) * 0.5f;
						v2d o  = (m_vec * 16.0f) * m_scale;
						app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos-o, ev, 4, new v2d(0.9f, 1.1f), 0.0f, 0.01f, new v2d(0.00025f, 0.00125f), m_size*0.25f, m_scale );

						m_timer.Set_Seconds( 0.5f + (frand() * (c * 10.0f)) );
					}
				}
			}

			// Push player
			// Inverse rotate player dif vector by engine angle
			v2d d, sz, h;

			// Get true size incase y is set to -1 / automatic
			sz = m_size;
			if( sz.y <= 0.0f )
			{
				Sprite_Cell sc = m_gfx.Get_Cell(0);
				sz.y = sz.x / sc.paspect;
			}

			// Rotate player offset to match the axis aligned box of the engine
			v.Rotate( m_rot );

			// Offset player rather than box
			h    = new v2d( sz.x * 0.75f, sz.y * 0.5f);
			v.x += h.x;

			// In the box??? ( X = 0 > 1, Y = -0.5 > 0.5)
			if( Point_In_Box( v.x, v.y, 0.0f, -h.y, h.x, sz.y ) )
			{
				d.x = v.x;
				d.y = Math.Abs( v.y );

				// Convert into perctage of box position
				d.x /= h.x;
				d.y /= h.y;
				d.y = 1.0f - d.y;

				// Vector to apply
				v.x = sz.x * 0.001f * m_efficiency;
				v.y = 0.0f;

				// Scale acording to centre
				if( d.y < 0.8f )
				{
					d.y /= 0.8f;

					v.x *= d.y;
				}

				// Roate to match engine
				v.Rotate( -m_rot );

				// Apply
				v   *= app.m_window.Get_Time_Scale();

				app.m_player.m_vec -= v;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Settle()
		{
			// Clipped
			if( m_clipped )
				return;

			// Clipped by any parent?
			if( Clipped() )
			{
				m_clipped = true;
				return;
			}

			// Off screen
			if( (m_gfx != null) && (m_efficiency > 0.0f) )
				m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		protected override void Show( Draw_Order.View view )
		{
			// Clipped
			if( m_clipped )
				return;

			if( (m_gfx != null) && (m_efficiency > 0.0f) )
			{
				// The flames
				float v, s;
				v2d   p, o;

				p = m_osp;
				s = look_frand( 0.9f, 1.1f ) * m_efficiency;

				v = (m_size.x - (s * m_size.x)) * 0.5f;
				o = new v2d( v, 0.0f );
				o.Rotate( -m_rot );

				m_picture.Keep( m_gfx, 0, p, new v2d(s*m_size.x, m_size.y), m_rot, m_colour, Anchor.Right,
				                Blend.Add_Clamp );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			App       app = App.app;
			GFX_Types ex  = GFX_Explosion;
			GFX_Types gl  = GFX_Glow;

			m_health = 0.0f;

			app.Add_Explosion( ex, gl, m_pos, new v2d(0,0), 6, new v2d(0.9f, 1.1f), m_size.x*1.2f, 0.01f, new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), m_scale, debris: m_size.x >= Effect_Debris.MIN_OBJECT );

			app.Play_Explosion( 1.0f );

			Drop_Credits();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Efficiency( float efficiency )
		{
			m_efficiency = efficiency;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Engine\" \"" + m_name + "\"" );
		}
	}
}
