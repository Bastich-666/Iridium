// --------------------------------------------------------------------------------------------------------------
// Port of Bonus.h / Bonus.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Player bonus pickups
//
// Render shows the pickups through their renderers (Effect_Looks.Frame).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.SFX_Types;
using static Iridium.BType;

namespace Iridium
{
	// ==============================================================================================================
	// Object types
	// ==============================================================================================================
	public enum BType
	{
		B_Credit,
		B_Health,
		B_Money,

		B_Unknown
	}

	// ==============================================================================================================
	// Base object class
	// ==============================================================================================================
	public class Bonus
	{
		public BType  m_type;
		public float  m_value;

		public Sprite m_gfx;
		public RGBA   m_clr;
		public float  m_duration, m_rate;
		public int    m_frame;
		public v2d    m_pos, m_rot, m_isize, m_size, m_vec;

		public v2d    m_osp, m_osr;
		public Timer  m_timer = new Timer(), m_atimer = new Timer();


		public Bonus()
		{
			m_type   = B_Unknown;

			m_gfx    = null;
			m_clr    = RGBA.WHITE;
			m_frame  = 0;
			m_pos    =
			m_rot    =
			m_size   =
			m_vec    =
			m_osp    =
			m_osr    = new v2d(0,0);

			m_duration =
			m_rate     = 0.0f;

			m_timer.Reset();
			m_atimer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Equivalent of the memset( 0 ) in Awards::Clear
		public void Zero()
		{
			m_type     = 0;
			m_value    = 0.0f;
			m_gfx      = null;
			m_clr      = new RGBA(0,0,0,0);
			m_duration = 0.0f;
			m_rate     = 0.0f;
			m_frame    = 0;
			m_pos      =
			m_rot      =
			m_isize    =
			m_size     =
			m_vec      =
			m_osp      =
			m_osr      = new v2d(0,0);
			m_timer    = new Timer();
			m_atimer   = new Timer();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			App app = App.app;

			if( m_gfx == null )
			{
				return;
			}

			// Unlucky its timed out
			if( m_timer.Expired() )
			{
				m_gfx = null;
				return;
			}

			// Animate
			if( m_atimer.Expired() )
			{
				m_atimer.Set_Seconds( m_rate );

				m_frame++;

				if( m_frame >= 36 )
				{
					m_frame = 0;
				}
			}

			v2d   t;
			float r;

			t = app.m_player.m_pos - m_pos;
			r = t.Magnitude2();

			m_vec *= 0.95f;

			if( app.m_player.m_health > 0.0f )
			{
				if( r < 0.09f )
				{
					t.Normalise();

					m_vec += (t * 0.0008f);
				}
			}

			t = m_vec * tscale;
			m_pos += t;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			App app = App.app;

			if( m_gfx == null )
			{
				return;
			}

			m_osp = app.Rel( m_pos ) * (1.0f + app.m_level.m_bottom_offset);
			m_osp.y /= app.m_window.Get_Aspect();
			m_osp += new v2d(0.5f,0.5f);

			if( (m_osp.x < -0.25f) || (m_osp.x > 1.25f) )
			{
				if( (m_osp.y < -0.25f) || (m_osp.y > 1.25f) )
				{
					return;
				}
			}

			int r,c;

			r = m_gfx.Get_Num_Cells() >> 2;
			c = 0;	// ORIGINAL BUG: c is left uninitialised for any other bonus type

			switch( m_type )
			{
				case B_Credit:
					c = r * 2;
					break;

				case B_Health:
					c = (app.m_player.m_health < 1.0f) ? r : 0;
					break;

				case B_Money:
					c = r * 3;
					break;
			}

			// Fade out
			float t = m_timer.Remaining_Seconds();

			if( t < 1.0f )
			{
				m_clr.w = t;
			}

			// Render (at the depth of game scale 1, as the position was projected)
			Effect_Looks.Frame( Effect_Set.Awards, m_gfx, c+m_frame, m_osp, m_size, 0.0f, m_clr, S_Centre,
			                    S_Alpha|S_Filter|S_Clear, 1.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Collect( v2d pos )
		{
			App   app    = App.app;
			v2d   dif    = pos - m_pos;
			float rng    = dif.Magnitude();
			float radius = m_size.x * 1.0f;

			if( rng < radius )
			{
				app.Play( SFX_Credit, 1.0f, 0 );

				switch( m_type )
				{
					case B_Credit:
						app.m_player.Add_Credits( 1 );
						break;

					case B_Health:
						app.m_player.Health( m_value );
						break;

					case B_Money:
						app.m_player.Add_Cash( (int)m_value );
						break;
				}

				return( true );
			}

			return( false );
		}
	}

	// ==============================================================================================================
	// ==============================================================================================================
	public class Awards
	{
		public const int MAX_Bonus = 64;

		public Bonus[] m_bonus = new Bonus[ MAX_Bonus ];

		public Awards()
		{
			for( int i=0; i<MAX_Bonus; i++ )
				m_bonus[ i ] = new Bonus();

			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			uint  i;
			Bonus b;

			for( i=0; i<MAX_Bonus; i++ )
			{
				b = m_bonus[ i ];

				if( b.m_gfx != null )
					b.m_gfx.Clear_Frames();
			}

			// memset( m_bonus, 0, sizeof( m_bonus ) );
			for( i=0; i<MAX_Bonus; i++ )
				m_bonus[ i ].Zero();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Bonus Get()
		{
			int i;

			for( i=0; i<MAX_Bonus; i++ )
			{
				if( m_bonus[ i ].m_gfx == null )
				{
					return( m_bonus[ i ] );
				}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			int   i;
			Bonus b;

			for( i=0; i<MAX_Bonus; i++ )
			{
				b = m_bonus[ i ];

				if( b.m_gfx != null )
				{
					b.Update( tscale );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			int   i;
			Bonus b;

			for( i=0; i<MAX_Bonus; i++ )
			{
				b = m_bonus[ i ];

				if( b.m_gfx != null )
				{
					b.Render();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Checker()
		{
			App app = App.app;

			if( app.m_player.m_health > 0.0f )
			{
				int   i;
				Bonus b;

				for( i=0; i<MAX_Bonus; i++ )
				{
					b = m_bonus[ i ];

					if( b.m_gfx != null )
					{
						if( b.Collect( app.m_player.m_pos ) )
						{
							b.m_gfx = null;
						}
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Bonus( GFX_Types gfx_index, BType type, float value, v2d position, float sz, v2d vec )
		{
			App app = App.app;

			if( type == B_Unknown )
				return;

			Bonus b = app.m_awards.Get();

			if( b == null )
				return;

			b.m_type     = type;
			b.m_value    = value;

			b.m_gfx      = app.m_gfx[ gfx_index ];
			b.m_osp      = new v2d(-1,-1);
			b.m_clr      = RGBA.WHITE;
			b.m_rate     = 1.0f / 30.0f;
			b.m_frame    = rand() % (b.m_gfx.Get_Num_Cells() >> 2);
			b.m_pos      = position;
			b.m_rot      = new v2d(0,0);
			b.m_vec      = vec;
			b.m_duration = 10.0f;

			b.m_isize =
			b.m_size  = new v2d( sz, -1.0f );

			b.m_timer.Set_Seconds( b.m_duration );
			b.m_atimer.Set_Seconds( b.m_rate );
		}
	}
}
