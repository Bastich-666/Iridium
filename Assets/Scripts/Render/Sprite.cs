// --------------------------------------------------------------------------------------------------------------
// A sprite sheet's data (from JEng5 Sprite.cpp / Sprite.h): its textures (Unity's own), its cells, a font's metrics and the most
// pictures of it that are shown at once. Unity renderers and the UI do the drawing (Object_Picture, Effect_Looks,
// Screen_Pictures, UI_Pictures).
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	// ==============================================================================================================
	public class Sprite_Cell
	{
		public v2d   pos;

		public v2d   size;     // UV size
		public float aspect;   // Aspect ratio

		public v2d   psize;    // Pixel size
		public float paspect;  // Pixel Aspect ratio

		public bool  mirror_u,
		             mirror_v;

		public void Copy_From( Sprite_Cell c )
		{
			pos      = c.pos;
			size     = c.size;
			aspect   = c.aspect;
			psize    = c.psize;
			paspect  = c.paspect;
			mirror_u = c.mirror_u;
			mirror_v = c.mirror_v;
		}
	}

	// ==============================================================================================================
	public partial class Sprite
	{
		string          m_sprite_name;

		public string Name => m_sprite_name;
		int             m_max_frame;		// -1: the sheet sets none

		int             m_num_textures;
		UnityEngine.Texture2D[] m_textures;
		string[]        m_texture_names;	// as the .spr gives them

		int             m_num_cells;
		Sprite_Cell[]   m_cells;

		float           m_base_line,
		                m_centre_line,
		                m_top_line,
		                m_bottom_line,
		                m_widest,
		                m_fixed_width;

		int             m_cb_max;

		// --------------------------------------------------------------------------------------------------------------
		public Sprite()
		{
			m_sprite_name     = null;

			m_max_frame       = -1;

			m_num_textures    = 0;
			m_textures        = null;
			m_texture_names   = null;

			m_num_cells       = 0;
			m_cells           = null;

			m_base_line       =
			m_centre_line     =
			m_top_line        =
			m_bottom_line     =
			m_widest          = 0.0f;
			m_fixed_width     = -1.0f;

			m_cb_max          = 0;
		}

		// --------------------------------------------------------------------------------------------------------------
		// Alloc
		// --------------------------------------------------------------------------------------------------------------
		public bool Allocate_Frames( int num )
		{
			m_max_frame = num;

			return( true );
		}

		public bool Allocate_Cells( int num )
		{
			// Store old
			Sprite_Cell[] old   = m_cells;
			int           count = m_num_cells;

			// Setup cell storage
			m_num_cells = num;
			m_cells     = new Sprite_Cell[ m_num_cells ];

			for( int i=0; i<m_num_cells; i++ )
				m_cells[ i ] = new Sprite_Cell();

			// Add exisiting if any
			if( old != null )
			{
				int copy = (m_num_cells > count) ? count : m_num_cells;

				for( int i=0; i<copy; i++ )
					m_cells[ i ].Copy_From( old[ i ] );
			}

			return( true );
		}

		public bool Allocate_Textures( int num )
		{
			// Store old
			UnityEngine.Texture2D[] old       = m_textures;
			string[]                old_names = m_texture_names;
			int                     count     = m_num_textures;

			m_num_textures  = num;
			m_textures      = new UnityEngine.Texture2D[ m_num_textures ];
			m_texture_names = new string[ m_num_textures ];

			// Add exisiting if any
			if( old != null )
			{
				int i, copy = (m_num_textures > count) ? count : m_num_textures;

				for( i=0; i<copy; i++ )
				{
					m_textures[i]      = old[i];
					m_texture_names[i] = old_names[i];
				}
			}

			return( true );
		}

		// CBuffer instancing is not used by Iridium (no .spr sets cbi_size)
		public bool Allocate_CBInstance( int num )
		{
			m_cb_max = num;

			return( true );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Setup
		// --------------------------------------------------------------------------------------------------------------
		public bool Load_Texture( int index, string filename, UnityEngine.Texture2D asset )
		{
			if( (m_textures != null) && (index < m_num_textures) )
			{
				if( asset == null )
				{
					return( false );
				}

				m_textures[ index ]      = asset;
				m_texture_names[ index ] = filename;
			}

			return( true );
		}

		public UnityEngine.Texture2D Get_Texture( int index )
		{
			if( (m_textures != null) && (index < m_num_textures) )
			{
				return( m_textures[ index ] );
			}

			return( null );
		}

		public int Get_Num_Textures()
		{
			return( m_num_textures );
		}

		public void Set_Cell( int index, v2d pos, v2d size )
		{
			if( index < m_num_cells )
			{
				Sprite_Cell c = m_cells[ index ];

				if( size.x < 0.0f )
				{
					size.x = -size.x;
					c.mirror_u = true;
				}

				if( size.y < 0.0f )
				{
					size.y = -size.y;
					c.mirror_v = true;
				}

				c.pos  = pos;
				c.size = size;

				UnityEngine.Texture2D t = Get_Texture( 0 );

				if( t != null )
					c.psize = size * new v2d( t.width, t.height );

				c.aspect  = size.x / size.y;
				c.paspect = c.psize.x / c.psize.y;

				if( c.psize.x > m_widest )
					m_widest = c.psize.x;
			}
		}

		public Sprite_Cell Get_Cell( int index )
		{
			if( index < m_num_cells )
			{
				return( m_cells[ index ] );
			}

			return( null );
		}

		public int Get_Num_Cells()
		{
			return( m_num_cells );
		}

		// The cell shown for a cell number (held inside the sheet), null without cells
		public Sprite_Cell Clamped_Cell( int cell )
		{
			if( (m_cells == null) || (m_num_cells <= 0) )
				return( null );

			if( cell < 0 )            cell = 0;
			if( cell >= m_num_cells ) cell = m_num_cells-1;

			return( m_cells[ cell ] );
		}

		// The most pictures of the sheet shown at once
		public int Get_Num_Frames()
		{
			return( (m_max_frame > 0) ? m_max_frame : 0 );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Disk
		// --------------------------------------------------------------------------------------------------------------
		// Refactor Phase 2: the .spr files are imported (Iridium > Import Sprite Sheets, with the original parser in
		// Assets/Scripts/Render/Import/SpriteParse.cs) into Unity sprites on the textures, plus a SpriteSet in
		// GameData for a plain sheet or a SpriteSheet asset for one that needs more. A sheet that is not there fails
		// as a missing file did.
		public bool Load( string filename )
		{
			string      path  = Game_Files.Get_Texture_Path() + filename + ".spr";
			SpriteSheet sheet = GameData.Get().Find_Sprite_Sheet( path );
			SpriteSet   set   = (sheet == null) ? GameData.Get().Find_Sprite_Set( path ) : null;

			if( (sheet == null) && (set == null) )
			{
				return( false );
			}

			m_sprite_name = filename;

			if( sheet != null )
				Load_Sheet( sheet );
			else
				Load_Set( set );

			return( true );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Misc
		// --------------------------------------------------------------------------------------------------------------
		public string Get_Name() { return( m_sprite_name ); }
	}
}
