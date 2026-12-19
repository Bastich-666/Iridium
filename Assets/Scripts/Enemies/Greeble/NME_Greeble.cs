// --------------------------------------------------------------------------------------------------------------
// Port of NME Greeble.h / NME Greeble.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Greeble / Logo term for added surface detail
//
// Refactor Phase 4c: the component on the Greeble prefab (Assets/Prefabs/Enemies/Greeble.prefab, made by
// Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on a pooled instance of the prefab; App drives it.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Greeble : NME
	{
		public override void On_Make()
		{
			base.On_Make();

			m_type       = O_NME_Greeble;
			m_max_health =
			m_health     = 0.5f;
			m_size.x     = 1.0f / (float)(App.app.m_level.m_tos_h >> 2);
			m_size.y     = -1.0f;
			m_score      = 10;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init( Object parent, uint spr_cell, v2d pos, float rot, v2d size, uint id, float scale, uint drop_credits )
		{
			App app = App.app;

			m_parent       = parent;
			m_gfx          = app.m_gfx[ (m_parent != null) ? GFX_NME_Greeble2 : GFX_NME_Greeble ];
			m_ipos         =
			m_pos          = pos;
			m_irot         =
			m_rot          = rot;
			m_size         = size;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;
			m_icell        =
			m_cell         = (int)spr_cell;

			if( spr_cell < app.m_nme.m_num_greeble_types )
				m_health = app.m_nme.m_greeble_health[ spr_cell ];
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab
		public bool Setup( v2d p, v2d sz, Spawn_Greeble s )
		{
			// Tile centring
			p  += (sz * 0.5f);

			Init( null, s.m_cell, p, s.m_rot, sz, s.m_id, s.m_scale, s.m_drop_credits );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Tick( float tscale )
		{
			m_vec  = m_pos - m_lpos;
			m_lpos = m_pos;

			NME_OSP( tscale );

			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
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

			if( m_gfx != null )
			{
				int f, c;

				// Refactor Phase 5: drawn in the game world by its own look (Update_Look), not from the batch
				Object owner = Sprite.s_owner;
				Sprite.s_owner = null;

				f = m_gfx.Add_Frame();

				Sprite.s_owner = owner;
				c = (m_cell * 2);
				if( m_health <= 0.0f )
				{
					c++;
				}
				m_size.y = -1.0f;

				m_gfx.Set_Frame( f, c, m_osp, m_size, m_rot+m_irot, m_colour, S_Centre);
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5 step 2: the frame Render adds, every frame, on the screen or not (Unity culls). The batch
		// it would join: GFX_NME_Greeble (App.Render_Game, ground objects) or GFX_NME_Greeble2 (on an assembly)
		public override void Update_Look()
		{
			Object_Look l = Object_Look.Of( this );

			if( m_gfx == null )
			{
				l.Hide();
				return;
			}

			int c = (m_cell * 2) + ((m_health <= 0.0f) ? 1 : 0);

			l.Show( this, m_gfx, c, new v2d( m_size.x, -1.0f ), m_rot+m_irot, m_colour, S_Centre, S_Alpha|S_Filter|S_Clear );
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

			app.Add_Explosion( ex, gl, m_pos, new v2d(0,0), 1, new v2d(0.5f, 1.0f), 0.0f,  0.0f,  new v2d(0.00025f, 0.0003125f), m_size, m_scale );
			app.Add_Score( m_score );

			Drop_Credits();

			app.m_smoke.Add_Emitter( 0.25f, this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
			App   app = App.app;
			float oh  = m_health;
			bool  gnd = Ground_Based();

			GFX_Types ex = gnd ? GFX_Explosion_Back : GFX_Explosion;
			GFX_Types gl = gnd ? GFX_Glow_Back      : GFX_Glow;

			if( m_health > 0.0f )
			{
				m_health -= z.m_damage;

				if( m_health <= 0.0f )
					Kill();
				else
					app.m_explosions.Add( ex, gl, 0.01f, z.m_pos, new v2d(0.025f,-1), -m_vec, m_scale );

				z.Destroy( oh, false, m_vec );
			}
			else
			{
				app.m_explosions.Add( ex, gl, 0.01f, z.m_pos, new v2d(0.025f,-1), -m_vec, m_scale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Greeble\" \"" + m_name + "\"" );
		}
	}
}
