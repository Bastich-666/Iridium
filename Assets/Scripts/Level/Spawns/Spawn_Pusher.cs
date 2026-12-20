// --------------------------------------------------------------------------------------------------------------
// A "Pusher" map object (refactor Phase 3e). No settings.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Pusher : Level_Spawn
	{
		public override bool Parse( string type, out string error )
		{
			error = null;
			return( true );
		}

		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz )
		{
			NME_Pusher pusher = Objects.Make<NME_Pusher>();

			if( pusher.Setup( p, sz, this ) )
				spawner.Add( pusher );
		}
	}
}
