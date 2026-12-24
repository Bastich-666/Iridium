// --------------------------------------------------------------------------------------------------------------
// A developer console: commands, variables, scrollback and line editing. Its window is DevConsoleView.
// Self contained (UI Toolkit and the Input System only), so the folder can be copied to another project.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DevTools
{
	// ==============================================================================================================
	public sealed partial class DevConsole : IDisposable
	{
		public const int MaxLines  = 1024;
		public const int Rows      = 30;
		public const int MaxInput  = 100;

		const float RepeatDelay = 0.4f;
		const float RepeatRate  = 0.02f;

		public sealed class Command
		{
			public string                     name;
			public Action<DevConsole, string> run;		// the whole line typed
			public bool                       hidden;	// left out of help
		}

		public sealed class Variable
		{
			public string         name;
			public Func<string>   get;
			public Action<string> set;		// null: read only
		}

		public string       Title       = "Console";
		public string       Application_Name;				// shown by sysinfo; null: product name and version
		public Key          ToggleKey   = Key.F1;
		public bool         ShowFpsOnTab = true;
		public List<string> Banner      = new List<string>();	// printed at the top of help

		public Action<DevConsole, string> Unknown;		// a line whose first word is no command

		readonly List<Command>  m_commands  = new List<Command>();
		readonly List<Variable> m_variables = new List<Variable>();
		readonly List<string>   m_lines     = new List<string>();	// newest first

		string m_input = "";
		string m_last  = "";
		int    m_cursor;
		int    m_scroll;
		bool   m_open;
		bool   m_info_shown;

		Keyboard m_keyboard;		// the one whose text is being listened to
		Key      m_repeat_key;
		float    m_repeat_at;
		bool     m_toggle_was;

		public DevConsole()
		{
			Add_Builtins();
		}

		public bool IsOpen
		{
			get => m_open;

			set
			{
				if( m_open == value )
					return;

				m_open = value;

				if( m_open && !m_info_shown )
				{
					m_info_shown = true;
					Print_System_Info();
				}

				if( !m_open )
					m_view?.Release_Mouse();
			}
		}

		public IReadOnlyList<string>   Lines     => m_lines;
		public IReadOnlyList<Command>  Commands  => m_commands;
		public IReadOnlyList<Variable> Variables => m_variables;
		public string                  Input     => m_input;
		public int                     Cursor    => m_cursor;
		public int                     Scroll    => m_scroll;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A command of the same name is replaced, keeping its place
		public void Register( string name, Action<DevConsole, string> run, bool hidden = false )
		{
			Command c = new Command { name = name, run = run, hidden = hidden };
			int     i = m_commands.FindIndex( o => string.Equals( o.name, name, StringComparison.OrdinalIgnoreCase ) );

			if( i < 0 )
				m_commands.Add( c );
			else
				m_commands[ i ] = c;
		}

		public void AddVariable( string name, Func<string> get, Action<string> set = null )
		{
			m_variables.Add( new Variable { name = name, get = get, set = set } );
		}

		// Text that is not to be read as rich text
		public static string Plain( string text )
		{
			return( (text ?? "").Replace( "<", "<noparse><</noparse>" ) );
		}

		public void Print( string line )
		{
			m_lines.Insert( 0, line ?? "" );

			if( m_lines.Count > MaxLines )
				m_lines.RemoveAt( MaxLines );
		}

		public void Clear()
		{
			m_lines.Clear();
			m_scroll = 0;
		}

		// As pressing Enter on the line: echoed, then run
		public void Run( string line )
		{
			line = line ?? "";

			Print( Plain( line ) );

			if( line.Trim().Length == 0 )
				return;

			string  word = line.TrimStart().Split( ' ', '\t' )[ 0 ];
			Command c    = m_commands.Find( o => string.Equals( o.name, word, StringComparison.OrdinalIgnoreCase ) );

			if( c != null )
			{
				m_last = line;
				c.run( this, line );
			}
			else
				Unknown?.Invoke( this, line );
		}

		// The first command starting with the text, or null
		public string Complete( string start )
		{
			if( string.IsNullOrEmpty( start ) )
				return( null );

			return( m_commands.Find( c => c.name.StartsWith( start, StringComparison.OrdinalIgnoreCase ) )?.name );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Line editing
		public void Type( char c )
		{
			if( (c < 32) || (c == 127) || (m_input.Length >= MaxInput) )
				return;

			m_input = m_input.Insert( m_cursor, c.ToString() );
			m_cursor++;
		}

		public void Press( Key key )
		{
			switch( key )
			{
				case Key.Enter:
				case Key.NumpadEnter:
					string line = m_input;

					m_input  = "";
					m_cursor = 0;
					m_scroll = 0;

					Run( line );
					break;

				case Key.Backspace:
					if( m_cursor > 0 )
						m_input = m_input.Remove( --m_cursor, 1 );
					break;

				case Key.Delete:
					if( m_cursor < m_input.Length )
						m_input = m_input.Remove( m_cursor, 1 );
					break;

				case Key.LeftArrow:  m_cursor = Mathf.Max( 0, m_cursor - 1 );               break;
				case Key.RightArrow: m_cursor = Mathf.Min( m_input.Length, m_cursor + 1 );  break;
				case Key.Home:       m_cursor = 0;                                          break;
				case Key.End:        m_cursor = m_input.Length;                             break;
				case Key.UpArrow:    Scroll_By(  1 );                                       break;
				case Key.DownArrow:  Scroll_By( -1 );                                       break;
				case Key.PageUp:     Scroll_By(  Rows );                                    break;
				case Key.PageDown:   Scroll_By( -Rows );                                    break;

				case Key.Tab:
					string text = (m_input.Length == 0) ? m_last : Complete( m_input );

					if( text != null )
					{
						m_input  = text;
						m_cursor = text.Length;
					}
					break;
			}
		}

		public void Scroll_By( int lines )
		{
			m_scroll = Mathf.Clamp( m_scroll + lines, 0, Mathf.Max( 0, m_lines.Count - Rows ) );
		}

		static readonly Key[] s_keys = { Key.Enter, Key.NumpadEnter, Key.Backspace, Key.Delete, Key.LeftArrow, Key.RightArrow,
		                                 Key.Home, Key.End, Key.UpArrow, Key.DownArrow, Key.PageUp, Key.PageDown, Key.Tab };

		readonly bool[] m_was_down = new bool[ 13 ];		// one for each of s_keys

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Once a frame: the toggle key, typing, the mouse and the window
		public void Tick()
		{
			Keyboard kb    = Keyboard.current;
			bool     focus = Application.isFocused || Application.isBatchMode;

			bool toggle = focus && (kb != null) && (ToggleKey != Key.None) && kb[ ToggleKey ].isPressed;

			if( toggle && !m_toggle_was )
				IsOpen = !IsOpen;

			m_toggle_was = toggle;

			Listen( m_open ? kb : null );
			Read_Keys( (focus && (kb != null)) ? kb : null );

			bool fps = !m_open && ShowFpsOnTab && focus && (kb != null) && kb.tabKey.isPressed;

			Count_Frame();

			if( (m_view == null) && (m_open || fps) )
				m_view = new DevConsoleView( this );

			m_view?.Tick( focus, fps );
		}

		// Keys held when the console opens are not taken as presses
		void Read_Keys( Keyboard kb )
		{
			float now = Time.realtimeSinceStartup;

			for( int i=0; i<s_keys.Length; i++ )
			{
				Key  k    = s_keys[ i ];
				bool down = (kb != null) && kb[ k ].isPressed;

				if( m_open && down && !m_was_down[ i ] )
				{
					m_repeat_key = k;
					m_repeat_at  = now + RepeatDelay;
					Press( k );
				}
				else if( m_open && down && (k == m_repeat_key) && (now >= m_repeat_at) )
				{
					m_repeat_at = now + RepeatRate;
					Press( k );
				}

				m_was_down[ i ] = down;
			}
		}

		void Listen( Keyboard kb )
		{
			if( kb == m_keyboard )
				return;

			if( m_keyboard != null )
				m_keyboard.onTextInput -= Type;

			m_keyboard = kb;

			if( m_keyboard != null )
				m_keyboard.onTextInput += Type;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		DevConsoleView m_view;
		int            m_frames;
		float          m_fps_from;

		public float          Fps  { get; private set; }
		public DevConsoleView View => m_view;

		void Count_Frame()
		{
			float now = Time.realtimeSinceStartup;

			m_frames++;

			if( now - m_fps_from >= 0.5f )
			{
				Fps        = m_frames / (now - m_fps_from);
				m_frames   = 0;
				m_fps_from = now;
			}
		}

		public void Dispose()
		{
			Listen( null );
			m_view?.Dispose();
			m_view = null;
		}
	}
}
