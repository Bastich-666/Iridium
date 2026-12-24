// --------------------------------------------------------------------------------------------------------------
// Port of Hiscore.h / Hiscore.cpp: hiscore IO and control
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
//
// File format is unchanged ("hiscores - score N.dat" / "hiscores - speed N.dat" in the user data folder):
// a CRC32C (key 21313) followed by sizeof(HSdata) * MAX_HISCORES bytes, the whole file encrypted with key 21313.
// Records are packed at 21 bytes (value, info, 13 byte name) but the buffer is sized with sizeof(HSdata), which
// the C++ compiler pads to 24, so 300 unused bytes follow the records.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using static Iridium.MiscMath;

namespace Iridium
{
	// ==============================================================================================================
	public static class HiscoreDefs
	{
		public const int MAX_HISCORE_LEN  = 13;

		public const int MAX_HISCORES     = 100;
		public const int MAX_SCORE_TABLES = 3;
		// MAX_SPEED_TABLES is in AppDefs

		public const int dnum = 4;
		public const int unum = 42;

		// sizeof( HSdata ) in the C++ (DWORD, DWORD, char[13], padded to a multiple of 4)
		public const int SIZEOF_HSDATA    = 24;
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public enum HTable
	{
		HT_Easy,
		HT_Normal,
		HT_Hard,
		HT_Speedrun_1,
		HT_Speedrun_2,
		HT_Speedrun_3,
		HT_Speedrun_4,
		HT_Speedrun_5,
		HT_Speedrun_6,
		HT_Steam_Easy,
		HT_Steam_Normal,
		HT_Steam_Hard,
		HT_Steam_Speedrun_1,
		HT_Steam_Speedrun_2,
		HT_Steam_Speedrun_3,
		HT_Steam_Speedrun_4,
		HT_Steam_Speedrun_5,
		HT_Steam_Speedrun_6
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public class HSdata
	{
		public uint   value;
		public uint   info;	// bottom 8bit are level top 24bits are game id
		public string name;		// at most MAX_HISCORE_LEN-1 characters

		public HSdata()
		{
			value = 0;
			info  = 0;
			name  = "";
		}

		public void Copy( HSdata src )
		{
			value = src.value;
			info  = src.info;
			name  = src.name;
		}
	}

	// ==============================================================================================================
	public class Hiscore
	{
		public static readonly string[] dname = { "James",
		                                          "Kevin",
		                                          "Scott",
		                                          "Daniel" };

		public static readonly string[] uname = { "Unknown",
		                                          "Anonymous",
		                                          "Silence",
		                                          "No Name",
		                                          "Error 404",
		                                          "Error 205",
		                                          "NULL Pointer",
		                                          "Godzilla",
		                                          "Kong",
		                                          "Static",
		                                          "Who?",
		                                          "Percy",
		                                          "Archibald",
		                                          "Terence",
		                                          "Floella",
		                                          "Sandra",
		                                          "Cyril",
		                                          "Margaret",
		                                          "Priscilla",
		                                          "Gimbal lock",
		                                          "Fizban",
		                                          "Raistlin",
		                                          "Asimov",
		                                          "Heinlein",
		                                          "Iain M Banks",
		                                          "Spanner",
		                                          "Turnip",
		                                          "Try Harder",
		                                          "hahahaha",
		                                          "Carrot",
		                                          "Carrot",
		                                          "Ddoofus",
		                                          "Egbert",
		                                          "Pants",
		                                          "Kumquat",
		                                          "Gerbil",
		                                          "Buttercup",
		                                          "Burrito",
		                                          "m4rt3z",
		                                          "TranceAddict",
		                                          "Steven Bell",
		                                          "LoopKitchen" };

		HSdata[][] m_score = new HSdata[ HiscoreDefs.MAX_SCORE_TABLES ][];
		HSdata[][] m_speed = new HSdata[ AppDefs.MAX_SPEED_TABLES   ][];

		float m_pos;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Hiscore()
		{
			int i;

			m_pos = 0.0f;

			for( i=0; i<HiscoreDefs.MAX_SCORE_TABLES; i++ )
				m_score[ i ] = New_Table();

			for( i=0; i<AppDefs.MAX_SPEED_TABLES; i++ )
				m_speed[ i ] = New_Table();

			for( i=0; i<HiscoreDefs.MAX_SCORE_TABLES; i++ )
				Defaults( m_score[ i ] );

			for( i=0; i<AppDefs.MAX_SPEED_TABLES; i++ )
				Defaults( m_speed[ i ] );

			Load();
		}

		static HSdata[] New_Table()
		{
			HSdata[] t = new HSdata[ HiscoreDefs.MAX_HISCORES ];

			for( int i=0; i<HiscoreDefs.MAX_HISCORES; i++ )
				t[ i ] = new HSdata();

			return( t );
		}

		// ~Hiscore() calls Save(). App calls Save() from its shutdown (OnApplicationQuit) instead.

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Defaults( HSdata[] table )
		{
			int i;

			for( i=0; i<HiscoreDefs.MAX_HISCORES; i++ )
			{
				table[ i ].value = 0;
				table[ i ].info  = 0;
				table[ i ].name  = dname[ i%HiscoreDefs.dnum ];
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Import( string filename, HSdata[] table )
		{
			string fname;

			Game_Files.Data_Path( out fname, filename, true );

			Import_File( fname, table );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The same from a full path (only reads)
		void Import_File( string fname, HSdata[] table )
		{
			CFile  f = new CFile();
			uint   s, sz, fsz, crc;
			int    p;
			byte[] d;

			if( f.Load( fname ) )
			{
				sz  = HiscoreDefs.SIZEOF_HSDATA * HiscoreDefs.MAX_HISCORES;
				fsz = f.Get_Size();
				d   = f.Get_Pointer();

				Misc.Decrypt( d, 0, fsz, 21313 );

				p   = 0;
				crc = 0;

				if( fsz > sz )
				{
					p   = 4;
					crc = Misc.CRC32C( 21313, d, p, sz );

					if( crc != BitConverter.ToUInt32( d, 0 ) )
					{
						Defaults( table );
						return;
					}
				}

				// ORIGINAL BUG: a file shorter than the records is read past its end. The port stops at the end.
				for( s=0; s<HiscoreDefs.MAX_HISCORES; s++ )
				{
					if( p + 8 + HiscoreDefs.MAX_HISCORE_LEN > d.Length )
						break;

					// Score
					table[s].value = BitConverter.ToUInt32( d, p );

					p += 4;

					// Info
					// bottom 8bit are level top 24bits are game id
					table[s].info = BitConverter.ToUInt32( d, p );

					p += 4;

					// Name
					table[s].name = Name_Filter( Read_Name( d, p ) );

					p += HiscoreDefs.MAX_HISCORE_LEN;
				}
			}
		}

		// C string from a 13 byte name field (strcpy_s into 13 bytes, so at most 12 characters)
		static string Read_Name( byte[] d, int p )
		{
			int l = 0;

			while( (l < HiscoreDefs.MAX_HISCORE_LEN - 1) && (d[ p + l ] != 0) )
				l++;

			return( CFile.s_enc.GetString( d, p, l ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load()
		{
			int i;

			for( i=0; i<HiscoreDefs.MAX_SCORE_TABLES; i++ )
				Import( "hiscores - score " + (i+1) + ".dat", m_score[i] );

			for( i=0; i<AppDefs.MAX_SPEED_TABLES; i++ )
				Import( "hiscores - speed " + (i+1) + ".dat", m_speed[i] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 7: the original game's tables in folder, merged into these (the best of both). Returns how
		// many files were read. Only reads; the caller saves.
		public int Merge( string folder )
		{
			int i, n = 0;

			for( i=0; i<HiscoreDefs.MAX_SCORE_TABLES; i++ )
				n += Merge_File( folder + "hiscores - score " + (i+1) + ".dat", m_score[ i ], false );

			for( i=0; i<AppDefs.MAX_SPEED_TABLES; i++ )
				n += Merge_File( folder + "hiscores - speed " + (i+1) + ".dat", m_speed[ i ], true );

			return( n );
		}

		// times: the speed run tables, where less is better and 0 is an empty place
		int Merge_File( string fname, HSdata[] table, bool times )
		{
			if( !CFile.Exists( fname ) )
				return( 0 );

			HSdata[] other = New_Table();

			Defaults( other );
			Import_File( fname, other );

			// Every entry of this table, and those of the other that it does not already hold (entry for entry, so
			// the default names are not doubled)
			List<HSdata> all  = new List<HSdata>( table );
			bool[]       used = new bool[ table.Length ];

			foreach( HSdata o in other )
			{
				int found = -1;

				for( int i=0; (i<table.Length) && (found < 0); i++ )
				{
					if( !used[ i ] && (table[ i ].value == o.value) && (table[ i ].info == o.info) && (table[ i ].name == o.name) )
						found = i;
				}

				if( found >= 0 )
					used[ found ] = true;
				else
					all.Add( o );
			}

			// Best first; equal ones keep their order, this table's before the other's
			uint Rank( HSdata d ) => times ? ((d.value == 0) ? uint.MaxValue : d.value) : uint.MaxValue - d.value;

			HSdata[] best = all.OrderBy( Rank ).Take( table.Length ).ToArray();
			HSdata[] copy = New_Table();

			for( int i=0; i<table.Length; i++ )
				copy[ i ].Copy( best[ i ] );

			for( int i=0; i<table.Length; i++ )
				table[ i ].Copy( copy[ i ] );

			return( 1 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Export( string filename, HSdata[] table )
		{
			int    sz = HiscoreDefs.SIZEOF_HSDATA * HiscoreDefs.MAX_HISCORES;
			byte[] d  = new byte[ sz + 4 ];
			int    s, p, src;
			uint   crc;

			// NOTE: the C++ clears only sz bytes, so the last 4 bytes of the buffer (inside the CRC) are
			// uninitialised memory. They are zero here.
			src =
			p   = 4;

			for( s=0; s<HiscoreDefs.MAX_HISCORES; s++ )
			{
				// Score
				BitConverter.GetBytes( table[s].value ).CopyTo( d, p );

				p += 4;

				// Info
				// bottom 8bit are level top 24bits are game id
				BitConverter.GetBytes( table[s].info ).CopyTo( d, p );

				p += 4;

				// Name (strcpy: the name and its terminator, the rest stays zero)
				byte[] n = CFile.s_enc.GetBytes( table[s].name );
				Array.Copy( n, 0, d, p, Math.Min( n.Length, HiscoreDefs.MAX_HISCORE_LEN - 1 ) );

				p += HiscoreDefs.MAX_HISCORE_LEN;
			}

			crc = Misc.CRC32C( 21313, d, src, (uint)sz );
			BitConverter.GetBytes( crc ).CopyTo( d, 0 );

			Misc.Encrypt( d, 0, (uint)(sz+4), 21313 );

			string fname;

			Game_Files.Data_Path( out fname, filename, false );

			try
			{
				File.WriteAllBytes( fname, d );
			}
			catch( Exception )
			{
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Save()
		{
			int i;

			for( i=0; i<HiscoreDefs.MAX_SCORE_TABLES; i++ )
				Export( "hiscores - score " + (i+1) + ".dat", m_score[i] );

			for( i=0; i<AppDefs.MAX_SPEED_TABLES; i++ )
				Export( "hiscores - speed " + (i+1) + ".dat", m_speed[i] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public int Hiscore_Index( int difficulty, uint value )
		{
			int      i, f;
			HSdata[] data;

			if( difficulty >= HiscoreDefs.MAX_SCORE_TABLES )
				App.Error( true, "Inavlid hiscore table index!" );

			data = m_score[ difficulty ];

			// Find
			i = 0;

			while( data[i].value >= value )
			{
				i++;

				if( i >= HiscoreDefs.MAX_HISCORES )
					return( -1 );
			}

			f = i;

			// Move down
			for( i=HiscoreDefs.MAX_HISCORES-1; i>f; i-- )
				data[i].Copy( data[i-1] );

			// Insert
			data[f].value = value;
			data[f].info  = 0;
			data[f].name  = "            ";

			return( f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Hiscore( int difficulty, int index, int level, int game_id, string name )
		{
			HSdata data;

			if( index < HiscoreDefs.MAX_HISCORES )
			{
				if( difficulty >= HiscoreDefs.MAX_SCORE_TABLES )
					App.Error( true, "Inavlid hiscore table index!" );

				data = m_score[ difficulty ][ index ];

				name = Name_Filter( name );

				data.name = name;

				data.info = (uint)((level & 0xff) | ((game_id & 0xffffff) << 8));
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public int Find_Hiscore( int difficulty, int game_id )
		{
			HSdata[] data;
			int      i;
			uint     m;

			// Which table
			if( difficulty >= HiscoreDefs.MAX_SCORE_TABLES )
				App.Error( true, "Inavlid hiscore table index!" );

			data = m_score[ difficulty ];

			// Where on table
			for( i=0; i<HiscoreDefs.MAX_HISCORES; i++ )
				if( data[i].value > 0 )
				{
					m = ((data[i].info) >> 8) & 0xffffff;

					if( m == (uint)game_id )
						return( i );
				}

			return( -1 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public HSdata Get_Hiscore( int difficulty, int index )
		{
			HSdata[] data;

			if( difficulty >= HiscoreDefs.MAX_SCORE_TABLES )
				App.Error( true, "Inavlid hiscore table index!" );

			data = m_score[ difficulty ];

			if( (index >= 0) && (index < HiscoreDefs.MAX_HISCORES) )
				return( data[index] );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delete_Hiscore( int difficulty, int index )
		{
			int      i;
			HSdata[] data;

			if( difficulty >= HiscoreDefs.MAX_SCORE_TABLES )
				App.Error( true, "Inavlid hiscore table index!" );

			data = m_score[ difficulty ];

			// NOTE: the last entry is left as a copy of the one above it (as the original)
			if( index >= 0 )
				for( i=index; i<HiscoreDefs.MAX_HISCORES-1; i++ )
					data[i].Copy( data[i+1] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_ID( int difficulty, int level, int game_id, uint value, string name )
		{
			HSdata[] data;
			int      i;
			uint     m;

			// Which table
			if( difficulty >= HiscoreDefs.MAX_SCORE_TABLES )
				App.Error( true, "Inavlid hiscore table index!" );

			data = m_score[ difficulty ];

			// Where on table
			for( i=0; i<HiscoreDefs.MAX_HISCORES; i++ )
				if( data[i].value > 0 )
				{
					m = (data[i].info) >> 8 & 0xffffff;

					if( m == (uint)game_id )
						break;
				}

			// Does not exist???
			if( i == HiscoreDefs.MAX_HISCORES )
				return;

			// Remove old entry
			// ORIGINAL BUG: reads data[MAX_HISCORES] (one past the table) when the entry is the last one.
			// Not called anywhere in the game. The port stops at the end of the table.
			while( i<HiscoreDefs.MAX_HISCORES )
			{
				if( i+1 >= HiscoreDefs.MAX_HISCORES )
					break;

				data[i].Copy( data[i+1] );
				i++;

				if( data[i].value == 0 )
					break;
			}

			// Find new position
			i = Hiscore_Index( difficulty, value );

			// Error???
			if( i < 0 )
				return;

			// Setup
			Set_Hiscore( difficulty, i, level, game_id, name );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public int Record_Time( uint ms, int level )
		{
			if( level < AppDefs.MAX_SPEED_TABLES )
			{
				HSdata[] table = m_speed[ level ];
				int      i     = 0;

				while( (table[i].value > 0) && (table[i].value < ms) )
				{
					i++;

					if( i >= HiscoreDefs.MAX_HISCORES )
						return( -1 );
				}

				return( i );
			}

			return( -1 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public int Insert_Time( uint ms, int level, int game_id, string name = "            " )
		{
			if( level < AppDefs.MAX_SPEED_TABLES )
			{
				HSdata[] table = m_speed[ level ];
				int      i, f;

				// Find
				i = 0;

				while( (table[i].value > 0) && (table[i].value < ms) )
				{
					i++;

					if( i >= HiscoreDefs.MAX_HISCORES )
						return( -1 );
				}

				f = i;

				// Move down
				for( i=HiscoreDefs.MAX_HISCORES-1; i>f; i-- )
					table[i].Copy( table[i-1] );

				// Insert
				table[f].value = ms;
				table[f].info  = (uint)((level & 0xff) | ((game_id & 0xffffff) << 8));

				name = Name_Filter( name );

				table[f].name = name;

				return( f );
			}

			return( -1 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public HSdata Get_Data( HTable table, uint entry )
		{
			if( entry >= HiscoreDefs.MAX_HISCORES )
				return( null );

			HSdata[] data;

			switch( table )
			{
				case HTable.HT_Easy:          data=m_score[0];    break;
				case HTable.HT_Normal:        data=m_score[1];    break;
				case HTable.HT_Hard:          data=m_score[2];    break;
				case HTable.HT_Speedrun_1:    data=m_speed[0];    break;
				case HTable.HT_Speedrun_2:    data=m_speed[1];    break;
				case HTable.HT_Speedrun_3:    data=m_speed[2];    break;
				case HTable.HT_Speedrun_4:    data=m_speed[3];    break;
				case HTable.HT_Speedrun_5:    data=m_speed[4];    break;
				case HTable.HT_Speedrun_6:    data=m_speed[5];    break;
				// HT_Steam_*: Steam leaderboards are out of scope
				default:
					return( null );
			}

			return( data[ entry ] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public string Random_Name()
		{
			uint i = (uint)(rand() % HiscoreDefs.unum);

			return( uname[ i ] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Safe_Name( string source )
		{
			uint remove = 0;

			if( Misc.String_In_String( source, "fuck",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "f*ck",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "fu*k",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "fuc",     false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "fuk",     false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "bastard", false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "cunt",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "arse",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "wanker",  false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "bitch",   false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "akira",   false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "b1tch",   false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "shit",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "5hit",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "sh1t",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "5h1t",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "arse",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "ar5e",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "ass",     false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "a55",     false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "hate",    false ) >= 0 )    remove++;
			if( Misc.String_In_String( source, "h8",      false ) >= 0 )    remove++;

			if( remove > 0 )
				return( false );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public string Name_Filter( string source )
		{
			if( !Safe_Name( source ) )
				return( Random_Name() );

			return( source );
		}
	}
}
