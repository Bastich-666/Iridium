// --------------------------------------------------------------------------------------------------------------
// Keys by DirectInput scan code, which is how controls.txt and the menus name them, and the Unity key each
// one is (both are physical key positions). From JEng5 Input.h (c) J.S.Roberts 2002 - 2019.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine.InputSystem;

namespace Iridium
{
	// ==============================================================================================================
	public static class DIK
	{
		public const uint DIK_ESCAPE       = 0x01;
		public const uint DIK_1            = 0x02;
		public const uint DIK_2            = 0x03;
		public const uint DIK_3            = 0x04;
		public const uint DIK_4            = 0x05;
		public const uint DIK_5            = 0x06;
		public const uint DIK_6            = 0x07;
		public const uint DIK_7            = 0x08;
		public const uint DIK_8            = 0x09;
		public const uint DIK_9            = 0x0A;
		public const uint DIK_0            = 0x0B;
		public const uint DIK_MINUS        = 0x0C;
		public const uint DIK_EQUALS       = 0x0D;
		public const uint DIK_BACK         = 0x0E;
		public const uint DIK_TAB          = 0x0F;
		public const uint DIK_Q            = 0x10;
		public const uint DIK_W            = 0x11;
		public const uint DIK_E            = 0x12;
		public const uint DIK_R            = 0x13;
		public const uint DIK_T            = 0x14;
		public const uint DIK_Y            = 0x15;
		public const uint DIK_U            = 0x16;
		public const uint DIK_I            = 0x17;
		public const uint DIK_O            = 0x18;
		public const uint DIK_P            = 0x19;
		public const uint DIK_LBRACKET     = 0x1A;
		public const uint DIK_RBRACKET     = 0x1B;
		public const uint DIK_RETURN       = 0x1C;
		public const uint DIK_LCONTROL     = 0x1D;
		public const uint DIK_A            = 0x1E;
		public const uint DIK_S            = 0x1F;
		public const uint DIK_D            = 0x20;
		public const uint DIK_F            = 0x21;
		public const uint DIK_G            = 0x22;
		public const uint DIK_H            = 0x23;
		public const uint DIK_J            = 0x24;
		public const uint DIK_K            = 0x25;
		public const uint DIK_L            = 0x26;
		public const uint DIK_SEMICOLON    = 0x27;
		public const uint DIK_APOSTROPHE   = 0x28;
		public const uint DIK_GRAVE        = 0x29;
		public const uint DIK_LSHIFT       = 0x2A;
		public const uint DIK_BACKSLASH    = 0x2B;
		public const uint DIK_Z            = 0x2C;
		public const uint DIK_X            = 0x2D;
		public const uint DIK_C            = 0x2E;
		public const uint DIK_V            = 0x2F;
		public const uint DIK_B            = 0x30;
		public const uint DIK_N            = 0x31;
		public const uint DIK_M            = 0x32;
		public const uint DIK_COMMA        = 0x33;
		public const uint DIK_PERIOD       = 0x34;
		public const uint DIK_SLASH        = 0x35;
		public const uint DIK_RSHIFT       = 0x36;
		public const uint DIK_MULTIPLY     = 0x37;
		public const uint DIK_LMENU        = 0x38;
		public const uint DIK_LALT         = DIK_LMENU;
		public const uint DIK_SPACE        = 0x39;
		public const uint DIK_CAPITAL      = 0x3A;
		public const uint DIK_F1           = 0x3B;
		public const uint DIK_F2           = 0x3C;
		public const uint DIK_F3           = 0x3D;
		public const uint DIK_F4           = 0x3E;
		public const uint DIK_F5           = 0x3F;
		public const uint DIK_F6           = 0x40;
		public const uint DIK_F7           = 0x41;
		public const uint DIK_F8           = 0x42;
		public const uint DIK_F9           = 0x43;
		public const uint DIK_F10          = 0x44;
		public const uint DIK_NUMLOCK      = 0x45;
		public const uint DIK_SCROLL       = 0x46;
		public const uint DIK_NUMPAD7      = 0x47;
		public const uint DIK_NUMPAD8      = 0x48;
		public const uint DIK_NUMPAD9      = 0x49;
		public const uint DIK_SUBTRACT     = 0x4A;
		public const uint DIK_NUMPAD4      = 0x4B;
		public const uint DIK_NUMPAD5      = 0x4C;
		public const uint DIK_NUMPAD6      = 0x4D;
		public const uint DIK_ADD          = 0x4E;
		public const uint DIK_NUMPAD1      = 0x4F;
		public const uint DIK_NUMPAD2      = 0x50;
		public const uint DIK_NUMPAD3      = 0x51;
		public const uint DIK_NUMPAD0      = 0x52;
		public const uint DIK_DECIMAL      = 0x53;
		public const uint DIK_OEM_102      = 0x56;
		public const uint DIK_F11          = 0x57;
		public const uint DIK_F12          = 0x58;
		public const uint DIK_NUMPADENTER  = 0x9C;
		public const uint DIK_RCONTROL     = 0x9D;
		public const uint DIK_DIVIDE       = 0xB5;
		public const uint DIK_SYSRQ        = 0xB7;
		public const uint DIK_RMENU        = 0xB8;
		public const uint DIK_RALT         = DIK_RMENU;
		public const uint DIK_PAUSE        = 0xC5;
		public const uint DIK_HOME         = 0xC7;
		public const uint DIK_UP           = 0xC8;
		public const uint DIK_PRIOR        = 0xC9;
		public const uint DIK_PGUP         = DIK_PRIOR;
		public const uint DIK_LEFT         = 0xCB;
		public const uint DIK_RIGHT        = 0xCD;
		public const uint DIK_END          = 0xCF;
		public const uint DIK_DOWN         = 0xD0;
		public const uint DIK_NEXT         = 0xD1;
		public const uint DIK_PGDN         = DIK_NEXT;
		public const uint DIK_INSERT       = 0xD2;
		public const uint DIK_DELETE       = 0xD3;
		public const uint DIK_LWIN         = 0xDB;
		public const uint DIK_RWIN         = 0xDC;
		public const uint DIK_APPS         = 0xDD;

