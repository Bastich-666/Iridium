// --------------------------------------------------------------------------------------------------------------
// An "Exit" map object (refactor Phase 3e): the level's exit area (Level_Tasks::Set_Exit uses the first one).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Level_Exit : Level_Placed
	{
		// TMX_Object_Ex::Make_Poly: the polygon in screen units, its bounds one unit deeper each way on y
		public Poly Make_Exit_Poly()
		{
			Poly poly;
			uint i;

			poly = Make_Poly().Clone();
			poly.m_bounds.Reset();

			// Convert poly pixel location into a % screen size
			for( i=0; i<poly.m_count; i++ )
			{
				poly.m_points[ i ] /= (float)App.app.m_level.m_pos_h;
				poly.m_bounds.Expand( poly.m_points[ i ] );
			}

			poly.m_bounds.m_xyz1 -= new v3d(0, 1, 0 );
			poly.m_bounds.m_xyz2 += new v3d(0, 1, 0 );
			poly.m_bounds.Update();

			return( poly );
		}

		protected override Color Gizmo_Colour()
		{
			return( new Color( 1.0f, 1.0f, 0.3f, 0.8f ) );
		}
	}
}
