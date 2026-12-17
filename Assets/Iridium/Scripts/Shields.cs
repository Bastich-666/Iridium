// --------------------------------------------------------------------------------------------------------------
// Port of Shields.h / Shields.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Shield bubble effect
// --------------------------------------------------------------------------------------------------------------

using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class Shield
	{
		public Sprite m_gfx;
		public Object m_location;
		public Timer  m_timer = new Timer();

		public Shield()
		{
			m_gfx      = null;
			m_location = null;

			m_timer.Reset();
		}

		// Equivalent of the memset( 0 ) in Shields::Init
		public void Zero()
		{
			m_gfx      = null;
			m_location = null;
			m_timer    = new Timer();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( GFX_Types gfx, float rate, Object location )
		{
			m_gfx      = App.app.m_gfx[ gfx ];
			m_location = location;

			m_timer.Set_Seconds( rate );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			if( m_gfx != null )
			{
				int f = m_gfx.Add_Frame();

				RGBA clr = RGBA.WHITE;
				clr.w = m_timer.Percent_Remaining();

				v2d sz = new v2d( m_location.m_size.x * 1.5f, -1 );

				m_gfx.Set_Frame( f, 0, m_location.m_osp, sz, 0.0f, clr, S_Addition|S_Centre );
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
			}
		}
	}

	// ==============================================================================================================
	public class Shields
	{
		public const int MAX_ShieldS = 512;

		public Shield[] m_Shields = new Shield[ MAX_ShieldS ];

		public Shields()
		{
			for( int i=0; i<MAX_ShieldS; i++ )
				m_Shields[ i ] = new Shield();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			// memset( m_Shields, 0, sizeof( m_Shields ) )
			for( int i=0; i<MAX_ShieldS; i++ )
				m_Shields[ i ].Zero();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			// Update Shields
			for( uint i=0; i<MAX_ShieldS; i++ )
			{
				m_Shields[ i ].Update( tscale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			// Render Shields
			for( uint i=0; i<MAX_ShieldS; i++ )
			{
				m_Shields[ i ].Render();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add( GFX_Types gfx, float rate, Object location )
		{
			for( uint i=0; i<MAX_ShieldS; i++ )
			{
				if( m_Shields[ i ].m_gfx == null )
				{
					m_Shields[ i ].Setup( gfx, rate, location );

					return;
				}
			}
		}
	}
}
