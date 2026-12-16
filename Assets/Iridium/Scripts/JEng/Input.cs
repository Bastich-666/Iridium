// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Input.cpp / Input.h (DirectInput 8 keyboard, mouse and game controllers)
//
// Device state comes from the Unity Input System instead of DirectInput:
//   DX_Keyboard   - 256 buttons indexed by DIK scan code (DIK table below maps to Unity Keys, which
//                   are also physical key positions)
//   DX_Mouse      - relative movement per sample (Unity delta in pixels stands in for DI mickeys)
//   DX_Controller - DIJOYSTATE layout as DirectInput reports an XInput pad:
//                   axes 0 lX, 1 lY, 2 lZ (triggers), 3 lRz, 4/5 sliders, 6 lRx, 7 lRy
//                   buttons 0 A, 1 B, 2 X, 3 Y, 4 LB, 5 RB, 6 Back, 7 Start, 8 LS, 9 RS
//                   POV in hundredths of a degree, 0xffffffff when centred
//                   Other joysticks: stick to axes 0/1, buttons in device order, hat to POV.
//
// DirectInput was opened DISCL_FOREGROUND, so reads fail and all buttons clear while the window
// does not have focus. The same happens here.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.DIK;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Iridium
{
	// ==============================================================================================================
	// DirectInput key codes (dinput.h)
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
	}

	// ==============================================================================================================
	public class Button
	{
		protected uint m_held, m_released;

		public Button()
		{
			Set( 0, 0 );
		}

		public void Update( bool state )
		{
			if( state )
			{
				if( m_held != 0xffffffff )
				{
					m_held += 1;
				}
			}

			if( !state && (m_held != 0) )
			{
				m_released = m_held;
				m_held     = 0;
			}
			else
			{
				m_released = 0;
			}
		}

		public uint Held()
		{
			return( m_held );
		}

		public uint Released()
		{
			return( m_released );
		}

		public bool Pressed()
		{
			if( m_held == 1 )
			{
				return( true );
			}

			return( false );
		}

		public void Set( uint held, uint released )
		{
			m_held     = held;
			m_released = released;
		}
	}

	// ==============================================================================================================
	public class Axis
	{
		protected float m_angle, m_zone;

		public Axis()
		{
			m_angle = 0.0f;
			m_zone  = 0.15f;
		}

		public void Update( float a )
		{
			if( m_zone == 0.0f )
			{
				m_angle = a;
			}
			else
			{
				if( MathF.Abs(a) < m_zone )
				{
					m_angle = 0.0f;
				}
				else
				{
					m_angle = (a < 0.0f) ? (a + m_zone) : (a - m_zone);
					m_angle = m_angle / (1.0f - m_zone);
				}
			}
		}

		public float Angle()                        { return( m_angle ); }
		public float Get_Dead_Zone()                { return( m_zone ); }
		public void  Set_Dead_Zone( float dead_zone ) { m_zone = dead_zone; }
		public void  Set( float angle )             { m_angle = angle; }
	}

	// ==============================================================================================================
	public class DX_Keyboard
	{
		public Button[] m_key = new Button[ 256 ];

		Input m_parent;

		public DX_Keyboard()
		{
			for( int i=0; i<256; i++ )
				m_key[ i ] = new Button();
		}

		public void Setup( Input input )
		{
			m_parent = input;
		}

		public void Sample()
		{
			Keyboard kb = Keyboard.current;

			// GetDeviceState fails without focus (DISCL_FOREGROUND)
			if( (kb == null) || !Application.isFocused )
			{
				Clear();
				return;
			}

			for( int i=0; i<256; i++ )
			{
				Key k = DIK.s_to_key[ i ];

				bool down = (k != Key.None) && kb[ k ].isPressed;

				m_key[ i ].Update( down );
			}
		}

		public void Clear()
		{
			for( int i=0; i<256; i++ )
			{
				m_key[ i ].Set( 0, 0 );
			}
		}

		public bool Shift()
		{
			if( (m_key[ DIK.DIK_LSHIFT ].Held() != 0) || (m_key[ DIK.DIK_RSHIFT ].Held() != 0) )
				return( true );

			return( false );
		}

		public bool Caps_Lock()
		{
			// GetKeyState( VK_CAPITAL ) toggle state is not exposed by the Input System
			return( false );
		}
	}

	// ==============================================================================================================
	public class DX_Mouse
	{
		public const int MAX_DX_MOUSE_BUTTONS = 8;

		public v3d      m_pos;
		public v3d      m_vec;
		public Button[] m_button = new Button[ MAX_DX_MOUSE_BUTTONS ];

		Input m_parent;

		public DX_Mouse()
		{
			m_pos = new v3d(0.0f,0.0f,0.0f);
			m_vec = new v3d(0.0f,0.0f,0.0f);

			for( int i=0; i<MAX_DX_MOUSE_BUTTONS; i++ )
				m_button[ i ] = new Button();
		}

		public void Setup( Input input )
		{
			m_parent = input;
		}

		public void Sample()
		{
			Mouse ms = Mouse.current;

			if( (ms == null) || !Application.isFocused )
			{
				Clear();
				return;
			}

			v3d dat;

			Vector2 d = ms.delta.ReadValue();

			dat.x = d.x;
			dat.y = -d.y;                               // DI y is down positive
			dat.z = ms.scroll.ReadValue().y;

			m_vec += dat;
			m_vec *= 0.5f;

			// ORIGINAL: relative mickeys added to a 0-1 position and clamped, so m_pos sits at 0 or 1.
			m_pos += dat;

			m_pos.x = m_pos.x < 0.0f ? 0.0f : m_pos.x > 1.0f ? 1.0f : m_pos.x;
			m_pos.y = m_pos.y < 0.0f ? 0.0f : m_pos.y > 1.0f ? 1.0f : m_pos.y;

			m_button[ 0 ].Update( ms.leftButton.isPressed );
			m_button[ 1 ].Update( ms.rightButton.isPressed );
			m_button[ 2 ].Update( ms.middleButton.isPressed );
			m_button[ 3 ].Update( ms.backButton.isPressed );
			m_button[ 4 ].Update( ms.forwardButton.isPressed );

			for( int i=5; i<MAX_DX_MOUSE_BUTTONS; i++ )
				m_button[ i ].Update( false );
		}

		public void Clear()
		{
			for( int i=0; i<MAX_DX_MOUSE_BUTTONS; i++ )
			{
				m_button[ i ].Set( 0, 0 );
			}
		}

		public bool Inside( float xp, float yp, float radius )
		{
			float xd = xp - m_pos.x;
			float yd = yp - m_pos.y;
			float d  = (xd * xd) + (yd * yd);

			if( d < (radius * radius) )
			{
				return( true );
			}

			return( false );
		}

		public bool Inside( float x1, float y1, float x2, float y2 )
		{
			if( (m_pos.x >= x1) && (m_pos.x < x2) )
			{
				if( (m_pos.y >= y1) && (m_pos.y < y2) )
				{
					return( true );
				}
			}

			return( false );
		}
	}

	// ==============================================================================================================
	public class Controller
	{
		protected Input  m_parent;
		protected string m_name = "";
		internal  Controller m_next;

		public virtual void   Update()                         { }
		public virtual string Name()                           { return( m_name ); }
		public virtual float  Axis_Angle( uint index )         { return( 0.0f ); }
		public virtual uint   Axis_Count()                     { return( 0 ); }
		public virtual bool   Button_Pressed( uint index )     { return( false ); }
		public virtual uint   Button_Held( uint index )        { return( 0 ); }
		public virtual bool   Button_Released( uint index )    { return( false ); }
		public virtual uint   Button_Count()                   { return( 0 ); }
		public virtual uint   POV()                            { return( 0 ); }
		public virtual void   Set_Name( string name )          { m_name = name; }
		public virtual void   Set_Axis_Angle( uint axis, float val ) { }
		public virtual void   Set_Button( uint index, uint held, uint released ) { }
		public virtual void   Set_POV( uint pov )              { }
		public virtual void   Dead_Zone( uint axis, float range ) { }
	}

	// --------------------------------------------------------------------------------------------------------------
	public class DX_Controller : Controller
	{
		uint        m_num_axis;
		Axis[]      m_axis;

		uint        m_num_buttons;
		Button[]    m_buttons;

		uint        m_pov_val, m_pov_held;

		InputDevice m_dev;

		// Generic joystick buttons in device order
		List<ButtonControl> m_joy_buttons;

		public DX_Controller()
		{
			m_dev         = null;
			m_num_axis    = 0;
			m_axis        = null;
			m_num_buttons = 0;
			m_buttons     = null;
			m_pov_val     = 0xffffffff;
			m_pov_held    = 0;
			m_next        = null;
		}

		public InputDevice Get_Device() { return( m_dev ); }

		public void Initialize( InputDevice dev, Input input )
		{
			m_parent = input;

			string name;
			uint   id;

			id   = 1;
			name = dev.displayName;

			while( input.Get_Controller( name ) != null )
			{
				id++;
				name = dev.displayName + " " + id;
			}

			Set_Name( name );

			App.Log( "    Device: " + m_name + "\n" );

			m_dev = dev;

			m_num_axis    = 8;
			m_axis        = new Axis[ m_num_axis ];

			for( int i=0; i<m_num_axis; i++ )
				m_axis[ i ] = new Axis();

			if( dev is Gamepad )
			{
				m_num_buttons = 10;
			}
			else
			{
				m_joy_buttons = new List<ButtonControl>();

				foreach( InputControl c in dev.allControls )
				{
					if( (c is ButtonControl b) && !c.synthetic && (c.parent == dev) )
						m_joy_buttons.Add( b );
				}

				m_num_buttons = (uint)m_joy_buttons.Count;
			}

			m_buttons = new Button[ m_num_buttons ];

			for( int i=0; i<m_num_buttons; i++ )
				m_buttons[ i ] = new Button();

			input.Add_Controller( this );
		}

		static float AConv( float unity_val )
		{
			// Unity -1..1 to the DI 0..65535 range and back through the DXC_AUpdate conversion
			int b = (int)MathF.Round( (unity_val + 1.0f) * 32767.5f );

			if( b < 0 )         b = 0;
			if( b > 65535 )     b = 65535;

			return( (float)( b - 32768 ) / 32768.0f );
		}

		public override void Update()
		{
			if( m_next != null )
			{
				m_next.Update();
			}

			if( (m_dev != null) && m_dev.added && Application.isFocused )
			{
				float[] a = new float[ 8 ] { 0, 0, 0, 0, 0, 0, 0, 0 };
				bool[]  b = new bool[ m_num_buttons ];
				uint    pov = 0xffffffff;
				Vector2 dpad = Vector2.zero;

				if( m_dev is Gamepad gp )
				{
					Vector2 ls = gp.leftStick.ReadUnprocessedValue();
					Vector2 rs = gp.rightStick.ReadUnprocessedValue();

					a[ 0 ] = ls.x;
					a[ 1 ] = -ls.y;
					a[ 2 ] = gp.leftTrigger.ReadUnprocessedValue() - gp.rightTrigger.ReadUnprocessedValue();
					a[ 6 ] = rs.x;
					a[ 7 ] = -rs.y;

					b[ 0 ] = gp.buttonSouth.isPressed;
					b[ 1 ] = gp.buttonEast.isPressed;
					b[ 2 ] = gp.buttonWest.isPressed;
					b[ 3 ] = gp.buttonNorth.isPressed;
					b[ 4 ] = gp.leftShoulder.isPressed;
					b[ 5 ] = gp.rightShoulder.isPressed;
					b[ 6 ] = gp.selectButton.isPressed;
					b[ 7 ] = gp.startButton.isPressed;
					b[ 8 ] = gp.leftStickButton.isPressed;
					b[ 9 ] = gp.rightStickButton.isPressed;

					dpad = gp.dpad.ReadUnprocessedValue();
				}
				else if( m_dev is Joystick js )
				{
					Vector2 st = js.stick.ReadUnprocessedValue();

					a[ 0 ] = st.x;
					a[ 1 ] = -st.y;

					if( js.twist != null )
						a[ 3 ] = js.twist.ReadUnprocessedValue();

					for( int i=0; i<m_num_buttons; i++ )
						b[ i ] = m_joy_buttons[ i ].isPressed;

					if( js.hatswitch != null )
						dpad = js.hatswitch.ReadUnprocessedValue();
				}

				// DI centres an absent axis at 32767 (just under 0 after conversion)
				for( uint i=0; i<m_num_axis; i++ )
					m_axis[ i ].Update( AConv( a[ i ] ) );

				for( int i=0; i<m_num_buttons; i++ )
				{
					m_buttons[i].Update( b[ i ] );
				}

				// POV: hundredths of a degree clockwise from up
				if( (dpad.x != 0.0f) || (dpad.y != 0.0f) )
				{
					float deg = MathF.Atan2( dpad.x, dpad.y ) * (180.0f / MathF.PI);

					if( deg < 0.0f )
						deg += 360.0f;

					pov = (uint)(MathF.Round( deg / 45.0f ) * 4500.0f) % 36000;
				}

				m_pov_val = pov;

				if( m_pov_val != 0xffffffff )
				{
					m_pov_held++;
				}
				else
				{
					m_pov_held = 0;
				}
			}
		}

		public override float Axis_Angle( uint index )
		{
			if( index < m_num_axis )
			{
				return( m_axis[ index ].Angle() );
			}

			return( 0.0f );
		}

		public override uint Axis_Count()                       { return( m_num_axis ); }

		public override bool Button_Pressed( uint index )
		{
			if( index < m_num_buttons )
			{
				if( m_buttons[ index ].Pressed() )
				{
					return( true );
				}
			}

			return( false );
		}

		public override uint Button_Held( uint index )
		{
			if( index < m_num_buttons )
			{
				return( m_buttons[ index ].Held() );
			}

			return( 0 );
		}

		public override bool Button_Released( uint index )
		{
			if( index < m_num_buttons )
			{
				if( m_buttons[ index ].Released() > 0 )
				{
					return( true );
				}
			}

			return( false );
		}

		public override uint Button_Count()                     { return( m_num_buttons ); }
		public override uint POV()                              { return( m_pov_val ); }

		public override void Set_Axis_Angle( uint axis, float val )
		{
			if( axis < m_num_axis )
			{
				m_axis[ axis ].Set( val );
			}
		}

		public override void Set_Button( uint index, uint held, uint released )
		{
			if( index < m_num_buttons )
			{
				m_buttons[ index ].Set( held, released );
			}
		}

		public override void Dead_Zone( uint axis, float range )
		{
			if( axis < m_num_axis )
			{
				m_axis[ axis ].Set_Dead_Zone( range );
			}
		}
	}

	// ==============================================================================================================
	public class Input
	{
		DX_Keyboard m_keyboard;
		DX_Mouse    m_mouse;
		Controller  m_game_controllers;

		public bool Initialize()
		{
			Close();

			App.Log( "Creating DInput instance... Ok\n" );

			App.Log( "  Creating default keyboard... " );
			m_keyboard = new DX_Keyboard();
			m_keyboard.Setup( this );
			App.Log( "Ok\n" );

			App.Log( "  Creating default mouse... " );
			m_mouse = new DX_Mouse();
			m_mouse.Setup( this );
			App.Log( "Ok\n" );

			App.Log( "  Creating pad/joystick controller pool\n" );

			// Attached game controllers (DI8DEVCLASS_GAMECTRL, DIEDFL_ATTACHEDONLY)
			foreach( InputDevice dev in InputSystem.devices )
			{
				if( (dev is Gamepad) || (dev is Joystick) )
				{
					DX_Controller dxc = new DX_Controller();

					dxc.Initialize( dev, this );
				}
			}

			if( Get_Num_Controllers() == 0 )
			{
				App.Log( "No joypads / joysticks found???\n" );
			}
			else
			{
				App.Log( "\n" );
			}

			return( true );
		}

		public bool Refresh()
		{
			Close();

			return( Initialize() );
		}

		public void Sample()
		{
			if( m_keyboard != null )
			{
				m_keyboard.Sample();
			}

			if( m_mouse != null )
			{
				m_mouse.Sample();
			}

			if( m_game_controllers != null )
			{
				m_game_controllers.Update();
			}
		}

		public void Close()
		{
			m_keyboard         = null;
			m_mouse            = null;
			m_game_controllers = null;
		}

		public DX_Keyboard Get_Keyboard()   { return( m_keyboard ); }
		public DX_Mouse    Get_Mouse()      { return( m_mouse ); }

		public void Add_Controller( Controller dxc )
		{
			if( m_game_controllers == null )
			{
				m_game_controllers = dxc;
			}
			else
			{
				Controller g = m_game_controllers;

				while( g.m_next != null )
				{
					g = g.m_next;
				}

				g.m_next = dxc;
			}
		}

		public Controller Get_Controller( string name )
		{
			return( Get_Controller( name, out uint _ ) );
		}

		public Controller Get_Controller( string name, out uint index_found )
		{
			uint       c   = 0;
			Controller dev = m_game_controllers;

			index_found = 0;

			while( dev != null )
			{
				if( string.Equals( dev.Name(), name, StringComparison.OrdinalIgnoreCase ) )
				{
					index_found = c;

					return( dev );
				}

				c++;
				dev = dev.m_next;
			}

			return( null );
		}

		public uint Get_Num_Controllers()
		{
			uint       c   = 0;
			Controller dev = m_game_controllers;

			while( dev != null )
			{
				c++;
				dev = dev.m_next;
			}

			return( c );
		}

		public Controller Get_Controller( int index )
		{
			Controller dev = m_game_controllers;

			while( index != 0 )
			{
				if( dev == null )
				{
					return( null );
				}

				dev = dev.m_next;
				index--;
			}

			return( dev );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Key name (as written in config files) to DIK code
		public static uint DIK( string ascii )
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
