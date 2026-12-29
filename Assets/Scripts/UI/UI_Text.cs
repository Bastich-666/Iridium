// --------------------------------------------------------------------------------------------------------------
// Text on the UI in Audiowide (James, 2026-12-29), in place of the bitmap font: the size and height that the old
// text "scale" and line flags gave, and the game's text codes as UI Toolkit rich text.
//
// The panel is 1920 x 1080 units over the game's picture (UI_Screen). Labels take the "iridium-text" class of
// Assets/UI/Iridium.uss.
// --------------------------------------------------------------------------------------------------------------

using System.Text;

namespace Iridium
{
	// ==============================================================================================================
	public static class UI_Text
	{
		// Which part of a line of text is put at a given height (Base_Centre: a little above the base line, what the old
		// base and centre flags together gave)
		public enum Line { Top, Cap_Centre, Base, Bottom, Base_Centre }

		// Audiowide, as parts of the font size
		const float ASCENT = 2027.0f / 2048.0f;			// the top of a label's text down to its base line
		const float CAP    = 1434.0f / 2048.0f;			// the height of a capital

		// The bitmap font (its .spr file): a capital was 57 cell pixels high, and a scale of 1.0 made a cell pixel
		// 1080 / (68 * 1.25) units
		const float CELL       = 1080.0f / (68.0f * 1.25f);
		const float CAP_HEIGHT = 57.0f * CELL;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The font size (panel units) that makes capitals as tall as the bitmap font's were at this scale
		public static float Font_Size( float scale )
		{
			return( scale * CAP_HEIGHT / CAP );
		}

		// Where a label's top goes (panel units) for its line to be where the bitmap font put it at height y
		public static float Top( float y, float scale, Line line )
		{
			float base_line;

			switch( line )
			{
				case Line.Top:          base_line = 64.0f * CELL;    break;
				case Line.Cap_Centre:   base_line = 29.0f * CELL;    break;
				case Line.Base:         base_line =  3.0f * CELL;    break;
				case Line.Bottom:       base_line = -4.0f * CELL;    break;
				default:                base_line = -32.0f * CELL;   break;
			}

			return( y + (base_line * scale) - (ASCENT * Font_Size( scale )) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Figures in columns (the score, the score tables): every character the bitmap font's fixed width, 64 cell
		// pixels. That text stood half a character left of where ordinary text would (Fixed_Shift, panel units)
		public static string Fixed( string rich )
		{
			float em = 64.0f * CELL / Font_Size( 1.0f );

			return( "<mspace=" + em.ToString( "F3", System.Globalization.CultureInfo.InvariantCulture ) + "em>" + rich + "</mspace>" );
		}

		public static float Fixed_Shift( float scale )
		{
			return( -32.0f * CELL * scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The game's codes as rich text: |Crrrgggbbb a colour, |Aaaa an alpha (each three digits, 0 to 255).
		// (|T, a tab, is only used in console text, which the developer console shows.) Characters the bitmap font had
		// no picture for were not drawn: the page texts hold some (non breaking spaces saved as UTF-8)
		public static string Rich( string str )
		{
			if( string.IsNullOrEmpty( str ) )
				return( string.Empty );

			StringBuilder rich = new StringBuilder( str.Length + 32 );

			for( int i = 0; i < str.Length; i++ )
			{
				char c = str[ i ];

				if( c == '|' )
				{
					char code = (i+1 < str.Length) ? char.ToUpperInvariant( str[ i+1 ] ) : '\0';

					i++;

					if( code == 'C' )
					{
						rich.Append( "<color=#" );

						for( int n = 0; n < 3; n++, i += 3 )
							rich.Append( Number( str, i+1 ).ToString( "X2" ) );

						rich.Append( '>' );
					}
					else if( code == 'A' )
					{
						rich.Append( "<alpha=#" ).Append( Number( str, i+1 ).ToString( "X2" ) ).Append( '>' );

						i += 3;
					}
				}
				else if( c == '<' )
				{
					rich.Append( "<noparse><</noparse>" );
				}
				else if( (c == '\n') || ((c >= ' ') && (c <= '~')) )
				{
					rich.Append( c );
				}
			}

			return( rich.ToString() );
		}

		// Three digits from at, 0 to 255
		static int Number( string str, int at )
		{
			int v = 0;

			for( int d = 0; d < 3; d++ )
			{
				char c = (at+d < str.Length) ? str[ at+d ] : '0';

				v = (v * 10) + (((c >= '0') && (c <= '9')) ? (c - '0') : 0);
			}

			return( (v > 255) ? 255 : v );
		}
	}
}
