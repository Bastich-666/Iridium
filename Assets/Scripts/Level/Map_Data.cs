// --------------------------------------------------------------------------------------------------------------
// Plain data the level prefabs store for the TMX map structures (refactor Phase 3): properties, tilesets and the
// tile layer cells a Tilemap does not hold. Iridium > Import Levels fills them from the parse.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	// A Tiled custom property (TMX_Property), the whole union as parsed
	[Serializable]
	public struct Map_Property
	{
		public string  m_name;
		public PType   m_type;
		public string  m_string;
		public bool    m_string_null;    // Unity keeps null as "", and a property can be an empty string (glow="")
		public float   m_float;
		public int     m_int;
		public Vector4 m_colour;
		public bool    m_bool;
	}

	// A tileset slot (TMX_Tileset); the sprite is loaded by name as the parse did
	[Serializable]
	public struct Map_Tileset
	{
		public uint   m_base_index;
		public string m_name;
		public uint   m_tile_width, m_tile_height, m_total, m_columns;
		public string m_filename;
		public uint   m_image_width, m_image_height;
		public bool   m_has_tiles;       // m_tile was allocated (a tilecount; no Iridium tileset has per tile data in it)
		public string m_gfx;             // sprite sheet name loaded for it, null if none
	}

	// A tile layer cell kept outside the Tilemap: a value that is not a tile of the map's first tileset, which is
	// the only one the game draws (tiles of other tilesets, the collision layers' markers). Raw TMX value, flip
	// flags included.
	[Serializable]
	public struct Map_Cell
	{
		public int  m_index;             // y * width + x
		public uint m_value;
	}
}
