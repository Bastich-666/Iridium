// --------------------------------------------------------------------------------------------------------------
// Plain data the level prefabs store for the TMX map structures (refactor Phase 3): properties, tilesets and the
// tile layer cells a Tilemap does not hold. Level_Map_Build turns them back into the TMX classes the game uses.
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

		public static Map_Property[] From( TMX_Properties props )
		{
			Map_Property[] list = new Map_Property[ (props.m_properties != null) ? props.m_num_properties : 0 ];

			for( int i=0; i<list.Length; i++ )
			{
				TMX_Property p = props.m_properties[ i ];

				p.Get_Raw( out string s, out float f, out int n, out RGBA c, out bool b );

				list[ i ] = new Map_Property
				{
					m_name   = p.m_name,
					m_type   = p.m_type,
					m_string      = s,
					m_string_null = (s == null),
					m_float  = f,
					m_int    = n,
					m_colour = new Vector4( c.x, c.y, c.z, c.w ),
					m_bool   = b,
				};
			}

			return( list );
		}

		// has_array: whether the parse allocated the array (a <properties> block, even an empty one)
		public static void To( Map_Property[] list, bool has_array, TMX_Properties props )
		{
			if( !has_array )
				return;

			props.Allocate_Properties( (uint)list.Length );

			for( int i=0; i<list.Length; i++ )
			{
				Map_Property m = list[ i ];

				props.m_properties[ i ].Set_Raw( m.m_type, Level_Map.N( m.m_name ), m.m_string_null ? null : (m.m_string ?? ""), m.m_float, m.m_int,
				                                 new RGBA( m.m_colour.x, m.m_colour.y, m.m_colour.z, m.m_colour.w ), m.m_bool );
			}
		}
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
