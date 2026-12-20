// --------------------------------------------------------------------------------------------------------------
// A "Laser_Wall" map object (refactor Phase 3e): a polygon (the wall).
//
// Settings (NME_Laser_Wall::Setup): none for a permanent wall, else "<count> <id> <id> ...", the objects that
// keep it up (count clamped to MAX_LDendancies).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Laser_Wall : Level_Spawn
	{
		public bool   m_permanent = true;	// no settings
		public uint[] m_children;			// ids of the objects keeping it up

		// ----------------------------------------------------------------------------------------------------------
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				m_permanent = true;
				m_children  = new uint[ 0 ];
				return( true );
			}

			// ORIGINAL BUG: buf is 16 chars but Get_String is told it is 256 (harmless here)
			string buf;
			uint   i, n;

			Token( type, 0, 256, out buf );
			n = (uint)atoi( buf );

			if( n > NME_Laser_Wall.MAX_LDendancies )
				n = NME_Laser_Wall.MAX_LDendancies;

			m_children = new uint[ n ];

			for( i=0; i<n; i++ )
			{
				Token( type, (int)(i+1), 256, out buf );
				m_children[ i ] = (uint)atoi( buf );
			}

			m_permanent = false;

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Laser_Wall wall = Objects.Make<NME_Laser_Wall>();

			if( wall.Setup( this ) )
				spawner.Add( wall );
		}
	}
}
