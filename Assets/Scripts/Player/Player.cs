// --------------------------------------------------------------------------------------------------------------
// Port of Player.h / Player.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Player controller
//
// Refactor Phase 4c: Player is the component on the Player prefab (Assets/Prefabs/Player.prefab, made by
// Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on an instance of the prefab; App drives it.
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.IMode;
using static Iridium.GMode;
using static Iridium.GFX_Types;
using static Iridium.ZType;
using static Iridium.ZMode;
using static Iridium.UTypes;
using static Iridium.SFX_Types;
using static Iridium.VFX_Types;
using static Iridium.ORType;

namespace Iridium
{
	// ==============================================================================================================
	public class Orbs
	{
		public const int MAX_Orb = 6;

		public float  m_rad;
		public v2d[]  m_pos    = new v2d[ MAX_Orb ];
		public v2d[]  m_target = new v2d[ MAX_Orb ];
		public Timer  m_anim   = new Timer();
		public float  m_anim_rate;
		public uint   m_frame;

		public Orbs()
		{
			m_rad  = 0.05f;

			for( uint i=0; i<MAX_Orb; i++ )
			{
				m_pos   [ i ] =
				m_target[ i ] = new v2d(0,0);
			}

			m_anim.Reset();
			m_anim_rate = 1.0f / 30.0f;
			m_frame = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( uint lvl )
		{
			App app = App.app;

			if( lvl == 0 )
				return;

			if( m_anim.Elapsed_Seconds() > m_anim_rate )
			{
				Sprite g = app.m_gfx[ GFX_Player_Orb ];

				if( m_frame >= g.Get_Num_Cells() )
					m_frame = 0;
				else
					m_frame++;
			}

			Get_Targets( lvl );

			uint  i;
			float r, d;
			v2d   v;

			// Move towards target
			r = 0.001f;
			for( i=0; i<lvl; i++ )
			{
				v = m_pos[i] - m_target[i];
				d = v.Magnitude();

				if( d < r )
				{
					m_pos[i] = m_target[i];
				}
				else
				{
					if( d < 0.05f )
					{
						d = 0.25f;
					}
					else
					{
						d -= 0.05f;
						d *= 2.0f;
						d += 0.25f;

						if( d > 1.0f )
							d = 1.0f;
					}

					v *= d;

					m_pos[i] -= v;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render( uint lvl )
		{
			App app = App.app;

			if( lvl > 0 )
			{
				uint   i, nc, c;
				Sprite g;
				v2d    sz, p;
				float  a;

				// Fail in with players arrival
				Player player;
				RGBA   clr;

				player = app.m_player;

				if( player.m_invulnerable )
					clr = new RGBA( 1.0f, 1.0f, 1.0f, player.m_invulnerable_t.Percent_Elapsed() );
				else
					clr = RGBA.WHITE;

				g  = app.m_gfx[ GFX_Player_Orb ];
				nc = (uint)g.Get_Num_Cells();
				sz = new v2d(0.025f, -1.0f);
				a  = app.m_window.Get_Aspect();

				for( i=0; i<lvl; i++ )
				{
					p    = app.Rel( m_pos[ i ] );
					p   *= (1.0f + app.m_level.m_bottom_offset);
					p.y /= a;

					p += new v2d(0.5f,0.5f);

					c = m_frame + (i * 4);
					if( c >= nc )
						c -= nc;

					player.m_picture.Show( g, (int)c, p, sz, 0.0f, clr, S_Centre, S_Alpha|S_Addition|S_Filter|S_Clear, player.m_scale );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set( v2d pos )
		{
			for( uint i=0; i<MAX_Orb; i++ )
			{
				m_pos   [ i ] = pos;
				m_target[ i ] = pos;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Get_Targets( uint lvl )
		{
			int   tidx, tsz, i, o;
			v2d[] trail;

			tidx  = (int)App.app.m_player.m_trail_ins;
			tsz   = (int)App.app.m_player.m_trail_sz;
			trail = App.app.m_player.m_trail;

			for( i=0; i<lvl; i++ )
			{
				o = tidx - ((i+1) * 8);

				while( o < 0 )
					o += tsz;

				while( o >= tsz )
					o -= tsz;

				m_target[ i ] = trail[ o ];
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Fire( ZType weapon, float damage, float duration, float speed, float vec, v2d size )
		{
			App     app = App.app;
			uint    i;
			Zap     z;

			UOption op = app.m_player.m_upgrades.Get_Option( UT_Orb );

			if( op != null )
			{
				for( i=0; i<op.m_lvl; i++ )
				{
					z = app.m_weapons.Get();

					if( z != null )
					{
						z.m_mode     = Z_Player;
						z.m_type     = weapon;
						z.m_gfx      = app.m_gfx[ (int)GFX_Player_Blaster+(int)weapon ];
						z.m_damage   = damage * 0.7f;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 0;
						z.m_duration = duration;
						z.m_timer.Set_Seconds( z.m_duration );

						z.m_pos   = m_pos[i];
						z.m_size  = size * 0.75f;
						z.m_rot   = (speed < 0.0f ) ? D180 : 0.0f;
						z.m_vec   = new v2d(vec + speed, 0.0f );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Force_Location()
		{
			Player plr = App.app.m_player;

			plr.Clear_Trail();

			for( uint i=0; i<MAX_Orb; i++ )
			{
				m_pos[ i ] = m_target[ i ] = plr.m_pos;
			}
		}
	}

	// ==============================================================================================================
	public enum ORType
	{
		ORT_Beam,
		ORT_Rocket,
		ORT_Missile,
		ORT_None
	}

	// ==============================================================================================================
	public class OutRig
	{
		public ORType m_type;
		public uint   m_level;
		public v2d    m_pos, m_target, m_offset, m_vec;
		public Timer  m_timer = new Timer();
		public float  m_fire_rate;
		public Timer  m_anim  = new Timer();
		public float  m_anim_rate;
		public uint   m_frame;

		public OutRig()
		{
			m_type      = ORT_None;
			m_level     = 0;
			m_pos       =
			m_target    =
			m_offset    =
			m_vec       = new v2d(0,0);
			m_fire_rate = 0.4f;
			m_frame     = 0;
			m_anim_rate = 1.0f / 30.0f;

			m_timer.Reset();
			m_anim.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Target()
		{
			App   app = App.app;
			float scale;

			m_target    = app.m_player.m_pos;
			m_target.y += m_offset.y;

			if( app.m_player.m_vec.x > 0 )
			{
				scale   = app.m_player.m_vec.x / app.m_player.m_limit.x;
				m_target.x -= (scale * m_offset.x);
			}
			else
			{
				scale = -app.m_player.m_vec.x / app.m_player.m_limit.x;
				m_target.x += (scale * m_offset.x);
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set( ORType type, float rate )
		{
			m_type      = type;
			m_fire_rate = rate;

			Target();

			m_vec = new v2d(0,0);
			m_pos = m_target;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			if( m_type != ORT_None )
			{
				Target();

				v2d vec = (m_target - m_pos) * 0.1f;

				m_vec *= 0.75f;
				m_vec += (vec * tscale);

				m_pos += m_vec;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			App    app = App.app;
			Sprite g;
			int    nc, c;
			v2d    sz, p;
			float  a, t;

			// Fail in with players arrival
			Player player;
			RGBA   clr;

			player = app.m_player;

			if( player.m_invulnerable )
				clr = new RGBA( 1.0f, 1.0f, 1.0f, player.m_invulnerable_t.Percent_Elapsed() );
			else
				clr = RGBA.WHITE;

			g  = app.m_gfx[ GFX_Player_OutRig ];
			a  = app.m_window.Get_Aspect();

			if( m_type == ORT_Beam )
				sz = new v2d(0.035f, -1.0f);
			else
				sz = new v2d(0.025f, -1.0f);

			p    = app.Rel( m_pos );
			p   *= (1.0f + app.m_level.m_bottom_offset);
			p.y /= a;

			p += new v2d(0.5f,0.5f);

			nc = 16;

			if( app.m_player.m_flipping )
			{
				if( app.m_player.m_facing_left )
				{
					t = app.m_player.m_flip.Percent_Elapsed();
				}
				else
				{
					t = app.m_player.m_flip.Percent_Remaining();
				}
				c = nc + (int)(uint)(15.0f * t);

				player.m_picture.Show( g, c, p, sz, 0.0f, clr, S_Centre, S_Alpha|S_Filter|S_Clear, player.m_scale );
			}
			else
			{
				c  = (int)m_frame;
				if( app.m_player.m_facing_left )
				{
					c += nc;
					c += nc;
				}

				player.m_picture.Show( g, c, p, sz, 0.0f, clr, S_Centre, S_Alpha|S_Filter|S_Clear, player.m_scale );

				if( m_anim.Elapsed_Seconds() > m_anim_rate )
				{
					if( m_frame < (nc - 1) )
					{
						m_frame++;
					}
					else
					{
						m_frame = 0;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Fire( uint level )
		{
			App    app = App.app;
			Zap    z;
			Player p;

			p = app.m_player;

			m_timer.Set_Seconds( m_fire_rate );

			float dam;
			v2d   sz = new v2d(0,0), spd, vec;	// sz uninitialised in the C++ (only x is set for rockets / missiles)

			switch( m_type )
			{
				case ORT_Beam:
					z = app.m_weapons.Get();

					if( z != null )
					{
						app.Play( SFX_Player_Shot_3_Cannon, 0.8f );

						dam  = (float)level * 0.6f + 1.0f;
						sz   = new v2d( 0.3f, (float)level * 0.04f + 0.06f );
						spd = new v2d(0.035f, 0.0f);

						z.m_mode     = Z_Player;
						z.m_type     = Z_Beam;
						z.m_gfx      = app.m_gfx[ GFX_Player_Beam ];
						z.m_damage   = dam;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 0;
						z.m_duration = 0.75f;
						z.m_pos      = m_pos;
						z.m_size     = sz;
						z.m_rot      = p.m_facing_left ? D180 : 0.0f;
						z.m_vec      = p.m_facing_left ? -spd : spd;
						z.m_timer.Set_Seconds( z.m_duration );
					}
					break;

				case ORT_Rocket:
					z = app.m_weapons.Get();

					if( z != null )
					{
						app.Play( SFX_Player_Rockets, 0.8f, 0 );
						dam  = (float)level * 0.1f + 0.1f;
						sz.x = (float)level * 0.0025f + 0.0125f;
						spd  = new v2d(0.003f, 0.0f);

						vec = p.m_vec * 0.9f;
						vec.y += frand( -0.001f, 0.001f );

						z.m_mode     = Z_Player;
						z.m_type     = Z_Rocket;
						z.m_gfx      = app.m_gfx[ GFX_Player_Rocket ];
						z.m_damage   = dam;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 0;
						z.m_duration = 2.5f;
						z.m_pos      = m_pos;
						z.m_size     = sz;
						z.m_rot      = p.m_facing_left ? D180 : 0.0f;
						z.m_in       = vec;
						z.m_vec      = p.m_facing_left ? -spd : spd;
						z.m_timer.Set_Seconds( z.m_duration );
					}
					break;

				case ORT_Missile:
					z = app.m_weapons.Get();

					if( z != null )
					{
						app.Play( SFX_Player_Missiles, 0.8f, 0 );
						dam  = (float)level * 0.15f + 0.15f;
						sz.x = (float)level * 0.0025f + 0.0125f;
						spd  = new v2d(0.003f, 0.0f);

						z.m_mode     = Z_Player;
						z.m_type     = Z_Missile;
						z.m_pos      = m_pos;
						z.m_gfx      = app.m_gfx[ GFX_Player_Rocket ];
						z.m_target   = null;
						z.m_damage   = dam;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 1;
						z.m_duration = 5.0f;
						z.m_size     = sz;
						z.m_rot      = p.m_facing_left ? D180 : 0.0f;
						z.m_in       = m_vec;
						z.m_vec      = m_vec;
						z.m_ltime    = 0.0f;
						z.m_timer.Set_Seconds( z.m_duration );
					}
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Force_Location()
		{
			Target();

			m_pos = m_target;
		}
	}

	// ==============================================================================================================
	public class OutRiggers
	{
		public const int MAX_OutRig = 6;

		public OutRig[] m_unit = new OutRig[ MAX_OutRig ];

		public OutRiggers()
		{
			for( int i=0; i<MAX_OutRig; i++ )
				m_unit[ i ] = new OutRig();

			m_unit[0].m_type   = ORT_None;
			m_unit[0].m_offset = new v2d( 0.025f, -0.035f );

			m_unit[1].m_type   = ORT_None;
			m_unit[1].m_offset = new v2d( 0.025f, 0.035f );

			m_unit[2].m_type   = ORT_None;
			m_unit[2].m_offset = new v2d( 0.05f, -0.06f );

			m_unit[3].m_type   = ORT_None;
			m_unit[3].m_offset = new v2d( 0.05f, 0.06f );

			m_unit[4].m_type   = ORT_None;
			m_unit[4].m_offset = new v2d( 0.075f, -0.085f );

			m_unit[5].m_type   = ORT_None;
			m_unit[5].m_offset = new v2d( 0.075f, 0.085f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			uint   i;
			OutRig o;

			for( i=0; i<MAX_OutRig; i++ )
			{
				o = m_unit[ i ];

				if( o.m_type != ORT_None )
					m_unit[ i ].Update( tscale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			uint   i;
			OutRig o;

			for( i=0; i<MAX_OutRig; i++ )
			{
				o = m_unit[ i ];

				if( o.m_type != ORT_None )
					m_unit[ i ].Render();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Force_Location()
		{
			for( uint i=0; i<MAX_OutRig; i++ )
				m_unit[ i ].Force_Location();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Fire( bool main_weapon, uint level )
		{
			uint   i;
			OutRig o;

			for( i=0; i<MAX_OutRig; i++ )
			{
				o = m_unit[ i ];

				switch( o.m_type )
				{
					case ORT_Beam:
						if( main_weapon )
							m_unit[ i ].Fire( level );
						break;

					case ORT_Rocket:
					case ORT_Missile:
						if( !main_weapon )
							m_unit[ i ].Fire( level );
						break;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add( UOption op, ORType type )
		{
			uint   i;
			OutRig r;

			op.m_lvl++;

			for( i=0; i<MAX_OutRig; i++ )
			{
				r = m_unit[ i ];

				if( r.m_type == ORT_None )
				{
					r.Set( type, 0.2f );
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			for( uint i=0; i<MAX_OutRig; i++ )
				m_unit[ i ].m_type = ORT_None;
		}
	}

	// ==============================================================================================================
	// Refactor Phase 5 (update order): first: it moves the camera, and the enemies read where it is
	[UnityEngine.DefaultExecutionOrder( -50 )]
	public class Player : Object
	{
		const float Max_Turbo    = 0.01f;

		public const int   Trail_Length = 256;
		public const float Trail_Rate   = 1.0f/60.0f;

		protected uint     m_cash;
		protected bool     m_cash_collected;

		public bool        m_facing_left,
		                   m_flipping,
		                   m_focus,
		                   m_invulnerable;
		public v2d         m_vec, m_limit, m_spd, m_vpos;
		public int         m_level, m_lives;
		public float       m_health, m_shield, m_shield_max, m_turbo, m_2nd_value;
		public ZType       m_weapon;
		public uint        m_score, m_lscore;
		public Timer       m_level_timer = new Timer();
		public float[]     m_level_times = new float[ MAX_SPEED_TABLES ];
		public Timer       m_fire_delay  = new Timer();
		public Timer       m_flip        = new Timer(), m_fire      = new Timer(), m_fire_angled      = new Timer(), m_fire_rear      = new Timer(), m_rocket      = new Timer(), m_missile      = new Timer();
		public float       m_flip_rate,                 m_fire_rate,                m_fire_angled_rate,                m_fire_rear_rate,                m_rocket_rate,                m_missile_rate;
		public Timer       m_trail_sample = new Timer();
		public uint        m_trail_ins, m_trail_sz;
		public v2d[]       m_trail = new v2d[ Trail_Length ];
		public Orbs        m_orbs        = new Orbs();
		public OutRiggers  m_outriggers  = new OutRiggers();
		public uint        m_check_point;
		public Upgrades    m_upgrades    = new Upgrades();
		public float       m_multiplier;
		public Timer       m_chain          = new Timer(),
		                   m_pulse          = new Timer(),
		                   m_invulnerable_t = new Timer();

		public override void On_Make()
		{
			base.On_Make();

			m_type         = O_Player;
			m_focus        = true;

			m_picture = GetComponent<Object_Picture>();
			m_picture.Clear();

			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Weapon_Type( ref float damage, ref float speed, ref float duration, ref v2d size )
		{
			switch( m_weapon )
			{
				case Z_Blaster:
					damage   = 0.5f;
					speed    = 0.01f;
					size     = new v2d(0.03f,-1.0f);
					duration = 0.9f;
					break;

				case Z_Plasma:
					damage   = 1.0f;
					speed    = 0.016f;
					size     = new v2d(0.1f,-1.0f);
					duration = 0.65f;
					break;

				case Z_Laser:
					damage   = 1.5f;
					speed    = 0.024f;
					size     = new v2d(0.2f,-1.0f);
					duration = 0.4f;
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Standard forward fire
		public void Main_Gun( bool overload )
		{
			App   app = App.app;
			float damage = 0, speed = 0, duration = 0;	// uninitialised in the C++, set by Weapon_Type
			v2d   size = new v2d(0,0), zp, off;
			Zap   z;
			uint  sid = (uint)SFX_Player_Shot_1 + (uint)m_weapon;

			if( m_fire.Expired() )
			{
				Weapon_Type( ref damage, ref speed, ref duration, ref size );

				z   = app.m_weapons.Get();
				off = m_pos - app.m_pos;
				zp  = m_pos;

				if( z != null )
				{
					m_fire.Set_Seconds( overload ? 0.0f : m_fire_rate );

					z.m_mode     = Z_Player;
					z.m_type     = m_weapon;
					z.m_gfx      = app.m_gfx[ (int)GFX_Player_Blaster+(int)m_weapon ];
					z.m_damage   = damage * 0.5f;
					z.m_clr      = RGBA.WHITE;
					z.m_frame    = 0;
					z.m_duration = duration;
					z.m_timer.Set_Seconds( z.m_duration );

					// Applya bit of vertical scalling according to players ship tilt
					float pct = 1.0f - (Math.Abs(m_vec.y) / m_limit.y);

					pct *= 0.4f;
					pct += 0.6f;

					Rumble.Shot();

					zp.y -= 0.005f * pct;

					z.m_pos   = zp;
					z.m_size  = size;
					z.m_rot   = m_facing_left ? D180 : 0.0f;
					z.m_vec   = new v2d(m_vec.x + (m_facing_left ? -speed : speed), 0.0f );

					if( overload )
						app.Play( (SFX_Types)sid, 0.8f );
					else
						app.Play( (SFX_Types)sid, 0.8f, 0 );
				}

				z   = app.m_weapons.Get();
				off = m_pos - app.m_pos;
				zp  = m_pos;

				if( z != null )
				{
					m_fire.Set_Seconds( overload ? 0.0f : m_fire_rate );

					z.m_mode     = Z_Player;
					z.m_type     = m_weapon;
					z.m_gfx      = app.m_gfx[ (int)GFX_Player_Blaster+(int)m_weapon ];
					z.m_damage   = damage * 0.5f;
					z.m_clr      = RGBA.WHITE;
					z.m_frame    = 0;
					z.m_duration = duration;
					z.m_timer.Set_Seconds( z.m_duration );

					// Applya bit of vertical scalling according to players ship tilt
					float pct = 1.0f - (Math.Abs(m_vec.y) / m_limit.y);

					pct *= 0.4f;
					pct += 0.6f;

					zp.y += 0.005f * pct;

					z.m_pos   = zp;
					z.m_size  = size;
					z.m_rot   = m_facing_left ? D180 : 0.0f;
					z.m_vec   = new v2d(m_vec.x + (m_facing_left ? -speed : speed), 0.0f );

					app.Play( (SFX_Types)sid, 0.8f, 0 );
				}

				m_orbs.Fire( m_weapon, damage * 0.75f, duration, m_facing_left ? -speed : speed, m_vec.x, size * 0.75f );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Rear fire
		public void Rear_Gun( bool overload )
		{
			App     app = App.app;
			float   damage = 0, speed = 0, duration = 0;	// uninitialised in the C++, set by Weapon_Type
			v2d     size = new v2d(0,0);
			Zap     z;
			UOption o;
			uint    sid = (uint)SFX_Player_Shot_1 + (uint)m_weapon;

			o = m_upgrades.Get_Option( UT_Rear_Fire );

			if( (o != null) && (o.m_lvl > 0) )
			{
				if( m_fire_rear.Expired() )
				{
					Weapon_Type( ref damage, ref speed, ref duration, ref size );

					z = app.m_weapons.Get();

					if( z != null )
					{
						m_fire_rear.Set_Seconds( overload ? 0.0f : m_fire_rear_rate );

						z.m_mode     = Z_Player;
						z.m_type     = m_weapon;
						z.m_gfx      = app.m_gfx[ (int)GFX_Player_Blaster+(int)m_weapon ];
						z.m_damage   = damage * 0.5f;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 0;
						z.m_duration = duration * 1.25f;
						z.m_timer.Set_Seconds( z.m_duration );

						z.m_pos   = m_pos;
						z.m_size  = size;
						z.m_rot   = m_facing_left ? 0 : D180;
						z.m_vec   = new v2d(m_vec.x + (m_facing_left ? speed : -speed), 0.0f );

						app.Play( (SFX_Types)sid, 0.4f, 2 );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Diagonal
		public void Diagonal_Gun( bool overload )
		{
			App     app = App.app;
			float   damage = 0, speed = 0, duration = 0, ang;	// uninitialised in the C++, set by Weapon_Type
			v2d     size = new v2d(0,0);
			Zap     z;
			UOption o;
			uint    sid = (uint)SFX_Player_Shot_1 + (uint)m_weapon;

			o = m_upgrades.Get_Option( UT_Angled_Fire );

			if( (o != null) && (o.m_lvl > 0) )
			{
				if( m_fire_angled.Expired() )
				{
					Weapon_Type( ref damage, ref speed, ref duration, ref size );

					ang     = D16 + (D1 * ((float)(2-(int)m_weapon) * 10.0f));
					damage *= 0.5f;
					speed  *= 1.5f;
					z = app.m_weapons.Get();

					if( z != null )
					{
						m_fire_angled.Set_Seconds( overload ? 0.0f : m_fire_angled_rate );

						z.m_mode     = Z_Player;
						z.m_type     = m_weapon;
						z.m_gfx      = app.m_gfx[ (int)GFX_Player_Blaster+(int)m_weapon ];
						z.m_damage   = damage;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 0;
						z.m_duration = duration * 0.7f;
						z.m_timer.Set_Seconds( z.m_duration );

						z.m_pos   = m_pos;
						z.m_size  = size;
						if( m_facing_left )
						{
							z.m_rot = D180 + ang;
							z.m_vec = new v2d(-speed, 0.0f );
						}
						else
						{
							z.m_rot = ang;
							z.m_vec = new v2d(speed, 0.0f );
						}
						z.m_vec.Rotate( ang );
						z.m_vec += m_vec;

						app.Play( (SFX_Types)sid, 0.4f, 3 );
					}

					z = app.m_weapons.Get();

					if( z != null )
					{
						m_fire_angled.Set_Seconds( overload ? 0.0f : m_fire_angled_rate );

						z.m_mode     = Z_Player;
						z.m_type     = m_weapon;
						z.m_gfx      = app.m_gfx[ (int)GFX_Player_Blaster+(int)m_weapon ];
						z.m_damage   = damage;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 0;
						z.m_duration = duration * 0.7f;
						z.m_timer.Set_Seconds( z.m_duration );

						z.m_pos   = m_pos;
						z.m_size  = size;
						if( m_facing_left )
						{
							z.m_rot = D180 - ang;
							z.m_vec = new v2d(-speed, 0.0f );
						}
						else
						{
							z.m_rot = -ang;
							z.m_vec = new v2d(speed, 0.0f );
						}
						z.m_vec.Rotate( -ang );
						z.m_vec   += m_vec;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_2nd_Level()
		{
			float   val;
			UOption o;

			o = m_upgrades.Get_Option( UT_Rockets );

			if( (o != null) && (o.m_upgrade != null) )
				val = (float)o.m_ammo / (float)o.m_upgrade.m_max_ammo;
			else
				val = 0.0f;

			return( val );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_Overload_Level()
		{
			return( App.app.m_controls.m_overload_value );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Rockets
		public void Rockets()
		{
			App     app = App.app;
			Zap     z;
			Upgrade u;
			uint    l;
			UOption o, p;

			if( m_rocket.Expired() )
			{
				o = m_upgrades.Get_Option( UT_Rockets );

				if( (o != null) && (o.m_max > 0) && (o.m_ammo > 0))
				{
					p = m_upgrades.Get_Option( UT_Pod_Rockets );

					u = o.m_upgrade;
					l = o.m_max;

					// Store value for GUI use
					m_2nd_value = (float)o.m_ammo / (float)u.m_max_ammo;

					float dam, sprd;
					v2d   size, spd, s;
					uint  i;

					dam  = 1.0f + (l * 0.25f);
					spd  = new v2d(0.003f, 0.0f);
					size = new v2d(0.03f,-1.0f);
					sprd = 0.001f + (0.000125f * l);

					m_rocket.Set_Seconds( 0.075f );
					o.m_ammo--;

					for( i=0; i<2; i++ )
					{
						spd.y = sprd * (float)(i + 1);

						z = app.m_weapons.Get();
						if( z != null )
						{
							s.x = spd.x * frand( 0.8f, 1.2f );
							s.y = spd.y * frand( 0.2f, 1.0f );

							z.m_mode     = Z_Player;
							z.m_type     = Z_Rocket;
							z.m_gfx      = app.m_gfx[ GFX_Player_Rocket ];
							z.m_damage   = dam;
							z.m_clr      = RGBA.WHITE;
							z.m_frame    = 0;
							z.m_duration = 2.5f;
							z.m_size     = size;
							z.m_rot      = m_facing_left ? D180 : 0.0f;
							z.m_in       = m_vec * 0.9f;
							z.m_vec      = new v2d(m_facing_left ? -s.x : s.x, ((i & 1) != 0) ? s.y : -s.y );
							z.m_timer.Set_Seconds( z.m_duration );

							app.Play( SFX_Player_Rockets, 0.8f );
							Rumble.Launch();

							z.m_pos   = m_pos;
						}

						spd *= 0.975f;
					}

					if( p != null )
						m_outriggers.Fire( false, p.m_max-1 );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Object Target( bool left, bool up )
		{
			v2d p1, p2;

			p1.x = left ? -1.0f : 0.0f;
			p2.x = left ?  0.0f : 1.0f;

			p1.y = up ? -1.0f : 0.0f;
			p2.y = up ?  0.0f : 1.0f;

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Missiles()
		{
			App     app = App.app;
			Zap     z;
			Upgrade u;
			uint    l;
			UOption o, p;

			if( m_missile.Expired() )
			{
				o = m_upgrades.Get_Option( UT_Missiles );

				if( (o != null) && (o.m_max > 0) && (o.m_ammo > 0))
				{
					p = m_upgrades.Get_Option( UT_Pod_Missiles );

					u = o.m_upgrade;
					l = o.m_max;

					float dam, sprd;
					v2d   size, spd, s;

					dam  = 1.75f + (l * 0.5f);
					spd  = new v2d(0.003f, 0.0f);
					size = new v2d(0.03f,-1.0f);
					sprd = 0.001f + (0.00005f * l);

					m_missile.Set_Seconds( 0.075f );
					o.m_ammo--;

					z = app.m_weapons.Get();
					if( z != null )
					{
						s.x = spd.x * frand( 0.8f, 1.2f );
						s.y = spd.y * frand( 0.2f, 1.0f );

						z.m_mode     = Z_Player;
						z.m_type     = Z_Missile;
						z.m_pos      = m_pos;
						z.m_gfx      = app.m_gfx[ GFX_Player_Rocket ];
						z.m_target   = null;
						z.m_damage   = dam;
						z.m_clr      = RGBA.WHITE;
						z.m_frame    = 1;
						z.m_duration = 2.0f;
						z.m_size     = size;
						z.m_rot      = m_facing_left ? D180 : 0.0f;
						z.m_in       = new v2d(0,0);
						z.m_vec      = m_vec;
						z.m_ltime    = 0.0f;
						z.m_timer.Set_Seconds( z.m_duration );

						app.Play( SFX_Player_Missiles, 0.8f );
						Rumble.Launch();
					}

					if( p != null )
						m_outriggers.Fire( false, p.m_max-1 );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear_Trail()
		{
			m_trail_sample.Set_Seconds( Trail_Rate );

			m_trail_ins =
			m_trail_sz  = 1;

			for( uint i=0; i<Trail_Length; i++ )
			{
				m_trail[ i ] = m_pos;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Trail()
		{
			if( m_trail_sample.Expired() )
			{
				if( ++m_trail_ins == Trail_Length )
					m_trail_ins = 0;

				m_trail[ m_trail_ins ] = m_pos;

				if( m_trail_sz < Trail_Length )
					m_trail_sz++;

				m_trail_sample.Set_Seconds( Trail_Rate );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_OSP()
		{
			App app = App.app;

			// Make on screen position relative to view location
			m_osp  = m_pos - app.m_pos;
			m_osp *= (1.0f + app.m_level.m_bottom_offset);

			m_osp.y /= app.m_window.Get_Aspect();
			m_osp += new v2d(0.5f,0.5f);
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Tick( float tscale )
		{
			App         app = App.app;
			Key_States kb  = app.m_window.Get_Input().Get_Keyboard();

			// The DBG_Start / DBG_Log F3 timing logs from the original are debug only and are not ported

			// Monitor active time
			uint l = (uint)m_level >> 2;

			if( l >= MAX_SPEED_TABLES )
				return;

			// Player active
			if( (app.m_mode == C_Active) && (!app.m_pause) )
			{
				if( m_level_timer.Paused() )
					m_level_timer.Resume();
			}

			// Player inactive
			else
			{
				if( !m_level_timer.Paused() )
					m_level_timer.Pause();
			}

			// Alive???
			if( m_health <= 0.0f )
			{
				if( m_focus )
				{
					m_vpos *= 0.95f;
					app.Centre_Camera( m_pos + m_vpos );
				}
				return;
			}

			// Used to update the player/screen position for the level entrace anim
			if( tscale == 0.0f )
			{
				app.Centre_Camera( m_pos );
				Update_OSP();
				return;
			}

			// Check for level completion
			if( (app.m_mode == C_Active) && app.m_level.Exit_Level( m_pos ) )
			{
				Finish_Level();
				return;
			}

			// Update state cahnges
			m_cash_collected = false;

			// Cheat cash
			if( kb != null )
			{
				if( (app.m_cheats & Cheat_Credits) != 0 )
				{
					if( kb.m_key[DIK.DIK_F2].Pressed() )
					{
						app.m_player.Add_Credits( 1 );
					}
				}
			}

			// Update extras
			Update_Trail();
			Update_Chain();

			// Shield regeneration
			if( m_shield > 0.0f )
			{
				m_shield += (0.0002f * tscale);

				if( m_shield > m_shield_max )
				{
					m_shield = m_shield_max;
				}
			}

			// Flip
			if( m_flip.Expired() )
			{
				m_flipping = false;

				if( app.m_controls.m_flip > 0 )
				{
					m_flipping    = true;
					m_facing_left = !m_facing_left;

					m_flip.Set_Seconds( m_flip_rate );
				}
			}

			// Upgrades!!!!
			if( app.m_controls.m_buy == 1 )
			{
				m_upgrades.Collect();
			}

			float v, val;
			bool  back;

			// Horizontal movement
			v = app.m_controls.m_horizontal;

			if( v != 0.0f )
			{
				back     = m_facing_left ? (v > 0.0f ? true : false) : (v < 0.0f ? true : false);
				val      = v * (back ? (m_spd.x*0.5f): m_spd.x);
				val     *= tscale;
				float mx, mv;

				mx = m_limit.x + Math.Abs(m_turbo);
				mv = Math.Abs(m_vec.x + val);

				if( mv < mx )
					m_vec.x += val;
				else
					if( mv < Math.Abs(m_vec.x) )
						m_vec.x += val;
			}

			// Slow down if facing in the oppersite direction to travel
			// Makes a nice smooth arc rather an sudden changes :)
			if( m_facing_left )
			{
				if( m_vec.x > 0.0f )
					m_vec.x *= (1.0f - (tscale * 0.025f));
			}
			else
			{
				if( m_vec.x < 0.0f )
					m_vec.x *= (1.0f - (tscale * 0.025f));
			}

			// Turbo!!!
			m_turbo *= 0.995f;
			if( app.m_controls.m_turbo )
			{
				float lim = (Max_Turbo * 0.9f) + m_limit.x;

				if( Math.Abs(m_vec.x) <= lim )
				{
					m_turbo = m_facing_left ? -Max_Turbo : Max_Turbo;
					m_vec.x += m_turbo;
				}
				else
				{
					if( m_vec.x < 0.0f)
						m_vec.x = -lim;
					else
						m_vec.x = lim;
				}

				app.Play( SFX_Player_Turbo, 1.0f );
			}

			// Vertical movement
			v = app.m_controls.m_vertical;

			if( v != 0.0f )
			{
				float mv;

				val  = v * m_spd.y;
				val *= tscale;
				mv   = Math.Abs(m_vec.y + val);

				if( mv < m_limit.y )
					m_vec.y += val;
				else
					if( mv < Math.Abs(m_vec.y) )
						m_vec.y += val;
			}
			else
			{
				m_vec.y *= (1.0f - (tscale * 0.1f));
			}

			// Check for collision
			bool  clear;
			v2d   cp, mv2;
			float dam;

			clear = true;
			mv2   = m_vec * tscale;
			cp    = m_pos;

			if( (app.m_cheats & Cheat_Walls) == 0 )
			{
				// Scale player position as the coll object layer is not a 1-1 match to the
				// col mask due to level parralax scaling
				// The actual intersection test already has its y axis scaled
				cp  = m_pos;
				cp -= app.m_pos;
				cp /= app.m_level.m_tiles.m_coll_player.m_scale;
				cp += app.m_pos;

				if( app.m_level.Check_Coll_Player( cp, mv2 ) != 0xffffffff )
				{
					// The coll check itself does not need scaling
					cp  = m_pos;
					dam = 0.0f;

					while( app.m_coll.Collide( ref cp, ref mv2, ref dam, true ) )
					{
						clear = false;

						if( m_turbo != 0.0f )
							dam += (Math.Abs( m_turbo ) / Max_Turbo) * 1.0f;

						Damage( dam );
					}
				}
			}

			if( clear )
			{
				m_pos += mv2;
			}
			else
			{
				m_pos = cp;
				m_vec = mv2 * new v2d(0.5f,0.25f);
			}

			// Check points
			uint c = app.m_level.Check_Point_Player();

			if( c != 0xffffffff )
				m_check_point = c;

			// Clamp to level size
			float tw,th;
			Level_Tiles tmx;
			float w,h;

			tw  = 1.0f / (float)app.m_level.m_tos_h;
			th  = 1.0f / (float)app.m_level.m_tos_v;
			tmx = app.m_level.m_current.m_tiles;

			w  = (float)tmx.m_width  * tw;
			h  = (float)tmx.m_height * th;

			w  = (float)tmx.m_width  * app.m_level.m_tile_width;
			h  = (float)tmx.m_height * app.m_level.m_tile_width;

			// Clamp player location
			float ho = app.m_level.m_bottom_offset + m_size.x;
			float vo = ho * app.m_window.Get_Aspect();

			ho *= 0.5f;
			vo *= 0.5f;

			m_pos.x = Clamp_Value( m_pos.x, ho, w-ho );
			m_pos.y = Clamp_Value( m_pos.y, vo, h-vo );

			// Update outrig weapons
			m_outriggers.Update( tscale );

			// FIRE!!!!
			UOption o;

			if( (app.m_mode == C_Active) && (m_fire_delay.Elapsed_Seconds() > 0.016) && ((!m_flipping) || (m_flipping && (m_flip.Percent_Elapsed() > 0.5f))) )
			{
				bool overload = (app.m_controls.m_overload > 0) ? true : false;

				if( (app.m_controls.m_firing > 0) || overload )
				{
					m_fire_delay.Reset();

					Main_Gun     ( overload );
					Rear_Gun     ( overload );
					Diagonal_Gun ( overload );
				}

				if( (app.m_controls.m_fire1 == 1) || overload )
				{
					o = m_upgrades.Get_Option( UT_Pod_Beam );
					if( o != null )
						m_outriggers.Fire( true, o.m_max-1 );
				}

				if( app.m_controls.m_fire2 > 0 )
				{
					Rockets();
					Missiles();
				}
			}

			o = m_upgrades.Get_Option( UT_Orb );

			if( o != null )
				m_orbs.Update( o.m_lvl );

			// Find and set app position to the same as the player so the view is looking at the player
			float laap, re1, re2;
			bool  look_ahead;

			re1 = app.m_right_edge - 0.5f;
			re2 = app.m_right_edge - 1.5f;

			// Left most edge (no screen scroll)
			if( m_pos.x < 0.5f )
			{
				laap       = m_pos.x / 0.5f;
				look_ahead = false;
			}
			// Left edge, blend in look ahead with scolling
			else if( m_pos.x < 1.5f )
			{
				laap       = (m_pos.x - 0.5f) / 1.0f;
				look_ahead = true;
			}
			// Right most edge (no screen scroll)
			else if( m_pos.x > re1 )
			{
				laap       = (m_pos.x - re1) / 0.5f;
				look_ahead = false;
			}
			// Right edge, blend in look ahead with scolling
			else if( m_pos.x > re2 )
			{
				laap       = 1.0f - ((m_pos.x - re2) / 1.0f);
				look_ahead = true;
			}
			// Normal opperation
			else
			{
				laap       = 1.0f;
				look_ahead = true;
			}

			// Dynamic look ahead camera
			// With smoothing and variable speed movement depending on player facing
			if( look_ahead )
			{
				v2d   vo2, vpos, vc;
				float rng, off, spd;
				bool  backwards;

				v  = (m_vec.x * 25.0f) * laap;
				if( Math.Abs(v) > 0.35f )
				{
					if( v > 0.0f )
						v = 0.35f;

					if( v < -0.0f )
						v = -0.35f;
				}
				vo2 = new v2d( v, 0.0f );

				backwards = false;

				if( m_facing_left )
				{
					if( vo2.x > 0 )
					{
						backwards = true;
					}
				}
				else
				{
					if( vo2.x < 0 )
					{
						backwards = true;
					}
				}

				if( backwards )
				{
					vo2.x = 0.0f;
					spd = Math.Abs( m_vpos.x ) * 0.05f;
				}
				else
				{
					spd = 0.006f;
				}

				vc  = vo2 - m_vpos;
				rng = vc.Magnitude();
				off = spd * tscale;

				if( rng < off )
				{
					m_vpos = vo2;
				}
				else
				{
					if( rng > 0 )
					{
						vc /= rng;
						vc *= off;
						m_vpos += vc;
					}
				}

				vpos = m_pos + m_vpos;

				if( m_focus )
					app.Centre_Camera( vpos );
			}

			// Used only for Left / Right edges when no scrolling is active
			else
			{
				if( m_focus )
					app.Centre_Camera( m_pos );
			}

			Update_OSP();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The arrival and respawn invulnerability, and the size the drawing and the game go by
		public override void Settle()
		{
			App app = App.app;

			if( (m_health > 0.0f) && ((app.m_mode == C_Quit) || (app.m_mode == C_Active)) )
			{
				m_invulnerable = !m_invulnerable_t.Expired();
				m_size.y       = -1;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			// The flags App draws the player's sheets with
			const uint BATCH = S_Alpha|S_Filter|S_Clear;

			App     app = App.app;
			Sprite  g;
			int     f, c;		// f: the flicker step
			float   p, v, l;
			v2d     sz;
			RGBA    clr;
			UOption o;

			clr = RGBA.WHITE;

			if( m_health > 0.0f )
			{
				switch( app.m_mode )
				{
					case C_Get_Ready:
						v = app.m_timer.Percent_Elapsed();

						if( v > 0.5f )
						{
							v -= 0.5f;
							v /= 0.5f;

							g = app.m_gfx[ GFX_Player_X360 ];

							clr.w = v;

							m_picture.Show( g, 0, m_osp, m_size, 0.0f, clr, S_Centre, BATCH, m_scale );
						}
						break;

					case C_Quit:
					case C_Active:
						// setup retro m_invulnerable_t flicker
						if( m_invulnerable )
						{
							p = m_invulnerable_t.Percent_Remaining();
							f = (int)(p / 0.01f);

							if( (f & 1) != 0 )
								clr.w = 0.0f;
						}

						if( m_flipping )
						{
							// Setup player frame
							p = m_flip.Percent_Elapsed();
							if( p < 0.5f )
							{
								p *= 2.0f;

								g = app.m_gfx[ GFX_Player_Y360 ];

								c = (int)(17.0f * p);

								if( !m_facing_left )
									c += 36;
							}
							else
							{
								p -= 0.5f;
								p *= 2.0f;

								g = app.m_gfx[ GFX_Player_X360 ];

								c = (int)(18.0f + (17.0f * p));

								if( m_facing_left )
									c += 36;
							}
						}
						else
						{
							// Setup player engine effect
							g  = app.m_gfx[ GFX_Player_Jets ];
							sz = new v2d(0.08f, 0.04f);
							l  = m_limit.x + Math.Abs( Max_Turbo );
							p  = (float)Math.Abs(m_vec.x);
							v  = (p < l) ? (p / l) : 1;
							c  = (int)(uint)(4.0f * v);
							c += look_rand()&1;

							v     = (v * 2.5f) + 1.0f;
							sz.x *= v;

							// Apply a bit of vertical scalling according to players ship tilt
							float pct = 1.0f - (Math.Abs(m_vec.y) / m_limit.y);

							pct *= 0.4f;
							pct += 0.6f;

							sz.y *= pct;

							v = (v*0.5f) * (sz.x*0.1f);

							if( app.m_player.m_facing_left )
								m_picture.Show( g, c, m_osp-new v2d(v,0.0f), sz, 0.0f, clr, S_Left|S_Mirror_X, BATCH, m_scale );
							else
								m_picture.Show( g, c, m_osp+new v2d(v,0.0f), sz, 0.0f, clr, S_Right, BATCH, m_scale );

							// Setup player frame
							g = app.m_gfx[ GFX_Player_X360 ];
							v = m_vec.y;

							if( v < -m_limit.y )    v = -m_limit.y;
							if( v >  m_limit.y )    v =  m_limit.y;

							c = (int)((v / m_limit.y) * -6.0f);
							if( c < 0 )
								c = 36 + c;

							if( m_facing_left )
								c += 36;
						}

						m_picture.Show( g, c, m_osp, m_size, 0.0f, clr, S_Centre, BATCH, m_scale );
						break;
				}

				// Fail in with players arrival
				switch( app.m_mode )
				{
					case C_Delay:
					case C_Get_Ready:
					case C_Level_Intro:
						return;

					default:
						o = m_upgrades.Get_Option( UT_Orb );

						if( o != null )
							m_orbs.Render( o.m_lvl );

						m_outriggers.Render();
						break;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			uint i;

			// LOL was originally backwards!!!!
			m_facing_left       = false;
			m_flipping          = false;
			m_invulnerable      = false;

			m_vec               = new v2d( 0.0f, 0.0f );
			m_limit             = new v2d( 0.0f, 0.0f );
			m_spd               = new v2d( 0.0f, 0.0f );
			m_vpos              = new v2d( 0.0f, 0.0f );

			m_level             = 0;
			m_lives             = 0;
			m_health            = 0.0f;
			m_shield            = 0.0f;
			m_shield_max        = 1.0f;
			m_score             = 0;
			m_lscore            = 0;

			// Clear and pause timers
			m_level_timer.Reset();
			m_level_timer.Pause();

			for( i=0; i<MAX_SPEED_TABLES; i++ )
				m_level_times[i] = 0.0f;

			m_weapon = Z_Blaster;
			m_turbo  = 0.0f;

			m_fire_delay  .Reset();

			m_flip        .Reset();
			m_fire        .Reset();
			m_fire_angled .Reset();
			m_fire_rear   .Reset();
			m_rocket      .Reset();
			m_missile     .Reset();

			m_flip_rate         = 0.0f;
			m_fire_rate         = 0.0f;
			m_fire_angled_rate  = 0.0f;
			m_fire_rear_rate    = 0.0f;
			m_rocket_rate       = 0.0f;
			m_missile_rate      = 0.0f;

			m_multiplier = 1.0f;
			m_chain.Reset();
			m_pulse.Reset();
			m_invulnerable_t.Reset();

			m_size = new v2d( 0.045f, -1.0f );

			m_trail_sample.Reset();
			m_trail_ins = 0;
			m_trail_sz = 0;
			for( i=0; i<Trail_Length; i++ )
				m_trail[ i ] = new v2d(0,0);

			m_cash    = 0;

			m_outriggers.Clear();

			m_check_point = 0xffffffff;

			// DEBUG
			m_upgrades.Init();

			m_lives             = 0;
			m_level             = 0;
			m_fire_rate         = 0.2f;
			m_fire_angled_rate  = 0.15f;
			m_flip_rate         = 0.75f;
			m_spd               = new v2d( 0.0004f, 0.0004f );
			m_limit             = new v2d( 0.006f,  0.003f  );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Finish_Level()
		{
			App app = App.app;

			m_check_point = 0xffffffff;			// Clear checkpoint
			Add_Score( 25000 );					// Add bonus score
			m_level++;							// Inc level counter

			m_vec   = new v2d(0,0);
			m_turbo = 0.0f;

			// Setup level / shop :)
			if( app.Setup_Level( (uint)m_level ) )
			{
				// Steam_Integration achievements are out of scope
				return;
			}

			// Game / Demo complete
			app.Complete();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Position_At_Start()
		{
			App app = App.app;

			m_check_point = 0xffffffff;

			m_pos.x  = 0.15f;
			m_pos.y  = ((float)app.m_level.m_map_height * (float)app.m_level.m_tile_width) * 0.5f;

			// Fix initial screen position so we dont centre at the top left 0,0 position
			Update_OSP();

			m_facing_left = false;
			m_vec         = new v2d(0,0);

			if( m_focus )
				app.Centre_Camera( m_pos );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup()
		{
			App app = App.app;

			if( m_lives == 0 )
				switch( app.m_gmode )
				{
					case GM_Easy:      m_lives = 6;    break;
					case GM_Speed:
					case GM_Normal:    m_lives = 5;    break;
					case GM_Hard:      m_lives = 3;    break;
				}

			// Always start with some rockets :p
			UOption o;

			o = m_upgrades.Get_Option( UT_Rockets );
			if( o != null )
				o.m_ammo = o.m_upgrade.m_max_ammo;

			o = m_upgrades.Get_Option( UT_Missiles );
			if( o != null )
				o.m_ammo = o.m_upgrade.m_max_ammo;


			m_health      = 1.0f;
			m_shield      = m_shield_max;
			m_facing_left = false;

			m_fire.Reset();

			if( m_check_point == 0xffffffff )
				Position_At_Start();
			else
				m_pos = app.m_level.Get_Checkpoint( m_check_point );

			m_vpos = new v2d(0,0);
			m_vec  = new v2d( m_limit.x * 0.25f, 0.0f );

			// reset orb / outrig locations
			Clear_Trail();

			m_orbs.Force_Location();
			m_outriggers.Force_Location();

			m_orbs.Set( m_pos );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Health( float health )
		{
			App app = App.app;

			if( m_health < 1.0f )
				m_health += health;
			else
				m_shield += health;

			if( m_health >= 1.0f )
			{
				if( m_shield <= 0.0f )
					app.Play_Voice( VFX_Shields_up );

				m_shield += m_health - 1.0f;
				m_health = 1.0f;
			}
			else
			{
				app.Play_Voice( VFX_Health_restored );
			}

			if( m_shield > m_shield_max )
				m_shield = m_shield_max;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Damage( float damage )
		{
			App app = App.app;

			if( m_lives > 0 )
			{
				if( m_invulnerable )
				{
					app.m_shields.Add( GFX_Shield, 0.35f, this );
					return;
				}

				if( (app.m_cheats & Cheat_Damage) != 0 )
					damage = 0.0f;

				// Enhancement: the pad feels the hit, harder once it reaches the hull
				if( damage > 0.0f )
				{
					if( damage > m_shield )
						Rumble.Pulse( 0.75f, 0.6f, 0.3f );
					else
						Rumble.Pulse( 0.2f, 0.55f, 0.15f );
				}

				if( (m_shield > 0.0f) && (damage > m_shield) )
				{
					damage   -= m_shield;
					m_shield  = 0.0f;
					m_health -= damage;

					app.m_shields.Add( GFX_Shield, 0.35f, this );
					app.m_explosions.Add( GFX_Explosion, GFX_Glow, 0.01f, m_pos, new v2d(0.06f,-1), new v2d(-m_vec.x, m_vec.y)*0.75f, m_scale );

					app.Play_Voice( VFX_Shields_down );
				}
				else
				{
					// Shields
					if( m_shield > 0.0f )
					{
						m_shield -= damage;
						app.m_shields.Add( GFX_Shield, 0.35f, this );
					}

					// Hull damage
					else
					{
						m_health -= damage;
						app.m_explosions.Add( GFX_Explosion, GFX_Glow, 0.01f, m_pos, new v2d(0.06f,-1), new v2d(-m_vec.x, m_vec.y)*0.75f, m_scale );
					}
				}

				// Dead???
				if( m_health <= 0.0f )
					Die();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Damage( Zap z )
		{
			if( m_lives > 0 )
				if( z != null )
				{
					// Clear zap
					z.m_vec = -m_vec;
					z.Destroy( m_health, true, m_vec );

					// Only die once per life
					if( m_health <= 0.0f )
					{
						m_health = 0.0f;
						return;
					}

					Damage( z.m_damage );
				}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Die()
		{
			App     app = App.app;
			uint    i;
			v2d     v;
			float   t;
			UOption o;
			OutRig  p;

			m_shield = 0.0f;
			m_health = 0.0f;

			app.Play_Explosion( 1.0f );
			app.m_mode = C_Die;

			Rumble.Pulse( 1.0f, 1.0f, 1.0f );
			Effect_Scorch.Add( m_pos, m_scale, 0.1f );
			Effect_Debris.Burst( m_pos, new v2d(0,0), m_scale, 0.14f );

			if( (app.m_cheats & Cheat_Lives) == 0 )
				m_lives -= 1;

			m_vec = new v2d(0,0);

			// Players ship
			v = new v2d(0,0);
			t = 0.0f;

			for( i=0; i<16; i++ )
			{
				v = new v2d(0.0f,frand(0.0003f, 0.002f) );
				v.Rotate( frand() * D360 );

				t = frand( 0.9f, 1.1f ) / 60.0f;

				app.m_explosions.Add( GFX_Explosion, GFX_Glow, t, m_pos, new v2d(0.1f,-1), v, m_scale );
			}

			// Orbs
			o = m_upgrades.Get_Option( UT_Orb );

			if( o != null )
				for( i=0; i<o.m_lvl; i++ )
					app.m_explosions.Add( GFX_Explosion, GFX_Glow, t, m_orbs.m_pos[i], new v2d(0.06f,-1), v, m_scale );

			// Ouriggers
			for( i=0; i<OutRiggers.MAX_OutRig; i++ )
			{
				p = m_outriggers.m_unit[ i ];
				if( p.m_type != ORT_None )
					app.m_explosions.Add( GFX_Explosion, GFX_Glow, t, p.m_pos, new v2d(0.06f,-1), v, m_scale );
			}

			app.m_shockwaves.Add( GFX_Shockwave, 0.6f, m_pos, m_vec, m_size*3.5f, m_scale );

			// Drop cash
			uint drop = m_cash >> 1;
			if( drop > 200 )
				drop = 200;

			m_cash -= drop;

			if( drop > 0 )
				app.Add_Bonus_Cash( m_pos, drop );

			if( m_lives == 0 )
				app.Play_Voice( VFX_Game_over );

			app.Shake_Camera( 1.0f, new v2d(0.0125f, 0.025f) );

			// Sounds off
			app.m_sounds.m_sfx[ (int)SFX_Player_Overload ].Stop();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Chain()
		{
			if( m_chain.Expired() )
			{
				m_multiplier = 1.0f;
				m_chain.Reset();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Continue_Chain()
		{
			m_multiplier += 0.1f;
			m_chain.Set_Seconds( 3.0f );
			m_pulse.Set_Seconds( 0.5f );

			if( m_multiplier > 2.5f )
				m_multiplier = 2.5f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Extra_Life( uint pnts )
		{
			uint lscore, boundry;

			lscore  = m_lscore;
			boundry = 150000 + ((uint)(m_level+1) * 50000);

			m_lscore += pnts;

			if( (lscore < boundry) && (m_lscore >= boundry) )
			{
				App.app.Play_Voice( VFX_Extra_life );

				m_lives++;

				m_lscore = 0;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Score( uint points )
		{
			float pnts = (float)points * m_multiplier;
			uint  pts  = (uint)pnts;

			// Steam_Integration achievements are out of scope

			m_score += pts;

			Extra_Life( pts );

			Continue_Chain();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Collected_Cash()
		{
			return( m_cash_collected );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Get_Cash()
		{
			return( m_cash );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Cash( int cash )
		{
			m_cash = unchecked( (uint)((int)m_cash + cash) );

			// ORIGINAL BUG: m_cash is u32, so the C++ "if( m_cash < 0 ) m_cash = 0;" can never be true
			// and a negative total wraps round instead of clamping to 0

			if( cash > 0 )
				m_cash_collected = true;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Cash( int cash )
		{
			m_cash = unchecked( (uint)cash );

			// ORIGINAL BUG: as Add_Cash, the C++ "if( m_cash < 0 )" clamp can never be true
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Get_Credits()
		{
			return( m_upgrades.Get_Credits() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Credits( int credits )
		{
			m_upgrades.Add_Credits( credits );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Credits( int credits )
		{
			m_upgrades.Set_Credits( credits );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Player\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Pause()
		{
			m_level_timer.Pause();

			if( m_invulnerable )
				m_invulnerable_t.Pause();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Resume()
		{
			m_invulnerable_t.Resume();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Level_Time( uint level )
		{
			if( (level > 0) && ((level % 4) == 0) )
			{
				uint l = (level >> 2) - 1;

				if( m_level_times[ l ] == 0.0f )
				{
					float s = m_level_timer.Elapsed_Seconds();

					m_level_times[ l ] = s;
				}

				m_level_timer.Reset();

				// ORIGINAL BUG: Paused() only queries the state, the timer is not actually paused here
				m_level_timer.Paused();
			}
		}
	}
}
