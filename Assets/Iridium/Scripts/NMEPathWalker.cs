// --------------------------------------------------------------------------------------------------------------
// Port of NME Path Walker.h / NME Path Walker.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Path Walker / Simple NME attack patterns
// --------------------------------------------------------------------------------------------------------------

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

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Craft_Types
	{
		public string m_name;					// Name
		public uint   m_spr_index;				// Sprite page index
		public float  m_size;					// visible size
		public float  m_csize;					// Player shot shot radius
		public float  m_coll;					// player not shot collsion radius
		public float  m_health;					// Health
		public float  m_shields;				// Shields if any
		public float  m_speed;					// Speed
		public uint   m_value;					// Money drop value
		public uint   m_score;					// Score for destroying
		public BType  m_bonus;					// Bonus to drop if any

		public float  m_detection_range;		// Max range it shoots at player
		public float  m_fire_rate;				// Fire rate
		public float  m_fire_chance;			// Fire chance
		public float  m_spread;					// Shot spread / inacuracy

		public float  m_shot_damge;				// Shot damage
		public float  m_shot_duration;			// How longf before shot disipates
		public float  m_shot_speed;				// Shot speed
		public float  m_shot_size;				// Shot speed

		public NME_Craft_Types()
		{
			m_name      = null;
			m_spr_index = 0;
			m_size      = 0.0f;
			m_csize     = 0.0f;
			m_health    = 0.0f;
			m_shields   = 0.0f;
			m_speed     = 0.0f;
			m_value     = 0;
			m_bonus     = B_Unknown;

			m_detection_range = 0.0f;
			m_fire_rate       = 0.0f;
			m_fire_chance     = 1.0f;
			m_spread          = 0.0f;

			m_shot_damge    = 0.0f;
			m_shot_duration = 0.0f;
			m_shot_speed    = 0.0f;
			m_shot_size     = 0.0f;

			m_coll = 0.0f;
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

			// Visual size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_size = (float)atof( buf );

			// Collision vs shots
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_csize = (float)atof( buf );

			// Collision vs player
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_coll = (float)atof( buf );

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shields = (float)atof( buf );

			// Speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_speed = (float)atof( buf );

			// Detection range
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_detection_range = (float)atof( buf );

			// Fire rate
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_fire_rate = (float)atof( buf );

			// Fire chance
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_fire_chance = (float)atof( buf );

			// Shot spread
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_spread = (float)atof( buf );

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
		public void Apply( NME_Path_Walker walker )
		{
			App app = App.app;

			walker.Add_Anim( app.m_gfx[ (uint)GFX_NME_Scorpion + m_spr_index ], 0.033f, 0 );

			walker.m_isize      =
			walker.m_size       = new v2d( m_size, -1 );
			walker.m_col_rad    = m_csize;
			walker.m_score      = (uint)m_value;
			walker.m_bonus      = m_bonus;
			walker.m_value      = m_value;

			// Difficulty scale
			switch( app.m_gmode )
			{
				case GM_Easy:
					walker.m_max_health =
					walker.m_ihealth    = m_health * 0.7f;
					walker.m_shields    = m_shields * 0.7f;
					walker.m_fire_rate  = m_fire_rate * 3.0f;
					break;

				case GM_Normal:
				case GM_Speed:
					walker.m_max_health =
					walker.m_ihealth    = m_health * 0.75f;
					walker.m_shields    = m_shields * 0.75f;
					walker.m_fire_rate  = m_fire_rate * 2.0f;
					break;

				case GM_Hard:
					walker.m_max_health =
					walker.m_ihealth    = m_health;
					walker.m_shields    = m_shields;
					walker.m_fire_rate  = m_fire_rate;
					break;
			}

			walker.m_health = walker.m_ihealth;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool In_Range( v2d p1, v2d p2 )
		{
			v2d   d;
			float r;

			d = p1 - p2;
			// sqrt optimisation
			r = d.Magnitude2();

			if( r < (m_detection_range * m_detection_range) )
			{
				return( true );
			}

			return( false );
		}
	}

	// ==============================================================================================================
	public class NME_Form
	{
		public NME_Craft_Types m_type;
		public v2d             m_offset_xz;
		public float           m_offset_s;

		public NME_Form()
		{
			m_type      = null;
			m_offset_xz = new v2d(0,0);
			m_offset_s  = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load( CFile f, NME_Formation parent )
		{
			string buf, tmp;
			uint   i;
			int    p;

			p = 0;

			// ORIGINAL BUG: p is not reset when a line is skipped, so a comment line shifts the column read
			while( f.Get_Line( out buf, 256 ) != 0 )
			{
				i = (uint)buf.Length;

				if( CFile.Get_Str( buf, i, p++, out tmp, 256, false ) == 0 )
					continue;

				if( (tmp.Length >= 2) && (tmp[0] == '/') && (tmp[1] == '/') )
					continue;

				m_type = App.app.m_nme.Find_Craft( tmp );
				if( m_type == null )
					App.Error( true, "Unable to find craft type \"" + tmp + "\" in formation \"" + parent.m_name + "\"\n" );

				CFile.Get_Str( buf, i, p++, out tmp, 256, false );
				m_offset_s = (float)atof( tmp );

				CFile.Get_Str( buf, i, p++, out tmp, 256, false );
				m_offset_xz.x = (float)atof( tmp );

				CFile.Get_Str( buf, i, p++, out tmp, 256, false );
				m_offset_xz.y = (float)atof( tmp );

				break;
			}
		}
	}

	// ==============================================================================================================
	public class NME_Formation
	{
		public string     m_name;
		public uint       m_size;
		public NME_Form[] m_data;

		public NME_Formation()
		{
			m_name = null;
			m_size = 0;
			m_data = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load( CFile f )
		{
			string buf, tmp;
			uint   i;

			while( f.Get_Line( out buf, 256 ) != 0 )
			{
				i = (uint)buf.Length;

				if( CFile.Get_Str( buf, i, 0, out tmp, 256, false ) == 0 )
					continue;

				if( (tmp.Length >= 2) && (tmp[0] == '/') && (tmp[1] == '/') )
					continue;

				m_name = tmp;

				CFile.Get_Str( buf, i, 1, out tmp, 256, false );
				m_size = (uint)atoi( tmp );
				m_data = new NME_Form [ m_size ];
				for( uint j=0; j<m_size; j++ )
					m_data[ j ] = new NME_Form();
				break;
			}

			if( m_data != null )
				for( i=0; i<m_size; i++ )
					m_data[i].Load( f, this );
		}
	}

	// ==============================================================================================================
	public class NME_Formations
	{
		public uint            m_total;
		public NME_Formation[] m_data;

		public NME_Formations()
		{
			m_total = 0;
			m_data  = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load()
		{
			CFile f = new CFile();

			if( !f.Load( "data/formations.txt" ) )
				App.Error( true, "Unable to load the formations database!!!\n");

			string buf, tmp;
			uint   i;

			while( f.Get_Line( out buf, 256 ) != 0 )
			{
				i = (uint)buf.Length;

				if( CFile.Get_Str( buf, i, 0, out tmp, 256, false ) == 0 )
					continue;

				if( (tmp.Length >= 2) && (tmp[0] == '/') && (tmp[1] == '/') )
					continue;

				m_total = (uint)atoi( tmp );
				m_data  = new NME_Formation [ m_total ];
				for( uint j=0; j<m_total; j++ )
					m_data[ j ] = new NME_Formation();
				break;
			}

			if( m_data != null )
				for( i=0; i<m_total; i++ )
					m_data[i].Load( f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public NME_Formation Find( string name )
		{
			for( uint i=0; i<m_total; i++ )
				if( (m_data[i].m_name != null) && (string.CompareOrdinal(m_data[i].m_name, name) == 0) )
					return( m_data[i] );

			return( null );
		}
	}

	// ==============================================================================================================
	public class NME_Path_Walker : NME
	{
		public NME_Craft_Types m_craft_type;
		public v2d             m_target, m_aim, m_offset;
		public float           m_ispos, m_spos;
		public bool            m_drop_cash;
		public float           m_ihealth;

		public NME_Path_Walker()
		{
			m_type       = O_NME_Path_Walker;

			m_craft_type = null;

			m_target     =
			m_aim        =
			m_offset     = new v2d(0,0);
			m_ispos      =
			m_spos       = 0.0f;
			m_drop_cash  = false;

			m_max_health =
			m_health     = 0.2f;
			m_fire_rate  = 2.0f;

			// Extra overides
			m_score      = 100;
			m_bonus      = B_Unknown;
			m_vec        = new v2d(0,0);
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Craft_Type( NME_Craft_Types craft_type )
		{
			if( craft_type != null )
			{
				m_craft_type = craft_type;

				m_craft_type.Apply( this );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Worth_A_Shot()
		{
			App app = App.app;

			// Time to fire?
			if( m_timer.Expired() )
			{
				// In range?
				if( m_craft_type.In_Range( m_pos, app.m_player.m_pos ) )
				{
					// Take a chance?
					if( frand() < m_craft_type.m_fire_chance )
					{
						// Valid intersection?
						float spd = m_craft_type.m_shot_speed * app.m_level.m_current.m_overrides.m_shot_speed;

						// Note: the C++ writes m_aim through a pointer, Interception_Point only sets it on success
						if( v2d.Interception_Point( app.m_player.m_pos, app.m_player.m_vec, m_pos, spd, out v2d aim ) )
						{
							m_aim = aim;
							return( true );
						}
					}

					// Stop race conbdiotion causing almost imediate fire
					m_timer.Set_Seconds( m_fire_rate );
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
		{
			App app = App.app;

			if( m_clipped )
				return;

			// Valid?
			if( m_craft_type == null )
				return;

			// Alive?
			if( m_health <= 0.0f )
				return;

			// Editor paused
			if( app.m_disable )
			{
				NME_OSP( tscale );
				return;
			}

			m_vec  = m_pos - m_lpos;
			m_lpos = m_pos;

			// Fire
			if( Worth_A_Shot() )
			{
				Zap z = app.m_weapons.Get();

				if( z != null )
				{
					v2d d, v;
					d = m_aim - m_pos;

					z.m_mode     = Z_NME;
					z.m_damage   = m_craft_type.m_shot_damge;
					z.m_type     = Z_Enemy;
					z.m_gfx      = app.m_gfx[ GFX_NME_Shot ];
					z.m_clr      = RGBA.WHITE;
					z.m_frame    = 0;
					z.m_duration = m_craft_type.m_shot_duration;
					z.m_timer.Set_Seconds( z.m_duration );

					d.Normalise();
					z.m_vec   = d * m_craft_type.m_shot_speed * app.m_level.m_current.m_overrides.m_shot_speed;

					v = d * app.m_level.m_tile_width;

					z.m_pos   = m_pos + v;
					z.m_rot   = -(Calc_Angle( v.x, v.y ) - D90);
					z.m_size  = new v2d( m_craft_type.m_shot_size,-1.0f );


					// Glow Effect
					Sprite s = app.m_gfx[ GFX_Glow ];
					int    f = s.Add_Frame();
					float  r = frand( 0.075f, 0.1f );
					s.Set_Frame( f, 0, m_osp, new v2d(r,r), 0.0f, RGBA.RED, S_Centre );

					app.Play( SFX_NME_Shot_1, 0.8f );
				}

				// Reset
				m_timer.Set_Seconds( m_fire_rate );
			}

			// Check for player collsions
			Player_Coll();

			// Animate
			if( m_anims != null )
				m_anims.Update( tscale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			if( m_clipped )
				return;

			if( m_health > 0.0f )
			{
				m_size.y = -1;

				// Render
				if( m_anims != null )
					m_anims.Render( m_osp, m_rot, m_size, m_colour );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			App app = App.app;

			m_health = 0.0f;

			// Do NOT Inform anyone as these auto respawn on looping :p

			if( (rand() % 100) < 10 )
			{
				app.Add_Bonus_Health( m_pos, 0.5f );
			}

			app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, new v2d(-m_vec.x, m_vec.y)*0.75f, 4, new v2d(0.9f, 1.1f), m_size.x*1.25f, 0.01f, new v2d(0.00025f, 0.00125f), m_size, m_scale );
			app.Add_Score( m_score );
			app.Play_Explosion( 1.0f );

			if( m_drop_cash && (m_value > 0) )
			{
				app.Add_Bonus_Cash( m_pos, m_value );
			}

			Drop_Credits();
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
			float dam = Math.Abs(z.m_damage);
			float oh  = m_health;
			v2d   v   = new v2d( -m_vec.x, m_vec.y );

			Damage( dam );

			App.app.m_explosions.Add( GFX_Explosion, GFX_Glow, 0.01f, z.m_pos, new v2d(0.025f,-1), v, m_scale );

			z.Destroy( oh, false, m_vec );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Path_Walker\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Player_Coll()
		{
			App    app = App.app;
			v2d    v;
			float  d, d2, r;
			Player p;

			p = app.m_player;
			r = p.m_size.x * 0.5f;

			if( (m_health <= 0.0f) || (p.m_health <= 0.0f) )
			{
				return;
			}

			if( m_craft_type.m_coll > 0.0f )
			{
				v = p.m_pos - m_pos;
				d = v.Magnitude2();

				if( app.m_player.m_invulnerable && (d < 0.001f) )
				{
					Kill();
				}
				else
				{
					d2 = m_craft_type.m_coll * m_craft_type.m_coll;

					if( d < d2 )
					{
						d = (float)Math.Sqrt(d) - r - m_craft_type.m_coll;

						if( d <= 0.0f )
						{
							v *= 0.1f;

							app.m_explosions.Add( GFX_Explosion, GFX_Glow, 0.01f, m_pos-v, new v2d(0.025f,-1), -m_vec, m_scale );

							p.Damage( m_size.x * 4.0f );

							v.Set_Length( 0.005f );
							v.y *= 0.6f;

							p.m_vec += v;

							Damage( p.m_health + p.m_shield );

							if( (m_health <= 0.0f) || (p.m_health <= 0.0f) )
							{
								return;
							}
						}
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override uint Get_Value()
		{
			return( m_craft_type.m_value );
		}
	}

	// ==============================================================================================================
	public class NME_Path : NME
	{
		public bool              m_active;
		public Spline2           m_spline = new Spline2();
		public float             m_slen, m_unit;
		public new Timer         m_timer  = new Timer();	// Hides Object::m_timer like the C++ member

		public NME_Craft_Types   m_craft_type;

		public uint              m_num_children;
		public NME_Path_Walker[] m_children;

		public float             m_length;
		public bool              m_loop;
		public bool              m_reverse;

		// Delayed allocation
		public bool              m_delayed;
		public uint              m_delayed_by_id;
		public Object            m_delayed_by;
		public Timer             m_delayed_timer = new Timer();

		// Disable
		public bool              m_disabled;
		public uint              m_disabled_by_id;
		public Object            m_disabled_by;

		// Grouping
		public float             m_child_gap;
		public uint              m_batch_count;
		public uint              m_batch_size;
		public NME_Formation     m_formation;

		// Extents
		public float             m_left_edge, m_right_edge;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public NME_Path()
		{
			m_type         = O_NME_Path;

			m_num_children = 0;
			m_children     = null;

			m_active = false;
			m_slen   =
			m_unit   = 0.0f;

			m_craft_type = null;

			m_num_children = 0;
			m_children = null;

			m_length  = 0.0f;
			m_loop    = false;
			m_reverse = false;

			m_delayed       = false;
			m_delayed_by_id = 0;
			m_delayed_by    = null;
			m_delayed_timer.Reset();

			m_disabled       = false;
			m_disabled_by_id = 0;
			m_disabled_by    = null;

			m_child_gap = 0.0f;
			m_batch_count =
			m_batch_size = 0;
			m_formation = null;

			m_left_edge = float.MaxValue;
			m_right_edge = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( TMX_Object_Ex obj )
		{
			App app = App.app;

			if( obj.m_poly.m_count == 0 )
			{
				App.Error( false, "Paths require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			int    i;
			uint   id;
			float  delay_seconds, duration;
			Object delay_object, disable_object;
			string buf;

			Clear();

			m_active = true;
			i        = 0;

			uint  batch_cnt, batch_size;
			float child_gap;

			if( CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, i++, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
				App.Error( false, "Paths require a total duration in seconds\n" );
			duration = (float)atof( buf );

			if( CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, i++, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
				App.Error( false, "Paths require a batch count setting\n" );
			batch_cnt = (uint)atoi( buf );

			if( CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, i++, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
				App.Error( false, "Paths require a batch size setting\n" );
			batch_size = (uint)atoi( buf );

			if( CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, i++, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
				App.Error( false, "Paths require a batch gap size setting\n" );
			child_gap = (float)atof( buf );

			// Delayed activation :p
			delay_object  = null;
			delay_seconds = 0.0f;

			CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, i++, out buf, 256, CF_Mode.CFM_Standard );
			m_craft_type = app.m_nme.Find_Craft( buf );

			// Default paramter values
			delay_seconds  = 0.0f;
			id             = 0xffffffff;
			delay_object   = null;
			disable_object = null;

			// Read parameters if any
			while( CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, i++, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
			{
				switch( buf[0] )
				{
					case 'l':
					case 'L':
						m_loop = true;
						break;

					case 't':
					case 'T':
						delay_seconds = (float)atof( buf.Substring(1) );
						break;

					case 'o':
					case 'O':
						m_delayed_by_id = (uint)atoi( buf.Substring(1) );
						break;

					case 'd':
					case 'D':
						m_disabled_by_id = (uint)atoi( buf.Substring(1) );
						break;

					case 'r':
					case 'R':
						m_reverse = true;
						break;

					case 'h':
					case 'H':
						if( app.m_gmode != GM_Hard )
							return( false );
						break;
				}
			}

			Setup_Spline( obj.m_poly, m_loop, m_reverse );
			Setup_Edges();
			Setup_Children( child_gap, batch_cnt, batch_size, delay_object, delay_seconds, disable_object );

			m_timer.Set_Seconds( duration );
			m_id  = obj.m_id;

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup_Formation( TMX_Object_Ex obj )
		{
			App app = App.app;

			if( obj.m_poly.m_count == 0 )
			{
				App.Error( false, "Paths require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			int           i;
			uint          id;
			float         delay_seconds;
			Object        delay_object, disable_object;
			string        buf;
			NME_Formation formation;

			Clear();

			m_active = true;
			i        = 0;

			uint  l, batch_cnt;
			float duration;

			l = (uint)obj.m_type.Length;

			if( CFile.Get_String( obj.m_type, l, i++, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
				App.Error( false, "Paths require a total duration in seconds\n" );
			duration = (float)atof( buf );

			if( CFile.Get_String( obj.m_type, l, i++, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
				App.Error( false, "Paths require a batch count setting\n" );
			batch_cnt = (uint)atoi( buf );

			if( CFile.Get_String( obj.m_type, l, i++, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
				App.Error( false, "Missing formation link name setting\n" );
			formation = app.m_nme.m_formation.Find( buf );

			// Delayed activation :p
			delay_object  = null;
			delay_seconds = 0.0f;

			// Default paramter values
			delay_seconds  = 0.0f;
			id             = 0xffffffff;
			delay_object   = null;
			disable_object = null;

			// Read parameters if any
			while( CFile.Get_String( obj.m_type, l, i++, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
			{
				switch( buf[0] )
				{
					case 'l':
					case 'L':
						m_loop = true;
						break;

					case 't':
					case 'T':
						delay_seconds = (float)atof( buf.Substring(1) );
						break;

					case 'o':
					case 'O':
						id           = (uint)atoi( buf.Substring(1) );
						delay_object = app.Find_Object( id );
						break;

					case 'd':
					case 'D':
						id             = (uint)atoi( buf.Substring(1) );
						disable_object = app.Find_Object( id );
						break;

					case 'r':
					case 'R':
						m_reverse = true;
						break;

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

			Setup_Spline( obj.m_poly, m_loop, m_reverse );
			Setup_Edges();
			Setup_Children( batch_cnt, formation, delay_object, delay_seconds, disable_object );

			m_timer.Set_Seconds( duration );
			m_id  = obj.m_id;

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			m_active = false;
			m_slen   =
			m_unit   = 0.0f;

			m_delayed    = false;
			m_delayed_by = null;
			m_delayed_timer.Reset();

			m_num_children = 0;
			m_children     = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clip_Children()
		{
			for( uint i=0; i<m_num_children; i++ )
				if( m_children[ i ] != null )
					m_children[ i ].m_clipped = true;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
		{
			App app = App.app;

			// Editor pause
			if( app.m_disable )
				return;

			// Any delayed activity ?
			if( m_delayed )
			{
				// Start if the timer has run out?
				if( (m_delayed_by == null) && m_delayed_timer.Expired() )
					Delayed_Start();

				m_clipped = true;
				Clip_Children();
				return;
			}

			// Clip
			if( (app.m_player.m_pos.x < m_left_edge) || (app.m_player.m_pos.x > m_right_edge) )
			{
				m_clipped = true;
				Clip_Children();
				return;
			}

			m_clipped = false;

			// Directly update children
			uint            i;
			v2d             vec;
			NME_Path_Walker n;

			for( i=0; i<m_num_children; i++ )
			{
				// ORIGINAL BUG: children removed via Remove() are set to NULL and then dereferenced here
				n = m_children[ i ];

				if( m_timer.Expired() )
					m_timer.Restart();

				float pct = m_timer.Percent_Elapsed();
				float off = pct - n.m_spos;

				if( off >= 1.0f)
					off -= 1.0f;

				if( off <  0.0f)
					off += 1.0f;

				if( off < 0.05f )
				{
					if( n.m_health <= 0.0f )
					{
						if( !m_loop )
						{
							if( m_disabled )
							{
								n.m_health = 0.0f;
							}
							else
							{
								n.m_osp = new v2d(-1,-1);
								n.m_craft_type.Apply( n );
							}
						}
					}
				}

				// Get base position
				m_spline.Get_Position_Linear( off, ref n.m_pos );

				// Is this on or nearly on the screen
				n.m_osp  = app.Get_OSP( n.m_pos, n.m_scale );
				n.m_osp += new v2d(0.5f,0.5f);

				n.m_clipped = App.Clip_Screen( n.m_osp, new v2d(0.5f,0.5f) );

				// Yes so calc 2nd spline poisition and angle
				if( !n.m_clipped )
				{
					// Find target heading
					m_spline.Get_Position_Linear( off+m_unit, ref n.m_target );

					// Calc facing
					vec    = n.m_pos - n.m_target;
					n.m_rot = Calc_Angle( vec.x, vec.y ) - D90;

					// Build offset vcector
					vec = n.m_offset;
					vec.Rotate( -n.m_rot );

					// Apply it
					n.m_pos    += vec;
					n.m_target += vec;

					// Recalc due to offset
					n.m_osp  = app.Get_OSP( n.m_pos, n.m_scale );
					n.m_osp += new v2d(0.5f,0.5f);
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
			// Waiting for a special object to start path?
			if( m_delayed && (nme == m_delayed_by) )
			{
				Delayed_Start();
				return;
			}

			// Waiting for a special object to stop path?
			if( !m_disabled && (nme == m_disabled_by) )
			{
				m_disabled = true;
				return;
			}

			for( uint i=0; i<m_num_children; i++ )
			{
				if( m_children[i] == nme )
				{
					m_children[i] = null;
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delayed_Start()
		{
			m_delayed = false;

			Setup_Children( m_child_gap, m_batch_count, m_batch_size, null, 0.0f, m_disabled_by );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Spline( Poly src, bool loop, bool reverse )
		{
			m_slen = NMEUtil.Make_Spline( src, loop, m_spline, ref m_unit, reverse );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Find extents so we can clip the entire path
		public void Setup_Edges()
		{
			float step, sloc;
			uint  i;
			v2d   pos = new v2d(0,0);	// Note: uninitialised in the C++, always written below

			m_left_edge  = float.MaxValue;
			m_right_edge = 0.0f;
			step         = 1.0f / 100.0f;
			sloc         = 0.0f;

			for( i=0; i<100; i++ )
			{
				m_spline.Get_Position_Linear( sloc, ref pos );

				if( pos.x < m_left_edge )
					m_left_edge = pos.x;

				if( pos.x > m_right_edge )
					m_right_edge = pos.x;

				sloc += step;
			}

			// Add abit extra
			m_left_edge  -= 1.0f;
			m_right_edge += 1.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Children( uint batch_count, NME_Formation formation, Object delayed_by, float delay_start, Object disabled_by )
		{
			App app = App.app;

			if( batch_count == 0    ) return;
			if( formation   == null ) return;

			// Store for later use :p
			if( disabled_by != null )
			{
				m_disabled_by = disabled_by;
				m_disabled_by.Inform_Add( this );
			}

			// Store for later setup :p
			if( (delayed_by != null) || (delay_start > 0.0f) )
			{
				m_delayed = true;

				// Condition 1
				if( delayed_by != null )
				{
					m_delayed_by = delayed_by;
					m_delayed_by.Inform_Add( this );
				}

				// Condition 2
				m_delayed_timer.Set_Seconds( delay_start );

				// Parameters
				m_formation = formation;
				return;
			}

			// Setup now :D
			uint            b,c,i,nc,path_frame_start;

			float           batch_gap;
			NME_Path_Walker n;
			NME_Form        form;

			nc               =
			path_frame_start = 0;
			batch_gap        = 1.0f / batch_count;

			m_formation      = formation;
			m_num_children   = m_formation.m_size * batch_count;
			m_children       = new NME_Path_Walker [ m_num_children ];

			for( b=0, i=0; b<batch_count; b++ )
			{
				for( c=0; c<m_formation.m_size; c++ )
				{
					form = m_formation.m_data[c];

					n = m_children[ i++ ] = new NME_Path_Walker();

					n.Set_Craft_Type( form.m_type );
					nc = (uint)n.m_anims.m_gfx.Get_Num_Cells();

					n.m_ispos  =
					n.m_spos   = (b * batch_gap) + (form.m_offset_s * m_unit);
					n.m_parent = this;

					m_spline.Get_Position_Linear( n.m_spos, ref n.m_pos );

					m_spline.Get_Position_Linear( n.m_spos, ref n.m_target );

					n.m_offset = form.m_offset_xz;

					while( path_frame_start >= nc )
					{
						path_frame_start -= nc;
					}

					n.m_anims.m_frame = (int)path_frame_start;
					n.m_drop_cash     = m_loop;

					path_frame_start += 2;

					app.m_nme.Add( n );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Children( float child_gap, uint batch_count, uint batch_size, Object delayed_by, float delay_start, Object disabled_by )
		{
			App app = App.app;

			if( batch_count == 0 ) return;
			if( batch_size  == 0 ) return;

			// Store for later setup :p
			if( (delayed_by != null) || (delay_start > 0.0f) )
			{
				m_delayed = true;

				// Condition 2
				m_delayed_timer.Set_Seconds( delay_start );

				// Parameters
				m_child_gap   = child_gap;
				m_batch_count = batch_count;
				m_batch_size  = batch_size;
				return;
			}


			// Setup now :D
			uint            b,c,i,nc,path_frame_start;

			float           batch_gap;
			NME_Path_Walker n;

			nc               =
			path_frame_start = 0;
			batch_gap        = 1.0f / batch_count;
			m_num_children   = batch_size * batch_count;

			m_children = new NME_Path_Walker [ m_num_children ];

			for( b=0, i=0; b<batch_count; b++ )
			{
				for( c=0; c<batch_size; c++ )
				{
					n = m_children[ i++ ] = new NME_Path_Walker();

					n.Set_Craft_Type( m_craft_type );

					if( n.m_anims != null )
					{
						nc = (uint)n.m_anims.m_gfx.Get_Num_Cells();

						n.m_ispos  =
						n.m_spos   = (b * batch_gap) + (c * child_gap * m_unit);
						n.m_parent = this;

						m_spline.Get_Position_Linear( n.m_spos, ref n.m_pos );

						while( path_frame_start >= nc )
						{
							path_frame_start -= nc;
						}

						n.m_anims.m_frame = (int)path_frame_start;
						n.m_drop_cash     = m_loop;

						path_frame_start += 2;

						app.m_nme.Add( n );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Path\" \"" + m_name + "\"" );
		}


		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Pause()
		{
			m_timer.Pause();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Resume()
		{
			m_timer.Resume();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Find_Refs()
		{
			App app = App.app;

			// Convert index back from a pointer to an id number
			if( m_delayed_by_id > 0 )
			{
				m_delayed_by = app.Find_Object( m_delayed_by_id );

				if( m_delayed_by != null )
					m_delayed_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + (int)m_delayed_by_id );
			}


			// Convert index back from a pointer to an id number
			if( m_disabled_by_id > 0 )
			{
				m_disabled_by = app.Find_Object( m_disabled_by_id );

				if( m_disabled_by != null )
					m_disabled_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + (int)m_disabled_by_id );
			}
		}
	}
}
