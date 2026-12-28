// --------------------------------------------------------------------------------------------------------------
// Port of Smoke.h / Smoke.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Smoke effect
//
// Render shows the particles through the smoke's renderers (Effect_Looks), as puffs of its flipbook.
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.GFX_Types;
using static Iridium.AppDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class Smoke_Particle
	{
		public bool  m_active;
		public v2d   m_pos,
		             m_vec,
		             m_osp;
		public float m_size,
		             m_expansion,
		             m_scale,
		             m_bang;
		public Timer m_timer = new Timer();

		public Smoke_Particle()
		{
			m_active    = false;
			m_pos       =
			m_vec       =
			m_osp       = new v2d(0,0);
			m_size      =
			m_expansion =
			m_scale     = 0.0f;
			m_bang      = look_frand() * D360;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			App    app = App.app;
			float  pct, scl, rot;
			Sprite spr;

			if( m_active )
			{
				if( m_timer.Expired() )
				{
					m_active = false;
				}
				else
				{
					m_osp = app.Rel( m_pos );

					if( (m_osp.x > -0.6f) && (m_osp.x < 0.6f) )
					{
						pct    = m_timer.Percent_Elapsed();
						scl    = m_scale + (0.15f * pct);
						m_osp *= (scl + app.m_level.m_bottom_offset);
						spr    = app.m_gfx[ (scl > 1.06) ? GFX_Smoke : GFX_Smoke_Back ];
						rot    = (D45 * pct) + m_bang;

						m_osp.y /= app.m_window.Get_Aspect();
						m_osp   += new v2d( 0.5f, 0.5f );

						float sz;
						RGBA  clr;

						sz  = m_size + (pct * m_expansion);
						clr = new RGBA( 1,1,1, (float)Math.Sin( pct*D180 ) * 0.3f );

						// Effects upgrade: the puff flipbook, where its texture is there (it is not in git)
						if( !Game_World.Active() || !Effect_Looks.Puff( pct, spr, m_osp, sz, rot, clr, S_Alpha|S_Centre, scl ) )
						{
							Effect_Looks.Frame( Effect_Set.Smoke, spr, 0, m_osp, new v2d(sz,-1), rot, clr, S_Alpha|S_Centre,
							                    S_Alpha|S_Filter|S_Clear, scl );
						}
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Process( v2d pos, v2d vec, float size )
		{
			v2d off = m_pos - pos;

			if( Math.Abs(off.x) < size )
			{
// sqrt optimisation
//				float rng = off.Magnitude();
				float rng = off.Magnitude2();

//				if( rng < size )
				if( rng < (size * size) )
				{
					float pct = 1.0f - (rng / size);
					float len = 0.0002f * pct;

					off.Set_Length( len );
					off += vec * 0.025f;

					m_vec += off;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			App app = App.app;

			if( m_active )
			{
				// Dynamic smoke
				if( app.m_dynamic_smoke > 0 )
				{
					Process( app.m_player.m_pos, app.m_player.m_vec, 0.025f );

					// More than just player interation
					if( app.m_dynamic_smoke > 1 )
					{
						NME            nme;
						NME_Asm_Object naobj;

						for( uint i=0; i<MAX_NME; i++ )
						{
							nme = app.m_spawner.m_nme[ i ];

							if( (nme != null) && (!nme.m_clipped) )
							{
								switch( nme.m_type )
								{
									case O_NME_Asm_Object:
										// Assemblies also
										if( app.m_dynamic_smoke == 2 )
										{
											naobj = (NME_Asm_Object)nme;

											if( naobj.m_assembly.m_health > 0.0f )
												Process( nme.m_pos, nme.m_vec*2.0f, 0.03f );
										}
										break;

									case O_NME_Path_Walker:
									case O_NME_Mine:
									case O_NME_Asteroid:
										Process( nme.m_pos, nme.m_vec, nme.m_size.x * 0.5f );
										break;
								}
							}
						}
					}
				}

				m_pos += m_vec;
				m_vec *= 0.985f;
			}
		}
	}

	// ==============================================================================================================
	public class Smoke_Emitter
	{
		public const int MAX_Emitter_Particles = 10;

		public Smoke_Particle[] m_particles = new Smoke_Particle[ MAX_Emitter_Particles ];
		public bool             m_active,
		                        m_clipped;
		public Object           m_parent;
		public v2d              m_pos,
		                        m_size;
		public float            m_rate,
		                        m_scale,
		                        m_duration;
		public Timer            m_timer = new Timer();

		public Smoke_Emitter()
		{
			for( int i=0; i<MAX_Emitter_Particles; i++ )
				m_particles[ i ] = new Smoke_Particle();

			m_active   =
			m_clipped  = false;
			m_parent   = null;
			m_pos      =
			m_size     = new v2d(0,0);
			m_rate     =
			m_scale    = 0.0f;
			m_duration = 2.0f;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( float rate, Object parent )
		{
			m_active = true;
			m_rate   = rate;
			m_parent = parent;

			m_timer.Set_Seconds( rate );

			for( uint i=0; i<MAX_Emitter_Particles; i++ )
				m_particles[ i ].m_active = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( float rate, v2d location, v2d size, float scale )
		{
			m_active = true;
			m_rate   = rate;
			m_parent = null;
			m_pos    = location;
			m_size   = size;
			m_scale  = scale;

			m_timer.Set_Seconds( rate );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Particle( v2d location, float size, v2d vec, float scale, float rate = 2.0f )
		{
			uint           i;
			Smoke_Particle p;

			for( i=0; i<MAX_Emitter_Particles; i++ )
			{
				p = m_particles[ i ];

				if( !p.m_active )
				{
					float noise = 0.00025f;

					vec.x += look_frand( -noise, noise );
					vec.y += look_frand( -noise, noise );

					p.m_active    = true;
					p.m_pos       = location;
					p.m_vec       = vec;
					p.m_size      = size;
					p.m_expansion = size;
					p.m_scale     = scale;

					p.m_timer.Set_Seconds( rate );
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			App   app = App.app;
			uint  i;
			v2d   dif;
			NME   n;
			float sz;

			if( !m_active || (m_rate == 0.0f) )
			{
				m_clipped = true;
				return;
			}

			if( m_parent != null )
				dif = app.Rel( m_parent.m_pos );
			else
				dif = app.Rel( m_pos );

			if( Math.Abs( dif.x ) >= 1.5f )
			{
				m_clipped = true;
				return;
			}

			m_clipped = false;

			for( i=0; i<MAX_Emitter_Particles; i++ )
				m_particles[ i ].Update( tscale );

			if( m_timer.Expired() )
			{
				m_timer.Set_Seconds( m_rate );

				if( m_parent != null )
				{
					n  = (NME)m_parent;
					sz = n.m_size.x;

					if( sz > 0.2f )
						sz = 0.2f;

					Add_Particle( n.m_pos, sz, n.m_vec, n.m_scale, m_duration );
				}
				else
				{
					sz = m_size.x;

					if( sz > 0.2f )
						sz = 0.2f;

					Add_Particle( m_pos, sz, new v2d(0,0), m_scale, m_duration );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			if( m_clipped )
				return;

			uint           i;
			Smoke_Particle p;

			for( i=0; i<MAX_Emitter_Particles; i++ )
			{
				p = m_particles[ i ];

				if( p.m_active )
					p.Render();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Pause()
		{
			uint           i;
			Smoke_Particle p;

			// ORIGINAL BUG: calls Paused() (a status query) instead of Pause(), so the emitter timer keeps running.
			m_timer.Paused();

			for( i=0; i<MAX_Emitter_Particles; i++ )
			{
				p = m_particles[ i ];

				if( p.m_active )
					p.m_timer.Pause();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resume()
		{
			uint           i;
			Smoke_Particle p;

			m_timer.Resume();

			for( i=0; i<MAX_Emitter_Particles; i++ )
			{
				p = m_particles[ i ];

				if( p.m_active )
					p.m_timer.Resume();
			}
		}
	}

	// ==============================================================================================================
	public class Smoke_Handler
	{
		public const int MAX_Smoke_Emitter = 256;

		public Smoke_Emitter[] m_emitters = new Smoke_Emitter[ MAX_Smoke_Emitter ];
		public uint            m_emitter_max;

		public Smoke_Handler()
		{
			for( int i=0; i<MAX_Smoke_Emitter; i++ )
				m_emitters[ i ] = new Smoke_Emitter();

			m_emitter_max = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			uint i;

			for( i=0; i<m_emitter_max; i++ )
				m_emitters[ i ].m_active = false;

			m_emitter_max = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			uint i;

			for( i=0; i<m_emitter_max; i++ )
				m_emitters[ i ].Update( tscale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			uint i;

			for( i=0; i<m_emitter_max; i++ )
				m_emitters[ i ].Render();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Smoke_Emitter Add_Emitter( float rate, Object parent )
		{
			uint          i;
			Smoke_Emitter e;

			// check we have not already attached an emitter
			for( i=0; i<m_emitter_max; i++ )
			{
				e = m_emitters[ i ];

				// Dont add if its already been done
				if( e.m_active )
					if( e.m_parent == parent )
						return( null );
			}

			// Add it
			if( m_emitter_max < MAX_Smoke_Emitter )
			{
				e = m_emitters[ m_emitter_max++ ];
				e.Setup( rate, parent );

				return( e );
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Smoke_Emitter Add_Emitter( float rate, v2d location, v2d size, float scale )
		{
			uint          i;
			Smoke_Emitter e;

			// ORIGINAL BUG: only reuses inactive slots below m_emitter_max and never grows the list, so this
			// fails if every slot in use is active (and always fails when the list is empty).
			for( i=0; i<m_emitter_max; i++ )
			{
				e = m_emitters[ i ];

				if( !e.m_active )
				{
					e.Setup( rate, location, size, scale );

					return( e );
				}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Remove_Emitter( Object parent )
		{
			for( uint i=0; i<m_emitter_max; i++ )
			{
				if( m_emitters[ i ].m_parent == parent )
				{
					m_emitters[ i ].m_active = false;
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Pause()
		{
			for( uint i=0; i<m_emitter_max; i++ )
				if( m_emitters[ i ].m_parent != null )
					m_emitters[ i ].Pause();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resume()
		{
			for( uint i=0; i<m_emitter_max; i++ )
				if( m_emitters[ i ].m_parent != null )
					m_emitters[ i ].Resume();
		}
	}
}
