// --------------------------------------------------------------------------------------------------------------
// Editor half of the sprite sheet assets (refactor Phase 2): copies a parsed sprite's state into a SpriteSheet.
// Load_Sheet (SpriteSheetLoad.cs) puts it back.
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
			sheet.m_path   = JEng.Normalise( path );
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

				for( int i=0; i<m_num_cells; i++ )
				{
					Sprite_Cell c = m_cells[ i ];

					sheet.m_cells[ i ] = new SpriteSheet.Cell
					{
						m_pos      = new Vector2( c.pos.x,   c.pos.y ),
						m_size     = new Vector2( c.size.x,  c.size.y ),
						m_aspect   = c.aspect,
						m_psize    = new Vector2( c.psize.x, c.psize.y ),
						m_paspect  = c.paspect,
						m_mirror_u = c.mirror_u,
						m_mirror_v = c.mirror_v,
					};
				}
			}
			else
			{
				sheet.m_cell_count = -1;
				sheet.m_cells      = new SpriteSheet.Cell[ 0 ];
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
