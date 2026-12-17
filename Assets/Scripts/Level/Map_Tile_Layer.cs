// --------------------------------------------------------------------------------------------------------------
// One tile layer of a level prefab (refactor Phase 3): a TMX tile layer as a Unity Tilemap.
//
// Tiles of the map's first tileset are in the Tilemap (cell x, -y - 1; Tiled's flip flags as the tile's transform
// matrix, see Map_Tiles). Anything else the layer holds is in m_cells. The rest of the TMX layer (name, colour,
// properties) and what Iridium's layer callback made of the properties (parallax scale, additive, glow, distort)
// are kept as they were parsed.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.Tilemaps;

namespace Iridium
{
	[RequireComponent( typeof( Tilemap ) )]
	public class Map_Tile_Layer : MonoBehaviour
	{
		// TMX_Layer
		public string         m_name;
		public Vector4        m_colour;
		public Vector2        m_offset;
		public TMX_Types      m_type;
		public bool           m_has_properties;
		public Map_Property[] m_properties;

		// TMX_TLayer
		public bool           m_visible;
		public uint           m_width, m_height, m_sz;
		public Map_Cell[]     m_cells;

		// TMX_TLayer_Ex (from the layer properties)
		public float          m_scale;
		public bool           m_add;
		public bool           m_glow;
		public Vector2        m_freq1, m_freq2;
		public float          m_offset_ex;
		public float          m_distort, m_amp1, m_amp2, m_speed1, m_speed2;
	}
}
