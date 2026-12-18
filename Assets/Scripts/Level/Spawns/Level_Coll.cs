// --------------------------------------------------------------------------------------------------------------
// A "Coll" map object (refactor Phase 3e): a collision polygon of the level (Coll_Handler::Setup).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Level_Coll : Level_Placed
	{
		protected override Color Gizmo_Colour()
		{
			return( new Color( 0.3f, 1.0f, 0.3f, 0.8f ) );
		}
	}
}
