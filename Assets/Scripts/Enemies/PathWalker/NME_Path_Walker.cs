// --------------------------------------------------------------------------------------------------------------
// Port of NME Path Walker.h / NME Path Walker.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Path Walker / Simple NME attack patterns
//
// Refactor Phase 4c: NME_Path_Walker is the component on the PathWalker prefab
// (Assets/Prefabs/Enemies/PathWalker.prefab, made by Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one
// on a pooled instance of the prefab; App drives it. The craft and formation types stay in this file.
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
	[Serializable]
	public partial class NME_Craft_Types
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
	[Serializable]
	public partial class NME_Form
	{
		[NonSerialized]
		public NME_Craft_Types m_type;
		public int             m_type_index;			// Index of m_type in the craft table (-1 = none), resolved at import
		public v2d             m_offset_xz;
		public float           m_offset_s;

		public NME_Form()
		{
			m_type      = null;
			m_type_index = -1;
			m_offset_xz = new v2d(0,0);
			m_offset_s  = 0.0f;
		}

	}

	// ==============================================================================================================
	[Serializable]
	public partial class NME_Formation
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

	}

	// ==============================================================================================================
	public partial class NME_Formations
	{
		public uint            m_total;
		public NME_Formation[] m_data;

		public NME_Formations()
		{
			m_total = 0;
			m_data  = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// From the formation table (imported from formations.txt). Craft types are resolved from their index in
		// the craft table, which NME::Init has already loaded.
		public void Load()
		{
			NME_Formation[]   table = GameData.Get().m_formations.m_formations;
			NME_Craft_Types[] craft = App.app.m_nme.m_craft_types;
			uint              i;

			m_total = (uint)table.Length;
			m_data  = new NME_Formation[ m_total ];

			for( i=0; i<m_total; i++ )
			{
				m_data[ i ] = table[ i ].Clone();

				if( m_data[ i ].m_data != null )
				{
					foreach( NME_Form f in m_data[ i ].m_data )
						f.m_type = ((f.m_type_index >= 0) && (craft != null) && (f.m_type_index < craft.Length)) ? craft[ f.m_type_index ] : null;
				}
			}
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

		public override void On_Make()
		{
			base.On_Make();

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
		public override void Tick( float tscale )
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
				{
					// Drawn in the game world by its own look (Update_Look), so its batch frame is not copied
					// there. The batch still takes it, for the walkers' shadows and their place in the order
					Object owner = Sprite.s_owner;
					Sprite.s_owner = null;

					Render_Backend.Has_Look( m_anims.m_gfx );
					m_anims.Render( m_osp, m_rot, m_size, m_colour );

					Sprite.s_owner = owner;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// What Render adds, as a shared shape moved into place (there are many walkers, and building each one's
		// quad every frame was slow on a handheld)
		public override void Update_Look()
		{
			Object_Look l = Object_Look.Begin( this );

			if( (m_parent != null) && !m_clipped && (m_health > 0.0f) && (m_anims != null) )
				l.Frame_Shared( m_anims.m_gfx, m_anims.m_frame, m_osp, new v2d( m_size.x, -1.0f ), m_rot, m_colour, S_Centre, S_Alpha|S_Filter|S_Clear, 2 );

			l.End();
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

			app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, new v2d(-m_vec.x, m_vec.y)*0.75f, 4, new v2d(0.9f, 1.1f), m_size.x*1.25f, 0.01f, new v2d(0.00025f, 0.00125f), m_size, m_scale, debris: m_size.x >= Effect_Debris.MIN_OBJECT );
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
}
