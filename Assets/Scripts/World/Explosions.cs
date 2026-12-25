// --------------------------------------------------------------------------------------------------------------
// Port of Explosions.h / Explosions.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Expolision effects
//
// Refactor Phase 5 step 2: the live explosions and their glows are also drawn in the game world (Effect_Looks),
// set every frame from Update_Look: the glow as Render adds it (one Effect_Mesh per sprite batch), and since the
// effects upgrade the explosion itself as a particle burst (Effect_Burst) in place of the sprite's animation.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class Explosion
	{
		// The size of its picture (fireball, sparks, glow and the light round it) against the original's
		// (James, 2026-12-25)
		const float LOOK_SIZE = 0.85f;

		public Sprite m_gfx;
		public Sprite m_glow;
		public int    m_frame;
		public v2d    m_pos,
		              m_vec,
		              m_size,
		              m_osp;
		public float  m_frate,
		              m_rot,
		              m_scale;
		public Timer  m_timer = new Timer();
		public bool   m_delayed;
		public bool   m_relative;
		public float  m_glow_r;			// refactor Phase 5: the glow size Render last drew (it picks one with frand each frame)

		Effect_Burst  m_burst;			// effects upgrade: what it shows in the world

		public Explosion()
		{
			m_gfx   = null;
			m_glow  = null;
			m_frame = 0;
			m_pos   =
			m_vec   =
			m_size  =
			m_osp   = new v2d(0,0);
			m_frate = 1.0f / 30.0f;
			m_rot   = 0.0f;
			m_scale = 1.0f;

			m_timer.Reset();

			m_delayed  = false;
			m_relative = true;
		}

		// Equivalent of the memset( 0 ) in Explosions::Init
		public void Zero()
		{
			m_gfx      = null;
			m_glow     = null;
			m_frame    = 0;
			m_pos      =
			m_vec      =
			m_size     =
			m_osp      = new v2d(0,0);
			m_frate    = 0.0f;
			m_rot      = 0.0f;
			m_scale    = 0.0f;
			m_timer    = new Timer();
			m_delayed  = false;
			m_relative = false;
			m_glow_r   = 0.0f;

			Release_Look();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( GFX_Types explosion_gfx, GFX_Types glow_gfx, float rate, v2d location, v2d size, v2d vec, float scale, float delay_seconds = 0.0f, bool relative = true )
		{
			App app = App.app;

			Release_Look();

			m_gfx   = app.m_gfx[ explosion_gfx ];
			m_glow  = app.m_gfx[ glow_gfx ];
			m_frame = 0;
			m_pos   = location;
			m_vec   = vec;
			m_size  = size;
			m_osp   = new v2d(-1,-1);
			m_frate = rate;
			m_rot   = frand() * D360;
			m_scale = scale;

			if( delay_seconds > 0.0f )
			{
				m_delayed = true;
				m_timer.Set_Seconds( delay_seconds );
			}
			else
			{
				m_delayed = false;
				m_timer.Set_Seconds( m_frate );
			}

			m_relative = relative;

			if( !m_relative )
				m_osp = location;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			if( m_delayed )
				return;

			if( m_gfx != null )
			{
				int f = m_gfx.Add_Frame();

				m_gfx.Set_Frame( f, m_frame, m_osp, m_size, m_rot, RGBA.WHITE, S_Addition|S_Centre );

				// Glow Effect
				float r = m_size.x + frand( m_size.x * 2.0f, m_size.x * 6.0f );
				m_glow_r = r;
				f = m_glow.Add_Frame();
				m_glow.Set_Frame( f, 0, m_osp, new v2d(r,r), 0.0f, new RGBA(1.0f,0.2f,0.1f,0.2f), S_Centre );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5 step 2: at the depth of its game scale (Update places m_osp with m_scale +
		// m_bottom_offset): the burst at the explosion's progress, and the glow Render adds at the size it drew. The
		// glow's batch is GFX_Glow (App.Render_Game, air) or GFX_Glow_Back (ground), drawn S_Addition|S_Filter|S_Clear;
		// the burst takes the glow's place in the order
		public void Update_Look( bool shown )
		{
			if( !shown || m_delayed || (m_gfx == null) )
			{
				Release_Look();
				return;
			}

			const uint BATCH = S_Addition|S_Filter|S_Clear;

			App  app    = App.app;
			bool ground = (m_gfx == app.m_gfx[ GFX_Explosion_Back ]);

			if( m_burst == null )
			{
				m_burst = Effect_Looks.Take_Burst();

				if( m_burst != null )
					m_burst.Restart();
			}

			float progress = (m_frame + m_timer.Percent_Elapsed()) / m_gfx.Get_Num_Cells();

			// Enhancement: it lights what is round it
			Effect_Looks.Flash( m_osp, m_size.x * LOOK_SIZE, progress, app.m_window.Get_Size() );

			if( m_burst != null )
			{
				m_burst.Show( progress, m_osp, Game_World.Depth_K( m_scale ), m_size.x * LOOK_SIZE, m_rot,
				              Render_Backend.Look_Order( m_gfx, m_glow ),
				              Render_Backend.Look_Order( m_gfx, app.m_gfx[ GFX_Explosion ] ) + 1 );		// over the smoke
			}

			Effect_Looks.Mesh( m_glow, BATCH, ground ? "Explosion Glows (ground)" : "Explosion Glows" )
			            .Frame( 0, m_osp, new v2d(m_glow_r,m_glow_r) * LOOK_SIZE, 0.0f, new RGBA(1.0f,0.2f,0.1f,0.2f), S_Centre, m_scale );
		}

		void Release_Look()
		{
			if( m_burst != null )
				Effect_Looks.Give_Back_Burst( m_burst );

			m_burst = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			App app = App.app;

			if( m_delayed )
			{
				if( m_timer.Expired() )
				{
					m_delayed = false;
					m_timer.Set_Seconds( m_frate );
				}
				else
				{
					return;
				}
			}

			if( m_gfx != null )
			{
				// Animate
				if( m_timer.Expired() )
				{
					m_frame++;

					if( m_frame >= m_gfx.Get_Num_Cells() )
					{
						m_gfx = null;
						return;
					}

					m_timer.Set_Seconds( m_frate );
				}
			}

			// Relative to player of just where its put
			if( m_relative )
			{
				// Move
				m_pos.x -= (m_vec.x * tscale);
				m_pos.y += (m_vec.y * tscale);

				// On screen position
				m_osp = app.Rel( m_pos ) * (app.m_level.m_bottom_offset + m_scale);
				m_osp.y /= app.m_window.Get_Aspect();
				m_osp += new v2d(0.5f,0.5f);
			}
		}
	}

	// ==============================================================================================================
	public class Explosions
	{
		public const int MAX_EXPLOSIONS = 512;

		public Explosion[] m_explosions = new Explosion[ MAX_EXPLOSIONS ];

		public Explosions()
		{
			for( int i=0; i<MAX_EXPLOSIONS; i++ )
				m_explosions[ i ] = new Explosion();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			// memset( m_explosions, 0, sizeof( m_explosions ) )
			for( int i=0; i<MAX_EXPLOSIONS; i++ )
				m_explosions[ i ].Zero();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			uint      i;
			Explosion e;

			// Update Explosions
			for( i=0; i<MAX_EXPLOSIONS; i++ )
			{
				e = m_explosions[ i ];
				if( e.m_gfx != null )
					e.Update( tscale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			uint      i;
			Explosion e;

			// Render Explosions
			for( i=0; i<MAX_EXPLOSIONS; i++ )
			{
				e = m_explosions[ i ];
				if( e.m_gfx != null )
					m_explosions[ i ].Render();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5 step 2: every live explosion's frames in the effect meshes (Effect_Looks.Update); none out
		// of a level
		public void Update_Look( bool shown )
		{
			for( uint i=0; i<MAX_EXPLOSIONS; i++ )
			{
				m_explosions[ i ].Update_Look( shown );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add( GFX_Types explosion_gfx, GFX_Types glow_gfx, float rate, v2d location, v2d size, v2d vec, float scale, float delay_seconds = 0.0f, bool relative = true )
		{
			for( uint i=0; i<MAX_EXPLOSIONS; i++ )
			{
				if( m_explosions[ i ].m_gfx == null )
				{
					m_explosions[ i ].Setup( explosion_gfx, glow_gfx, rate, location, size, vec, scale, delay_seconds, relative );
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Pause()
		{
			for( uint i=0; i<MAX_EXPLOSIONS; i++ )
			{
				if( m_explosions[ i ].m_gfx != null )
				{
					m_explosions[ i ].m_timer.Pause();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resume()
		{
			for( uint i=0; i<MAX_EXPLOSIONS; i++ )
			{
				if( m_explosions[ i ].m_gfx != null )
				{
					m_explosions[ i ].m_timer.Resume();
				}
			}
		}
	}
}
