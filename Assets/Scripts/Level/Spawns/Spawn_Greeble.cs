// --------------------------------------------------------------------------------------------------------------
// A "Greeble" map object (refactor Phase 3e). Settings: the greeble sprite cell (atoi of the type string).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Greeble : Level_Spawn
	{
		public uint m_cell;				// greeble sprite cell

		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			m_cell = (uint)atoi( type );

			return( true );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Greeble greeble = Objects.Make<NME_Greeble>();

			if( greeble.Setup( p, sz, this ) )
				spawner.Add( greeble );
		}
	}
}
