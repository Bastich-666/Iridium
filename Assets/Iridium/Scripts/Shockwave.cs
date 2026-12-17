// --------------------------------------------------------------------------------------------------------------
// Port of Shockwave.h / Shockwave.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Shockwave effect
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
				int f = m_gfx.Add_Frame();

				float s   = m_timer.Percent_Elapsed();
				float p   = 1.0f - ((s < 0.5f) ? 0.0f : ((s-0.5f) * 2.0f));
				RGBA  clr = new RGBA( 1,1,1,p );

				if( m_relative )
				{
					m_osp = app.Rel( m_pos );
					m_osp *= (1.0f + app.m_level.m_tmx.m_bottom_offset);
					m_osp.y /= app.m_jwin.Get_Swap_Chain().Get_Aspect();
					m_osp += new v2d(0.5f,0.5f);
				}

				v2d sz = new v2d( m_size.x * s, -1 );

				m_gfx.Set_Frame( f, 0, m_osp, sz, 0.0f, clr, S_Centre );
			}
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
