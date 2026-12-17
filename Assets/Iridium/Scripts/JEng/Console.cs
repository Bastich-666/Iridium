// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Console.cpp / Console.h (console v1.3) and the Input_Field edit buffer from Edit.cpp
//
// J-Eng-5 game libraries (c) J.S.Roberts 2002 - 2010
//
// The command processing, history buffer, auto complete and key handling are ported line for line.
//
// The original console is a window from JEng's Intuition GUI library (Gdt_Window with a text Gadget for the
// display, a Gdt_Edit for the command line, and FPS / CPU / camera gadgets). Intuition is not ported. Here the
// window is drawn directly with the same resource sprites (resource/arial font, resource/bas_relief tiles,
// resource/shadow), keeping the layout numbers from Console::Init. Window dragging, the close / back / minimise
// buttons and the camera info gadget (Iridium has no 3D camera) are left out.
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.SpriteDefs;
using static Iridium.DIK;

namespace Iridium
{
	// ==============================================================================================================
	public class Con_Alias
	{
		public string    alias;
		public Con_Alias next;

		public Con_Alias()
		{
			alias = null;
			next  = null;
		}

		public void Alloc( string txt )
		{
			alias = txt;
		}
	}

	// ==============================================================================================================
	public abstract class Con_Cmd
	{
		public string  cmd;
		public Con_Cmd next;
		public bool    m_hide;

		public Con_Cmd()
		{
			cmd    = null;
			next   = null;
			m_hide = false;
		}

		public abstract void Process( string buffer, Console parent );

		public virtual void Add( Console console )
		{
			console.Add_Command( this );
		}
	}

	// ==============================================================================================================
	public class Con_Help : Con_Cmd
	{
		public Con_Help()
		{
			cmd = "help";
		}

		public override void Process( string buffer, Console parent )
		{
			#if DEVELOPMENT_BUILD || UNITY_EDITOR
				string build = "Debug mode";
			#else
				string build = "Release mode";
			#endif

			string arc = (IntPtr.Size == 8) ? "64 bit" : "32 bit";

			parent.Print( "|c255255000JEng5 XTK (c) J.S.Roberts BSc HONS" );
			parent.Print( "|c255255000DirectX 11, " + build + ", " + arc );
			parent.Print( "|c255255000Application: " + App.version );
			parent.Print( "|c255255255------------------------------------------------------------" );
			parent.Print( "|c255255000Comand list:" );

			Con_Cmd here = parent.m_commands;

			while( here != null )
			{
				if( !here.m_hide )
					parent.Print( "|t|c000255255" + here.cmd );

				here = here.next;
			}
		}
	}

	// ==============================================================================================================
	// The original sets the Windows master volume through the Core Audio endpoint API. Unity can only set its own
	// output level, so this sets AudioListener.volume instead.
	public class Con_Master_Volume : Con_Cmd
	{
		public Con_Master_Volume()
		{
			cmd = "mvol";
		}

