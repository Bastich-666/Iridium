// --------------------------------------------------------------------------------------------------------------
// One map object of a level prefab (refactor Phase 3): a TMX object as parsed (enemy placements, paths,
// formations, collision polygons, checkpoints, the exit). Kept for Build_TMX and LevelCheck until refactor Phase
// 3f; the game uses the spawn prefab instances under each object layer's "Spawns" (Level_Placed, Phase 3e).
//
// Positions are in map pixels (64 per tile, y down) as in the TMX file. The GameObject is placed at the object's
// position for viewing in the editor only.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Map_Object : MonoBehaviour
	{
		// TMX_Object
		public uint           m_id;
		public string         m_name;
		public string         m_type;              // Iridium's packed settings ("7 2 2 1 Star_Blade")
		public Vector2        m_pos, m_size;
		public float          m_rot;
		public Vector3[]      m_points;            // polygon / polyline points (x, 0, y in pixels), empty if none
		public bool           m_has_properties;
		public Map_Property[] m_properties;

		// TMX_Object_Ex (from the object properties)
		public float          m_scale;
		public Vector4        m_colour_ex;
		public uint           m_drop_credits;

		// ----------------------------------------------------------------------------------------------------------
		void OnDrawGizmos()
		{
			Level_Map map = GetComponentInParent<Level_Map>();

			if( map == null )
				return;

			Gizmos.color = new Color( 1.0f, 0.6f, 0.1f, 0.8f );

			if( (m_points != null) && (m_points.Length > 1) )
			{
				for( int i=0; i<m_points.Length - 1; i++ )
					Gizmos.DrawLine( map.Pixel_To_Local( m_points[ i ].x, m_points[ i ].z ), map.Pixel_To_Local( m_points[ i+1 ].x, m_points[ i+1 ].z ) );
			}
			else
			{
				Vector3 a = map.Pixel_To_Local( m_pos.x, m_pos.y );
				Vector3 b = map.Pixel_To_Local( m_pos.x + m_size.x, m_pos.y + m_size.y );

				Gizmos.DrawWireCube( (a + b) * 0.5f, new Vector3( Mathf.Abs( b.x - a.x ), Mathf.Abs( b.y - a.y ), 0.0f ) + Vector3.one * 0.05f );
			}
		}
	}
}
