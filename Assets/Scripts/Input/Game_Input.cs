// --------------------------------------------------------------------------------------------------------------
// Refactor Phase 7: the game and menu controls, read through the actions in Assets/Input/Iridium.inputactions.
//
// Controls.m_map (DIK codes for keys; button or axis numbers for the pad, as controls.txt holds them) stays the
// record of what is bound; it is applied to the actions as binding overrides. The controls are read once a frame,
// with the hold counts and the pad's dead zone as before.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Iridium
{
	public class Game_Input
	{
		const int   COUNT     = Controls.KY_Pause + 1;		// the rebindable commands, in m_map's order
		const float DEAD_ZONE = 0.15f;

		static readonly string[] NAMES = { "Left", "Right", "Up", "Down", "Flip", "Buy", "Fire1", "Fire2", "Turbo", "Pause" };
		static readonly string[] DIRS  = { "Left", "Right", "Up", "Down" };

		static readonly string[] PAD_BUTTONS = { "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder",
		                                         "rightShoulder", "select", "start", "leftStickPress", "rightStickPress" };

		InputActionAsset m_actions;

		readonly InputAction[] m_game  = new InputAction[ COUNT ];
		readonly InputAction[] m_arrow = new InputAction[ 4 ];
		readonly InputAction[] m_dpad  = new InputAction[ 4 ];
		InputAction m_back, m_enter, m_space, m_click;

		// What the bindings were last made from
		readonly int[] m_bound = new int[ Controls.MAX_INPUT ];
		InputDevice    m_bound_pad;
		Keyboard       m_bound_keys;
		bool           m_is_bound;

		readonly int[]    m_code     = new int[ COUNT ];	// the pad code of each command
		readonly Button[] m_key      = New( COUNT );
		readonly float[]  m_pad      = new float[ COUNT ];
		readonly Button[] m_pad_held = New( COUNT );
		readonly bool[]   m_arrows   = new bool[ 4 ];
		readonly bool[]   m_hat      = new bool[ 4 ];
		readonly Button   m_esc = new Button(), m_return = new Button(), m_spacebar = new Button(), m_mouse = new Button();
		readonly Button[] m_any_key = New( 256 );		// every key by DIK code, for the key screen

		static Button[] New( int n )
		{
			Button[] b = new Button[ n ];

			for( int i=0; i<n; i++ )
				b[ i ] = new Button();

			return( b );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool  Key( int ky )           { return( m_key[ ky ].Held() != 0 ); }
		public bool  Arrow( int dir )        { return( m_arrows[ dir ] ); }		// Controls.KY_Left to KY_Down
		public bool  Dpad( int dir )         { return( m_hat[ dir ] ); }
		public float Pad( int jp )           { return( m_pad[ jp - Controls.JP_Left ] ); }
		public bool  Pad_Held( int jp )      { return( m_pad_held[ jp - Controls.JP_Left ].Held() > 0 ); }
		public bool  Pad_Released( int jp )  { return( m_pad_held[ jp - Controls.JP_Left ].Released() > 0 ); }
		public bool  Back_Released()         { return( m_esc.Released() != 0 ); }
		public bool  Enter_Released()        { return( m_return.Released() != 0 ); }
		public bool  Space_Released()        { return( m_spacebar.Released() != 0 ); }
		public bool  Click_Pressed()         { return( m_mouse.Pressed() ); }

		// The first of the listed DIK codes (ended by 0xffffffff) let go this frame, taken so that it reads once
		public uint Released_Key( uint[] list )
		{
			for( int i=0; list[ i ] != 0xffffffff; i++ )
			{
				Button b = m_any_key[ list[ i ] ];

				if( b.Released() > 0 )
				{
					b.Set( 0, 0 );

					return( list[ i ] );
				}
			}

			return( 0xffffffff );
		}

		// A pad's axis as the pad screen numbers them, -1 to 1 with the dead zone out
		public static float Read_Axis( InputDevice pad, int n )
		{
			float v = 0.0f;

			if( pad is Gamepad gp )
			{
				Vector2 ls = gp.leftStick.ReadUnprocessedValue();
				Vector2 rs = gp.rightStick.ReadUnprocessedValue();

				if( n == 0 )    v =  ls.x;
				if( n == 1 )    v = -ls.y;
				if( n == 2 )    v = gp.leftTrigger.ReadUnprocessedValue() - gp.rightTrigger.ReadUnprocessedValue();
				if( n == 6 )    v =  rs.x;
				if( n == 7 )    v = -rs.y;
			}
			else if( pad is Joystick js )
			{
				Vector2 st = js.stick.ReadUnprocessedValue();

				if( n == 0 )                          v =  st.x;
				if( n == 1 )                          v = -st.y;
				if( (n == 3) && (js.twist != null) )  v = js.twist.ReadUnprocessedValue();
			}

			return( Dead_Zoned( Quantise( v ) ) );
		}

		public static bool Read_Button( InputDevice pad, int n )
		{
			ButtonControl b = Pad_Button( pad, n );

			return( (b != null) && b.isPressed );
		}

		// The pad's button of that number, or null
		static ButtonControl Pad_Button( InputDevice pad, int n )
		{
			if( pad is Gamepad )
				return( ((n >= 0) && (n < PAD_BUTTONS.Length)) ? (ButtonControl)pad[ PAD_BUTTONS[ n ] ] : null );

			if( pad is Joystick js )
			{
				// Buttons in the order the device lists them
				foreach( InputControl c in js.allControls )
				{
					if( (c is ButtonControl b) && !c.synthetic && (c.parent == js) && (n-- == 0) )
						return( b );
				}
			}

			return( null );
		}

		static float Dead_Zoned( float v )
		{
			return( Math.Abs( v ) < DEAD_ZONE ? 0.0f : (v - Math.Sign( v ) * DEAD_ZONE) / (1.0f - DEAD_ZONE) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Once a frame. pad is the chosen controller, or null
		public void Sample( int[] map, InputDevice pad )
		{
			if( (pad != null) && !pad.added )
				pad = null;

			Bind( map, pad );

			// Without focus keys and mouse read as up, and the pad keeps what it last read
			bool focus = Application.isFocused || Application.isBatchMode;

			for( int i=0; i<COUNT; i++ )
				Held( m_key[ i ], focus, focus && Down( m_game[ i ], 0 ) );

			for( int i=0; i<4; i++ )
				m_arrows[ i ] = focus && Down( m_arrow[ i ] );

			Held( m_esc,      focus, focus && Down( m_back  ) );
			Held( m_return,   focus, focus && Down( m_enter ) );
			Held( m_spacebar, focus, focus && Down( m_space ) );
			Held( m_mouse,    focus, focus && Down( m_click ) );

			Keyboard keys = Keyboard.current;

			for( int i=0; i<256; i++ )
			{
				Key k = DIK.s_to_key[ i ];

				Held( m_any_key[ i ], focus, focus && (keys != null) && (k != UnityEngine.InputSystem.Key.None) && keys[ k ].isPressed );
			}

			if( (pad == null) || !focus )
				return;

			for( int i=0; i<4; i++ )
				m_hat[ i ] = Down( m_dpad[ i ] );

			for( int i=0; i<COUNT; i++ )
			{
				m_pad[ i ] = Pad_Value( m_game[ i ], m_code[ i ] );

				// A release counts for buttons only, not for an axis
				m_pad_held[ i ].Update( (Math.Abs( m_code[ i ] ) < 1000) && (m_pad[ i ] > 0.0f) );
			}
		}

		// Losing focus lets go of everything, without counting as a release
		static void Held( Button b, bool focus, bool down )
		{
			if( focus )
				b.Update( down );
			else
				b.Set( 0, 0 );
		}

		// Any control of the action held; binding picks one of its bindings (-1: all of them)
		static bool Down( InputAction a, int binding = -1 )
		{
			foreach( InputControl c in a.controls )
			{
				if( (binding >= 0) && (a.GetBindingIndexForControl( c ) != binding) )
					continue;

				if( (c is ButtonControl b) && b.isPressed )
					return( true );
			}

			return( false );
		}

		// 0 to 1: a button, or one direction of an axis with the dead zone taken out
		static float Pad_Value( InputAction a, int code )
		{
			float val = 0.0f;

			foreach( InputControl c in a.controls )
			{
				if( a.GetBindingIndexForControl( c ) != 1 )
					continue;

				if( Math.Abs( code ) < 1000 )
				{
					if( (c is ButtonControl b) && b.isPressed )
						val = 1.0f;

					continue;
				}

				float v = Dead_Zoned( Axis_Value( c ) );

				val = Math.Max( val, (code > 0) ? v : -v );
			}

			return( val );
		}

		// The whole axis the control is part of: sticks right and down positive, triggers left less right
		static float Axis_Value( InputControl c )
		{
			if( c.parent is StickControl stick )
			{
				Vector2 s = stick.ReadUnprocessedValue();

				return( Quantise( ((c.name == "left") || (c.name == "right")) ? s.x : -s.y ) );
			}

			if( (c.device is Gamepad gp) && ((c == gp.leftTrigger) || (c == gp.rightTrigger)) )
				return( Quantise( gp.leftTrigger.ReadUnprocessedValue() - gp.rightTrigger.ReadUnprocessedValue() ) );

			return( (c is AxisControl ax) ? Quantise( ax.ReadUnprocessedValue() ) : 0.0f );
		}

		// Through DirectInput's 0..65535 range and back, as the old reader did
		static float Quantise( float v )
		{
			int b = Math.Clamp( (int)MathF.Round( (v + 1.0f) * 32767.5f ), 0, 65535 );

			return( (float)(b - 32768) / 32768.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Binding overrides from the map, when it, the keyboard or the pad changes
		void Bind( int[] map, InputDevice pad )
		{
			Keyboard keys = Keyboard.current;
			bool     same = m_is_bound && (m_actions != null) && (pad == m_bound_pad) && (keys == m_bound_keys);

			for( int i=0; same && (i<Controls.MAX_INPUT); i++ )
				same = (map[ i ] == m_bound[ i ]);

			if( same )
				return;

			if( m_actions == null )
				Create();

			for( int i=0; i<COUNT; i++ )
			{
				m_code[ i ] = map[ Controls.JP_Left + i ];

				m_game[ i ].ApplyBindingOverride( 0, Key_Path( keys, map[ i ] ) );
				m_game[ i ].ApplyBindingOverride( 1, Pad_Path( pad, m_code[ i ] ) );
			}

			Array.Copy( map, m_bound, Controls.MAX_INPUT );

			m_bound_pad  = pad;
			m_bound_keys = keys;
			m_is_bound   = true;
		}

		void Create()
		{
			m_actions = UnityEngine.Object.Instantiate( GameData.Get().m_input_actions );
			m_actions.hideFlags = HideFlags.DontSave;

			InputActionMap game = m_actions.FindActionMap( "Game", true );

			for( int i=0; i<COUNT; i++ )
				m_game[ i ] = game.FindAction( NAMES[ i ], true );

			for( int i=0; i<4; i++ )
			{
				m_arrow[ i ] = game.FindAction( "Arrow" + DIRS[ i ], true );
				m_dpad[ i ]  = game.FindAction( "Dpad"  + DIRS[ i ], true );
			}

			m_back  = game.FindAction( "Back",  true );
			m_enter = game.FindAction( "Enter", true );
			m_space = game.FindAction( "Space", true );
			m_click = game.FindAction( "Click", true );
		}

		// An empty path binds nothing
		static string Key_Path( Keyboard keys, int dik )
		{
			Key k = ((dik >= 0) && (dik < 256)) ? DIK.s_to_key[ dik ] : UnityEngine.InputSystem.Key.None;

			if( (keys == null) || (k == UnityEngine.InputSystem.Key.None) )
				return( "" );

			return( "<Keyboard>/" + keys[ k ].name );
		}

		// Pad codes: 0 up a button; 1000+n and -1000-n the two directions of axis n
		static string Pad_Path( InputDevice pad, int code )
		{
			bool axis     = Math.Abs( code ) >= 1000;
			bool positive = code > 0;
			int  n        = axis ? Math.Abs( code ) - 1000 : code;

			if( pad is Gamepad )
			{
				if( !axis )
					return( ((n >= 0) && (n < PAD_BUTTONS.Length)) ? "<Gamepad>/" + PAD_BUTTONS[ n ] : "" );

				switch( n )
				{
					case 0: return( "<Gamepad>/leftStick/"  + (positive ? "right" : "left") );
					case 1: return( "<Gamepad>/leftStick/"  + (positive ? "down"  : "up") );
					case 2: return( positive ? "<Gamepad>/leftTrigger" : "<Gamepad>/rightTrigger" );
					case 6: return( "<Gamepad>/rightStick/" + (positive ? "right" : "left") );
					case 7: return( "<Gamepad>/rightStick/" + (positive ? "down"  : "up") );
				}
			}
			else if( pad is Joystick js )
			{
				if( !axis )
					return( Pad_Button( pad, n )?.path ?? "" );

				switch( n )
				{
					case 0: return( js.stick.path + (positive ? "/right" : "/left") );
					case 1: return( js.stick.path + (positive ? "/down"  : "/up") );
					case 3: return( (js.twist != null) ? js.twist.path : "" );
				}
			}

			return( "" );
		}
	}
}
