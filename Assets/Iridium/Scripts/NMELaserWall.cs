// --------------------------------------------------------------------------------------------------------------
// Port of NME Laser Wall.h / NME Laser Wall.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Laser Wall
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

		public NME_Laser_Wall()
		{
			m_type      = O_NME_Laser_Wall;
			m_cidx      = 0xffffffff;
			m_active    = false;
			m_coll      = null;
			m_size      = new v2d( 0.05f, 0.0f );
			m_rot       = 0.0f;
			m_bonus     = B_Unknown;
			m_permanent = false;
			m_score     = 1500;

			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( TMX_Object_Ex obj )
		{
			App app = App.app;

			if( obj.m_poly.m_count == 0 )
			{
				App.Error( false, "Laser defense walls require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			m_active        = true;
			m_coll          = obj.m_poly;
			m_gfx           = app.m_gfx[ GFX_NME_Laser_Wall ];
			m_coll.m_damage = 100.0f;
			m_id            = obj.m_id;
			m_scale         = obj.m_scale;

			if( obj.m_type != null )
			{
				// ORIGINAL BUG: buf is 16 chars but Get_String is told it is 256 (harmless here)
				string buf;
				uint   i, n;

				CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, 0, out buf, 256, CF_Mode.CFM_Standard );
				n = (uint)atoi( buf );

				if( n > MAX_LDendancies )
					n = MAX_LDendancies;

				for( i=0; i<n; i++ )
				{
					CFile.Get_String( obj.m_type, (uint)obj.m_type.Length, (int)(i+1), out buf, 256, CF_Mode.CFM_Standard );

					// Use pointer as an index number for later pointer caching
					m_children_id[ i ] = (uint)atoi( buf );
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
		public override void Update( float tscale )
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

					app.m_nme.Remove( this );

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
		public override void Render()
		{
			App app = App.app;

			// Clipped assembly is any
			if( (m_parent != null) && m_parent.m_disable )
				return;

			v2d   rp, a, b, v, osp, sz1, sz2, sz3,sz;
			float rng, vol, et;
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

					osp = m_osp;
					sz1 = new v2d(m_size.x*0.8f, m_size.y);
					sz2 = new v2d(m_size.x*1.6f, m_size.y);
					sz3 = new v2d(m_size.x*3.6f, m_size.y);
					et  = m_timer.Elapsed_Seconds();

					m_gfx.Set_Cell( 0, new v2d(0.0f,et*2.0f), new v2d(1.0f, 1.0f / m_size.y) );
					m_osp = osp * 1.045f;
					m_osp += new v2d(0.5f,0.5f);
					sz = sz3 * 1.045f;
					m_gfx.Set_Frame( m_gfx.Add_Frame(), 0, m_osp, sz, m_rot, new RGBA(0.6f,0,0,0.5f), S_Centre );

					m_gfx.Set_Cell( 0, new v2d(0.0f,et*2.4f), new v2d(1.0f, 2.4f / m_size.y) );
					m_osp = osp * 1.03f;
					m_osp += new v2d(0.5f,0.5f);
					sz = sz2 * 1.03f;
					m_gfx.Set_Frame( m_gfx.Add_Frame(), 0, m_osp, sz, m_rot, RGBA.RED, S_Centre );

					m_gfx.Set_Cell( 0, new v2d(0.0f,et*1.2f), new v2d(1.0f, 1.0f / m_size.y) );
					m_osp = osp * 1.06f;
					m_osp += new v2d(0.5f,0.5f);
					sz = sz1 * 1.06f;
					m_gfx.Set_Frame( m_gfx.Add_Frame(), 0, m_osp, sz, m_rot, RGBA.CYAN, S_Centre );

					m_gfx.Set_Cell( 0, new v2d(0.0f,-et*1.33f), new v2d(1.0f, 1.0f / m_size.y) );
					m_osp = osp * 1.045f;
					m_osp += new v2d(0.5f,0.5f);
					sz = sz3 * 1.045f;
					m_gfx.Set_Frame( m_gfx.Add_Frame(), 0, m_osp, sz3, m_rot,  new RGBA(1,0,0,0.35f), S_Centre );

					m_gfx.Set_Cell( 0, new v2d(0.0f,-et*1.66f), new v2d(1.0f, 4.2f / m_size.y) );
					m_osp = osp * 1.03f;
					m_osp += new v2d(0.5f,0.5f);
					sz = sz2 * 1.03f;
					m_gfx.Set_Frame( m_gfx.Add_Frame(), 0, m_osp, sz, m_rot, new RGBA(0.2f,0.6f,0,1), S_Centre );

					m_gfx.Set_Cell( 0, new v2d(0.0f,-et*2.1f), new v2d(1.0f, 3.3f / m_size.y) );
					m_osp = osp * 1.06f;
					m_osp += new v2d(0.5f,0.5f);
					sz = sz1 * 1.06f;
					m_gfx.Set_Frame( m_gfx.Add_Frame(), 0, m_osp, sz, m_rot, new RGBA(0,0.5f,0.5f,1), S_Centre );
				}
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
					m_children[ i ] = app.Find_Object( m_children_id[ i ] );
					if( m_children[ i ] != null )
						m_children[ i ].Inform_Add( this );
					else
						App.Error( false, "Unable to find object id " + (int)m_children_id[ i ] + "!!!" );
				}
			}
		}
	}
}
