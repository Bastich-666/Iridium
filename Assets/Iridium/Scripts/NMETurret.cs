// --------------------------------------------------------------------------------------------------------------
// Port of NME Turret.h / NME Turret.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Turrets
// --------------------------------------------------------------------------------------------------------------

#define Relative_Shots

using System;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.GMode;
using static Iridium.ZMode;
using static Iridium.ZType;
using static Iridium.TType;

namespace Iridium
{
	// ==============================================================================================================
	public enum TType
	{
		TT_Pulse,
		TT_Gatling,
		TT_Double,
		TT_Triple,
		TT_Up,
		TT_Down,
		TT_Left,
		TT_Right,

		TT_Max
	}

	// ==============================================================================================================
	public class NME_Turret_Types
	{
		public string m_name;
		public uint   m_spr_index;
		public TType  m_type;

		public float  m_size;
		public float  m_csize;
		public float  m_health;
		public float  m_shield;
		public float  m_speed;

		public uint   m_value;
		public uint   m_score;

		public uint   m_sim;
		public v2d    m_custom;
		public float  m_spread;
		public float  m_fire_rate;
		public float  m_detection_range;

		public float  m_shot_damge;
		public float  m_shot_duration;
		public float  m_shot_speed;
		public float  m_shot_size;

		public NME_Turret_Types()
		{
			m_name = null;
			m_type = TT_Max;

			m_size   = 0.0f;
			m_csize  = 0.0f;
			m_health = 0.0f;
			m_shield = 0.0f;
			m_speed  = 0.0f;
			m_value  = 0;
			m_score  = 0;

			m_sim             = 0;
			m_spread          = 0.0f;
			m_fire_rate       = 0.0f;
			m_detection_range = 0.0f;

			m_shot_damge    = 0.0f;
			m_shot_duration = 0.0f;
			m_shot_speed    = 0.0f;
			m_shot_size     = 0.0f;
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

			// Type
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			if( _strcmpi( buf, "Pulse"    ) == 0 )    m_type = TT_Pulse;
			if( _strcmpi( buf, "Gattling" ) == 0 )    m_type = TT_Gatling;
			if( _strcmpi( buf, "Double"   ) == 0 )    m_type = TT_Double;
			if( _strcmpi( buf, "Triple"   ) == 0 )    m_type = TT_Triple;
			if( _strcmpi( buf, "Up"       ) == 0 )    m_type = TT_Up;
			if( _strcmpi( buf, "Down"     ) == 0 )    m_type = TT_Down;
			if( _strcmpi( buf, "Left"     ) == 0 )    m_type = TT_Left;
			if( _strcmpi( buf, "Right"    ) == 0 )    m_type = TT_Right;

			if( m_type == TT_Max )
			{
				return( false );
			}

			// Visual size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_size = (float)atof( buf );

			// Collision vs shots
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_csize = (float)atof( buf );

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shield = (float)atof( buf );

			// Rotation speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_speed = D1 * (float)atof( buf );

			// Number of simultaneous shots
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_sim = (uint)atoi( buf );

			// Turret specific parameter 1
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_custom.x = (float)atof( buf );

			// Turret specific parameter 2
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_custom.y = (float)atof( buf );

			// Shot spread
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_spread = (float)atof( buf ) * Deg2Rad;

			// Fire rate
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_fire_rate = (float)atof( buf );

			// Detection range
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_detection_range = (float)atof( buf );

			// Value
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_value = (uint)atoi( buf );

			// Points
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_score = (uint)atoi( buf );

			// Shot damage
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_damge = (float)atof( buf );

			// Shot duration
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_duration = (float)atof( buf );

			// Shot speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_speed = (float)atof( buf );

			// Shot size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_size = (float)atof( buf );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Apply( NME_Turret turret )
		{
			App app = App.app;

			turret.m_sub_type = this;

			uint idx = m_spr_index;

			if( turret.Ground_Based() )
				idx += (uint)GFX_NME_Turret_Single;
			else
				idx += (uint)GFX_NME_Turret_Single_b;

			turret.m_gfx = app.m_gfx[ idx ];

			// ORIGINAL BUG: idx is offset a second time, the value is never used again
			if( turret.Ground_Based() )
				idx += (uint)GFX_NME_Turret_Single;
			else
				idx += (uint)GFX_NME_Turret_Single_b;

			switch( m_type )
			{
				case TT_Up:
					turret.m_irot = D270;
					turret.Add_Anim( turret.m_gfx, 1.0f / (float)m_custom.x );
					break;

				case TT_Down:
					turret.m_irot = D90;
					turret.Add_Anim( turret.m_gfx, 1.0f / (float)m_custom.x );
					break;

				case TT_Left:
					turret.m_irot = D180;
					turret.Add_Anim( turret.m_gfx, 1.0f / (float)m_custom.x );
					break;

				case TT_Right:
					turret.m_irot = 0.0f;
					turret.Add_Anim( turret.m_gfx, 1.0f / (float)m_custom.x );
					break;
			}

			turret.m_rot = turret.m_irot;

			turret.m_isize      =
			turret.m_size       = new v2d( m_size, -1 );
			turret.m_col_rad    = m_csize;

			// Difficulty scale
			switch( app.m_gmode )
			{
				case GM_Easy:
					turret.m_max_health =
					turret.m_health     = m_health * 0.7f;
					turret.m_shields    = m_shield * 0.7f;
					turret.m_fire_rate  = m_fire_rate * 3.0f;
					break;

				case GM_Speed:
				case GM_Normal:
					turret.m_max_health =
					turret.m_health     = m_health * 0.75f;
					turret.m_shields    = m_shield * 0.75f;
					turret.m_fire_rate  = m_fire_rate * 1.5f;
					break;

				case GM_Hard:
					turret.m_max_health =
					turret.m_health     = m_health;
					turret.m_shields    = m_shield;
					turret.m_fire_rate  = m_fire_rate;
					break;
			}

			turret.m_score = m_score;
			turret.m_value = m_value;

			// Apply level scale (zap damage aplied when needed)
			Level_Overrides lo = app.m_level.m_current.m_overrides;

			turret.m_health    *= lo.m_health;
			turret.m_shields   *= lo.m_shield;
			turret.m_score      = (uint)(turret.m_score * lo.m_score);
			turret.m_fire_rate *= lo.m_fire_rate;

			turret.m_max_health = turret.m_health;
		}
	}

