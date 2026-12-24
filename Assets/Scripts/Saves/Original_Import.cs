// --------------------------------------------------------------------------------------------------------------
// Refactor Phase 7: the save slots and hiscores of the original game ("Saved Games/Nebula-Design/Iridium"),
// brought into this game's folder the first time it finds them. The file format is the same in both.
//
// The original's files are only ever read. Hiscores keep the best of both; this game's save slots stay where they
// are and the original's fill the free ones. A marker file stops it happening again, so entries the game has since
// replaced do not come back.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Iridium
{
	public static class Original_Import
	{
		const string MARKER = "original import.txt";

	#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
		[DllImport( "shell32.dll" )]
		static extern int SHGetKnownFolderPath( ref Guid id, uint flags, IntPtr token, out IntPtr path );
	#endif

		// Where the original keeps them, with a trailing slash; null where there was no original
		public static string Folder()
		{
		#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
			Guid   saved_games = new Guid( "4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4" );
			IntPtr p;

			if( SHGetKnownFolderPath( ref saved_games, 0, IntPtr.Zero, out p ) != 0 )
				return( null );

			string root = Marshal.PtrToStringUni( p );

			Marshal.FreeCoTaskMem( p );

			return( root.Replace( '\\', '/' ) + "/Nebula-Design/Iridium/" );
		#else
			return( null );
		#endif
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Run( App app )
		{
			Run( app, Folder() );
		}

		public static void Run( App app, string folder )
		{
			string marker;

			Game_Files.Data_Path( out marker, MARKER, false );

			if( (folder == null) || !Directory.Exists( folder ) || File.Exists( marker ) )
				return;

			try
			{
				int tables = app.m_hiscore.Merge( folder );
				int slots  = app.m_states.Merge( folder );

				// Nothing there yet: look again next time
				if( (tables == 0) && (slots == 0) )
					return;

				// The original's count of games, so new games do not take the ids its entries and saves carry
				app.m_game_count = Math.Max( app.m_game_count, Games_Played( folder + "config.txt" ) );

				app.m_hiscore.Save();
				app.m_states.Save( AppDefs.MAX_Save_States );

				File.WriteAllText( marker, "Imported " + tables + " hiscore tables and " + slots + " saves from " + folder + "\n" );
			}
			catch( Exception e )
			{
				Debug.LogWarning( "Original game import failed: " + e );
			}
		}

		static uint Games_Played( string fname )
		{
			if( !File.Exists( fname ) )
				return( 0 );

			foreach( string line in File.ReadAllLines( fname ) )
			{
				string[] w = line.Split( new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries );

				if( (w.Length > 1) && w[ 0 ].Equals( "games_played", StringComparison.OrdinalIgnoreCase ) && uint.TryParse( w[ 1 ], out uint n ) )
					return( n & 0xffffff );
			}

			return( 0 );
		}
	}
}
