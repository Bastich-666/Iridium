// --------------------------------------------------------------------------------------------------------------
// App.cpp: system logging (Log, Con, Error)
//
// sys_log ("log.txt", LOG_VIS_STUDIO_OUT | LOG_FILE_OUT) goes to the Unity log.
// Error() showed a MessageBox and asserted when fatal; here it logs an error.
// --------------------------------------------------------------------------------------------------------------

using System.Text;
using UnityEngine;

namespace Iridium
{
	public partial class App
	{
		static readonly StringBuilder s_log_line = new StringBuilder();

		// Log output arrives in pieces ("Creating... ", "Ok\n"), so lines are joined before printing
		public static void Log( string output )
		{
			foreach( char c in output )
			{
				if( c == '\n' )
				{
					Debug.Log( s_log_line.ToString() );
					s_log_line.Clear();
				}
				else if( c != '\r' )
				{
					s_log_line.Append( c );
				}
			}
		}

		public static void Con( string output )
		{
			Console c = app.m_window.Get_Console();

			c.Print( output );
		}

		public static void Error( bool faital, string output )
		{
			if( faital )
				Debug.LogError( "Error!!! (fatal) " + output );
			else
				Debug.LogError( "Error!!! " + output );
		}
	}
}