	// ==============================================================================================================
	public class NME_Turret : NME
	{
		public NME_Turret_Types m_sub_type;
		public Timer            m_burst = new Timer(), m_cool = new Timer();
		public float            m_aim, m_range;
		public v2d              m_fvec;
		public float            m_fangle;

		public NME_Turret()
		{
			App app = App.app;

			m_type            = O_NME_Turret;
			m_sub_type        = null;
			m_max_health      =
			m_health          = 5.0f;
			m_isize           =
			m_size            = new v2d( 1.0f / (float)(app.m_level.m_tos_h >> 1), -1.0f );
			m_col_rad         = m_size.x * 0.75f;
			m_fire_rate       = 0.075f;
			m_rot             = 0.0f;
			m_aim             = 0.0f;
			m_range           = D180;
			m_bonus           = B_Money;
			m_score           = 350;
			m_fvec            = new v2d(0,0);
			m_fangle          = 0.0f;

			m_timer.Reset();
			m_burst.Reset();
			m_cool.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init( Object parent, string type_name, v2d pos, v2d size, uint id, float scale, uint drop_credits )
		{
			App    app = App.app;
			string buf;
			CFile.Get_String( type_name, (uint)type_name.Length, 0, out buf, 256, CF_Mode.CFM_Standard );

			NME_Turret_Types type = app.m_nme.Find_Turret( buf );

			if( type == null )
			{
				App.Error( false, "Unrecognised Turret Type! OId = " + (int)id );
				return( false );
			}

			m_parent       = parent;
			m_ipos         =
			m_pos          = pos;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;

			type.Apply( this );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( v2d p, v2d sz, TMX_Object_Ex obj )
		{
			App app = App.app;

			// Tile centring
			p  += (sz * 0.5f);

			// Type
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

			return( Init( null, obj.m_type, p, sz, obj.m_id, obj.m_scale, obj.m_drop_credits ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Fire_Shot( float damage, v2d vec, v2d pos, float ang )
		{
			App app = App.app;
			Zap z   = app.m_weapons.Get();

			if( z != null )
			{
				z.m_mode     = Z_NME;
				z.m_damage   = damage;
				z.m_type     = Z_Enemy;
				z.m_gfx      = app.m_gfx[ GFX_NME_Shot ];
				z.m_clr      = RGBA.WHITE;
				z.m_frame    = 0;
				z.m_duration = m_sub_type.m_shot_duration;
				z.m_vec      = vec;
				z.m_pos      = pos;
				z.m_rot      = ang;
				z.m_size     = new v2d( m_sub_type.m_shot_size, -1 );

				z.m_timer.Set_Seconds( z.m_duration );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Fire( v2d vec )
		{
			App             app    = App.app;
			Level_Overrides lo     = app.m_level.m_current.m_overrides;
			float           damage = m_sub_type.m_shot_damge * lo.m_damage;
			float           speed  = m_sub_type.m_shot_speed * lo.m_shot_speed;

			v2d   v, tv, o;
			float a, ang, tm, ts, tl;

			v = tv = new v2d(0,0);

			switch( m_sub_type.m_type )
			{
				case TT_Up:
				case TT_Down:
				case TT_Left:
				case TT_Right:
					ang = (m_parent != null) ? -m_rot : m_rot;
					v.y = (float)Math.Sin( ang ) * speed;
					v.x = (float)Math.Cos( ang ) * speed;
					break;

				default:
					ang = Calc_Angle( vec.x, vec.y );

					v = vec;
					v.Set_Length( speed );
					break;
			}

#if Relative_Shots
			v += m_vec;
#endif

			// ORIGINAL BUG: tv is resized before it is set, then overwritten by tv = v
			tm = v.Magnitude();
			ts = speed * 1.0f;
			tl = speed * 2.0f;
			if( tm < ts )    tv.Set_Length( ts );
			if( tm > tl )    tv.Set_Length( tl );

			tv = v;

			switch( m_sub_type.m_type )
			{
				case TT_Pulse:
				case TT_Gatling:

				case TT_Up:
				case TT_Down:
				case TT_Left:
				case TT_Right:
					Fire_Shot( damage, v, m_pos + tv, ang );
					break;

				case TT_Double:
					o = m_sub_type.m_custom;
					a = D90 - m_rot - m_aim;
					o.Rotate( a );

					Fire_Shot( damage, v, m_pos + tv + o, ang );
					Fire_Shot( damage, v, m_pos + tv - o, ang );
					break;

				case TT_Triple:

					o = v;
					a = m_sub_type.m_custom.x * Deg2Rad;

					Fire_Shot( damage, v, m_pos + tv, ang );

					v = o;
					v.Rotate( -a );

					Fire_Shot( damage, v, m_pos + tv, ang );

					v = o;
					v.Rotate( a );

					Fire_Shot( damage, v, m_pos + tv, ang );
					break;
			}

			// Gun Glow Effect
			// ORIGINAL BUG: ( 0.075f, 0.1f ) is a comma expression, so this is m_size.x + 0.1f
			Sprite s = app.m_gfx[ GFX_Glow ];
			int    f = s.Add_Frame();
			float  r = m_size.x + ( 0.1f );
			s.Set_Frame( f, 0, m_osp, new v2d(r,r), 0.0f, RGBA.RED, S_Centre );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public v2d Target_Solution( v2d target_pos, v2d target_vec )
		{
			v2d ap, res, tvec;

#if Relative_Shots
			tvec = target_vec - m_vec;
#else
			tvec = target_vec;
#endif

			if( v2d.Interception_Point( target_pos, tvec, m_pos, m_sub_type.m_shot_speed, out ap ) )
			{
				res = ap - m_pos;
			}
			else
			{
				res = target_pos - m_pos;
			}

			return( res );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Aim( ref float tscale, ref float target_angle, ref float turn_angle, ref float abs_turn_angle )
		{
			float turn_rate = m_sub_type.m_speed * tscale;

			// Face direction
			if( abs_turn_angle < turn_rate )
			{
				m_aim = -m_rot + target_angle;
			}

			// Turn toward direction
			else
			{
				m_aim += turn_angle > 0 ? turn_rate : -turn_rate;

				// 360 degree free rotation
				if( m_range >= D180 )
				{
					m_aim = Wrap_Angle( m_aim );
				}

				// Limited rotation range
				else
				{
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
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

			m_vec  = m_pos - m_lpos;
			m_lpos = m_pos;

			v2d off = m_ipos;

			if( m_parent != null )
				off.Rotate( -m_parent.m_rot );

			NME_OSP( tscale );

			// Off screen
			Level_Overrides lo    = app.m_level.m_current.m_overrides;
			float           drng  = m_sub_type.m_detection_range * lo.m_detection_range;
			float           drng2 = drng * 2.0f;

			m_clipped = App.Clip_Screen( m_osp, new v2d(drng, drng) );

			if( m_clipped )
				return;

			// Do nothing if zero time
			if( tscale == 0.0f )
				return;

			if( m_health <= 0.0f )
			{
				if( m_timer.Expired() )
				{
					v2d       bv, ev;
					float     t, scl;
					GFX_Types ex, gl;
					bool      gnd;

					gnd = Ground_Based();
					ex  = gnd ? GFX_Explosion_Back : GFX_Explosion;
					gl  = gnd ? GFX_Glow_Back      : GFX_Glow;
					scl = m_scale * m_scale * m_scale * m_scale * m_scale;
					bv  = new v2d(-m_vec.x, m_vec.y) * 0.75f;

					ev = new v2d( 0, (m_size.x * 0.005f) );
					ev.Rotate( frand()*D360 );

					bv += ev;

					app.Add_Explosion( ex, gl, m_pos, bv, 2, new v2d(1.0f, 1.6f), 0.0f, 0.0025f*scl, new v2d(0.00005f, 0.00005f)*scl, new v2d(0.025f,-1), m_scale );

					t = 1.5f + frand( 0.5f, 6.5f);

					m_timer.Set_Seconds( t );
				}
				return;
			}

			// Error?
			if( m_sub_type == null )
				return;

			float asp = app.m_jwin.Get_Swap_Chain().Get_Aspect();
			float sw  = app.m_level.m_tile_width;
			float sh  = app.m_level.m_tile_width;
			float sx  = app.m_player.m_pos.x -  0.5f        + (0.5f * sw);
			float sy  = app.m_player.m_pos.y - (0.5f / asp) + (0.5f * sh);

			v2d   d;
			float r;
			float a, ad, aad;
			int   lf;

			switch( m_sub_type.m_type )
			{
				case TT_Gatling:
					d = Target_Solution( app.m_player.m_pos, app.m_player.m_vec );
					r = d.Magnitude();
					a = 0.0f;

					if( r < drng2 )
					{
						// Aiming / Getting ready to fire
						if( m_burst.Expired() )
						{
							a   = Wrap_Angle( -Calc_Angle( d.x, -d.y ) + D90 );
							ad  = Angle_Diff( a - m_rot, m_aim );
							aad = Math.Abs( ad );

							// Time to fire?
							if( m_cool.Expired() )
							{
								// Fire if pointing about the correct direction
								if( r < drng )
								{
									if( aad < D4 )
									{
										m_burst.Set_Seconds( m_sub_type.m_custom.x );
										m_cool.Set_Seconds( m_sub_type.m_custom.y );

										m_fvec = d;
										m_fvec.Set_Length( m_sub_type.m_shot_speed );

										m_fangle = Calc_Angle( d.x, d.y );
									}
								}
							}

							// Aim
							Aim( ref tscale, ref a, ref ad, ref aad );
						}

						// Burst fire!!!
						else
						{
							// Time to fire?
							if( m_timer.Expired() )
							{
								// Spread
								if( m_sub_type.m_spread > 0.0f )
								{
									r  = m_fangle;
									r += frand( -m_sub_type.m_spread, m_sub_type.m_spread );

									d  = new v2d( -(float)Math.Sin(r), (float)Math.Cos(r) );
									d *= m_sub_type.m_shot_speed;
								}
								else
								{
									d = m_fvec;
								}

								Fire( d );

								// Sounds
								app.Play( SFX_NME_Shot_1, 0.8f );

								// Reset
								m_timer.Set_Seconds( m_fire_rate );
							}
						}
					}
					break;

				case TT_Pulse:
				case TT_Double:
				case TT_Triple:
					d = Target_Solution( app.m_player.m_pos, app.m_player.m_vec );
					r = d.Magnitude();

					if( r < drng2 )
					{
						a   = Wrap_Angle( -Calc_Angle( d.x, -d.y ) + D90 );
						ad  = Angle_Diff( a - m_rot, m_aim );
						aad = Math.Abs( ad );

						// Fire if pointing about the correct direction
						if( r < drng )
						{
							if( aad < D4 )
							{
								// Time to fire?
								if( m_timer.Expired() )
								{
									// Spread
									if( m_sub_type.m_spread > 0.0f )
									{
										r  = frand( -m_sub_type.m_spread, m_sub_type.m_spread );
										r += a;
										d.y = -(float)Math.Sin( r ) * m_sub_type.m_shot_speed;
										d.x =  (float)Math.Cos( r ) * m_sub_type.m_shot_speed;
									}

									Fire( d );

									// Sounds
									app.Play( SFX_NME_Shot_1, 0.8f );

									// Reset
									m_timer.Set_Seconds( m_fire_rate );
								}
							}
						}

						Aim( ref tscale, ref a, ref ad, ref aad );
					}
					break;

				case TT_Up:
				case TT_Down:
				case TT_Left:
				case TT_Right:
					// ORIGINAL BUG: m_anims is read before the null check below
					lf = m_anims.m_frame;

					if( m_anims != null )
					{
						m_anims.Update( tscale );
					}

					d = app.m_player.m_pos - m_pos;
					r = d.Magnitude();

					// In range
					if( r < drng )
					{
						// Time to fire?
						if( (m_anims.m_frame == 0) && (lf != m_anims.m_frame) )
						{
							Fire( d );

							// Sounds
							app.Play( SFX_NME_Shot_1, 0.8f );

							// Reset
							m_timer.Set_Seconds( m_fire_rate );
						}
					}
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			App app = App.app;

			// Clipped
			if( m_clipped )
				return;

			// Clipped assembly is any
			if( (m_parent != null) && m_parent.m_disable )
				return;

			if( Clipped() )
				return;

			if( m_gfx != null )
			{
				int   f, n;
				v2d   p;
				float r, br;

				p  = m_osp;

				switch( m_sub_type.m_type )
				{
					case TT_Pulse:
					case TT_Gatling:
					case TT_Double:
					case TT_Triple:
						br = (m_parent != null) ? m_parent.m_rot : m_irot;
						r  = Wrap_Angle( (m_rot + m_aim) - (br + m_irot) );
						n  = m_gfx.Get_Num_Cells() - 5;

						if( m_health > 0.0f )
						{
							m_cell = n - (int)((Wrap_Angle(r-D90) / D360 ) * (float)n);
						}
						else
						{
							if( m_cell <= n )
							{
								m_cell = n + 1 + (rand() % 4);

								n = (int)m_sub_type.m_spr_index;

								if( Ground_Based() )
									n += (int)GFX_NME_Turret_Single;
								else
									n += (int)GFX_NME_Turret_Single_b;

								m_gfx = app.m_gfx[ n ];
							}
						}

						f = m_gfx.Add_Frame();
						m_gfx.Set_Frame( f, m_cell, p, m_size, br + m_irot, m_colour, S_Centre );
						break;

					case TT_Up:
					case TT_Down:
					case TT_Left:
					case TT_Right:
						if( m_anims != null )
						{
							m_size.y = -1.0F;
							br = (m_parent != null) ? D180+m_rot : 0.0f;
							m_anims.Render( p, br, m_size, m_colour );
						}
						break;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			App       app = App.app;
			float     oh  = m_health;
			bool      gnd = Ground_Based();
			GFX_Types ex  = gnd ? GFX_Explosion_Back : GFX_Explosion;
			GFX_Types gl  = gnd ? GFX_Glow_Back      : GFX_Glow;

			m_health = 0.0f;

			// Inform parent about demise
			Inform_All();

			// Update exit critea incase it is depending on this object
			app.m_level.Exit_ID_Check( (int)m_id );

			app.Add_Explosion( ex, gl, m_pos, new v2d(0,0), 6, new v2d(0.9f, 1.1f), m_size.x*1.2f, 0.01f, new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), m_scale );
			app.Add_Bonus_Cash( m_pos, m_value );

			app.Add_Score( m_score );

			app.Play_Explosion( 1.0f );

			Drop_Credits();

			app.m_smoke.Add_Emitter( 0.25f, this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
			App   app = App.app;
			float dam = Math.Abs(z.m_damage);
			float oh  = m_health;
			bool  gnd = Ground_Based();

			GFX_Types ex = gnd ? GFX_Explosion_Back : GFX_Explosion;
			GFX_Types sh = gnd ? GFX_Shield_Back    : GFX_Shield;
			GFX_Types gl = gnd ? GFX_Glow_Back      : GFX_Glow;

			if( m_shields > 0.0f )
			{
				m_shields -= dam;

				if( m_shields < 0.0f )
					m_shields = 0.0f;

				app.m_shields.Add( sh, 0.35f, this );
				app.m_explosions.Add( ex, gl, 0.01f, z.m_pos, new v2d(0.025f,-1), -m_vec, m_scale );
			}
			else
			{
				m_health -= dam;

				if( m_health <= 0.0f )
					Kill();
				else
					app.m_explosions.Add( ex, gl, 0.0f, z.m_pos, new v2d(0.025f,-1), -m_vec, m_scale );
			}

			z.m_vec = -m_vec;
			z.Destroy( oh, false, m_vec );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"|c255255000Turret\" \"" + m_name + "\"" );
		}
	}
}
