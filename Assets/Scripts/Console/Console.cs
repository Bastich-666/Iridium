// --------------------------------------------------------------------------------------------------------------
// Iridium's side of the developer console (Assets/DevConsole): the game's commands in the form App.Console.cs
// writes them, their "|cRRRGGGBBB" colour and "|t" tab codes, and the commands that came with JEng.
// Commands from JEng5 Console.cpp (c) J.S.Roberts 2002 - 2019.
// --------------------------------------------------------------------------------------------------------------

using DevTools;
using System.Text;
using System;
using static Iridium.DIK;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public abstract class Con_Cmd
	{
		public string cmd;
		public bool   m_hide;

		public abstract void Process( string buffer, Console parent );

		public virtual void Add( Console console )
		{
			console.Add_Command( this );
		}
	}

	// ==============================================================================================================
	// The original sets the Windows master volume through the Core Audio endpoint API. Unity can only set its own
	// output level, so this sets the mixer's Master group instead.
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

			App.app.m_audio.Set_Gain( Audio_Group.Master, UnityEngine.Mathf.Clamp01( (float)vol ) );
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
			uint          i, n;
			Input_Devices inp;
			Pad           p;
			string        tmp;

			inp = parent.m_window.Get_Input();

			n = inp.Get_Num_Controllers();

			// Overview
			if( CFile.Get_String( buffer, (uint)buffer.Length, 1, out tmp, 256, CF_Mode.CFM_Standard ) == 0 )
			{
				if( n == 0 )
					parent.Print( "No controllers detected" );

				for( i=0; i<n; i++ )
				{
					p = inp.Get_Controller( (int)i );

					parent.Print( "|tC " + i + "|t " + Buttons( p, 10 ) + Axes( p ) + "|t " + p.Name() );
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
					p = inp.Get_Controller( CRT.atoi( tmp ) );

					if( p == null )
					{
						if( n == 0 )
							parent.Print( "No controllers detected" );

						return;
					}

					parent.Print( "|t Device |t" + p.Name() );
					parent.Print( "|t Buttons |t" + Buttons( p, 16 ) );
					parent.Print( "|t Axis " + Axes( p ) );
				}
			}
		}

		static string Buttons( Pad p, int count )
		{
			string s = "";

			for( int j=0; j<count; j++ )
				s += Game_Input.Read_Button( p.Get_Device(), j ) ? 'X' : 'O';

			return( s );
		}

		static string Axes( Pad p )
		{
			string s = "";

			for( int j=0; j<8; j++ )
				s += ((j > 0) ? "," : "") + "|t" + Game_Input.Read_Axis( p.Get_Device(), j ).ToString( "0.0" );

			return( s );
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
				parent.m_window.Set_Refresh_Hz( (float)fps );
			}

			parent.m_window.Set_Slowdown( lock_ );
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
			Game_Window.Close();
		}
	}

	// ==============================================================================================================
	public class Console
	{
		public Game_Window m_window;
		public Con_Cmd     m_unknown;		// gets the lines that are no command

		readonly DevConsole m_dev = new DevConsole();

		public void Init( Game_Window window )
		{
			m_window = window;

			// Activation key, overridden from the config file
			Param p = Game_Files.config.Find( "console" );

			if( p != null )
			{
				uint dik = DIK.From_Name( p.m_data );

				if( (dik > 0) && (dik < 256) )
					m_dev.ToggleKey = DIK.s_to_key[ dik ];
			}

		#if DEVELOPMENT_BUILD || UNITY_EDITOR
			string build = "Debug mode";
		#else
			string build = "Release mode";
		#endif

			m_dev.Title            = "Console v2.0";
			m_dev.Application_Name = "Iridium " + App.version;

			m_dev.Banner.Clear();
			m_dev.Banner.Add( "JEng5 XTK (c) J.S.Roberts BSc HONS" );
			m_dev.Banner.Add( UnityEngine.SystemInfo.graphicsDeviceType + ", " + build + ", " + ((IntPtr.Size == 8) ? "64 bit" : "32 bit") );
			m_dev.Banner.Add( "Application: " + App.version );

			m_dev.Unknown = (c, line) => m_unknown?.Process( line, this );

			Add_Command( new Con_Master_Volume() );
			Add_Command( new Con_Controllers() );
			Add_Command( new Con_Slowdown() );
			Add_Command( new Con_Exec() );
			Add_Command( new Con_Exit() );

			m_dev.AddMenuItem( "Commands", "Pads", "pads" );
			m_dev.Run( "help" );
		}

		public void Add_Command( Con_Cmd command )
		{
			m_dev.Register( command.cmd, (c, line) => command.Process( line, this ), command.m_hide );
		}

		public void   Print( string output )  { m_dev.Print( To_Rich( output ?? "" ) ); }
		public void   Run( string line )      { m_dev.Run( line ); }
		public string Line( int i )           { return( (i < m_dev.Lines.Count) ? m_dev.Lines[ i ] : "" ); }
		public string Complete( string text ) { return( m_dev.Complete( text ) ); }
		public void   Update()                { m_dev.Tick(); }
		public void   Close()                 { m_dev.Dispose(); }

		// As in JEng5, the state is "hidden": true while the console is closed
		public bool Get_State()                { return( !m_dev.IsOpen ); }
		public void Set_State( bool hidden )   { m_dev.IsOpen = !hidden; }

		// The JEng codes as rich text and tabs
		static string To_Rich( string s )
		{
			StringBuilder rich = new StringBuilder();

			for( int i=0; i<s.Length; i++ )
			{
				char c    = s[ i ];
				char code = ((c == '|') && (i + 1 < s.Length)) ? char.ToLowerInvariant( s[ i+1 ] ) : ' ';

				if( (code == 'c') && (i + 10 < s.Length) && int.TryParse( s.Substring( i+2, 3 ), out int r ) &&
				    int.TryParse( s.Substring( i+5, 3 ), out int g ) && int.TryParse( s.Substring( i+8, 3 ), out int b ) )
				{
					rich.Append( "<color=#" + r.ToString( "X2" ) + g.ToString( "X2" ) + b.ToString( "X2" ) + ">" );
					i += 10;
				}
				else if( code == 't' )
				{
					rich.Append( '\t' );
					i++;
				}
				else if( c == '<' )
					rich.Append( "<noparse><</noparse>" );
				else
					rich.Append( c );
			}

			return( rich.ToString() );
		}
	}
}
