// --------------------------------------------------------------------------------------------------------------
// One object layer of a level prefab (refactor Phase 3): a TMX object group. What was placed from its objects
// is under its "Spawns" child (Import Level Spawns, refactor Phase 3e), in the order the game walks them (by id).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Map_Object_Layer : MonoBehaviour
	{
		// TMX_Layer
		public string         m_name;
		public Vector4        m_colour;
		public Vector2        m_offset;
		public TMX_Types      m_type;
		public bool           m_has_properties;
		public Map_Property[] m_properties;
	}
}
