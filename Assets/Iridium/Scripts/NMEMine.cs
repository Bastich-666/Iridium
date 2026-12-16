// --------------------------------------------------------------------------------------------------------------
// Port of NME Mine.h / NME Mine.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Mines
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.GMode;
using static Iridium.MType;

namespace Iridium
{
	// ==============================================================================================================
	public enum MType
	{
		MT_Static,
		MT_Homing,
		MT_Orbit,

		MT_Max
	}

	// ==============================================================================================================
	public class NME_Mine_Types
	{
		public string m_name;
		public uint   m_spr_index;
		public MType  m_type;

		public float  m_size;
		public float  m_csize;
		public float  m_health;
		public float  m_shield;
		public float  m_speed;

		public uint   m_value;
		public uint   m_score;

		public float  m_detection_range;
		public float  m_detonation_range;
		public bool   m_explode;
		public float  m_damage;

		public NME_Mine_Types()
		{
			m_name      = null;
			m_spr_index = 0;
			m_type      = MT_Max;

			m_size   =
			m_csize  =
			m_health =
			m_shield =
			m_speed  = 0.0f;
			m_value  = 0;
			m_score  = 0;

			m_detection_range  =
			m_detonation_range = 0.0f;
			m_explode          = false;
			m_damage           = 0.0f;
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

			// Speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_speed = (float)atof( buf );

			// Detection range
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_detection_range = (float)atof( buf );

			// Detonation range
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_detonation_range = (float)atof( buf );

			// Explosive
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			if( _strcmpi(buf,"true") == 0 )  m_explode = true;

			// Duration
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
		public void Apply( NME_Mine mine )
		{
			uint   idx = m_spr_index;
			Sprite spr = App.app.m_gfx[ (uint)GFX_NME_Mines + idx ];

			mine.Add_Anim( spr, 0.016f, 0 );

			mine.m_isize   =
			mine.m_size    = new v2d( m_size, -1 );
			mine.m_col_rad = m_csize;
			mine.m_health  = m_health;
			mine.m_shields = m_shield;
			mine.m_speed   = m_speed;

			mine.m_detection_range  = m_detection_range;
			mine.m_detonation_range = m_detonation_range;
			mine.m_explode          = m_explode;
			mine.m_damage           = m_damage;

			mine.m_score = m_score;
			mine.m_value = m_value;
		}
	}

	// ==============================================================================================================
	public class NME_Mine : NME
	{
		public float m_detection_range, m_detonation_range;
		public float m_speed, m_max_speed, m_radius, m_cradius, m_damage, m_spin;
		public bool  m_explode;

