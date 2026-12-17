// --------------------------------------------------------------------------------------------------------------
// Sprite.Load's half of the sprite sheet assets (refactor Phase 2): puts a sprite into the state the original
// .spr parse left it in. Store_Sheet (Import/SpriteSheetStore.cs) is the other half.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public partial class Sprite
	{
		void Load_Sheet( SpriteSheet sheet )
		{
			// The parse's own messages (block comments are logged as unrecognised tokens by the original)
			if( sheet.m_errors != null )
			{
				foreach( string e in sheet.m_errors )
					App.Error( false, e );
			}

			if( sheet.m_frames >= 0 )
				Allocate_Frames( sheet.m_frames );

			if( sheet.m_texture_count >= 0 )
			{
				Allocate_Textures( sheet.m_texture_count );

				for( int i=0; i<sheet.m_texture_count; i++ )
				{
					if( !string.IsNullOrEmpty( sheet.m_textures[ i ] ) )
						Load_Texture( i, sheet.m_textures[ i ] );
				}
			}

			// Cells: from the Unity sprite, or from the stored UVs where the cell has no sprite or the sprite still has
			// the rectangle those UVs were stored for. Set_Cell works out the
			// aspect and pixel size from texture 0 as the parse did; the mirror flags and the widest cell are restored
			// afterwards (in the parse they only ever accumulate).
			if( sheet.m_cell_count >= 0 )
			{
				Allocate_Cells( sheet.m_cell_count );

				for( int i=0; i<sheet.m_cell_count; i++ )
				{
					SpriteSheet.Cell s = sheet.m_cells[ i ];

					if( !s.m_set )
						continue;

					UnityEngine.Sprite us = (sheet.m_sprites != null) && (i < sheet.m_sprites.Length) ? sheet.m_sprites[ i ] : null;
					Vector2            pos, size;

					if( (us != null) && !(s.m_has_uv && (us.rect == s.m_rect)) )
						SpriteSheet.Rect_To_UV( us.rect, us.texture.width, us.texture.height, out pos, out size );
					else
					{
						pos  = s.m_pos;
						size = s.m_size;
					}

					Set_Cell( i, new v2d( pos.x, pos.y ), new v2d( size.x, size.y ) );

					m_cells[ i ].mirror_u = s.m_mirror_u;
					m_cells[ i ].mirror_v = s.m_mirror_v;
				}
			}

			m_cb_max      = sheet.m_cb_max;
			m_cb_count    = 0;

			m_base_line   = sheet.m_base_line;
			m_centre_line = sheet.m_centre_line;
			m_top_line    = sheet.m_top_line;
			m_bottom_line = sheet.m_bottom_line;
			m_widest      = sheet.m_widest;
			m_fixed_width = sheet.m_fixed_width;
		}
	}
}