		// Remaining dinput.h codes used by the Key_Con keymap (no Unity key mapping)
		public const uint DIK_F13          = 0x64;
		public const uint DIK_F14          = 0x65;
		public const uint DIK_F15          = 0x66;
		public const uint DIK_KANA         = 0x70;
		public const uint DIK_ABNT_C1      = 0x73;
		public const uint DIK_CONVERT      = 0x79;
		public const uint DIK_NOCONVERT    = 0x7B;
		public const uint DIK_YEN          = 0x7D;
		public const uint DIK_ABNT_C2      = 0x7E;
		public const uint DIK_NUMPADEQUALS = 0x8D;
		public const uint DIK_PREVTRACK    = 0x90;
		public const uint DIK_AT           = 0x91;
		public const uint DIK_COLON        = 0x92;
		public const uint DIK_UNDERLINE    = 0x93;
		public const uint DIK_KANJI        = 0x94;
		public const uint DIK_STOP         = 0x95;
		public const uint DIK_AX           = 0x96;
		public const uint DIK_UNLABELED    = 0x97;
		public const uint DIK_NEXTTRACK    = 0x99;
		public const uint DIK_MUTE         = 0xA0;
		public const uint DIK_CALCULATOR   = 0xA1;
		public const uint DIK_PLAYPAUSE    = 0xA2;
		public const uint DIK_MEDIASTOP    = 0xA4;
		public const uint DIK_VOLUMEDOWN   = 0xAE;
		public const uint DIK_VOLUMEUP     = 0xB0;
		public const uint DIK_WEBHOME      = 0xB2;
		public const uint DIK_NUMPADCOMMA  = 0xB3;
		public const uint DIK_POWER        = 0xDE;
		public const uint DIK_SLEEP        = 0xDF;
		public const uint DIK_WAKE         = 0xE3;
		public const uint DIK_WEBSEARCH    = 0xE5;
		public const uint DIK_WEBFAVORITES = 0xE6;
		public const uint DIK_WEBREFRESH   = 0xE7;
		public const uint DIK_WEBSTOP      = 0xE8;
		public const uint DIK_WEBFORWARD   = 0xE9;
		public const uint DIK_WEBBACK      = 0xEA;
		public const uint DIK_MYCOMPUTER   = 0xEB;
		public const uint DIK_MAIL         = 0xEC;
		public const uint DIK_MEDIASELECT  = 0xED;

