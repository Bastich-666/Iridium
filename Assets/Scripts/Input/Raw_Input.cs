// --------------------------------------------------------------------------------------------------------------
// Refactor Phase 7: the keys, mouse and pads for what is not a game control (Game_Input): name entry, menu
// shortcuts, pause, the console and cheats. Read from the Unity Input System once a frame, with hold counts.
// Keys and mouse buttons read as up while the window does not have focus.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Iridium
{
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
	public class Key_States
	{
		public Button[] m_key = new Button[ 256 ];

		public Key_States()
		{
			for( int i=0; i<256; i++ )
				m_key[ i ] = new Button();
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
	public class Mouse_State
	{
		public v3d      m_pos;
		public v3d      m_vec;
		public Button[] m_button = new Button[ 3 ];

		public Mouse_State()
		{
			m_pos = new v3d(0.0f,0.0f,0.0f);
			m_vec = new v3d(0.0f,0.0f,0.0f);

			for( int i=0; i<m_button.Length; i++ )
				m_button[ i ] = new Button();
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
		}

		public void Clear()
		{
			foreach( Button b in m_button )
				b.Set( 0, 0 );
		}
	}

	// ==============================================================================================================
	// A pad or joystick as the pad screen lists it. What it reads is Game_Input's business.
	public class Pad
	{
		InputDevice m_dev;
		string      m_name = "";

		public Pad( InputDevice dev, string name )
		{
			m_dev  = dev;
			m_name = name;
		}

		public InputDevice Get_Device() { return( m_dev ); }
		public string      Name()       { return( m_name ); }
	}

	// ==============================================================================================================
	public class Input_Devices
	{
		Key_States  m_keyboard;
		Mouse_State m_mouse;

		readonly List<Pad> m_pads = new List<Pad>();

		public bool Initialize()
		{
			Close();

			m_keyboard = new Key_States();
			m_mouse    = new Mouse_State();

			foreach( InputDevice dev in InputSystem.devices )
			{
				if( (dev is Gamepad) || (dev is Joystick) )
				{
					// Numbered where two share a name
					string name = dev.displayName;
					int    id   = 1;

					while( m_pads.Exists( p => p.Name() == name ) )
						name = dev.displayName + " " + (++id);

					m_pads.Add( new Pad( dev, name ) );

					App.Log( "    Device: " + name + "\n" );
				}
			}

			if( m_pads.Count == 0 )
				App.Log( "No joypads / joysticks found???\n" );

			return( true );
		}

		public bool Refresh()
		{
			return( Initialize() );
		}

		public void Sample()
		{
			m_keyboard?.Sample();
			m_mouse?.Sample();
		}

		public void Close()
		{
			m_keyboard = null;
			m_mouse    = null;
			m_pads.Clear();
		}

		public Key_States  Get_Keyboard()           { return( m_keyboard ); }
		public Mouse_State Get_Mouse()              { return( m_mouse ); }
		public uint        Get_Num_Controllers()    { return( (uint)m_pads.Count ); }
		public Pad         Get_Controller( int i )  { return( ((i >= 0) && (i < m_pads.Count)) ? m_pads[ i ] : null ); }
	}
}
