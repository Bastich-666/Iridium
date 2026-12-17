// --------------------------------------------------------------------------------------------------------------
// Sprite.Load's half of the sprite sheet assets (refactor Phase 2): puts a sprite into the state the original
// .spr parse left it in. Store_Sheet (Import/SpriteSheetStore.cs) is the other half.
// --------------------------------------------------------------------------------------------------------------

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

			if( sheet.m_cell_count >= 0 )
			{
				Allocate_Cells( sheet.m_cell_count );

				for( int i=0; i<sheet.m_cell_count; i++ )
				{
					SpriteSheet.Cell s = sheet.m_cells[ i ];
					Sprite_Cell      c = m_cells[ i ];

					c.pos      = new v2d( s.m_pos.x,   s.m_pos.y );
					c.size     = new v2d( s.m_size.x,  s.m_size.y );
					c.aspect   = s.m_aspect;
					c.psize    = new v2d( s.m_psize.x, s.m_psize.y );
					c.paspect  = s.m_paspect;
					c.mirror_u = s.m_mirror_u;
					c.mirror_v = s.m_mirror_v;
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
