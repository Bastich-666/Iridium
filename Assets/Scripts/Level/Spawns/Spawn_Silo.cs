// --------------------------------------------------------------------------------------------------------------
// A "Silo_Launcher", "Silo_Turret", "Silo_Mine" or "Silo_Rocket" map object (refactor Phase 3e).
//
// Settings (NME_Silo::Setup): "<sub type> [mine settings] [h|n] [max regeneration]". A mine silo has five values
// after the sub type: max children, radius, speed, shells, gap. The difficulty letter is only looked for at that
// one place, and the regeneration count is the token after it (atoi, so a word gives 0); 5 if there is none.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;
using static Iridium.Silo_Type;

namespace Iridium
{
	public class Spawn_Silo : Level_Spawn
	{
		public Silo_Type m_silo_type;		// set by the prefab (the object's name)
		public string    m_sub_type;		// launcher / turret / mine / rocket type name
		public uint      m_max_regen = 5;

		// Mine silos
		public uint      m_max_child;
		public float     m_radius;
		public float     m_speed;
		public uint      m_shells;
		public float     m_gap;

		// ----------------------------------------------------------------------------------------------------------
		public override bool Parse( string type, out string error )
		{
			string buf;
			int    c;

			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			c = 0;

			if( Token( type, c++, 64, out m_sub_type ) == 0 )
			{
				error = "Silo requires knowing what type it is";
				return( false );
			}

			m_max_regen = 5;

			if( m_silo_type == ST_Mine )
			{
				Token( type, c++, 64, out buf );
				m_max_child = (uint)atoi( buf );

				Token( type, c++, 64, out buf );
				m_radius = (float)atof( buf );

				Token( type, c++, 64, out buf );
				m_speed = (float)atof( buf );

				Token( type, c++, 64, out buf );
				m_shells = (uint)atoi( buf );

				Token( type, c++, 64, out buf );
				m_gap = (float)atof( buf );
			}

			// Correct_Mode
			if( Token( type, c, 64, out buf ) != 0 )
			{
				if( char.ToUpperInvariant( buf[0] ) == 'H' )
				{
					c++;
					m_hard_only = true;
				}
				if( char.ToUpperInvariant( buf[0] ) == 'N' )
				{
					c++;
					m_not_hard = true;
				}
			}

			// Regeneration
			if( Token( type, c, 64, out buf ) != 0 )
			{
				c++;
				m_max_regen = (uint)atoi( buf );
			}

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Silo silo = Objects.Make<NME_Silo>();

			if( silo.Setup( p, sz, this ) )
				spawner.Add( silo );
		}
	}
}
