// --------------------------------------------------------------------------------------------------------------
// Port of NME Asteroid.h / NME Asteroid.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Mines (asteroids and asteroid spawners)
//
// Refactor Phase 4c: NME_Asteroid is the component on the Asteroid prefab (Assets/Prefabs/Enemies/Asteroid.prefab,
// made by Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on a pooled instance of the prefab; App drives it.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.GMode;

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Asteroid : NME
	{
		const float asteroid_min_size = 0.05f;

		public float m_damage;
		public v2d   m_ivec;

		public override void On_Make()
		{
			base.On_Make();

			m_type             = O_NME_Asteroid;
			m_vec              = new v2d(0,0);
			m_size.x           = 0.125f;
			m_size.y           = -1.0f;
			m_col_rad          = m_size.x * 0.5f;
			m_damage           = 1.5f;
			m_ivec             = new v2d(0,0);
			m_max_health       =
			m_health           = 8.0f;
			m_bonus            = B_Money;

			m_score            = 2500;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Tick( float tscale )
		{
			App app = App.app;

			// Parent clip
			if( (m_parent != null) && m_parent.m_clipped )
				return;

			// Editor pause
			if( app.m_disable )
			{
				NME_OSP( tscale );
				return;
			}

			// Update
			m_lpos = m_pos;

			float dam = 0.0f;

			Wall_Bounce( tscale, ref dam );

			Object_Update( tscale );

			m_osp += new v2d(0.5f,0.5f);

			// Do nothing if zero time
			if( tscale == 0.0f )
				return;

			// Remove if out side of map
			bool kill = false;

			if( m_vec.x > 0 )
			{
				if(m_pos.x > (app.m_right_edge + 0.25f))
					kill = true;
			}
			else
			{
				if( m_pos.x < -0.25f )
					kill = true;
			}

			if( m_vec.y > 0 )
			{
				if(m_pos.y > (app.m_bottom_edge + 0.25f))
					kill = true;
			}
			else
			{
				if( m_pos.y < -0.25f )
					kill = true;
			}

			if( kill )
			{
				// Loop
				if( m_parent != null )
				{
					m_pos    = m_ipos;
					m_vec    = m_ivec;
					m_health = m_max_health;
				}

				// Kill
				else
				{
					Kill();
				}
			}

			// Off screen
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

			if( m_clipped )
				return;

			if( (m_health > 0.0f) && (app.m_player.m_health > 0.0f) )
			{
				// Hit player?
				v2d   vec, pl, @as;
				float rng;

				vec = app.m_player.m_pos - m_pos;
				rng = vec.Magnitude();

				if( rng < m_col_rad )
				{
					dam = m_damage * 4.0f;

					Damage( dam );

					if( dam > 0.75f )
						dam = 0.75f;

					app.m_player.Damage( dam );

					pl  = app.m_player.m_vec * 0.5f;
					@as =               m_vec * 0.5f;

					app.m_player.m_vec *= 0.5f;
					app.m_player.m_vec += @as;

					m_vec *= 0.5f;
					m_vec += pl;

					vec /= rng;
					vec *= 0.00125f;

					app.m_player.m_vec += vec;
					               m_vec -= vec;
				}
			}

			// Animate
			m_anims.Update( tscale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Destroy( bool force )
		{
			// Inform parent about demise
			Inform_All();

			// Remove from game
			App.app.m_spawner.Remove( this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			// Parent clip
			if( (m_parent != null) && m_parent.m_clipped )
				return;

			// Local clip
			if( !m_clipped )
				if( m_anims != null )
				{
					// Drawn in the game world by its own look (Update_Look), so its batch frame is not copied
					// there. The batch still takes it, for the asteroids' shadows and their place in the order
					Object owner = Sprite.s_owner;
					Sprite.s_owner = null;

					Render_Backend.Has_Look( m_anims.m_gfx );
					m_anims.Render( m_osp, 0.0f, m_size, m_colour );

					Sprite.s_owner = owner;
				}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// What Render adds, as a shared shape moved into place
		public override void Update_Look()
		{
			Object_Look l = Object_Look.Begin( this );

			if( !m_clipped && ((m_parent == null) || !m_parent.m_clipped) && (m_anims != null) )
				l.Frame_Shared( m_anims.m_gfx, m_anims.m_frame, m_osp, new v2d( m_size.x, -1.0f ), 0.0f, m_colour, S_Centre,
				                S_Alpha|S_Filter|S_Clear, (m_parent != null) ? 2 : 1 );

			l.End();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			m_health = 0.0f;

			App.app.Add_Score( m_score );

			Drop_Credits();

			Destroy( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( float amount )
		{
			App app = App.app;

			if( m_health > m_max_health )
				m_health = m_max_health;

			if( amount < 0.0f )
				return;

			m_health -= amount;

			if( m_health <= 0.0f )
			{
				if( m_size.x > asteroid_min_size )
				{
					float        divs;
					uint         amnt, i, nc;
					NME_Asteroid ast;
					v2d          rdir, soff;

					divs = (m_size.x * 1.5f) / asteroid_min_size;
					amnt = (uint)divs + 1;

					for( i=0; i<amnt; i++ )
					{
						rdir = new v2d( frand(-0.001f, 0.001f), frand(-0.001f, 0.001f) );
						ast  = Objects.Make<NME_Asteroid>();

						ast.m_max_health =
						ast.m_health     = m_max_health * 0.5f;
						ast.m_score      = m_score >> 2;
						ast.m_size       = new v2d( frand(0.2f, 0.6f) * m_size.x, -1.0f );
						ast.m_col_rad    = ast.m_size.x * 0.5f;
						ast.m_vec        = m_vec + rdir;

						soff = ast.m_vec;
						soff.Set_Length( ast.m_size.x * 0.5f );

						ast.m_pos     = m_pos + soff;

						ast.Add_Anim( app.m_gfx[ (int)GFX_NME_Asteroid + (rand() % 3) ], frand( 0.033f, 0.044f ) );
						nc = (uint)ast.m_anims.m_gfx.Get_Num_Cells();

						ast.m_anims.m_frame = (int)((uint)rand() % nc);

						app.m_spawner.Add( ast );
					}

					app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, new v2d(-m_vec.x, m_vec.y)*0.75f, 3, new v2d(0.9f, 1.1f), m_size.x, 0.01f, new v2d(0.00025f, 0.00125f), m_size, m_scale, debris: false );
				}

				Kill();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
			float oh = m_health;
			v2d   v  = new v2d( -m_vec.x, m_vec.y );

			Damage( z.m_damage );

			if( m_health > 0.0f )
				App.app.m_explosions.Add( GFX_Explosion, GFX_Glow, 0.01f, z.m_pos, new v2d(0.025f,-1), v, m_scale );

			z.Destroy( oh, false, m_vec );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Astreroid\" \"" + m_name + "\"" );
		}
	}
}
