// --------------------------------------------------------------------------------------------------------------
// A sprite sheet: what JEng5's Sprite::Load made of a .spr file (refactor Phase 2).
//
// Iridium > Import Sprite Sheets runs the original parser on each .spr in the original data folder. The cells
// become Unity sprites sliced on the sheet's first texture (edit them in the Sprite Editor), and this asset keeps
// the rest: which sprite is which cell, the texture list, the mirror flags and the font metrics. Sprite.Load
// rebuilds the sprite from it. The assets and the slices are the master copy; re-running the import overwrites
// edits.
//
// A cell keeps its original UV rectangle here when no Unity sprite can hold it (it tiles the texture, reaches past
// its edge, has no size, or the sheet has no texture), or when the nearest sprite rectangle does not give back the
// exact same floats (UVs the .spr gave directly, such as 0.231 on a 1760 pixel texture, miss by about 0.00003 of
// a pixel). The stored UVs are used only while the sprite still has the rectangle it was sliced with, so edits in
// the Sprite Editor take over.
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
			public bool    m_set;        // set by the .spr (unset cells keep the Sprite_Cell defaults)
			public bool    m_mirror_u;   // negative width in the .spr
			public bool    m_mirror_v;   // negative height in the .spr
			public bool    m_has_uv;     // m_pos and m_size hold the original UVs (see below)
			public Vector2 m_pos;        // UV rectangle (0-1, top left origin)
			public Vector2 m_size;
			public Rect    m_rect;       // the sprite rectangle the UVs belong to (if the cell has a sprite)
		}

		public string               m_path;               // "data/textures/<name>.spr", normalised (the lookup key)

		public int                  m_frames   = -1;      // frame (quad) capacity
		public int                  m_cb_max;             // cbi_size (unused by Iridium)

		public int                  m_texture_count = -1;
		public string[]             m_textures;           // texture file names per slot (loaded through Texture_Manager)
		public Texture2D[]          m_texture_assets;     // the same textures as assets

		public int                  m_cell_count = -1;
		public Cell[]               m_cells;
		public UnityEngine.Sprite[] m_sprites;            // per cell, sliced on texture 0 (null: the cell keeps its UVs)

		public float                m_base_line;
		public float                m_centre_line;
		public float                m_top_line;
		public float                m_bottom_line;
		public float                m_widest;
		public float                m_fixed_width;

		public string[]             m_errors;             // messages the parse logged (logged again when loaded)

		// ----------------------------------------------------------------------------------------------------------
		// A Unity sprite rectangle (pixels, bottom left origin) as JEng cell UVs (0-1, top left origin). The import
		// chooses rectangles that give back the original UVs exactly through this. Every step is cast to float so it
		// rounds the same way in the editor (Mono may keep floats at double precision) and in builds (IL2CPP).
		public static void Rect_To_UV( Rect r, float tw, float th, out Vector2 pos, out Vector2 size )
		{
			float top = (float)( r.y + r.height );

			pos  = new Vector2( (float)( r.x / tw ), (float)( (float)( th - top ) / th ) );
			size = new Vector2( (float)( r.width / tw ), (float)( r.height / th ) );
		}
	}
}
