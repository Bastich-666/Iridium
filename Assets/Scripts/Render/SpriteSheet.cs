// --------------------------------------------------------------------------------------------------------------
// A sprite sheet: what JEng5's Sprite::Load made of a .spr file (refactor Phase 2).
//
// Iridium > Import Sprite Sheets runs the original parser on each .spr in the original data folder and stores
// the sprite's state after the parse here (Assets/Data/Sprites). Sprite.Load copies it back in. The assets
// are the master copy; re-running the import overwrites edits.
//
// Counts of -1 mean the .spr never allocated that part (the array stays null in the Sprite).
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
			public Vector2 m_pos;        // UV position (0-1, top left origin as in JEng)
			public Vector2 m_size;       // UV size
			public float   m_aspect;     // size.x / size.y
			public Vector2 m_psize;      // pixel size (from texture 0 when the cell was set)
			public float   m_paspect;    // psize.x / psize.y
			public bool    m_mirror_u;
			public bool    m_mirror_v;
		}

		public string      m_path;               // "data/textures/<name>.spr", normalised (the lookup key)

		public int         m_frames   = -1;      // frame (quad) capacity
		public int         m_cb_max;             // cbi_size (unused by Iridium)

		public int         m_texture_count = -1;
		public string[]    m_textures;           // texture file names per slot (loaded through Texture_Manager)
		public Texture2D[] m_texture_assets;     // the same textures as assets

		public int         m_cell_count = -1;
		public Cell[]      m_cells;

		public float       m_base_line;
		public float       m_centre_line;
		public float       m_top_line;
		public float       m_bottom_line;
		public float       m_widest;
		public float       m_fixed_width;

		public string[]    m_errors;             // messages the parse logged (logged again when loaded)
	}
}
