// --------------------------------------------------------------------------------------------------------------
// A "Structure", "Radar" or "Reactor" map object (refactor Phase 3e). Settings: the structure type name
// (the whole type string for a Structure; "Radar" and "Reactor" are their own type).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Structure : Level_Spawn
	{
		public string m_structure;		// structure type name

		// The importer passes "Radar" / "Reactor" for those objects (NME_Handler::Setup ignored their type string)
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			m_structure = type;

			return( true );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Structure structure = Objects.Make<NME_Structure>();

			if( structure.Setup( p, sz, this ) )
				spawner.Add( structure );
		}
	}
}
