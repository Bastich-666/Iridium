// --------------------------------------------------------------------------------------------------------------
// Port of the Key_Con keymap from JEng5 Edit.h / Edit.cpp (UK keyboard ASCII <-> DIK lookup)
//
// Only Key_Con is ported. The rest of Edit.cpp (Input_Field) is the text edit gadget, not used here.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.DIK;

namespace Iridium
{
	public struct Key_Con
	{
		public int key, skey, ckey, dik;

		public Key_Con( int k, int s, int c, int d )
		{
			key  = k;
			skey = s;
			ckey = c;
			dik  = d;
		}

		static Key_Con K( int k, int s, int c, uint d ) { return( new Key_Con( k, s, c, (int)d ) ); }

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static readonly Key_Con[] uk_keymap =
		{
			K( 0x0,  0x0,  0x0,  DIK_ESCAPE ),
			K( '1',  '!',  '1',  DIK_1 ),
			K( '2',  '\"', '2',  DIK_2 ),
			K( '3',  127,  '3',  DIK_3 ),
			K( '4',  '$',  '4',  DIK_4 ),
			K( '5',  '%',  '5',  DIK_5 ),
			K( '6',  '^',  '6',  DIK_6 ),
			K( '7',  '&',  '7',  DIK_7 ),
			K( '8',  '*',  '8',  DIK_8 ),
			K( '9',  '(',  '9',  DIK_9 ),
			K( '0',  ')',  '0',  DIK_0 ),
			K( '-',  '_',  '-',  DIK_MINUS ),
			K( '=',  '+',  '=',  DIK_EQUALS ),
			K( 0x0,  0x0,  0x0,  DIK_BACK ),
			K( 0x0,  0x0,  0x0,  DIK_TAB ),
			K( 'q',  'Q',  'Q',  DIK_Q ),
			K( 'w',  'W',  'W',  DIK_W ),
			K( 'e',  'E',  'E',  DIK_E ),
			K( 'r',  'R',  'R',  DIK_R ),
			K( 't',  'T',  'T',  DIK_T ),
			K( 'y',  'Y',  'Y',  DIK_Y ),
			K( 'u',  'U',  'U',  DIK_U ),
			K( 'i',  'I',  'I',  DIK_I ),
			K( 'o',  'O',  'O',  DIK_O ),
			K( 'p',  'P',  'P',  DIK_P ),
			K( '[',  '{',  '[',  DIK_LBRACKET ),
			K( ']',  '}',  ']',  DIK_RBRACKET ),
			K( 0x0,  0x0,  0x0,  DIK_RETURN ),
			K( 0x0,  0x0,  0x0,  DIK_LCONTROL ),
			K( 'a',  'A',  'A',  DIK_A ),
			K( 's',  'S',  'S',  DIK_S ),
			K( 'd',  'D',  'D',  DIK_D ),
			K( 'f',  'F',  'F',  DIK_F ),
			K( 'g',  'G',  'G',  DIK_G ),
			K( 'h',  'H',  'H',  DIK_H ),
			K( 'j',  'J',  'J',  DIK_J ),
			K( 'k',  'K',  'K',  DIK_K ),
			K( 'l',  'L',  'L',  DIK_L ),
			K( ';',  ':',  ';',  DIK_SEMICOLON ),
			K( '\'', '@',  '\'', DIK_APOSTROPHE ),
			K( 0x0,  0x0,  0x0,  DIK_GRAVE ),
			K( 0x0,  0x0,  0x0,  DIK_LSHIFT ),
			K( '#',  '~',  '#',  DIK_BACKSLASH ),
			K( 'z',  'Z',  'Z',  DIK_Z ),
			K( 'x',  'X',  'X',  DIK_X ),
			K( 'c',  'C',  'C',  DIK_C ),
			K( 'v',  'V',  'V',  DIK_V ),
			K( 'b',  'B',  'B',  DIK_B ),
			K( 'n',  'N',  'N',  DIK_N ),
			K( 'm',  'M',  'M',  DIK_M ),
			K( ',',  '<',  ',',  DIK_COMMA ),
			K( '.',  '>',  '.',  DIK_PERIOD ),
			K( '/',  '?',  '/',  DIK_SLASH ),
			K( 0x0,  0x0,  0x0,  DIK_RSHIFT ),
			K( '*',  '*',  '*',  DIK_MULTIPLY ),
			K( 0x0,  0x0,  0x0,  DIK_LMENU ),
			K( ' ',  ' ',  ' ',  DIK_SPACE ),
			K( 0x0,  0x0,  0x0,  DIK_CAPITAL ),
			K( 0x0,  0x0,  0x0,  DIK_F1 ),
			K( 0x0,  0x0,  0x0,  DIK_F2 ),
			K( 0x0,  0x0,  0x0,  DIK_F3 ),
			K( 0x0,  0x0,  0x0,  DIK_F4 ),
			K( 0x0,  0x0,  0x0,  DIK_F5 ),
			K( 0x0,  0x0,  0x0,  DIK_F6 ),
			K( 0x0,  0x0,  0x0,  DIK_F7 ),
			K( 0x0,  0x0,  0x0,  DIK_F8 ),
			K( 0x0,  0x0,  0x0,  DIK_F9 ),
			K( 0x0,  0x0,  0x0,  DIK_F10 ),
			K( 0x0,  0x0,  0x0,  DIK_NUMLOCK ),
			K( 0x0,  0x0,  0x0,  DIK_SCROLL ),

			K( '\\', '|',  '\\', DIK_OEM_102 ),

			K( 0x0,  0x0,  0x0,  DIK_F11 ),
			K( 0x0,  0x0,  0x0,  DIK_F12 ),
			K( 0x0,  0x0,  0x0,  DIK_F13 ),
			K( 0x0,  0x0,  0x0,  DIK_F14 ),
			K( 0x0,  0x0,  0x0,  DIK_F15 ),

			K( 0x0,  0x0,  0x0,  DIK_KANA ),
			K( 0x0,  0x0,  0x0,  DIK_ABNT_C1 ),
			K( 0x0,  0x0,  0x0,  DIK_CONVERT ),
			K( 0x0,  0x0,  0x0,  DIK_NOCONVERT ),
			K( 0x0,  0x0,  0x0,  DIK_YEN ),
			K( 0x0,  0x0,  0x0,  DIK_ABNT_C2 ),
			K( '=',  '=',  '=',  DIK_NUMPADEQUALS ),
			K( 0x0,  0x0,  0x0,  DIK_PREVTRACK ),
			K( '@',  '@',  '@',  DIK_AT ),
			K( ':',  ':',  ':',  DIK_COLON ),
			K( 0x0,  0x0,  0x0,  DIK_UNDERLINE ),
			K( 0x0,  0x0,  0x0,  DIK_KANJI ),
			K( 0x0,  0x0,  0x0,  DIK_STOP ),
			K( 0x0,  0x0,  0x0,  DIK_AX ),
			K( 0x0,  0x0,  0x0,  DIK_UNLABELED ),
			K( 0x0,  0x0,  0x0,  DIK_NEXTTRACK ),

			K( 0x0,  0x0,  0x0,  DIK_NUMPADENTER ),
			K( 0x0,  0x0,  0x0,  DIK_RCONTROL ),

			K( 0x0,  0x0,  0x0,  DIK_MUTE ),
			K( 0x0,  0x0,  0x0,  DIK_CALCULATOR ),
			K( 0x0,  0x0,  0x0,  DIK_PLAYPAUSE ),
			K( 0x0,  0x0,  0x0,  DIK_MEDIASTOP ),
			K( 0x0,  0x0,  0x0,  DIK_VOLUMEDOWN ),
			K( 0x0,  0x0,  0x0,  DIK_VOLUMEUP ),
			K( 0x0,  0x0,  0x0,  DIK_WEBHOME ),

			K( ',',  ',',  ',',  DIK_NUMPADCOMMA ),
			K( '/',  '/',  '/',  DIK_DIVIDE ),
			K( 0x0,  0x0,  0x0,  DIK_SYSRQ ),
			K( 0x0,  0x0,  0x0,  DIK_RMENU ),
			K( 0x0,  0x0,  0x0,  DIK_PAUSE ),
			K( 0x0,  0x0,  0x0,  DIK_HOME ),
			K( 0x0,  0x0,  0x0,  DIK_UP ),
			K( 0x0,  0x0,  0x0,  DIK_PRIOR ),
			K( 0x0,  0x0,  0x0,  DIK_LEFT ),
			K( 0x0,  0x0,  0x0,  DIK_RIGHT ),
			K( 0x0,  0x0,  0x0,  DIK_END ),
			K( 0x0,  0x0,  0x0,  DIK_DOWN ),
			K( 0x0,  0x0,  0x0,  DIK_NEXT ),
			K( 0x0,  0x0,  0x0,  DIK_INSERT ),
			K( 0x0,  0x0,  0x0,  DIK_DELETE ),
			K( 0x0,  0x0,  0x0,  DIK_LWIN ),
			K( 0x0,  0x0,  0x0,  DIK_RWIN ),
			K( 0x0,  0x0,  0x0,  DIK_APPS ),
			K( 0x0,  0x0,  0x0,  DIK_POWER ),
			K( 0x0,  0x0,  0x0,  DIK_SLEEP ),
			K( 0x0,  0x0,  0x0,  DIK_WAKE ),
			K( 0x0,  0x0,  0x0,  DIK_WEBSEARCH ),
			K( 0x0,  0x0,  0x0,  DIK_WEBFAVORITES ),
			K( 0x0,  0x0,  0x0,  DIK_WEBREFRESH ),
			K( 0x0,  0x0,  0x0,  DIK_WEBSTOP ),
			K( 0x0,  0x0,  0x0,  DIK_WEBFORWARD ),
			K( 0x0,  0x0,  0x0,  DIK_WEBBACK ),
			K( 0x0,  0x0,  0x0,  DIK_MYCOMPUTER ),
			K( 0x0,  0x0,  0x0,  DIK_MAIL ),
			K( 0x0,  0x0,  0x0,  DIK_MEDIASELECT ),

			new Key_Con( -1, -1, -1, -1 )
		};

		public static Key_Con[] keymap_lookup = uk_keymap;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static char ASCII( uint dik, bool shift, bool capslock )
		{
			uint    i = 0;
			Key_Con k;

			do
			{
				k = keymap_lookup[ i ];

				if( k.key >= 32 )
				{
					if( k.dik == (int)dik )
					{
						if( shift )
							return( (char)k.skey );
						else if( capslock )
							return( (char)k.ckey );
						else
							return( (char)k.key );
					}
				}

				i++;
			}
			while( k.dik != -1 );

			return( (char)0 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static uint DIK( int ascii )
		{
			uint i = 0;

			do
			{
				if( keymap_lookup[i].key == ascii )
				{
					return( (uint)keymap_lookup[i].dik );
				}

				if( keymap_lookup[i].skey == ascii )
				{
					return( (uint)keymap_lookup[i].dik );
				}

				i++;
			}
			while( keymap_lookup[i].dik != -1 );

			return( 0 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Init_UK_Keymap()
		{
			keymap_lookup = uk_keymap;
		}
	}
}
