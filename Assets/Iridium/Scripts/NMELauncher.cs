// --------------------------------------------------------------------------------------------------------------
// Port of NME Launcher.h / NME Launcher.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Launchers
// --------------------------------------------------------------------------------------------------------------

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

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Launcher_Types
	{
		public string m_name;
		public uint   m_spr_index;
		public float  m_size;
		public float  m_csize;
		public float  m_health;
		public float  m_shield;

		public uint   m_value;
		public uint   m_score;

		public float  m_fire_rate;
		public float  m_detection_range;

		public float  m_shot_damge;
		public float  m_shot_duration;
		public float  m_shot_damp;
		public float  m_shot_speed;
		public float  m_shot_size;

		public NME_Launcher_Types()
		{
			m_name      = null;
			m_spr_index = 0;
			m_size      = 0.0f;
			m_csize     = 0.0f;
			m_health    = 0.0f;
			m_shield    = 0.0f;
			m_value     = 0;
			m_score     = 0;

			m_fire_rate = 0.0f;
			m_detection_range = 0.0f;

			m_shot_damge = 0.0f;
			m_shot_duration = 0.0f;
			m_shot_speed = 0.0f;
			m_shot_size = 0.0f;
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

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shield = (float)atof( buf );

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

			// Damage
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_damge = (float)atof( buf );

			// Duration
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_duration = (float)atof( buf );

			// Dampening
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_damp = (float)atof( buf );

			// Speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_speed = (float)atof( buf );

			// Size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_size = (float)atof( buf );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Apply( NME_Launcher launch )
		{
			App app = App.app;

			launch.m_sub_type = this;

			uint idx = m_spr_index << 1;

			if( launch.m_parent != null )
				idx++;

			launch.m_isize     =
			launch.m_size      = new v2d( m_size, -1 );
			launch.m_col_rad   = m_csize;

			launch.m_zduration = m_shot_duration;
			launch.m_zdamp     = m_shot_damp;
			launch.m_zsize.x   = m_shot_size;

			launch.m_score     = m_score;
			launch.m_value     = m_value;

			// Difficulty scale
			switch( app.m_gmode )
			{
				case GM_Easy:
					launch.m_max_health      =
					launch.m_health          = m_health * 0.7f;
					launch.m_shields         = m_shield * 0.7f;
					launch.m_fire_rate       = m_fire_rate * 3.0f;
					launch.m_detection_range = m_detection_range  * 0.7f;
					launch.m_zdamage         = m_shot_damge * 0.45f;
					launch.m_zspeed          = m_shot_speed * 0.8f;
					break;

				case GM_Normal:
				case GM_Speed:
					launch.m_max_health      =
					launch.m_health          = m_health * 0.75f;
					launch.m_shields         = m_shield * 0.75f;
					launch.m_fire_rate       = m_fire_rate * 2.0f;
					launch.m_detection_range = m_detection_range  * 0.75f;
					launch.m_zdamage         = m_shot_damge * 0.5f;
					launch.m_zspeed          = m_shot_speed * 0.85f;
					break;

				case GM_Hard:
					launch.m_max_health      =
					launch.m_health          = m_health;
					launch.m_shields         = m_shield;
					launch.m_fire_rate       = m_fire_rate;
					launch.m_detection_range = m_detection_range;
					launch.m_zdamage         = m_shot_damge;
					launch.m_zspeed          = m_shot_speed;
					break;
			}

			// Apply level scale
			Level_Overrides lo = app.m_level.m_current.m_overrides;

			launch.m_health          *= lo.m_health;
			launch.m_shields         *= lo.m_shield;
			launch.m_detection_range *= lo.m_detection_range;
			launch.m_fire_rate       *= lo.m_fire_rate;
			launch.m_zdamage         *= lo.m_damage;
			launch.m_score            = (uint)(launch.m_score * lo.m_score);

			launch.m_max_health = launch.m_health;
		}
	}

	// ==============================================================================================================
	public class NME_Launcher : NME
	{
		public NME_Launcher_Types m_sub_type;
		public float              m_detection_range;
		public bool               m_locking_target;

		public float              m_zdamage, m_zduration, m_zdamp, m_zspeed;
		public v2d                m_zsize;

		public Sprite             m_pre;

		public NME_Launcher()
		{
			App app = App.app;

			m_type            = O_NME_Launcher;
			m_sub_type        = null;
			m_max_health      =
			m_health          = 10.0f;
			m_isize           =
			m_size            = new v2d( 1.0f / (float)(app.m_level.m_tos_h >> 1), -1.0f );
			m_col_rad         = m_size.x * 0.75f;
			m_fire_rate       = 3.5f;
			m_detection_range = 0.75f;
			m_locking_target  = false;
			m_bonus           = B_Money;

			m_score           = 500;

			m_zdamage         = 1.0f;
			m_zduration       = 10.0f;
			m_zdamp           = 0.975f;
			m_zspeed          = 0.0004f;
			m_zsize           = new v2d( 0.035f,-1.0f );

			m_pre             = null;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init( Object parent, string type_name, v2d pos, float rot, v2d size, uint id, float scale, uint drop_credits )
		{
			App    app = App.app;
			string buf;
			int    idx = 0;
			uint   l   = (uint)type_name.Length;
			CFile.Get_String( type_name, l, idx++, out buf, 64, CF_Mode.CFM_Standard );
			NME_Launcher_Types type = app.m_nme.Find_Launcher( buf );

			if( type == null )
			{
				App.Error( false, "Unrecognised Launcher Type! OId = " + (int)id );
				return( false );
			}

			// Read parameters if any
			while( CFile.Get_String( type_name, l, idx++, out buf, 64, CF_Mode.CFM_Standard ) != 0 )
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

			m_parent       = parent;
			m_gfx          = app.m_gfx[ (m_parent != null) ? GFX_NME_Pilon2      : GFX_NME_Pilon      ];
			m_pre          = app.m_gfx[ (m_parent != null) ? GFX_NME_Homer_Back2 : GFX_NME_Homer_Back ];
			m_ipos         =
			m_pos          = pos;
			m_irot         =
			m_rot          = rot;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;

			type.Apply( this );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( v2d p, v2d sz, TMX_Object_Ex obj )
		{
			// Tile centring
			p += (sz * 0.5f);

			return( Init( null, obj.m_type, p, obj.m_rot, sz, obj.m_id, obj.m_scale, obj.m_drop_credits ) );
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

			NME_OSP( tscale );

			// Do nothing if zero time
			if( tscale == 0.0f )
			{
				return;
			}

			if( m_health <= 0.0f )
			{
				if( m_timer.Expired() )
				{
					float     t, scl;
					GFX_Types ex, gl;

					ex  = (m_parent != null) ? GFX_Explosion : GFX_Explosion_Back;
					gl  = (m_parent != null) ? GFX_Glow      : GFX_Glow_Back;
					scl = m_scale * m_scale * m_scale * m_scale * m_scale;

					app.Add_Explosion( ex, gl, m_pos, new v2d(-m_vec.x, m_vec.y)*0.75f, 2, new v2d(1.0f, 1.6f), 0.0f, 0.0025f*scl, new v2d(0.00005f, 0.00005f)*scl, new v2d(0.025f,-1), m_scale );

					t = 1.5f + frand( 0.5f, 6.5f);

					m_timer.Set_Seconds( t );
				}
				return;
			}

			// Editor pause
			if( app.m_disable )
				return;

			// Off screen
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_detection_range,m_detection_range) );

			if( m_clipped )
				return;

			v2d   d;
			float r;

			d = m_pos - app.m_player.m_pos;
			r = d.Magnitude();

			if( r < m_detection_range )
			{
				if( m_locking_target )
				{
					if( m_timer.Expired() )
					{
						// Launch!!!!
						Zap z = app.m_weapons.Get();

						app.Play( SFX_NME_Launcher, 1.0f );

						if( z != null )
						{
							z.m_mode     = Z_NME;
							z.m_damage   = m_zdamage;
							z.m_type     = Z_Homing;
							z.m_target   = app.m_player;
							z.m_gfx      = app.m_gfx[ GFX_NME_OrbOrange ];
							z.m_clr      = RGBA.WHITE;
							z.m_frame    = 0;
							z.m_duration = m_zduration;
							z.m_ltime    = 0.0f;
							z.m_timer.Set_Seconds( z.m_duration );

							z.m_rot   = 0.0f;
							z.m_pos   = m_pos;
							z.m_size  = m_zsize;
							z.m_vec   = m_vec;

							z.m_damp  = m_zdamp;
							z.m_spd   = m_zspeed;

							m_locking_target = false;
						}

						// Reset
						m_timer.Set_Seconds( m_fire_rate );
					}
				}
				else
				{
					m_locking_target = true;
					m_timer.Set_Seconds( m_fire_rate );

					app.Play( SFX_NME_Lockon, 1.0f );
				}
			}
			else
			{
				m_locking_target = false;
			}

			m_vec = m_pos - m_lpos;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			App app = App.app;

			// Clipped
			if( m_clipped )
				return;

			// Clipped assembly if any
			if( (m_parent != null) && m_parent.m_disable )
				return;

			if( m_gfx != null )
			{
				int    f;
				v2d    sz;
				Sprite s;
				float  scl, t;
				RGBA   clr;

				m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

				if( m_clipped )
					return;

				if( m_health > 0.0f )
				{
					// Pilon base graphic
					s = m_gfx;
					f = s.Add_Frame();
					s.Set_Frame( f, 0, m_osp, m_size, m_rot, m_colour, S_Centre );

					// Pre launch missile
					s   = m_pre;
					scl = m_timer.Percent_Elapsed();
					if( s != null )
					{
						if( scl > 0.5f )
						{
							t = (scl - 0.5f) * 2.0f;

							f   = s.Add_Frame();
							clr = new RGBA(1.0f,1.0f,1.0f,t);
							s.Set_Frame( f, 0, m_osp, m_zsize, 0.0f, clr, S_Centre );

						}
					}

					// Glow Effect
					sz  = new v2d(0.25f,0.25f) * scl;
					s   = app.m_gfx[ GFX_Glow ];
					f   = s.Add_Frame();
					s.Set_Frame( f, 0, m_osp, sz, 0.0f, new RGBA(1,0,0,0.25f), S_Centre );
				}
				else
				{
					s = m_gfx;
					f = s.Add_Frame();
					s.Set_Frame( f, 1, m_osp, m_size, m_rot, m_colour, S_Centre );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			App       app = App.app;
			bool      gnd = Ground_Based();
			GFX_Types ex  = gnd ? GFX_Explosion_Back : GFX_Explosion;
			GFX_Types gl  = gnd ? GFX_Glow_Back      : GFX_Glow;

			m_health = 0.0f;

			// Inform parent about demise
			Inform_All();

			app.m_shockwaves.Add( GFX_Shockwave, 0.4f, m_pos, new v2d(0,0), m_size*2.5f, m_scale );

			// Update exit critea incase it is depending on this object
			app.m_level.Exit_ID_Check( (int)m_id );

			app.Add_Explosion( ex, gl, m_pos, new v2d(0,0), 6, new v2d(0.9f, 1.1f), m_size.x*1.8f, 0.01f, new v2d(0.00025f, 0.00125f), new v2d(0.1f,-1), m_scale );
			app.Add_Bonus_Cash( m_pos, m_value );

			app.Add_Score( m_score );

			Drop_Credits();

			app.Play_Explosion( 1.0f );
			app.m_smoke.Add_Emitter( 0.25f, this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
			App   app = App.app;
			float oh  = m_health;
			bool  gnd = Ground_Based();

			GFX_Types ex = gnd ? GFX_Explosion_Back : GFX_Explosion;
			GFX_Types sh = gnd ? GFX_Shield_Back    : GFX_Shield;
			GFX_Types gl = gnd ? GFX_Glow_Back      : GFX_Glow;

			if( m_shields > 0.0f )
			{
				m_shields -= z.m_damage;

				if( m_shields < 0.0f )
					m_shields = 0.0f;

				app.m_shields.Add( sh, 0.35f, this );
				app.m_explosions.Add( ex, gl, 0.01f, z.m_pos, new v2d(0.025f,-1), new v2d(0.0f, 0.0f), m_scale );
			}
			else
			{	m_health -= z.m_damage;

				if( m_health <= 0.0f )
					Kill();
				else
					app.m_explosions.Add( ex, gl, 0.01f, z.m_pos, new v2d(0.025f,-1), new v2d(0.0f, 0.0f), m_scale );
			}

			z.Destroy( oh, false, m_vec );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"|c255000255Launcher\" \"" + m_name + "\"" );
		}
	}
}