		// DIK code -> Unity Key (Key.None where there is no key)
		public static readonly Key[] s_to_key = Build_Table();

		static Key[] Build_Table()
		{
			Key[] t = new Key[ 256 ];

			for( int i=0; i<256; i++ )
				t[ i ] = Key.None;

			t[ DIK_ESCAPE      ] = Key.Escape;
			t[ DIK_1           ] = Key.Digit1;
			t[ DIK_2           ] = Key.Digit2;
			t[ DIK_3           ] = Key.Digit3;
			t[ DIK_4           ] = Key.Digit4;
			t[ DIK_5           ] = Key.Digit5;
			t[ DIK_6           ] = Key.Digit6;
			t[ DIK_7           ] = Key.Digit7;
			t[ DIK_8           ] = Key.Digit8;
			t[ DIK_9           ] = Key.Digit9;
			t[ DIK_0           ] = Key.Digit0;
			t[ DIK_MINUS       ] = Key.Minus;
			t[ DIK_EQUALS      ] = Key.Equals;
			t[ DIK_BACK        ] = Key.Backspace;
			t[ DIK_TAB         ] = Key.Tab;
			t[ DIK_Q           ] = Key.Q;
			t[ DIK_W           ] = Key.W;
			t[ DIK_E           ] = Key.E;
			t[ DIK_R           ] = Key.R;
			t[ DIK_T           ] = Key.T;
			t[ DIK_Y           ] = Key.Y;
			t[ DIK_U           ] = Key.U;
			t[ DIK_I           ] = Key.I;
			t[ DIK_O           ] = Key.O;
			t[ DIK_P           ] = Key.P;
			t[ DIK_LBRACKET    ] = Key.LeftBracket;
			t[ DIK_RBRACKET    ] = Key.RightBracket;
			t[ DIK_RETURN      ] = Key.Enter;
			t[ DIK_LCONTROL    ] = Key.LeftCtrl;
			t[ DIK_A           ] = Key.A;
			t[ DIK_S           ] = Key.S;
			t[ DIK_D           ] = Key.D;
			t[ DIK_F           ] = Key.F;
			t[ DIK_G           ] = Key.G;
			t[ DIK_H           ] = Key.H;
			t[ DIK_J           ] = Key.J;
			t[ DIK_K           ] = Key.K;
			t[ DIK_L           ] = Key.L;
			t[ DIK_SEMICOLON   ] = Key.Semicolon;
			t[ DIK_APOSTROPHE  ] = Key.Quote;
			t[ DIK_GRAVE       ] = Key.Backquote;
			t[ DIK_LSHIFT      ] = Key.LeftShift;
			t[ DIK_BACKSLASH   ] = Key.Backslash;
			t[ DIK_Z           ] = Key.Z;
			t[ DIK_X           ] = Key.X;
			t[ DIK_C           ] = Key.C;
			t[ DIK_V           ] = Key.V;
			t[ DIK_B           ] = Key.B;
			t[ DIK_N           ] = Key.N;
			t[ DIK_M           ] = Key.M;
			t[ DIK_COMMA       ] = Key.Comma;
			t[ DIK_PERIOD      ] = Key.Period;
			t[ DIK_SLASH       ] = Key.Slash;
			t[ DIK_RSHIFT      ] = Key.RightShift;
			t[ DIK_MULTIPLY    ] = Key.NumpadMultiply;
			t[ DIK_LMENU       ] = Key.LeftAlt;
			t[ DIK_SPACE       ] = Key.Space;
			t[ DIK_CAPITAL     ] = Key.CapsLock;
			t[ DIK_F1          ] = Key.F1;
			t[ DIK_F2          ] = Key.F2;
			t[ DIK_F3          ] = Key.F3;
			t[ DIK_F4          ] = Key.F4;
			t[ DIK_F5          ] = Key.F5;
			t[ DIK_F6          ] = Key.F6;
			t[ DIK_F7          ] = Key.F7;
			t[ DIK_F8          ] = Key.F8;
			t[ DIK_F9          ] = Key.F9;
			t[ DIK_F10         ] = Key.F10;
			t[ DIK_NUMLOCK     ] = Key.NumLock;
			t[ DIK_SCROLL      ] = Key.ScrollLock;
			t[ DIK_NUMPAD7     ] = Key.Numpad7;
			t[ DIK_NUMPAD8     ] = Key.Numpad8;
			t[ DIK_NUMPAD9     ] = Key.Numpad9;
			t[ DIK_SUBTRACT    ] = Key.NumpadMinus;
			t[ DIK_NUMPAD4     ] = Key.Numpad4;
			t[ DIK_NUMPAD5     ] = Key.Numpad5;
			t[ DIK_NUMPAD6     ] = Key.Numpad6;
			t[ DIK_ADD         ] = Key.NumpadPlus;
			t[ DIK_NUMPAD1     ] = Key.Numpad1;
			t[ DIK_NUMPAD2     ] = Key.Numpad2;
			t[ DIK_NUMPAD3     ] = Key.Numpad3;
			t[ DIK_NUMPAD0     ] = Key.Numpad0;
			t[ DIK_DECIMAL     ] = Key.NumpadPeriod;
			t[ DIK_OEM_102     ] = Key.OEM1;
			t[ DIK_F11         ] = Key.F11;
			t[ DIK_F12         ] = Key.F12;
			t[ DIK_NUMPADENTER ] = Key.NumpadEnter;
			t[ DIK_RCONTROL    ] = Key.RightCtrl;
			t[ DIK_DIVIDE      ] = Key.NumpadDivide;
			t[ DIK_SYSRQ       ] = Key.PrintScreen;
			t[ DIK_RMENU       ] = Key.RightAlt;
			t[ DIK_PAUSE       ] = Key.Pause;
			t[ DIK_HOME        ] = Key.Home;
			t[ DIK_UP          ] = Key.UpArrow;
			t[ DIK_PRIOR       ] = Key.PageUp;
			t[ DIK_LEFT        ] = Key.LeftArrow;
			t[ DIK_RIGHT       ] = Key.RightArrow;
			t[ DIK_END         ] = Key.End;
			t[ DIK_DOWN        ] = Key.DownArrow;
			t[ DIK_NEXT        ] = Key.PageDown;
			t[ DIK_INSERT      ] = Key.Insert;
			t[ DIK_DELETE      ] = Key.Delete;
			t[ DIK_LWIN        ] = Key.LeftMeta;
			t[ DIK_RWIN        ] = Key.RightMeta;
			t[ DIK_APPS        ] = Key.ContextMenu;

			return( t );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Key name (as written in config files) to DIK code
		public static uint From_Name( string ascii )
		{
			uint val = 0;

			bool Is( string s ) { return( string.Equals( ascii, s, StringComparison.OrdinalIgnoreCase ) ); }

			if( ascii.Length == 1 )
			{
				val = Key_Con.DIK( ascii[0] );
			}
			else if( Is( "f1" ) )                                   val = DIK_F1;
			else if( Is( "f2" ) )                                   val = DIK_F2;
			else if( Is( "f3" ) )                                   val = DIK_F3;
			else if( Is( "f4" ) )                                   val = DIK_F4;
			else if( Is( "f5" ) )                                   val = DIK_F5;
			else if( Is( "f6" ) )                                   val = DIK_F6;
			else if( Is( "f7" ) )                                   val = DIK_F7;
			else if( Is( "f8" ) )                                   val = DIK_F8;
			else if( Is( "f9" ) )                                   val = DIK_F9;
			else if( Is( "f10" ) )                                  val = DIK_F10;
			else if( Is( "f11" ) )                                  val = DIK_F11;
			else if( Is( "f12" ) )                                  val = DIK_F12;
			else if( Is( "escape" ) )                               val = DIK_ESCAPE;
			else if( Is( "lctrl" )  || Is( "left control" ) )      val = DIK_LCONTROL;
			else if( Is( "rctrl" )  || Is( "right control" ) )     val = DIK_RCONTROL;
			else if( Is( "lshift" ) || Is( "left shift" ) )        val = DIK_LSHIFT;
			else if( Is( "rshift" ) || Is( "right shift" ) )       val = DIK_RSHIFT;
			else if( Is( "lalt" )   || Is( "left alt" ) )          val = DIK_LALT;
			else if( Is( "ralt" )   || Is( "right alt" ) )         val = DIK_RALT;
			else if( Is( "lwin" )   || Is( "left windows" ) )      val = DIK_LWIN;
			else if( Is( "rwin" )   || Is( "right windows" ) )     val = DIK_RWIN;
			else if( Is( "up" ) )                                   val = DIK_UP;
			else if( Is( "down" ) )                                 val = DIK_DOWN;
			else if( Is( "left" ) )                                 val = DIK_LEFT;
			else if( Is( "right" ) )                                val = DIK_RIGHT;
			else if( Is( "grave" ) )                                val = DIK_GRAVE;
			else if( Is( "tab" ) )                                  val = DIK_TAB;
			else if( Is( "pageup" ) )                               val = DIK_PGUP;
			else if( Is( "pagedown" ) )                             val = DIK_PGDN;
			else if( Is( "return" ) )                               val = DIK_RETURN;
			else if( Is( "space" ) )                                val = DIK_SPACE;
			else
			{
				if( (ascii.Length >= 2) && (ascii[0] == 'n') && (ascii[1] == 'p') )
				{
					string np = ascii.Substring( 2 );

					bool Np( string s ) { return( string.Equals( np, s, StringComparison.OrdinalIgnoreCase ) ); }

					     if( Np( "1" ) )        val = DIK_NUMPAD1;
					else if( Np( "2" ) )        val = DIK_NUMPAD2;
					else if( Np( "3" ) )        val = DIK_NUMPAD3;
					else if( Np( "4" ) )        val = DIK_NUMPAD4;
					else if( Np( "5" ) )        val = DIK_NUMPAD5;
					else if( Np( "6" ) )        val = DIK_NUMPAD6;
					else if( Np( "7" ) )        val = DIK_NUMPAD7;
					else if( Np( "8" ) )        val = DIK_NUMPAD8;
					else if( Np( "9" ) )        val = DIK_NUMPAD9;
					else if( Np( "dot" ) )      val = DIK_DECIMAL;
					else if( Np( "enter" ) )    val = DIK_NUMPADENTER;
					else if( Np( "lock" ) )     val = DIK_NUMLOCK;
					else if( Np( "slash" ) )    val = DIK_DIVIDE;
					else if( Np( "star" ) )     val = DIK_MULTIPLY;
					else if( Np( "minus" ) )    val = DIK_SUBTRACT;
					else if( Np( "plus" ) )     val = DIK_ADD;
				}
			}

			return( val );
		}
	}
}
