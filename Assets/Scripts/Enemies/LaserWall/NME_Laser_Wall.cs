// --------------------------------------------------------------------------------------------------------------
// Port of NME Laser Wall.h / NME Laser Wall.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Laser Wall
//
// Refactor Phase 4c: NME_Laser_Wall is the component on the LaserWall prefab (Assets/Prefabs/Enemies/LaserWall.prefab,
// made by Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on a pooled instance of the prefab; App drives it.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Laser_Wall : NME
	{
		public const int MAX_LDendancies = 8;

		public bool      m_active;
		public uint      m_cidx;
		public Poly      m_coll;
		public new Timer m_timer       = new Timer();	// Hides Object::m_timer like the C++ member
		public uint[]    m_children_id = new uint  [ MAX_LDendancies ];
		public Object[]  m_children    = new Object[ MAX_LDendancies ];
		public bool      m_permanent;

		public override void On_Make()
		{
			base.On_Make();

			m_type      = O_NME_Laser_Wall;
			m_cidx      = 0xffffffff;
			m_active    = false;
			m_coll      = null;
			m_size      = new v2d( 0.05f, 0.0f );
			m_rot       = 0.0f;
			m_bonus     = B_Unknown;
			m_permanent = false;
			m_score     = 1500;

			m_picture = GetComponent<Object_Picture>();
			m_picture.Clear();

			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab
		public bool Setup( Spawn_Laser_Wall s )
		{
			App  app  = App.app;
			Poly poly = s.Make_Poly();

			if( poly.m_count == 0 )
			{
				App.Error( false, "Laser defense walls require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			m_active        = true;
			m_coll          = poly;
			m_gfx           = app.m_gfx[ GFX_NME_Laser_Wall ];
			m_coll.m_damage = 100.0f;
			m_id            = s.m_id;
			m_scale         = s.m_scale;

			if( !s.m_permanent )
			{
				for( uint i=0; i<s.m_children.Length; i++ )
				{
					// Use pointer as an index number for later pointer caching
					m_children_id[ i ] = s.m_children[ i ];
				}

				m_permanent = false;
			}
			else
			{
				m_permanent = true;
			}

			m_cidx = app.m_coll.Add_Clone( m_coll );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			m_timer.Reset();

			for( uint i=0; i<MAX_LDendancies; i++ )
			{
				m_children_id[ i ] = 0;
				m_children   [ i ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Tick( float tscale )
		{
			App app = App.app;

			// Editor pause
			if( app.m_disable )
			{
				NME_OSP( tscale );
				return;
			}

			// Clipped by any parent?
			if( Clipped() )
			{
				m_clipped = true;
				return;
			}

			m_vec  = m_pos - m_lpos;
			m_lpos = m_pos;

			Object_Update( tscale );

			if( !m_permanent )
			{
				uint i, c;

				for( i=0, c=0; i<MAX_LDendancies; i++ )
					if( m_children[ i ] != null )
						c++;

				if( c == 0 )
				{
					app.m_coll.Remove( m_cidx );

					app.m_spawner.Remove( this );

					app.Add_Score( m_score );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
			for( uint i=0; i<MAX_LDendancies; i++ )
			{
				if( m_children[i] == nme )
				{
					m_children[i] = null;

					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A beam of the wall, as Settle leaves it for Render
		struct Beam
		{
			public v2d   osp;
			public float rot, length;
		}

		readonly System.Collections.Generic.List<Beam> m_beams = new System.Collections.Generic.List<Beam>();

		// Places each beam in turn: the barrier hum from the nearest, and the beams on screen for Render. It stops at
		// the first that is off the screen, as the original did
		public override void Settle()
		{
			App app = App.app;

			m_beams.Clear();

			// Clipped assembly is any
			if( (m_parent != null) && m_parent.m_disable )
				return;

			v2d   rp, a, b, v;
			float rng, vol;
			uint  i, np;

			if( m_gfx != null )
			{
				np = m_coll.m_count;

				for( i=0; i<np-1; i++ )
				{
					a = App.Pixel2Percent( m_coll.m_points[i] );
					b = App.Pixel2Percent( m_coll.m_points[i+1] );
					v = b - a;

					m_rot = Calc_Angle( v.x, v.y );

					m_pos = a + (v * 0.5f);

					m_size.y = v.Magnitude();

					Object_Update( 1.0f );

					// Drone sound assoiated to barriers
					rp  = app.m_player.m_pos - m_pos;
					rng = rp.Magnitude();
					vol = 0.0f;

					if( rng < 0.5f )
					{
						vol = 1.0f;
					}
					else
					{
						vol = rng - 0.5f;

						if( vol > 1.0f )
						{
							vol = 1.0f;
						}

						vol = 1.0f - vol;
					}

					if( vol > app.m_nme.m_barrier_val )
					{
						app.m_nme.m_barrier_val = vol;
					}

					// Off screen
					m_clipped = App.Clip_Screen( m_osp + new v2d(0.5f,0.5f), new v2d(1.0f,1.0f) );

					if( m_clipped )
						return;

					m_beams.Add( new Beam { osp = m_osp, rot = m_rot, length = m_size.y } );

					// Where the drawing's last layer left the wall's screen position
					m_osp  = m_osp * 1.06f;
					m_osp += new v2d(0.5f,0.5f);
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			// The flags App draws the laser wall sheet with
			const uint BATCH = S_Addition|S_Filter|S_Clear;

			App app = App.app;

			// Clipped assembly is any
			if( (m_parent != null) && m_parent.m_disable )
				return;

			v2d   at, osp, sz1, sz2, sz3, sz;
			float et, rot, length;

			foreach( Beam beam in m_beams )
			{
				osp    = beam.osp;
				rot    = beam.rot;
				length = beam.length;

				// PORT FIX (James, 2026-12-20): the shipped game's beams reached the wall's end points. By the source
				// they fall short: Set_Frame_Ex scales an explicit size.y by the screen height, while Get_OSP spaces
				// the ends in screen widths and by the wall's depth (scale + bottom offset). The beam length gets the
				// same projection as its ends. The texture scroll goes by |v|.
				float len = (m_scale + app.m_level.m_bottom_offset) / app.m_window.Get_Aspect();

				sz1 = new v2d(m_size.x*0.8f, length*len);
				sz2 = new v2d(m_size.x*1.6f, length*len);
				sz3 = new v2d(m_size.x*3.6f, length*len);
				et  = m_timer.Elapsed_Seconds();

				m_gfx.Set_Cell( 0, new v2d(0.0f,et*2.0f), new v2d(1.0f, 1.0f / length) );
				at = osp * 1.045f;
				at += new v2d(0.5f,0.5f);
				sz = sz3 * 1.045f;
				m_picture.Show_Scrolled( m_gfx, 0, at, sz, rot, new RGBA(0.6f,0,0,0.5f), S_Centre, BATCH, m_scale );

				m_gfx.Set_Cell( 0, new v2d(0.0f,et*2.4f), new v2d(1.0f, 2.4f / length) );
				at = osp * 1.03f;
				at += new v2d(0.5f,0.5f);
				sz = sz2 * 1.03f;
				m_picture.Show_Scrolled( m_gfx, 0, at, sz, rot, RGBA.RED, S_Centre, BATCH, m_scale );

				m_gfx.Set_Cell( 0, new v2d(0.0f,et*1.2f), new v2d(1.0f, 1.0f / length) );
				at = osp * 1.06f;
				at += new v2d(0.5f,0.5f);
				sz = sz1 * 1.06f;
				m_picture.Show_Scrolled( m_gfx, 0, at, sz, rot, RGBA.CYAN, S_Centre, BATCH, m_scale );

				m_gfx.Set_Cell( 0, new v2d(0.0f,-et*1.33f), new v2d(1.0f, 1.0f / length) );
				at = osp * 1.045f;
				at += new v2d(0.5f,0.5f);
				sz = sz3 * 1.045f;
				m_picture.Show_Scrolled( m_gfx, 0, at, sz3, rot, new RGBA(1,0,0,0.35f), S_Centre, BATCH, m_scale );

				m_gfx.Set_Cell( 0, new v2d(0.0f,-et*1.66f), new v2d(1.0f, 4.2f / length) );
				at = osp * 1.03f;
				at += new v2d(0.5f,0.5f);
				sz = sz2 * 1.03f;
				m_picture.Show_Scrolled( m_gfx, 0, at, sz, rot, new RGBA(0.2f,0.6f,0,1), S_Centre, BATCH, m_scale );

				m_gfx.Set_Cell( 0, new v2d(0.0f,-et*2.1f), new v2d(1.0f, 3.3f / length) );
				at = osp * 1.06f;
				at += new v2d(0.5f,0.5f);
				sz = sz1 * 1.06f;
				m_picture.Show_Scrolled( m_gfx, 0, at, sz, rot, new RGBA(0,0.5f,0.5f,1), S_Centre, BATCH, m_scale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Laser_Wall\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Find_Refs()
		{
			App  app = App.app;
			uint i;

			for( i=0; i<MAX_LDendancies; i++ )
			{
				if( m_children_id[ i ] > 0 )
				{
					m_children[ i ] = app.m_objects.Find( m_children_id[ i ] );
					if( m_children[ i ] != null )
						m_children[ i ].Inform_Add( this );
					else
						App.Error( false, "Unable to find object id " + (int)m_children_id[ i ] + "!!!" );
				}
			}
		}
	}
}
