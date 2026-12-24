// --------------------------------------------------------------------------------------------------------------
// Editor half of the sprite sheet assets (refactor Phase 2): copies a parsed sprite's state into a SpriteSheet,
// with every cell's UVs. Iridium > Import Sprite Sheets then moves the cells it can into Unity sprites (and clears
// their UVs here), and turns plain sheets into SpriteSets. Load_Sheet (SpriteSheetLoad.cs) puts the sprite back together.
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public partial class Sprite
	{
		public void Store_Sheet( SpriteSheet sheet, string path, List<string> errors )
		{
			sheet.m_path   = Game_Files.Normalise( path );
			sheet.m_frames = (m_vbuffer != null) ? m_max_frame : -1;
			sheet.m_cb_max = m_cb_max;

			// Textures (by file name, so Texture_Manager still shares them)
			if( m_textures != null )
			{
				sheet.m_texture_count  = m_num_textures;
				sheet.m_textures       = new string[ m_num_textures ];
				sheet.m_texture_assets = new Texture2D[ m_num_textures ];

				for( int i=0; i<m_num_textures; i++ )
				{
					Texture t = m_textures[ i ];

					sheet.m_textures[ i ]       = (t != null) ? t.Get_Filename() : "";
					sheet.m_texture_assets[ i ] = (t != null) ? t.Get_Texture() as Texture2D : null;
				}
			}
			else
			{
				sheet.m_texture_count  = -1;
				sheet.m_textures       = new string[ 0 ];
				sheet.m_texture_assets = new Texture2D[ 0 ];
			}

			// Cells
			if( m_cells != null )
			{
				sheet.m_cell_count = m_num_cells;
				sheet.m_cells      = new SpriteSheet.Cell[ m_num_cells ];
				sheet.m_sprites    = new UnityEngine.Sprite[ m_num_cells ];

				for( int i=0; i<m_num_cells; i++ )
				{
					Sprite_Cell c = m_cells[ i ];

					// A cell Set_Cell never touched still has every value at zero (Set_Cell would make its aspect NaN)
					bool set = (c.pos.x != 0) || (c.pos.y != 0) || (c.size.x != 0) || (c.size.y != 0) || (c.aspect != 0) ||
					           (c.psize.x != 0) || (c.psize.y != 0) || (c.paspect != 0) || c.mirror_u || c.mirror_v;

					sheet.m_cells[ i ] = new SpriteSheet.Cell
					{
						m_set      = set,
						m_mirror_u = c.mirror_u,
						m_mirror_v = c.mirror_v,
						m_pos      = new Vector2( c.pos.x,  c.pos.y ),
						m_size     = new Vector2( c.size.x, c.size.y ),
					};
				}
			}
			else
			{
				sheet.m_cell_count = -1;
				sheet.m_cells      = new SpriteSheet.Cell[ 0 ];
				sheet.m_sprites    = new UnityEngine.Sprite[ 0 ];
			}

			sheet.m_base_line   = m_base_line;
			sheet.m_centre_line = m_centre_line;
			sheet.m_top_line    = m_top_line;
			sheet.m_bottom_line = m_bottom_line;
			sheet.m_widest      = m_widest;
			sheet.m_fixed_width = m_fixed_width;

			sheet.m_errors = errors.ToArray();
		}
	}
}

#endif
