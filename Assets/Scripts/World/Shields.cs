// --------------------------------------------------------------------------------------------------------------
// Port of Shields.h / Shields.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Shield bubble effect
//
// Render shows the shields through their renderers (Effect_Looks.Frame).
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class Shield
	{
		public Sprite      m_gfx;
		public Object      m_location;
		public Timer       m_timer = new Timer();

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
		// At its object's depth. Its sheet is GFX_Shield (air) or GFX_Shield_Back (ground), both additive
		public void Render()
		{
			if( m_gfx != null )
			{
				RGBA clr = RGBA.WHITE;
				clr.w = m_timer.Percent_Remaining();

				v2d sz = new v2d( m_location.m_size.x * 1.5f, -1 );

				Effect_Looks.Frame( Effect_Set.Shields, m_gfx, 0, m_location.m_osp, sz, 0.0f, clr, S_Addition|S_Centre,
				                    S_Addition|S_Filter|S_Clear, m_location.m_scale );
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

		// Enhancement (James, 2026-12-23): the freshest shield on each ship, the only one of its shields shown
		Dictionary<Object, Shield> m_freshest = new Dictionary<Object, Shield>();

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
		// Enhancement: every hit adds a shield, and drawn on top of each other they add up to solid white, so a
		// ship shows only its freshest one. The list itself is as before
		public void Render()
		{
			m_freshest.Clear();

			foreach( Shield s in m_Shields )
			{
				if( s.m_gfx == null )
					continue;

				if( !m_freshest.TryGetValue( s.m_location, out Shield best ) || (s.m_timer.Percent_Remaining() > best.m_timer.Percent_Remaining()) )
					m_freshest[ s.m_location ] = s;
			}

			// Render Shields
			for( uint i=0; i<MAX_ShieldS; i++ )
			{
				Shield s = m_Shields[ i ];

				if( (s.m_gfx != null) && (m_freshest[ s.m_location ] == s) )
					s.Render();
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
