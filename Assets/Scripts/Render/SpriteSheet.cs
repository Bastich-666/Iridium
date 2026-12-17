// --------------------------------------------------------------------------------------------------------------
// A sprite sheet that needs more than its Unity sprites (refactor Phase 2): what JEng5's Sprite::Load made of a
// .spr file with mirrored cells, several textures, font metrics or cells no Unity sprite can hold. Plain sheets
// have no asset: they are a SpriteSet in GameData (SpriteSet.cs).
//
// Iridium > Import Sprite Sheets runs the original parser on each .spr in the original data folder and slices the
// cells into Unity sprites on the sheet's first texture (edit them in the Sprite Editor). This asset keeps which
// sprite is which cell and the rest. Cell UVs come from the sprite rectangles, so they can differ from the .spr's
// own numbers by a float step (no float pixel rectangle divides back to 0.231 on a 1760 pixel texture exactly).
// A cell with no Unity sprite keeps its UV rectangle here instead: it tiles the texture, reaches past its edge, has
// no size, or the sheet has no texture. The assets and slices are the master copy; re-running the import
// overwrites edits.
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
			public Vector2 m_pos;        // UV rectangle (0-1, top left origin), only for cells with no Unity sprite
			public Vector2 m_size;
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
		// chooses the rectangles that come closest to the original UVs through this. Every step is cast to float so it
		// rounds the same way in the editor (Mono may keep floats at double precision) and in builds (IL2CPP).
		public static void Rect_To_UV( Rect r, float tw, float th, out Vector2 pos, out Vector2 size )
		{
			float top = (float)( r.y + r.height );

			pos  = new Vector2( (float)( r.x / tw ), (float)( (float)( th - top ) / th ) );
			size = new Vector2( (float)( r.width / tw ), (float)( r.height / th ) );
		}
	}
}
