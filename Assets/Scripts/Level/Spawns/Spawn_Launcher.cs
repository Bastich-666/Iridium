// --------------------------------------------------------------------------------------------------------------
// A "Launcher" map object (refactor Phase 3e). Settings: "<launcher type> [h] [n]" (NME_Launcher::Init).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Launcher : Level_Spawn
	{
		public string m_launcher;		// launcher type name

		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			Token( type, 0, 64, out m_launcher );
			Parse_Mode_Flags( type, 1, 64 );

			return( true );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Launcher launcher = Objects.Make<NME_Launcher>();

			if( launcher.Setup( p, sz, this ) )
				spawner.Add( launcher );
		}
	}
}
