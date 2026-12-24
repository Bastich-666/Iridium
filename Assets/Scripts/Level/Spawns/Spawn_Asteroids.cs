// --------------------------------------------------------------------------------------------------------------
// An "Asteroids" map object (refactor Phase 3e): an asteroid spawner. Its polygon's three points are the spawn
// point (1), the direction and range (0) and the start spread (2).
//
// Settings (NME_Asteroid_Spawner::Setup): params from the first token on: s<speed>, r<spawn rate>,
// d<id> (disabled by), q<max children>, h (hard only), n (not hard). The speeds are kept in order, as the setup
// applies each one in turn.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Asteroids : Level_Spawn
	{
		public float[] m_speeds;			// each 's' in order
		public bool    m_has_spawn_rate;
		public float   m_spawn_rate;
		public bool    m_has_disabled_by;
		public uint    m_disabled_by_id;
		public bool    m_has_max_child;
		public uint    m_max_child;

#if UNITY_EDITOR
		// ----------------------------------------------------------------------------------------------------------
		public override bool Parse( string type, out string error )
		{
			List<float> speeds = new List<float>();
			string      buf;
			int         i;

			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			i = 0;

			while( Token( type, i, 64, out buf ) != 0 )
			{
				switch( buf[0] )
				{
					case 's':
					case 'S':
						speeds.Add( (float)atof( buf.Substring(1) ) );
						break;

					case 'r':
					case 'R':
						m_has_spawn_rate = true;
						m_spawn_rate     = (float)atof( buf.Substring(1) );
						break;

					case 'd':
					case 'D':
						m_has_disabled_by = true;
						m_disabled_by_id  = (uint)atoi( buf.Substring(1) );
						break;

					case 'q':
					case 'Q':
						m_has_max_child = true;
						m_max_child     = (uint)atoi( buf.Substring(1) );
						break;

					case 'h':
					case 'H':
						m_hard_only = true;
						break;

					case 'n':
					case 'N':
						m_not_hard = true;
						break;
				}

				// Next parameter if any
				i++;
			}

			m_speeds = speeds.ToArray();

			return( true );
		}
#endif

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Asteroid_Spawner asteroids = Objects.Make<NME_Asteroid_Spawner>( on );

			if( asteroids.Setup( this ) )
				spawner.Add( asteroids );
		}
	}
}
