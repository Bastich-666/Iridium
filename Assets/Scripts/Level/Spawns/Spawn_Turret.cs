// --------------------------------------------------------------------------------------------------------------
// A "Turret" map object (refactor Phase 3e). Settings: "<turret type> [h] [n]" (NME_Turret::Setup / Init).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Turret : Level_Spawn
	{
		public string m_turret;			// turret type name

		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				error = "no settings";
				return( false );
			}

			Token( type, 0, 256, out m_turret );		// Init reads the type name with a 256 character buffer
			Parse_Mode_Flags( type, 1, 64 );

			return( true );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Turret turret = Objects.Make<NME_Turret>();

			if( turret.Setup( p, sz, this ) )
				spawner.Add( turret );
		}
	}
}
