// --------------------------------------------------------------------------------------------------------------
// Port of NME Asteroid.h / NME Asteroid.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Mines (asteroids and asteroid spawners)
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.CRT;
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

		public NME_Asteroid()
		{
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
		public override void Update( float tscale )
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
			App.app.m_nme.Remove( this );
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
					m_anims.Render( m_osp, 0.0f, m_size, m_colour );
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
						ast  = new NME_Asteroid();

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

						app.m_nme.Add( ast );
					}

					app.Add_Explosion( GFX_Explosion, GFX_Glow, m_pos, new v2d(-m_vec.x, m_vec.y)*0.75f, 3, new v2d(0.9f, 1.1f), m_size.x, 0.01f, new v2d(0.00025f, 0.00125f), m_size, m_scale );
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

	// ==============================================================================================================
	public class NME_Asteroid_Spawner : NME
	{
		public const int MAX_ADendancies = 256;

		public uint     m_max_child;
		public Object[] m_children = new Object[ NME_Silo.MAX_SDendancies ];

		public float    m_speed_min;
		public float    m_speed_max;

		public float    m_spawn_rate;
		public v2d      m_start_vec;
		public float    m_range;

		public bool     m_disabled;
		public uint     m_disabled_by_id;
		public Object   m_disabled_by;

		public float    m_left_edge, m_right_edge;


		public NME_Asteroid_Spawner()
		{
			m_type      = O_NME_Asteroid_Spawner;
			m_max_child = 50;

			for( uint i=0; i<MAX_ADendancies; i++ )
				m_children[ i ] = null;

			m_max_health = 10.0f;

			m_speed_min = 0.001f;
			m_speed_max = 0.005f;

			m_spawn_rate = 2.0f;

			m_size.x     =  0.125f;
			m_size.y     = -1.0f;

			m_disabled       = false;
			m_disabled_by_id = 0;
			m_disabled_by    = null;

			m_left_edge = float.MaxValue;
			m_right_edge = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public NME_Asteroid Generate( bool start_line )
		{
			App          app = App.app;
			NME_Asteroid a;
			v2d          p, v;
			uint         i;

			p = m_pos + (m_start_vec * frand());

			if( start_line )
				v = new v2d(0,0);
			else
				v = m_vec * frand();

			a = new NME_Asteroid();

			a.m_ipos = p;
			a.m_pos  = p + v;
			a.m_ivec =
			a.m_vec  = m_vec * frand( m_speed_min, m_speed_max );

			a.m_parent  = this;
			a.m_health  = m_max_health;
			a.m_score   = m_score;
			a.m_size    = new v2d( frand(0.08f, 0.15f), -1 );

			i = (uint)((int)GFX_NME_Asteroid + (rand() % 3));

			a.Add_Anim( app.m_gfx[ i ], frand( 0.033f, 0.044f ) );
			uint nc = (uint)a.m_anims.m_gfx.Get_Num_Cells();

			a.m_anims.m_frame = (int)((uint)rand() % nc);

			app.m_nme.Add( a );

			return( a );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( TMX_Object_Ex obj )
		{
			App app = App.app;

			if( obj.m_poly.m_count == 0 )
			{
				App.Error( false, "Asteroid spawners require a poly with 2 section / 3 points\n" );
				return( false );
			}

			string buf;
			int    i;
			v2d    v1, v2;

			// Parameters
			i = 0;

			while( CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, i, out buf, 64, CF_Mode.CFM_Standard ) != 0 )
			{
				switch( buf[0] )
				{
					// ORIGINAL BUG: m_speed_min starts at 0.001f so it is never 0, every 's' sets the max speed
					case 's':
					case 'S':
						if( m_speed_min == 0.0f )
							m_speed_min = (float)atof( buf.Substring(1) );
						else
							m_speed_max = (float)atof( buf.Substring(1) );
						break;

					case 'r':
					case 'R':
						m_spawn_rate = (float)atof( buf.Substring(1) );
						break;

					case 'd':
					case 'D':
						m_disabled_by_id = (uint)atoi( buf.Substring(1) );
						break;

					case 'q':
					case 'Q':
						m_max_child = (uint)atoi( buf.Substring(1) );
						break;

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

				// Next parameter if any
				i++;
			}

			return( Setup_Area( obj.m_poly ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: the end of Setup (the spawn area from the polygon), shared with the prefab setup
		bool Setup_Area( Poly poly )
		{
			App   app = App.app;
			int   i;
			v2d   v1, v2;

			// Setup
			m_pos = poly.Get_Point_XZ( 1 ) / (float)app.m_level.m_pos_h;
			v1    = poly.Get_Point_XZ( 0 ) / (float)app.m_level.m_pos_h;
			v2    = poly.Get_Point_XZ( 2 ) / (float)app.m_level.m_pos_h;

			m_start_vec = v2 - m_pos;

			m_vec   = v1 - m_pos;
			m_range = m_vec.Magnitude();

			m_rot = Calc_Angle( m_vec.x, m_vec.y );

			// Find extents
			v2d[] pnts = { m_pos, v2, m_pos+m_vec, v2+m_vec };
			for( i=0; i<4; i++ )
			{
				if( pnts[i].x < m_left_edge  )    m_left_edge  = pnts[i].x;
				if( pnts[i].x > m_right_edge )    m_right_edge = pnts[i].x;
			}
			m_left_edge  -= 1.0f;
			m_right_edge += 1.0f;

			// Pre fill
			for( uint c=0; c<m_max_child; c++ )
			{
				m_children[ c ] = Generate( false );
			}

			m_timer.Reset();

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab (the settings in the order Setup applied them)
		public bool Setup( Spawn_Asteroids s )
		{
			Poly poly = s.Make_Poly();

			if( poly.m_count == 0 )
			{
				App.Error( false, "Asteroid spawners require a poly with 2 section / 3 points\n" );
				return( false );
			}

			// ORIGINAL BUG: m_speed_min starts at 0.001f so it is never 0, every 's' sets the max speed
			foreach( float speed in s.m_speeds )
			{
				if( m_speed_min == 0.0f )
					m_speed_min = speed;
				else
					m_speed_max = speed;
			}

			if( s.m_has_spawn_rate )     m_spawn_rate     = s.m_spawn_rate;
			if( s.m_has_disabled_by )    m_disabled_by_id = s.m_disabled_by_id;
			if( s.m_has_max_child )      m_max_child      = s.m_max_child;

			if( !s.Mode_Ok() )
				return( false );

			return( Setup_Area( poly ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
		{
			App app = App.app;

			if( m_disabled )
				return;

			// Clip
			if( (app.m_player.m_pos.x < m_left_edge) || (app.m_player.m_pos.x > m_right_edge) )
			{
				m_clipped = true;
				return;
			}
			m_clipped = false;

			uint i, f;

			if( !m_timer.Expired() )
				return;

			// Check children incase a new one needs spawning
			for( i=0, f=MAX_ADendancies; i<m_max_child; i++ )
			{
				if( m_children[ i ] == null )
				{
					f = i;
					break;
				}
			}

			// Spawn in slot f
			if( f != MAX_ADendancies )
			{
				m_children[ f ] = Generate( true );

				m_timer.Set_Seconds( m_spawn_rate );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
			// Waiting for a special object to stop path?
			if( !m_disabled && (nme == m_disabled_by) )
			{
				m_disabled = true;
				return;
			}

			for( uint i=0; i<MAX_ADendancies; i++ )
			{
				if( m_children[ i ] == nme )
				{
					m_children[ i ] = null;
					break;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Astreroid Spawner\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Find_Refs()
		{
			App app = App.app;

			if( m_disabled_by_id > 0 )
			{
				m_disabled_by = app.Find_Object( m_disabled_by_id );

				if( m_disabled_by != null )
					m_disabled_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + (int)m_disabled_by_id );
			}
		}
	}
}
