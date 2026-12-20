// --------------------------------------------------------------------------------------------------------------
// A point handle of a placed object (refactor Phase 5 step 4b, James 2026-12-20): a child transform the object
// reads one of its polygon points from, in sibling order (Spawn_Laser_Wall). Drag it in the Scene view to move the
// point. Its local position is the point's offset from the object in TMX pixels (x, -y), as Level_Placed keeps
// them, so the game's maths is unchanged.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Level_Point : MonoBehaviour
	{
		// The offset from the object (pixels, y down)
		public Vector2 Offset()
		{
			Vector3 p = transform.localPosition;

			return( new Vector2( p.x, -p.y ) );
		}

		public void Set_Offset( Vector2 o )
		{
			transform.localPosition = new Vector3( o.x, -o.y, 0.0f );
		}

		void OnDrawGizmos()
		{
			Gizmos.color = new Color( 1.0f, 0.25f, 0.25f, 0.8f );
			Gizmos.DrawWireSphere( transform.position, 0.06f );
		}
	}
}
