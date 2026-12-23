// --------------------------------------------------------------------------------------------------------------
// Port of NME Asteroid.h / NME Asteroid.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Mines (asteroids and asteroid spawners)
//
// Refactor Phase 4c: NME_Asteroid_Spawner is the component on the AsteroidSpawner prefab
// (Assets/Prefabs/Enemies/AsteroidSpawner.prefab, made by Iridium > Make Enemy Prefabs). Objects.Make puts a fresh
// one on a pooled instance of the prefab; App drives it. Split from NME_Asteroid.cs (one class per file, so that
// each can be a prefab component).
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
	// Refactor Phase 5 (update order): before its asteroids, which read its clipping
	[UnityEngine.DefaultExecutionOrder( -30 )]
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


		public override void On_Make()
		{
			base.On_Make();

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

			a = Objects.Make<NME_Asteroid>();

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

			app.m_spawner.Add( a );

			return( a );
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
		public override void Tick( float tscale )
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
				m_disabled_by = app.m_objects.Find( m_disabled_by_id );

				if( m_disabled_by != null )
					m_disabled_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + (int)m_disabled_by_id );
			}
		}
	}
}
