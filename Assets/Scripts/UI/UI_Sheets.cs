// --------------------------------------------------------------------------------------------------------------
// One screen of the front end drawn from several sheets: one UI_Quads element per sheet. The sheets are named
// bottom first each frame, and frames then go to their sheet's element, in whatever order they are drawn.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class UI_Sheets : UI_View
	{
		readonly List<Sprite>   m_sheets = new List<Sprite>();		// this frame's, bottom first
		readonly List<UI_Quads> m_quads  = new List<UI_Quads>();	// and their elements

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// This frame's sheets, bottom first (after Show)
		public void Layers( params Sprite[] sheets )
		{
			m_sheets.Clear();
			m_quads.Clear();

			foreach( Sprite sheet in sheets )
				Layer( sheet );
		}

		// Another layer on top. A sheet named twice is drawn to by name in its first layer: keep the one this returns
		public UI_Quads Layer( Sprite sheet )
		{
			UI_Quads quads = Next_Quads();

			quads.Clear_Quads();

			m_sheets.Add( sheet );
			m_quads .Add( quads );

			return( quads );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A frame of one of the sheets (see UI_Quads)
		public void Image( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA clr, uint flags = S_Centre )
		{
			Of( gfx )?.Image( gfx, cell, pos, size, angle, clr, flags );
		}

		// Text in a box, in one of the font sheets (see UI_Quads)
		public void Text( Sprite font, v2d pos, v2d size, float scale, RGBA clr, uint flags, string str )
		{
			Of( font )?.Text( font, pos, size, scale, clr, flags, str );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		UI_Quads Of( Sprite sheet )
		{
			int i = m_sheets.IndexOf( sheet );

			return( (i < 0) ? null : m_quads[ i ] );
		}
	}
}
