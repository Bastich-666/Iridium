// --------------------------------------------------------------------------------------------------------------
// Port of NME Rocket.h / NME Rocket.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Rockets
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.GMode;

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Rocket_Types
	{
		public string           m_name;
		public uint             m_spr_index;

		public float            m_size;
		public float            m_csize;
		public float            m_detection_range;
		public float            m_health;
		public float            m_shield;
		public float            m_thrust;
		public float            m_max_speed;
		public float            m_turn_rate;

		public NME_Rocket_Types m_split_type;
		public uint             m_split_count;
		public float            m_split_arc;
		public float            m_ai_delay;

		public float            m_damage;

		public uint             m_value;
		public uint             m_score;

		public NME_Rocket_Types()
		{
			m_name             = null;
			m_spr_index        = 0;

			m_size             =
			m_csize            =
			m_detection_range  =
			m_health           =
			m_shield           =
			m_thrust           = 0.0f;
			m_max_speed        = 0.0f;
			m_turn_rate        = 0.0f;

			m_split_type       = null;
			m_split_count      = 0;
			m_split_arc        =
			m_ai_delay         = 0.0f;

			m_damage           = 0.0f;

			m_value            = 0;
			m_score            = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load_Type( string line )
		{
			string buf;
			uint   l;
			int    p;

			l = (uint)line.Length;
			p = 0;

			// Name
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_name = buf;

			// Sprite index
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_spr_index = (uint)atoi( buf );

			// Size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_size = (float)atof( buf );

			// Collision vs shots
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_csize = (float)atof( buf );

			// Detection range
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_detection_range = (float)atof( buf );

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shield = (float)atof( buf );

			// Thrust
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_thrust = (float)atof( buf );

			// Max Speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_max_speed = (float)atof( buf );

			// Turn Rate
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_turn_rate = (float)atof( buf ) * Deg2Rad;

			// Split Type
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			if( _strcmpi( buf, "none" ) != 0 )
				m_split_type = App.app.m_nme.Find_Rocket( buf );

			// Split count
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_split_count = (uint)atoi( buf );

			// Split arc
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_split_arc = (float)atof( buf ) * Deg2Rad;

			// AI Delay
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_ai_delay = (float)atof( buf );

			// Damage
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_damage = (float)atof( buf );

			// Value
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_value = (uint)atoi( buf );

			// Points
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_score = (uint)atoi( buf );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Apply( NME_Rocket rocket )
		{
			App    app = App.app;
			uint   idx = m_spr_index;
			Sprite spr = app.m_gfx[ (uint)GFX_NME_Rocket + idx ];

			rocket.Add_Anim( spr, 0.016f, 0 );

			rocket.m_sub_type = this;
			rocket.m_isize    =
			rocket.m_size     = new v2d( m_size, -1 );
			rocket.m_col_rad  = m_csize;

			rocket.m_score    = m_score;
			rocket.m_value    = m_value;

			rocket.m_dumb.Set_Seconds( m_ai_delay );

			// Difficulty scale
			switch( app.m_gmode )
			{
				case GM_Easy:
					rocket.m_health   = m_health * 0.7f;
					rocket.m_shields  = m_shield * 0.7f;
					break;

				case GM_Normal:
				case GM_Speed:
					rocket.m_health   = m_health * 0.75f;
					rocket.m_shields  = m_shield * 0.75f;
					break;

				case GM_Hard:
					rocket.m_health   = m_health;
					rocket.m_shields  = m_shield;
					break;
			}

			// Apply level scale
			Level_Overrides lo = app.m_level.m_current.m_overrides;

			rocket.m_health   *= lo.m_health;
			rocket.m_shields  *= lo.m_shield;
			rocket.m_score     = (uint)(rocket.m_score * lo.m_score);

			rocket.m_max_health = rocket.m_health;
		}
	}

	// ==============================================================================================================
	public class NME_Rocket : NME
	{
		public NME_Rocket_Types m_sub_type;
		public bool             m_detected, m_launched;
		public Timer            m_dumb = new Timer();

		public NME_Rocket()
		{
			m_type       = O_NME_Rocket;
			m_vec        = new v2d(0,0);
			m_size.x     = 1.0f / (float)(App.app.m_level.m_tos_h >> 1);
			m_size.y     = -1.0f;
			m_col_rad    = m_size.x * 0.75f;
			m_max_health =
			m_health     = 100.0f;
			m_bonus      = B_Money;

			m_score      = 500;

			m_sub_type   = null;
			m_detected   = false;
			m_launched   = false;

			m_dumb.Reset();

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init( NME_Rocket_Types type, v2d pos, float angle, uint id, float scale )
		{
			if( type == null )
				return( false );

			m_ipos  =
			m_pos   = pos;
			m_irot  =
			m_rot   = angle;
			m_id    = id;
			m_scale = scale;

			type.Apply( this );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init( string type_name, v2d pos, float angle, uint id, float scale )
		{
			NME_Rocket_Types type = App.app.m_nme.Find_Rocket( type_name );

			if( type == null )
			{
				App.Error( false, "Unrecognised Rocket Type! OId = " + (int)id );
				return( false );
			}

			return( Init( type, pos, angle, id, scale ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( v2d p, v2d sz, TMX_Object_Ex obj )
		{
			App    app = App.app;
			string type, buf;
			int    idx = 0;
			uint   l   = (uint)obj.m_type.Length;

			CFile.Get_String( obj.m_type, l, idx++, out type, 64, CF_Mode.CFM_Standard );

			// Read parameters if any
			while( CFile.Get_String( obj.m_type, l, idx++, out buf, 64, CF_Mode.CFM_Standard ) != 0 )
			{
				switch( buf[0] )
				{
					case 'h':
					case 'H':
						if( app.m_gmode != GM_Hard )
							return( false );
						break;

					case 'n':
					case 'N':
						if( app.m_gmode == GM_Hard )
							return( false );
						break;
				}
			}

			return( Init( type, p, obj.m_rot, obj.m_id, obj.m_scale ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
		{
			App             app = App.app;
			Level_Overrides lo  = app.m_level.m_current.m_overrides;

			float           f, va, vs, rng, drng, spd, @as, a, spd_scale, turn_rate;
			float           dam = 0.0f;	// Note: uninitialised in the C++
			v2d             t, d;
			uint            i;
			NME_Rocket      r;
			NME             n;

			// Editor pause
			if( app.m_disable )
			{
				NME_OSP( tscale );
				return;
			}

			if( Clipped() )
			{
				m_clipped = true;
				return;
			}

			m_lpos = m_pos;

			t   = m_pos - app.m_player.m_pos;
			rng = t.Magnitude();
			va  = Wrap_Angle( -Calc_Angle( -t.x, t.y ) );
			vs  = Angle_Diff( m_rot, va );

			// Active
			if( m_detected )
			{
				// Launched ???
				if( m_launched )
				{
					if( rng > 1.5f )
					{
						app.m_nme.Remove( this );
						return;
					}
				}

				// Waiting
				else
				{
					drng = m_sub_type.m_detection_range * lo.m_detection_range;

					if( rng >= drng )
					{
						m_detected = false;
						return;
					}
				}
			}

			// Waiting???
			else
			{
				// Launch
				drng = m_sub_type.m_detection_range * lo.m_detection_range;

				if( rng < drng )
				{
					// In arc
					if( Math.Abs(vs) <= D16 )
					{
						m_detected = true;
						m_dumb.Set_Seconds( m_sub_type.m_ai_delay );
					}
				}
				// wait
				else
				{
					// Use silos position
					if( m_parent != null )
						m_pos = m_parent.m_pos;

					NME_OSP( tscale );
					m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );
					return;
				}
			}

			// Can turn???
			spd_scale = 1.0f;
			turn_rate = 0.0f;

			// Silo aiming rotation overide
			if( (!m_launched) && (m_parent != null) && (m_parent.m_type == O_NME_Silo) )
			{
				turn_rate = D1 * 2.0f * tscale;
			}

			// Normal opperation
			else
			{
				if( m_detected )
					if( m_dumb.Expired() )
						turn_rate  = m_sub_type.m_turn_rate;
			}

			// Actually turn???
			if( turn_rate > 0.0f )
			{
				f = turn_rate * tscale;
				if( Math.Abs(vs) <= f )
				{
					m_rot     = va;
					spd_scale = 1.0f;
				}
				else
				{
					vs = Clamp_Value(vs, -f, f );
					m_rot -= vs;

					spd_scale = 1.0f - (0.5f * (Math.Abs(vs) / f));
				}

				m_rot = Wrap_Angle( m_rot );
			}

			// Rotate towards player if silo launched
			if( (m_parent != null) && (m_parent.m_type == O_NME_Silo) )
			{
				if( !m_launched )
				{
					// Use silos position
					m_pos = m_parent.m_pos;

					if( spd_scale >= 0.9f )
					{
						m_launched = true;
						m_dumb.Restart();

						app.Play( SFX_NME_Rockets, 1.0f );
					}
				}
			}

			// Normal operation instant launches once detected
			else
			{
				m_launched = true;
			}

			// Active
			if( m_detected && m_launched )
			{
				m_vec *= 0.975f;

				if( spd_scale > 0.0f )
				{
					v2d vec = new v2d( 0.0f, (-m_sub_type.m_thrust * spd_scale) );
					vec.Rotate( -m_rot );
					m_vec += vec * tscale;
				}

				spd = m_vec.Magnitude();
				if( spd > m_sub_type.m_max_speed )
					m_vec.Set_Length( m_sub_type.m_max_speed );

				// Moving???
				if( spd > 0.0f )
					if( Wall_Bounce( tscale, ref dam ) )
						if( m_sub_type.m_split_type == null )
							Destroy( true );

				// Split???
				if( m_sub_type.m_split_type != null )
				{
					if( m_dumb.Expired() )
					{
						@as = m_sub_type.m_split_arc * -0.5f;
						a   = m_sub_type.m_split_arc / (float)(m_sub_type.m_split_count - 1);

						for( i=0; i<m_sub_type.m_split_count; i++ )
						{
							r = new NME_Rocket();
							f = m_rot + @as + (a * (float)i);

							r.Init( m_sub_type.m_split_type, m_pos, f, m_id, m_scale );

							v2d vec = new v2d( 0.0f, -m_sub_type.m_thrust );
							vec.Rotate( -m_rot );

							r.m_vec      = vec + (m_vec * 0.5f);
							r.m_detected = true;
							r.m_launched = true;

							r.m_dumb.Reset();

							app.m_nme.Add( r );
						}

						app.m_nme.Remove( this );
						return;
					}
				}
			}

			// Update
			NME_OSP( tscale );

			// Do nothing if zero time
			if( tscale == 0.0f )
				return;

			// Off screen
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

			// Kaboom?
			if( app.m_player.m_health > 0.0f )
				if( rng < m_col_rad )
					Destroy( false );

			// Check other NME like asteroids
			for( i=0; i<MAX_NME; i++ )
			{
				n = app.m_nme.m_nme[ i ];

				// Active???
				if( (n != null) && (n.m_col_rad > 0.0f) && (n.m_health > 0.0f) )
				{
					switch( n.m_type )
					{
						case O_NME_Mine:
						case O_NME_Asteroid:
							d = n.m_pos - m_pos;

							if( Math.Abs( d.x ) < 0.1f )
							{
								if( Math.Abs( d.y ) < 0.1f )
								{
									f = d.Magnitude();

									if( f < n.m_col_rad )
									{
										n.Damage( m_sub_type.m_damage );
										Destroy( true );
									}
								}
							}
							break;
					}
				}
			}


			m_anims.Update( tscale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Destroy( bool force )
		{
			App   app = App.app;
			v2d   vec;
			float rng;

			vec = app.m_player.m_pos - m_pos;
			rng = vec.Magnitude();

			if( rng < m_col_rad )
			{
				Level_Overrides lo  = app.m_level.m_current.m_overrides;
				float           dam = m_sub_type.m_damage * lo.m_damage;

				app.m_player.Damage( dam );

				vec.Set_Length( 0.005f );
				vec.y *= 0.6f;

				app.m_player.m_vec += vec;

				Inform_All();
			}

			app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, m_vec*new v2d(-0.75f, 0.75f), 6, new v2d(0.9f, 1.1f), m_size.x*2.0f, 0.01f, new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), m_scale );
			app.Play_Explosion( 1.0f );

			app.m_nme.Remove( this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			if( m_clipped )
				return;

			if( m_anims != null )
				m_anims.Render( m_osp, m_rot, m_size, m_colour );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			App app = App.app;

			m_health = 0.0f;

			// Inform parent about demise
			Inform_All();

			app.Add_Bonus_Cash( m_pos, m_value );
			app.Add_Score( m_score );

			Destroy( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( float amount )
		{
			if( m_shields > 0.0f )
			{
				m_shields -= amount;

				if( m_shields < 0.0f )
					m_shields = 0.0f;

				App.app.m_shields.Add( GFX_Shield, 0.35f, this );
			}
			else
			{
				m_health -= amount;

				if( m_health <= 0.0f )
					Kill();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
			float oh = m_health;

			Damage( z.m_damage );

			if( m_health > 0.0f )
				App.app.m_explosions.Add( GFX_Explosion, GFX_Glow, 0.01f, z.m_pos, new v2d(0.025f,-1), -m_vec, m_scale );

			z.Destroy( oh, false, m_vec );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Rocket\" \"" + m_name + "\"" );
		}
	}
}
