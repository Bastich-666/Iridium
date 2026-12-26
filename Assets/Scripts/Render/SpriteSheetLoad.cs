// --------------------------------------------------------------------------------------------------------------
// Sprite.Load's half of the sprite sheets (refactor Phase 2): puts a sprite into the state the original .spr parse
// left it in, from a SpriteSheet asset or a plain SpriteSet (cell UVs from the Unity sprites). Store_Sheet (Import/SpriteSheetStore.cs) is the other half.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public partial class Sprite
	{
		// The Unity sprites the cells came from (null where a cell has none)
		UnityEngine.Sprite[] m_unity_sprites;

		// The Unity sprite of a cell (clamped as Set_Frame clamps it) and how the cell mirrors it
		public UnityEngine.Sprite Unity_Sprite( int cell, out bool flip_x, out bool flip_y )
		{
			flip_x = flip_y = false;

			Sprite_Cell c = Clamped_Cell( cell );

			if( (c == null) || (m_unity_sprites == null) )
				return( null );

			flip_x = c.mirror_u;
			flip_y = c.mirror_v;

			int i = Mathf.Clamp( cell, 0, m_num_cells - 1 );

			return( (i < m_unity_sprites.Length) ? m_unity_sprites[ i ] : null );
		}

		void Load_Sheet( SpriteSheet sheet )
		{
			m_unity_sprites = sheet.m_sprites;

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
						Load_Texture( i, sheet.m_textures[ i ], sheet.m_texture_assets[ i ] );
				}
			}

			// Cells: from the Unity sprite, or from the stored UVs where the cell has no sprite. Set_Cell works out the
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

					if( us != null )
						Sprite_UV( us, out pos, out size );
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

		// ----------------------------------------------------------------------------------------------------------
		// A plain sheet: one texture, cells from its Unity sprites, and the metrics the parse gives a sheet that sets
		// none (bottom and base line at the first cell's pixel height, centre line half way)
		void Load_Set( SpriteSet set )
		{
			m_unity_sprites = set.m_sprites;

			if( set.m_frames >= 0 )
				Allocate_Frames( set.m_frames );

			Allocate_Textures( 1 );
			Load_Texture( 0, set.m_texture, System.Array.Find( set.m_sprites, s => s != null )?.texture );

			Allocate_Cells( set.m_sprites.Length );

			for( int i=0; i<set.m_sprites.Length; i++ )
			{
				if( set.m_sprites[ i ] == null )
					continue;

				Sprite_UV( set.m_sprites[ i ], out Vector2 pos, out Vector2 size );
				Set_Cell( i, new v2d( pos.x, pos.y ), new v2d( size.x, size.y ) );
			}

			m_cb_max      = 0;
			m_cb_count    = 0;

			m_top_line    = 0.0f;
			m_bottom_line = (m_num_cells > 0) ? m_cells[ 0 ].psize.y : 1.0f;
			m_base_line   = m_bottom_line;
			m_centre_line = (m_top_line + m_bottom_line) * 0.5f;
			m_fixed_width = -1.0f;
		}

		// A Unity sprite's rectangle as cell UVs on its texture
		static void Sprite_UV( UnityEngine.Sprite us, out Vector2 pos, out Vector2 size )
		{
			SpriteSheet.Rect_To_UV( us.rect, us.texture.width, us.texture.height, out pos, out size );
		}
	}
}