		public override void Process( string buffer, Console parent )
		{
			string buf;
			uint   sz;
			double vol;

			sz = (uint)buffer.Length;

			if( CFile.Get_String( buffer, sz, 1, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
			{
				parent.Print( "|c255255000Usage:" );
				parent.Print( "|t|c000255255mvol <volume>" );
				return;
			}

			vol = CRT.atof( buf );

			UnityEngine.AudioListener.volume = (float)vol;
		}
	}

	// ==============================================================================================================
	public class Con_Controllers : Con_Cmd
	{
		public Con_Controllers()
		{
			cmd = "pads";
		}

		public override void Process( string buffer, Console parent )
		{
			uint       i, j, n;
			Input      inp;
			Controller p;
			string     buf, tmp;

			inp = parent.m_jwin.Get_Input();

			n = inp.Get_Num_Controllers();

			// Overview
			if( CFile.Get_String( buffer, (uint)buffer.Length, 1, out tmp, 256, CF_Mode.CFM_Standard ) == 0 )
			{
				for( i=0; i<n; i++ )
				{
					p = inp.Get_Controller( (int)i );

					if( (p == null) && (i == 0) )
					{
						parent.Print( "No controllers detected" );

						continue;
					}

					if( p != null )
					{
						buf = "|tC " + i + "|t ";

						tmp = "";
						for( j=0; j<10; j++ )
							tmp += (p.Button_Held(j) != 0) ? 'X' : 'O';

						buf += tmp;

						for( j=0; j<8; j++ )
						{
							if( j > 0 )
								buf += ",";

							buf += "|t" + p.Axis_Angle(j).ToString( "0.0" );
						}

						buf += "|t ";
						buf += p.Name();

						parent.Print( buf );
					}
				}
			}

			// What parameter???
			else
			{
				// Refresh available
				if( CRT._strcmpi( tmp, "init" ) == 0 )
				{
					inp.Refresh();
				}

				// List specific Pad
				else
				{
					i = (uint)CRT.atoi( tmp );
					p = inp.Get_Controller( (int)i );

					if( (p == null) && (i == 0) )
						parent.Print( "No controllers detected" );

					if( p != null )
					{
						buf = "|t Device |t" + p.Name();
						parent.Print( buf );

						tmp = "";
						for( j=0; j<p.Button_Count(); j++ )
							tmp += (p.Button_Held(j) != 0) ? 'X' : 'O';

						buf = "|t Buttons |t" + tmp;

						parent.Print( buf );

						buf = "|t Axis ";

						for( j=0; j<p.Axis_Count(); j++ )
						{
							if( j > 0 )
								buf += ",";

							buf += "|t" + p.Axis_Angle(j).ToString( "0.0" );
						}

						parent.Print( buf );
					}
				}
			}
		}
	}

	// ==============================================================================================================
	public class Con_Slowdown : Con_Cmd
	{
		public Con_Slowdown()
		{
			cmd = "slowdown";
		}

		public override void Process( string buffer, Console parent )
		{
			string buf1;
			uint   l;
			int    fps;
			bool   lock_;

			l = (uint)buffer.Length;

			if( CFile.Get_String( buffer, l, 1, out buf1, 256, CF_Mode.CFM_Standard ) == 0 )
			{
				parent.Print( "|c255255000Usage:" );
				parent.Print( "|t|c000255255slowdown <fps> <lock>" );
				return;
			}

			fps = CRT.atoi( buf1 );

			if( CFile.Get_String( buffer, l, 2, out buf1, 256, CF_Mode.CFM_Standard ) != 0 )
			{
				if( CRT._strcmpi( buf1, "true" ) == 0 )
				{
					lock_ = true;
				}
				else
				{
					lock_ = (CRT.atoi( buf1 ) > 0) ? true : false;
				}
			}
			else
			{
				lock_ = false;
			}

			if( fps > 0 )
			{
				parent.m_jwin.Set_Refresh_Hz( (float)fps );
			}

			parent.m_jwin.Set_Slowdown( lock_ );
		}
	}

	// ==============================================================================================================
	public class Con_Exec : Con_Cmd
	{
		public Con_Exec()
		{
			cmd = "exec";
		}

		public override void Process( string buffer, Console parent )
		{
			string buf1;
			uint   l;

			l = (uint)buffer.Length;

			if( CFile.Get_String( buffer, l, 1, out buf1, 256, CF_Mode.CFM_Standard ) == 0 )
			{
				parent.Print( "|c255255000Usage:" );
				parent.Print( "|t|c000255255exec <DOS command and paramters>" );

				return;
			}

			buf1 = buffer.Substring( 5 );
			if( buf1.Length > 255 )
				buf1 = buf1.Substring( 0, 255 );

			buf1 = buf1.Replace( '/', '\\' );

			// _popen( buf1, "rt" ) runs the command through cmd.exe
			try
			{
				System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo( "cmd.exe", "/c " + buf1 );
				psi.UseShellExecute        = false;
				psi.RedirectStandardOutput = true;
				psi.CreateNoWindow         = true;

				using( System.Diagnostics.Process pipe = System.Diagnostics.Process.Start( psi ) )
				{
					string line;

					// Read pipe until end of file, or an error occurs.
					while( (line = pipe.StandardOutput.ReadLine()) != null )
						parent.Print( line );

					pipe.WaitForExit();

					// The original printf()s the return value to stdout, which a Windows app never shows
				}
			}
			catch( Exception )
			{
				parent.Print( "error: unable to execute command" );
			}
		}
	}

	// ==============================================================================================================
	public class Con_Exit : Con_Cmd
	{
		public Con_Exit()
		{
			cmd = "exit";
		}

		public override void Process( string buffer, Console parent )
		{
			JEng.Close();
		}
	}

	// ==============================================================================================================
	public enum CV_Type
	{
		CVT_u8,
		CVT_u16,
		CVT_u32,
		CVT_s8,
		CVT_s16,
		CVT_s32,
		CVT_float,
		CVT_double,
		CVT_v2d,
		CVT_v3d,

		CVT_Unknown
	}

	// The original stores a raw pointer to the variable. C# has no safe equivalent, so a variable is a getter and a
	// setter pair. Iridium never calls Add_Var, so the list stays empty.
	public class Con_Var
	{
		public string                       m_name;
		public CV_Type                      m_type;
		public Func<object>                 m_get;
		public Action<object>               m_put;

		public Con_Var()
		{
			m_name = null;
			m_type = CV_Type.CVT_Unknown;
			m_get  = null;
			m_put  = null;
		}

		public void Setup( string name, CV_Type type, Func<object> get, Action<object> put )
		{
			m_name = name;
			m_type = type;
			m_get  = get;
			m_put  = put;
		}

		public string Display()
		{
			object o = m_get();

			switch( m_type )
			{
				case CV_Type.CVT_u8:
				case CV_Type.CVT_u16:
				case CV_Type.CVT_u32:
				case CV_Type.CVT_s8:
				case CV_Type.CVT_s16:
				case CV_Type.CVT_s32:
					return( Convert.ToInt64( o ).ToString() );

				case CV_Type.CVT_float:
				case CV_Type.CVT_double:
					return( Convert.ToDouble( o ).ToString( "0.0000" ) );

				case CV_Type.CVT_v2d:
				{
					v2d v = (v2d)o;
					return( v.x.ToString( "0.0000" ) + ",  " + v.y.ToString( "0.0000" ) );
				}
			}

			return( "" );
		}

		public void Set( string value )
		{
			string buf;
			uint   l;

			switch( m_type )
			{
				case CV_Type.CVT_u8:     m_put( (byte)CRT.atoi( value ) );     break;
				case CV_Type.CVT_u16:    m_put( (ushort)CRT.atoi( value ) );   break;
				case CV_Type.CVT_u32:    m_put( (uint)CRT.atoi( value ) );     break;
				case CV_Type.CVT_s8:     m_put( (sbyte)CRT.atoi( value ) );    break;
				case CV_Type.CVT_s16:    m_put( (short)CRT.atoi( value ) );    break;
				case CV_Type.CVT_s32:    m_put( CRT.atoi( value ) );           break;
				case CV_Type.CVT_float:  m_put( (float)CRT.atof( value ) );    break;
				case CV_Type.CVT_double: m_put( CRT.atof( value ) );           break;

				case CV_Type.CVT_v2d:
				{
					v2d v = (v2d)m_get();
					l     = (uint)value.Length;

					if( CFile.Get_String( value, l, 0, out buf, 64, CF_Mode.CFM_Standard ) != 0 )
						v.x = (float)CRT.atof( buf );

					if( CFile.Get_String( value, l, 1, out buf, 64, CF_Mode.CFM_Standard ) != 0 )
						v.y = (float)CRT.atof( buf );

					m_put( v );
					break;
				}
			}
		}
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public class Con_Variables
	{
		public const uint MAX_Con_Var = 64;

		public Con_Var[] m_vars = new Con_Var[ MAX_Con_Var ];

		public Con_Variables()
		{
			for( uint i=0; i<MAX_Con_Var; i++ )
				m_vars[ i ] = new Con_Var();
		}

		public void Add( string name, CV_Type type, Func<object> get, Action<object> put )
		{
			uint i;

			for( i=0; i<MAX_Con_Var; i++ )
				if( m_vars[i].m_name == name )
					return;

			for( i=0; i<MAX_Con_Var; i++ )
				if( m_vars[i].m_get == null )
				{
					m_vars[i].Setup( name, type, get, put );
					return;
				}
		}

		public void Display( Console con, uint index = 0xffffffff )
		{
			uint    i;
			Con_Var v;

			if( index == 0xffffffff )
			{
				for( i=0; i<MAX_Con_Var; i++ )
				{
					v = m_vars[ i ];

					if( v.m_get != null )
						con.Print( i + "|t" + v.m_name + "|t|t" + v.Display() );
				}
			}
			else
			{
				if( index < MAX_Con_Var )
				{
					v = m_vars[ index ];

					if( v.m_get != null )
						con.Print( index + "|t" + v.m_name + "|t|t" + v.Display() );
				}
			}
		}
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public class Con_Vars : Con_Cmd
	{
		public Con_Vars()
		{
			cmd = "vars";
		}

		public override void Process( string buffer, Console parent )
		{
			string  buf;
			uint    l, i;
			Con_Var v;

			l = (uint)buffer.Length;

			// List all
			if( CFile.Get_String( buffer, l, 1, out buf, 256, CF_Mode.CFM_Standard ) == 0 )
			{
				parent.m_vars.Display( parent );
			}
			else
			{
				i = (uint)CRT.atoi( buf );
				if( i >= Con_Variables.MAX_Con_Var )
				{
					parent.Print( "|t|c255000000Invalid index" );
					return;
				}

				v = parent.m_vars.m_vars[ i ];
				if( v.m_get == null )
				{
					parent.Print( "|t|c255000000Invalid index" );
					return;
				}

				// Set value
				if( CFile.Get_String( buffer, l, 2, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
					v.Set( buf );

				// List value
				else
					parent.m_vars.Display( parent );
			}
		}
	}

	// ==============================================================================================================
	// Input_Field (Edit.cpp), the text buffer behind Gdt_Edit
	// ==============================================================================================================
	public enum EMode
	{
		EM_ALPHANUMERIC,
		EM_ALPHA,
		EM_NUMERIC,
		EM_NUMERIC_INT
	}

	public class Input_Field
	{
		protected JEng_Window m_jwin;

		protected EMode  m_mode;

		protected uint   m_size, m_limit;
		protected char[] m_buffer;
		protected bool   m_arrows;

		protected int    m_cursor;
		public    bool   m_cursor_state;

		protected float  m_flash_rate;
		protected float  m_repeat_rate;

		protected Timer  m_cflash = new Timer();
		protected Timer  m_repeat = new Timer();
		protected bool   m_repeating;

		public Input_Field()
		{
			Reset();

			m_jwin = null;
			m_mode = EMode.EM_ALPHANUMERIC;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Initialize( JEng_Window jwin, uint s )
		{
			m_jwin = jwin;

			Allocate( s );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			Array.Clear( m_buffer, 0, m_buffer.Length );
			m_cursor = 0;

			m_cursor_state = true;

			m_cflash.Set_Seconds( m_flash_rate );
			m_repeat.Set_Seconds( m_repeat_rate );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		int Length()
		{
			int l = 0;

			while( (l < m_buffer.Length) && (m_buffer[ l ] != 0) )
				l++;

			return( l );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Update()
		{
			if( (m_buffer == null) || (m_jwin == null) )
			{
				return( false );
			}

			int         i, j, length, c;
			bool        changed, okay;
			uint        hc;
			DX_Keyboard keyboard;
			bool        shift, caps;

			length = Length();

			if( m_cflash.Expired() )
			{
				m_cflash.Set_Seconds( m_flash_rate );

				m_cursor_state = !m_cursor_state;
			}

			changed  = false;
			keyboard = m_jwin.Get_Input().Get_Keyboard();

			if( keyboard == null )
				return( false );

			for( i=0; i<256; i++ )
			{
				// Key pressed or repeated
				hc = keyboard.m_key[ i ].Held();

				if( !(( hc == 1 ) || (( hc > 1 ) && ( m_repeat.Expired() ))) )
				{
					continue;
				}

				// Repeated key
				if( ( hc > 1 ) && ( m_repeat.Expired() ) )
				{
					m_repeating = true;
				}

				// Single key
				else
				{
					m_repeating = false;
				}

				// Vary key repeat delay
				if( m_repeating )
				{
					m_repeat.Set_Seconds( m_repeat_rate*0.05f );
				}
				else
				{
					m_repeat.Set_Seconds( m_repeat_rate );
				}

				// Home
				if( i == DIK_HOME )
				{
					m_cursor = 0;

					m_cflash.Set_Seconds( m_flash_rate );
					m_cursor_state = true;
					changed        = true;

					continue;
				}

				// End
				if( i == DIK_END )
				{
					m_cursor = length;

					m_cflash.Set_Seconds( m_flash_rate );
					m_cursor_state = true;
					changed        = true;

					continue;
				}

				if( m_arrows )
				{
					// m_cursor left
					if( i == DIK_LEFT )
					{
						if( m_cursor > 0 )
						{
							m_cursor--;

							m_cflash.Set_Seconds( m_flash_rate );
							m_cursor_state = true;
							changed        = true;
						}
						continue;
					}

					// m_cursor right
					if( i == DIK_RIGHT )
					{
						if( m_cursor < length )
						{
							m_cursor++;

							m_cflash.Set_Seconds( m_flash_rate );
							m_cursor_state = true;
							changed        = true;
						}
						continue;
					}

					// Delete (Right)
					if( i == DIK_DELETE )
					{
						if( length > m_cursor )
						{
							Array.Copy( m_buffer, m_cursor+1, m_buffer, m_cursor, length - m_cursor );

							m_cflash.Set_Seconds( m_flash_rate );
							m_cursor_state = true;
							changed        = true;
						}
						continue;
					}
				}

				// Backspace (Left)
				if( i == DIK_BACK )
				{
					if( m_cursor > 0 )
					{
						Array.Copy( m_buffer, m_cursor, m_buffer, m_cursor-1, length - m_cursor + 1 );

						m_cursor--;

						m_cflash.Set_Seconds( m_flash_rate );
						m_cursor_state = true;
						changed        = true;
					}
					continue;
				}

				// Valid char
				if( Length() < m_limit )
				{
					shift = keyboard.Shift();
					caps  = keyboard.Caps_Lock();

					c = Key_Con.ASCII( (uint)i, shift, caps );

					if( c > 0 )
					{
						okay = false;

						switch( m_mode )
						{
							case EMode.EM_ALPHANUMERIC:
								okay = true;
								break;

							case EMode.EM_ALPHA:
								if( i > DIK_0 )
								{
									okay = true;
								}
								break;

							case EMode.EM_NUMERIC:
								if( i == DIK_MINUS )
								{
									if( (m_cursor == 0) && (m_buffer[0] != c) )
									{
										okay = true;
									}
								}
								else if( i == DIK_PERIOD )
								{
									for( j=0; j<length; j++ )
									{
										if( m_buffer[ j ] == c )
										{
											break;
										}
									}

									if( j == length )
									{
										okay = true;
									}
								}
								else if( i <= DIK_0 )
								{
									okay = true;
								}
								break;

							case EMode.EM_NUMERIC_INT:
								if( i == DIK_MINUS )
								{
									if( (m_cursor == 0) && (m_buffer[0] != c) )
									{
										okay = true;
									}
								}
								else if( i <= DIK_0 )
								{
									okay = true;
								}
								break;
						}

						if( okay )
						{
							// Duplicate letters to right of m_cursor
							if( m_cursor != length )
							{
								for( j=length; j>m_cursor; j-- )
								{
									m_buffer[j] = m_buffer[j-1];
								}

								// Confirm end char after move
								m_buffer[ length+1 ] = (char)0;
							}

							// Add new char
							m_buffer[ m_cursor ] = (char)c;

							// Null end
							if( m_cursor == length )
							{
								m_buffer[ m_cursor+1 ] = (char)0;
							}

							// Move
							m_cursor++;
							length++;

							changed = true;
						}
					}
				}

				// m_cursor
				m_cflash.Set_Seconds( m_flash_rate );
				m_cursor_state = true;
			}

			return( changed );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set( string txt )
		{
			uint l = (uint)txt.Length;

			if( l > m_size )
				Allocate( l+1 );

			Array.Clear( m_buffer, 0, m_buffer.Length );
			txt.CopyTo( 0, m_buffer, 0, (int)l );

			m_cursor = (int)l;
		}

		public string Get()
		{
			return( new string( m_buffer, 0, Length() ) );
		}

		public void  Set_Cursor( int pos )    { m_cursor = pos; }
		public int   Get_Cursor()             { return( m_cursor ); }
		public void  Set_Mode( EMode mode )   { m_mode = mode; }
		public EMode Get_Mode()               { return( m_mode ); }

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		protected void Allocate( uint s )
		{
			m_size   = s;
			m_limit  = s;
			m_cursor = 0;

			// +2: the C++ buffer is m_size+1 and the insert code writes one past the terminator
			m_buffer = new char[ m_size+2 ];
		}

		protected void Reset()
		{
			m_size         = 0;
			m_limit        = 0;
			m_buffer       = null;
			m_cursor       = 0;
			m_cursor_state = true;
			m_flash_rate   = 0.5f;
			m_repeat_rate  = 0.4f;
			m_repeating    = false;
			m_arrows       = true;
		}
	}

	// ==============================================================================================================
	// Device Console Class
	// ==============================================================================================================
	public class Console
	{
		public const int CONSOLE_LINES   = 1024;
		public const int CONSOLE_COLUMNS =   80;
		public const int CONSOLE_ROWS    =   30;

		static float console_version = 1.3f;

		public JEng_Window   m_jwin;

		bool                 m_hidden;
		v2d                  m_pos, m_size;
		float                m_eh, m_ts1, m_ts2;

		public Input_Field   m_cli;						// Command edit field (Gdt_Edit::m_ed)
		string[]             m_display;					// Text on display (the display gadget lines)

		int                  m_position;					// view line position
		uint                 m_line_len;
		string[]             m_lines = new string[ CONSOLE_LINES ];	// Remap pointers for fast line scrolling

		public Con_Alias     m_alias;					// List of command names to auto complete
		public Con_Cmd       m_commands;				// List of commands
		public Con_Cmd       m_unknown;				// Optional user function to catch extras
		public uint          m_akey;					// DIK keycode to toggle console on / off

		string               m_last;					// Last command executed

		public Con_Variables m_vars = new Con_Variables();

		Sprite               m_font, m_tile, m_shadow;

		static Con_Help          con_help           = new Con_Help();
		static Con_Master_Volume con_master_volume  = new Con_Master_Volume();
		static Con_Controllers   con_controllers    = new Con_Controllers();
		static Con_Slowdown      con_slowdown       = new Con_Slowdown();
		static Con_Exec          con_exec           = new Con_Exec();
		static Con_Exit          con_exit           = new Con_Exit();
		static Con_Vars          con_vars           = new Con_Vars();

		public Console()
		{
			m_hidden   = true;

			m_cli      = null;
			m_display  = new string[ CONSOLE_ROWS ];

			m_position = 0;

			for( int i=0; i<CONSOLE_LINES; i++ )
			{
				m_lines[ i ] = "";
			}

			m_alias    = null;
			m_commands = null;
			m_unknown  = null;

			m_akey     = DIK_F1;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init( JEng_Window jwin )
		{
			string font = "resource/arial";
			string bas  = "resource/bas_relief";

			m_jwin = jwin;

			// Read activation key (overide) from config file
			Param p = JEng.config.Find( "console" );
			if( p != null )
				m_akey = Input.DIK( p.m_data );

			// Init
			m_pos  = new v2d( 0.0f, 0.0f );
			m_size = new v2d( 1.25f * jwin.Get_Swap_Chain().Get_Aspect(), 0.75f );	// Get_Aspect is height / width
			m_eh   = 0.06f * m_size.y;
			m_ts1  = 0.03f;
			m_ts2  = 0.035f;

			m_font = new Sprite( jwin );
			if( !m_font.Load( font ) )
				m_font = null;

			m_tile = new Sprite( jwin );
			if( !m_tile.Load( bas ) )
				m_tile = null;

			m_shadow = new Sprite( jwin );
			if( !m_shadow.Load( "resource/shadow" ) )
				m_shadow = null;

			// Input gadget
			m_cli = new Input_Field();
			m_cli.Initialize( jwin, 100 );
			m_cli.Set( "" );

			// Setup scroll backbuffer
			m_line_len = (CONSOLE_COLUMNS * 2) + 1;
			m_position = 0;

			for( int i=0; i<CONSOLE_LINES; i++ )
				m_lines[ i ] = "";

			// Setup buffer for last command storage
			m_last = "";

			// Add default commands
			Add_Command( con_help );
			Add_Command( con_master_volume );
			Add_Command( con_controllers );
			Add_Command( con_slowdown );
			Add_Command( con_exec );
			Add_Command( con_exit );
			Add_Command( con_vars );

			con_help.Process( "help", this );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// MAX 256 length strings
		public bool Expand_CLI( ref string cli )
		{
			uint      l;
			Con_Cmd   cmd;
			Con_Alias alias;

			if( cli != null )
			{
				l = (uint)cli.Length;

				if( l > 0 )
				{
					cmd = m_commands;

					while( cmd != null )
					{
						if( Misc.Match_String( cli, cmd.cmd, false ) )
						{
							cli = cmd.cmd;
							return( true );
						}

						cmd = cmd.next;
					}

					alias = m_alias;

					while( alias != null )
					{
						if( Misc.Match_String( cli, alias.alias, false ) )
						{
							cli = alias.alias;
							return( true );
						}

						alias = alias.next;
					}
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Var( string name, CV_Type type, Func<object> get, Action<object> put )
		{
			m_vars.Add( name, type, get, put );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Gadget_Handler::Update calls the window's Update once per frame (JEng_Window::Update)
		public bool Update()
		{
			string      buf, cmd, src;
			Con_Cmd     here;
			DX_Keyboard dx_kb;
			bool        found;
			int         i;

			if( m_jwin == null )
				return( false );

			dx_kb = m_jwin.Get_Input().Get_Keyboard();

			if( dx_kb == null )
				return( false );

			// toggle state
			if( dx_kb.m_key[ m_akey ].Pressed() )
			{
				m_hidden = !m_hidden;

				// gh->Set_Active( m_cli ) clears nothing, the edit keeps its text
			}

			// drop out if not visible
			if( m_hidden )
				return( false );

			// Default window update (the active Gdt_Edit updates its Input_Field)
			m_cli.Update();

			// Auto Complete :D
			if( dx_kb.m_key[ DIK_TAB ].Pressed() )
			{
				src = m_cli.Get();

				if( src.Length == 0 )
				{
					m_cli.Set( m_last );
				}
				else
				{
					i = m_cli.Get_Cursor();

					if( i > 0 )
					{
						i--;

						while( (i > 0) && (src[i] != ' ') )
							i--;

						if( src[i] == ' ' )
							i++;
					}

					cmd = src.Substring( i );

					buf = cmd;

					// NOTE: the original replaces the whole line, not just the word at the cursor
					if( Expand_CLI( ref buf ) )
						m_cli.Set( buf );
				}
			}

			// return
			if( dx_kb.m_key[ DIK_RETURN ].Pressed() )
			{
				found = false;
				cmd   = m_cli.Get();

				Print( cmd );

				if( cmd.Length > 0 )
				{
					CFile.Get_String( cmd, (uint)cmd.Length, 0, out buf, 1024, CF_Mode.CFM_Standard );

					here = m_commands;

					while( here != null )
					{
						if( CRT._strcmpi( here.cmd, buf ) == 0 )
						{
							m_last = (cmd.Length >= m_line_len) ? cmd.Substring( 0, (int)m_line_len-1 ) : cmd;

							here.Process( cmd, this );

							found = true;
							break;
						}

						here = here.next;
					}

					if( !found && (m_unknown != null) )
						m_unknown.Process( cmd, this );
				}

				m_cli.Set( "" );
			}

			// up
			if( dx_kb.m_key[ DIK_UP ].Pressed() )
			{
				m_position++;

				if( m_position > CONSOLE_LINES - CONSOLE_ROWS )
				{
					m_position = CONSOLE_LINES - CONSOLE_ROWS;
				}

				Refresh();
			}

			// down
			if( dx_kb.m_key[ DIK_DOWN ].Pressed() )
			{
				m_position--;

				if( m_position < 0 )
				{
					m_position = 0;
				}

				Refresh();
			}

			// page up
			if( dx_kb.m_key[ DIK_PGUP ].Pressed() )
			{
				m_position += CONSOLE_ROWS;

				if( m_position > CONSOLE_LINES - CONSOLE_ROWS )
				{
					m_position = CONSOLE_LINES - CONSOLE_ROWS;
				}

				Refresh();
			}

			// page down
			if( dx_kb.m_key[ DIK_PGDN ].Pressed() )
			{
				m_position -= CONSOLE_ROWS;

				if( m_position < 0 )
				{
					m_position = 0;
				}

				Refresh();
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Gadget_Handler::Render, after the game viewports
		public void Render()
		{
			if( m_jwin == null )
				return;

			if( m_hidden )
			{
				DX_Keyboard dx_kb = m_jwin.Get_Input().Get_Keyboard();

				if( (dx_kb != null) && (dx_kb.m_key[ DIK_TAB ].Held() != 0) && (m_shadow != null) && (m_font != null) )
				{
					m_shadow.Clear_Frames();
					m_shadow.Add_Frame();
					m_shadow.Set_Frame( 0, 4, new v2d(0.0f,0.0f), new v2d(0.1f,0.025f), 0.0f, RGBA.WHITE, S_Top_Left );
					m_shadow.Add_Frame();
					m_shadow.Set_Frame( 1, 4, new v2d(0.0f,0.0f), new v2d(0.1f,0.025f), 0.0f, RGBA.WHITE, S_Top_Left );
					m_shadow.Render( new v2d(0.0f,0.0f), new v2d(1.0f,1.0f), 0.0f, 0, S_Alpha|S_Filter|S_Top_Left|S_Clamp|S_Clear );

					string buf = m_jwin.Get_FPS().ToString();

					m_font.Clear_Frames();
					m_font.String( new v2d(0.0f,0.0f), new v2d(0.05f,0.04f), 0.03f, RGBA.WHITE, S_Centre|S_Right, "FPS: " );
					m_font.String( new v2d(0.05f,0.0f), new v2d(0.05f,0.04f), 0.03f, RGBA.WHITE, S_Centre|S_Left, buf );
					m_font.Render( new v2d(0.0f,0.0f), new v2d(1.0f,1.0f), 0.0f, 0, S_Alpha|S_Filter|S_Top_Left|S_Clamp|S_Clear );
				}
			}
			else
			{
				Render_Window();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Stand in for Gdt_Window::Render: client, title bar, display lines, command line, FPS
		void Render_Window()
		{
			if( (m_font == null) || (m_tile == null) )
				return;

			int   f;
			float th = 0.04f;										// Title bar height (Add_Title)
			v2d   cp = m_pos + new v2d( 0.0f, th );				// Client area
			float rh = (m_size.y - m_eh) / CONSOLE_ROWS;

			// Client and title (bas relief centre tile, Add_Client / Add_Title colours)
			f = m_tile.Add_Frame();
			m_tile.Set_Frame( f, 4, m_pos, new v2d( m_size.x, th ), 0.0f, new RGBA( 0.0f, 0.4f, 1.0f, 1.0f ), S_Top_Left );
			f = m_tile.Add_Frame();
			m_tile.Set_Frame( f, 4, cp, m_size, 0.0f, new RGBA( 0.0f, 0.0f, 0.0f, 0.75f ), S_Top_Left );
			m_tile.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

			m_font.Clear_Frames();

			m_font.String( m_pos + new v2d( 0.01f, 0.0f ), new v2d( 0.5f, th ), m_ts2, RGBA.WHITE, S_Left|S_Centre, "Console v" + console_version.ToString( "0.0" ) );
			m_font.String( m_pos + new v2d( m_size.x-0.19f, 0.0f ), new v2d( 0.12f, th ), m_ts1, RGBA.WHITE, S_Left|S_Centre|S_Format, "FPS: " + m_jwin.Get_FPS() );

			// Display gadget
			for( int i=0; i<CONSOLE_ROWS; i++ )
			{
				string line = m_display[ i ];

				if( !string.IsNullOrEmpty( line ) )
					m_font.String( cp + new v2d( 0.01f, rh * i ), new v2d( m_size.x - 0.02f, rh ), m_ts1, RGBA.WHITE, S_Left|S_Centre|S_Format, line );
			}

			// Input gadget, with the flashing cursor
			string cli = m_cli.Get();
			v2d    ep  = cp + new v2d( 0.01f, m_size.y - m_eh );

			m_font.String( ep, new v2d( m_size.x - 0.02f, m_eh ), m_ts2, RGBA.WHITE, S_Left|S_Centre, cli );

			if( m_cli.m_cursor_state )
			{
				int   c  = Math.Min( m_cli.Get_Cursor(), cli.Length );
				float cx = m_font.Length( cli.Substring( 0, c ), m_ts2, false );

				m_font.String( ep + new v2d( cx, 0.0f ), new v2d( 0.02f, m_eh ), m_ts2, RGBA.YELLOW, S_Left|S_Centre, "_" );
			}

			m_font.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Refresh()
		{
			int i, m;

			m = CONSOLE_ROWS - 1;

			for( i=0; i<CONSOLE_ROWS; i++ )
			{
				m_display[ i ] = m_lines[ m_position + m - i ];
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Print_Flat( string txt )
		{
			int i, m;

			m = CONSOLE_LINES - 1;

			for( i=m; i>0; i-- )
				m_lines[ i ] = m_lines[ i - 1 ];

			if( (m_line_len > 0) && (txt.Length > m_line_len-1) )
				m_lines[ 0 ] = txt.Substring( 0, (int)m_line_len-1 );
			else
				m_lines[ 0 ] = txt;

			Refresh();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Print( string output )
		{
			Print_Flat( output ?? "" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Alias( string alias )
		{
			if( alias != null )
			{
				if( m_alias != null )
				{
					Con_Alias here, last;

					// Already in list???
					here = m_alias;
					last = null;

					while( here != null )
					{
						if( CRT._strcmpi( here.alias, alias ) == 0 )
						{
							return;
						}

						last = here;
						here = here.next;
					}

					// Add to lasts next pointer
					if( last != null )
					{
						last.next = new Con_Alias();
						last.next.Alloc( alias );
					}
				}
				else
				{
					m_alias = new Con_Alias();
					m_alias.Alloc( alias );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Command( Con_Cmd cmd )
		{
			if( cmd != null )
			{
				if( m_commands != null )
				{
					Con_Cmd here, last;

					// Already in list???
					here = m_commands;
					last = null;

					while( here != null )
					{
						if( CRT._strcmpi( here.cmd, cmd.cmd ) == 0 )
						{
							return;
						}

						last = here;
						here = here.next;
					}

					// Add to lasts next pointer
					if( last != null )
					{
						last.next = cmd;
					}
				}
				else
				{
					m_commands = cmd;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Get_State returns m_hidden in JEng5, so it is true while the console is closed
		public bool Get_State()
		{
			return( m_hidden );
		}

		public void Set_State( bool hidden )
		{
			m_hidden = hidden;
		}
	}
}
