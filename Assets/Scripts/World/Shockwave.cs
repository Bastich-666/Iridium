// --------------------------------------------------------------------------------------------------------------
// Port of Shockwave.h / Shockwave.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Shockwave effect
//
// Render shows the rings through their renderers (Effect_Looks.Frame); Update_Look sets the screen ripple over each.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class Shockwave
	{
		public Sprite m_gfx;
		public v2d    m_pos, m_vec, m_size, m_osp;
		public float  m_scale;
		public Timer  m_timer = new Timer();
		public bool   m_relative;
		Effect_Ripple m_ripple;			// effects upgrade: the screen ripple over it

		public Shockwave()
		{
			m_gfx   = null;
			m_pos   =
			m_vec   =
			m_size  = new v2d(0,0);
			m_osp   = new v2d(-1,-1);
			m_scale = 1.0f;

			m_timer.Reset();

			m_relative = true;
		}

		// Equivalent of the memset( 0 ) in Shockwaves::Init
		public void Zero()
		{
			m_gfx      = null;
			m_pos      =
			m_vec      =
			m_size     =
			m_osp      = new v2d(0,0);
			m_scale    = 0.0f;
			m_timer    = new Timer();
			m_relative = false;

			Release_Ripple();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( GFX_Types gfx, float rate, v2d location, v2d vec, v2d size, float scale, bool relative = true )
		{
			m_gfx   = App.app.m_gfx[ gfx ];
			m_pos   = location;
			m_osp   = relative ? new v2d(-1,-1) : location;
			m_vec   = vec;
			m_size  = size;
			m_scale = scale;

			m_timer.Set_Seconds( rate );

			m_relative = relative;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			App app = App.app;

			if( m_gfx != null )
			{
				float s   = m_timer.Percent_Elapsed();
				float p   = 1.0f - ((s < 0.5f) ? 0.0f : ((s-0.5f) * 2.0f));
				RGBA  clr = new RGBA( 1,1,1,p );

				if( m_relative )
				{
					// Look change (James, 2026-12-19): at the depth of its game scale, as the explosion it comes with
					// (the original used scale 1 whatever m_scale was: 1.0f + m_bottom_offset)
					m_osp = app.Rel( m_pos );
					m_osp *= (m_scale + app.m_level.m_bottom_offset);
					m_osp.y /= app.m_window.Get_Aspect();
					m_osp += new v2d(0.5f,0.5f);
				}

				v2d sz = new v2d( m_size.x * s, -1 );

				Effect_Looks.Frame( Effect_Set.Shockwaves, m_gfx, 0, m_osp, sz, 0.0f, clr, S_Centre,
				                    S_Addition|S_Filter|S_Clear, m_scale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Effects upgrade: the screen ripple over the ring (the Distortion option), at the screen position Render
		// worked out
		public void Update_Look( bool shown )
		{
			if( (m_gfx == null) || !shown || (App.app.m_distortion == 0) )
			{
				Release_Ripple();
				return;
			}

			if( m_ripple == null )
				m_ripple = Effect_Looks.Take_Ripple();

			if( m_ripple != null )
				m_ripple.Show( m_timer.Percent_Elapsed(), m_osp, Game_World.Depth_K( m_scale ), m_size.x );
		}

		void Release_Ripple()
		{
			if( m_ripple != null )
				Effect_Looks.Give_Back_Ripple( m_ripple );

			m_ripple = null;
		}

		// A screen ripple is showing over this one
		public bool Rippling()
		{
			return( m_ripple != null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			if( m_gfx != null )
			{
				if( m_timer.Expired() )
				{
					m_gfx = null;
					return;
				}

				m_pos += (m_vec * tscale);
				m_vec *= 0.95f;
			}
		}
	}

	// ==============================================================================================================
	public class Shockwaves
	{
		public const int MAX_Shockwaves = 512;

		public Shockwave[] m_shockwaves = new Shockwave[ MAX_Shockwaves ];

		public Shockwaves()
		{
			for( int i=0; i<MAX_Shockwaves; i++ )
				m_shockwaves[ i ] = new Shockwave();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			// memset( m_shockwaves, 0, sizeof( m_shockwaves ) )
			for( int i=0; i<MAX_Shockwaves; i++ )
				m_shockwaves[ i ].Zero();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			// Update Shockwaves
			for( uint i=0; i<MAX_Shockwaves; i++ )
			{
				m_shockwaves[ i ].Update( tscale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			// Render Shockwaves
			for( uint i=0; i<MAX_Shockwaves; i++ )
			{
				m_shockwaves[ i ].Render();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Every shockwave's ripple (Effect_Looks.Update)
		public void Update_Look( bool shown )
		{
			for( uint i=0; i<MAX_Shockwaves; i++ )
			{
				m_shockwaves[ i ].Update_Look( shown );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Rippling()
		{
			for( uint i=0; i<MAX_Shockwaves; i++ )
			{
				if( m_shockwaves[ i ].Rippling() )
					return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add( GFX_Types gfx, float rate, v2d location, v2d vec, v2d size, float scale, bool relative = true )
		{
			for( uint i=0; i<MAX_Shockwaves; i++ )
			{
				if( m_shockwaves[ i ].m_gfx == null )
				{
					m_shockwaves[ i ].Setup( gfx, rate, location, vec, size, scale, relative );
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Pause()
		{
			for( uint i=0; i<MAX_Shockwaves; i++ )
			{
				if( m_shockwaves[ i ].m_gfx != null )
				{
					m_shockwaves[ i ].m_timer.Pause();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resume()
		{
			for( uint i=0; i<MAX_Shockwaves; i++ )
			{
				if( m_shockwaves[ i ].m_gfx != null )
				{
					m_shockwaves[ i ].m_timer.Resume();
				}
			}
		}
	}
}