		public NME_Mine()
		{
			m_type             = O_NME_Mine;
			m_vec              = new v2d(0,0);
			m_speed            = 0.0001f;
			m_max_speed        = 0.0025f;
			m_radius           = 0.0f;
			m_cradius          = 0.0f;
			m_size.x           = 1.0f / (float)(App.app.m_level.m_tos_h >> 1);
			m_size.y           = -1.0f;
			m_col_rad          = m_size.x * 0.75f;
			m_detection_range  = 0.35f;
			m_detonation_range = 0.0f;
			m_damage           = 1.5f;
			m_spin             = 0.0f;
			m_max_health       =
			m_health           = 100.0f;
			m_bonus            = B_Money;

			m_score            = 2500;

			m_explode          = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init( string type_name, v2d pos, uint id, float scale, uint drop_credits )
		{
			NME_Mine_Types type = App.app.m_nme.Find_Mine( type_name );

			if( type == null )
			{
				App.Error( false, "Unrecognised Mine Type! OId = " + (int)id );
				return( false );
			}

			m_ipos         =
			m_pos          = pos;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;

			type.Apply( this );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( v2d p, TMX_Object_Ex obj )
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

			return( Init( type, p, obj.m_id, obj.m_scale, obj.m_drop_credits ) );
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

			m_lpos = m_pos;

			v2d   vec, off;
			float rng, spd, r, vol;
			float dam = 0.0f;	// Note: uninitialised in the C++

			// Tethered and orbiting
			if( m_parent != null )
			{
				if( m_cradius < m_radius )
					m_cradius += 0.00125f * tscale;

				spd = m_speed;

				if( (m_parent.m_parent != null) && (m_parent.m_parent.m_type == O_NME_Asm_Object) )
				{
					NME_Asm_Object p = (NME_Asm_Object)m_parent.m_parent;

					if( p.m_assembly.m_efficiency > 0 )
					{
						spd *= p.m_assembly.m_efficiency;
					}
					else
					{
						Destroy( true );
						return;
					}
				}

				r  = spd * 0.01f;
				r *= app.m_jwin.Get_Time_Scale();

				m_spin = Wrap_Angle( m_spin + r );

				r = m_spin + m_rot;

				off = new v2d(0.0f, m_cradius );
				off.Rotate( -r );

				m_lpos = m_pos;
				m_pos  = Find_Chain_Offset() + off;
				m_vec  = m_pos - m_lpos;
			}

			// Free roaming
			else
			{
				if( m_speed > 0.0f )
				{
					// Position diffence vector and range
					vec = app.m_player.m_pos - m_pos;
					rng = vec.Magnitude();

					// Active / alive
					if( app.m_player.m_health > 0.0f )
					{
						// Home in on player
						if( rng < m_detection_range )
						{
							vec.Set_Length( m_speed * 0.95f );
							m_vec += vec;

							if( m_vec.Magnitude() > m_max_speed )
								m_vec.Set_Length( m_max_speed );

							// Range based sound
							if( rng < 0.25f )
							{
								vol = 1.0f;
							}
							else
							{
								vol  = rng - 0.25f;
								vol /= (m_detection_range - 0.25f);
								vol  = 1.0f - vol;
							}

							app.m_nme.m_homing_mine_val += vol;
						}

						// Drift to a stop
						else
						{
							m_vec *= 0.985f;
						}

						// Moving???
						spd = m_vec.Magnitude2();

						if( spd > 0.0f )
						{
							Wall_Bounce( tscale, ref dam );
						}
					}
				}
			}

			// Update
			Object_Update( tscale );

			m_osp += new v2d(0.5f,0.5f);

			// Do nothing if zero time
			if( tscale == 0.0f )
				return;

			// Off screen clipping check
			// Only simple clipping is required for mines as their parents have no infulence on it
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

			if( m_clipped )
				return;

			// Kaboom?
			if( app.m_player.m_health > 0.0f )
			{
				vec = app.m_player.m_pos - m_pos;
				rng = vec.Magnitude();

				if( rng < m_col_rad )
					Destroy( false );
			}

			m_anims.Update( tscale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Destroy( bool force )
		{
			App   app = App.app;
			v2d   vec;
			float rng, dam;

			vec = app.m_player.m_pos - m_pos;
			rng = vec.Magnitude();

			if( rng < m_col_rad )
			{
				dam = m_explode ? m_damage : m_damage * 0.25f;
				app.m_player.Damage( dam );

				if( m_explode )
					vec.Set_Length( 0.01f );
				else
					vec.Set_Length( 0.00333f );

				vec.y *= 0.6f;

				app.m_player.m_vec += vec;
			}

			if( m_explode || force )
			{
				Inform_All();

				app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, -m_vec*0.75f, 6, new v2d(0.9f, 1.1f), m_size.x*2.0f, 0.01f, new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), m_scale );
				app.Shake_Camera( 1.0f, new v2d(0.0125f, 0.025f) );
				app.Play_Explosion( 1.0f );

				app.m_nme.Remove( this );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			// Clipped
			if( m_clipped )
				return;

			if( m_anims != null )
			{
				m_size.y = -1.0F;
				m_anims.Render( m_osp, 0.0f, m_size, m_colour );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			App   app = App.app;
			float oh  = m_health;

			m_health = 0.0f;

			app.m_level.Exit_ID_Check( (int)m_id );
			app.Add_Bonus_Cash( m_pos, m_value );
			app.Add_Score( m_score );

			Drop_Credits();

			Destroy( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
			float oh  = m_health;
			v2d   vec = new v2d( -m_vec.x, m_vec.y );

			m_health -= z.m_damage;

			if( m_health <= 0.0f )
				Kill();
			else
				App.app.m_explosions.Add( GFX_Explosion, GFX_Glow, 0.01f, z.m_pos, new v2d(0.025f,-1), vec, m_scale );

			z.Destroy( oh, false, m_vec );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"|c255000000Mine\" \"" + m_name + "\"" );
		}
	}
}
