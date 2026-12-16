// --------------------------------------------------------------------------------------------------------------
// Imported .spr file (made by the SprImporter editor script).
//
// m_source keeps the original .spr bytes, which the runtime Sprite::Load port parses exactly as
// the C++ did. The cell list (in cell index order) and the sliced Unity Sprites are for editor use
// and for later work on the sequel; the port itself does not use them.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	public class SpriteSheet : ScriptableObject
	{
		[Serializable]
		public struct Cell
		{
			public Vector2 m_pos;      // UV position (0-1, top left origin as in JEng)
			public Vector2 m_size;     // UV size
			public bool    m_mirror_u;
			public bool    m_mirror_v;
		}

		public byte[]                 m_source;
		public string[]               m_textures;
		public Texture2D[]            m_texture_assets;
		public Cell[]                 m_cells;
		public UnityEngine.Sprite[]   m_sprites;
		public int                    m_frames;
	}
}
