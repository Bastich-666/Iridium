// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Misc/File.h/.cpp (CFile): what the game reads its text and binary files with. The parts only the
// importers use are in Import/File_Import.cs (refactor Phase 8).
//
// Byte level port of the tokeniser. Data is kept as bytes and strings are built with a 1:1 byte to
// char mapping (Latin-1) so every offset and length matches the original.
//
// Loading: the original first looks in the 7z resource (jeng->Get_File) then on disk. Here the
// resource is the imported project data (Game_Files.Get_File: the text files linked in GameData) and disk
// is the user data folder or an absolute path.
//
// The C++ reads data[length] (one past the end) in several places. For string sources that is the
// terminating 0, so the accessor here returns 0 for any out of range read.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Iridium
{
	public enum CF_Mode
	{
		CFM_Standard,
		CFM_CSV,
		CFM_XML
	}

	public partial class CFile
	{
		string  m_name;
		uint    m_offset;
		uint    m_size;
		byte[]  m_data;

		public CF_Mode m_mode;

		// Latin-1, bytes map 1:1 to chars
		public static readonly Latin1 s_enc = new Latin1();

		// ----------------------------------------------------------------------------------------------------------
		public CFile()
		{
			m_size   = 0;
			m_offset = 0;
			m_data   = null;
			m_mode   = CF_Mode.CFM_Standard;

			Reset();

			m_name = "";
		}

		// Byte accessor (0 when out of range, see header)
		static byte At( byte[] data, uint start, uint index )
		{
			ulong i = (ulong)start + index;

			if( (data == null) || (i >= (ulong)data.Length) )
				return( 0 );

			return( data[ i ] );
		}

		static string Copy( byte[] data, uint start, uint len )
		{
			if( len == 0 )
				return( "" );

			if( (ulong)start + len > (ulong)data.Length )
				len = (uint)Math.Max( 0, data.Length - (int)start );

			return( s_enc.GetString( data, (int)start, (int)len ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Static Functions
		// ----------------------------------------------------------------------------------------------------------
		public static uint Size( string filename )
		{
			// Resource file
			uint len = Game_Files.Get_File_Size( filename );

			if( len > 0 )
				return( len );

			// Disk based file
			string path = Game_Files.Disk_Path( filename );

			if( !File.Exists( path ) )
				return( 0 );

			return( (uint)new FileInfo( path ).Length );
		}

		public static bool Exists( string filename )
		{
			if( Game_Files.Get_File_Size( filename ) > 0 )
				return( true );

			return( File.Exists( Game_Files.Disk_Path( filename ) ) );
		}

		public static bool End_Char( byte l, CF_Mode mode )
		{
			if( End_LineChar( l ) )
				return( true );

			switch( mode )
			{
				case CF_Mode.CFM_Standard:
					if( (l==0x20) || (l==0x9) )
						return( true );
					break;

				case CF_Mode.CFM_CSV:
					if( l==0x2c )
						return( true );
					break;

				case CF_Mode.CFM_XML:
					if( l=='>' )
						return( true );
					break;
			}

			return( false );
		}

		public static bool End_LineChar( byte l )
		{
			if( (l == 0xD) || (l == 0xA) || (l==0) )
				return( true );

			return( false );
		}

		// ----------------------------------------------------------------------------------------------------------
		// data[ base + n ] is the C++ data[ n ]
		public static uint Get_Str( byte[] data, uint bas, uint length, int index, out string buf, uint size, bool use_quotes = true )
		{
			uint offset, start, len;
			byte l;
			bool quotes, end;

			buf    = "";
			offset = 0;
			start  = 0;
			len    = 0;

			while( index >= 0 )
			{
				quotes = false;
				end    = false;

				// Skip any end chars
				l = At( data, bas, offset );

				while( (offset < length) && End_Char( l, CF_Mode.CFM_Standard ) )
				{
					offset += 1;
					l = At( data, bas, offset );
				}

				start = offset;

				while( offset <= length )
				{
					if( offset == length )
					{
						end    = true;
						quotes = false;
					}
					else
					{
						l = At( data, bas, offset );

						if( use_quotes )
						{
							if( quotes )
							{
								end = (l == 0x22) ? true : false;
							}
							else
							{
								quotes = (l == 0x22) ? true : false;
								end    = End_Char( l, CF_Mode.CFM_Standard );
							}
						}
						else
						{
							// 2017 skip sections in quotes
							if( l == 0x22 )
							{
								offset++;
								while( (At( data, bas, offset ) != 0x22) && (offset < length) )
								{
									offset++;
								}
							}

							end = End_Char( l, CF_Mode.CFM_Standard );
						}
					}

					// end of string if end char or 2nd quote match
					if( end )
					{
						// Copy String
						start = quotes ? start+1 : start;
						len   = offset - start;

						if( len > 0 )
						{
							// Crop to buffer size if too big
							if( len > size-1 )
								len = size-1;

							buf = Copy( data, bas + start, len );
						}
						else
						{
							buf = "";
						}

						// Skip any other end chars
						do
						{
							offset += 1;
							l = At( data, bas, offset );
						}
						while( (offset < length) && End_Char( l, CF_Mode.CFM_Standard ) );

						// Set new offset and copy string to provided buffer
						if( index == 0 )
							return( offset );
						else
							buf = "";

						index--;
						break;
					}

					offset += 1;
				}

				if( offset >= length )
					break;
			}

			return( 0 );
		}

		// ----------------------------------------------------------------------------------------------------------
		public static uint Get_String( byte[] data, uint bas, uint length, int index, out string buf, uint size, CF_Mode mode = CF_Mode.CFM_Standard )
		{
			buf = "";

			if( data == null )
				return( 0 );

			if( length == 0 )
				return( 0 );

			uint rs = 0;

			switch( mode )
			{
				case CF_Mode.CFM_Standard:
					rs = Get_Str( data, bas, length, index, out buf, size );
					break;

		#if UNITY_EDITOR
				// Only the importers read the tables and maps
				case CF_Mode.CFM_CSV:
					rs = Get_CSV( data, bas, length, index, out buf, size );
					break;

				case CF_Mode.CFM_XML:
					rs = Get_XML( data, bas, length, index, out buf, size );
					break;
		#endif
			}

			return( rs );
		}

		// Convenience overload for C string sources (string + strlen)
		public static uint Get_Str( string source, uint length, int index, out string buf, uint size, bool use_quotes = true )
		{
			buf = "";

			if( source == null )
				return( 0 );

			return( Get_Str( s_enc.GetBytes( source ), 0, length, index, out buf, size, use_quotes ) );
		}

		// Convenience overload for C string sources (string + strlen)
		public static uint Get_String( string source, uint length, int index, out string buf, uint size, CF_Mode mode = CF_Mode.CFM_Standard )
		{
			buf = "";

			if( source == null )
				return( 0 );

			return( Get_String( s_enc.GetBytes( source ), 0, length, index, out buf, size, mode ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Allocation functions
		// ----------------------------------------------------------------------------------------------------------
		public bool Alloc( uint bytes )
		{
			Free();

			m_size = bytes;
			m_data = new byte[ m_size ];

			return( true );
		}

		public void Free()
		{
			if( m_data != null )
			{
				m_size   = 0;
				m_offset = 0;
				m_data   = null;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// Load a complete file, space will be allocated
		public bool Load( string filename, CF_Mode mode = CF_Mode.CFM_Standard )
		{
			if( filename == null )
				return( false );

			m_mode = mode;

			// Resource file
			uint len;

			len = Game_Files.Get_File_Size( filename );

			if( len > 0 )
			{
				m_name = filename;

				byte[] d = Game_Files.Get_File( filename );

				m_data   = d;
				m_size   = (d != null) ? (uint)d.Length : 0;
				m_offset = 0;

				if( m_size != len )
					return( false );

				return( true );
			}

			// Disk based file
			len = Size( filename );

			if( len == 0 )
				return( false );

			Alloc( len );

			try
			{
				byte[] d = File.ReadAllBytes( Game_Files.Disk_Path( filename ) );
				Array.Copy( d, m_data, Math.Min( d.Length, (int)m_size ) );
			}
			catch( Exception )
			{
				return( false );
			}

			m_name = filename;

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Buffer read functions
		// ----------------------------------------------------------------------------------------------------------
		public bool Reset()
		{
			m_offset = 0;

			if( m_data == null )
				return( false );

			return( true );
		}

		public uint Get_String( out string buf, uint space )
		{
			buf = "";

			if( m_data == null )
				return( 0 );

			if( m_offset >= m_size )
				return( 0 );

			uint p = Get_String( m_data, m_offset, m_size-m_offset, 0, out buf, space, m_mode );

			if( p == 0 )
				return( 0 );

			m_offset += p;

			return( p );
		}

		public uint Get_Line( out string buf, uint space )
		{
			buf = "";

			if( m_data == null )
				return( 0 );

			uint start = m_offset;
			uint len;
			byte l;

			while( m_offset <= m_size )
			{
				if( m_offset == m_size )
					l = 0;
				else
					l = m_data[ m_offset ];

				if( End_LineChar( l ) )
				{
					len = m_offset - start;

					// Crop to buffer size if too big
					// ORIGINAL BUG: crops to space, not space-1
					if( len > space-1 )
						len = space;

					buf = Copy( m_data, start, len );

					do
					{
						if( ++m_offset >= m_size )
							break;

						l = m_data[ m_offset ];
					}
					while( End_LineChar( l ) );

					return( len );
				}

				m_offset++;
			}

			return( 0 );
		}

		public byte[] Get_Pointer()     { return( m_data ); }
		public uint   Get_Size()        { return( m_size ); }
		public uint   Get_Position()    { return( m_offset ); }
		public void   Set_Position( uint pos ) { m_offset = pos; }
	}

	// ==============================================================================================================
	// MSVC C runtime string conversion helpers (atoi / atof / strtoul semantics)
	// ==============================================================================================================
	public static class CRT
	{
		static bool IsSpace( char c )
		{
			return( (c == ' ') || ((c >= '\t') && (c <= '\r')) );
		}

		// atoi: skip white space, optional sign, decimal digits, stop at first non digit, 0 if none
		public static int _strcmpi( string a, string b )
		{
			return( string.Compare( a ?? "", b ?? "", System.StringComparison.OrdinalIgnoreCase ) );
		}

		public static int atoi( string s )
		{
			if( s == null )
				return( 0 );

			int  i = 0, n = s.Length;
			long v = 0;
			bool neg = false;

			while( (i < n) && IsSpace( s[i] ) ) i++;

			if( (i < n) && ((s[i] == '+') || (s[i] == '-')) )
			{
				neg = (s[i] == '-');
				i++;
			}

			while( (i < n) && (s[i] >= '0') && (s[i] <= '9') )
			{
				v = (v * 10) + (s[i] - '0');

				if( v > 0xffffffffL )
					v = 0xffffffffL;

				i++;
			}

			if( neg )
				v = -v;

			// MSVC atoi saturates to INT_MIN / INT_MAX
			if( v > int.MaxValue )  return( int.MaxValue );
			if( v < int.MinValue )  return( int.MinValue );

			return( (int)v );
		}

		// atof: skip white space, parse the longest valid floating point prefix, 0 if none
		public static double atof( string s )
		{
			if( s == null )
				return( 0.0 );

			int i = 0, n = s.Length;

			while( (i < n) && IsSpace( s[i] ) ) i++;

			int start = i;

			if( (i < n) && ((s[i] == '+') || (s[i] == '-')) ) i++;

			int digits = 0;

			while( (i < n) && char.IsDigit( s[i] ) ) { i++; digits++; }

			if( (i < n) && (s[i] == '.') )
			{
				i++;
				while( (i < n) && char.IsDigit( s[i] ) ) { i++; digits++; }
			}

			if( digits == 0 )
				return( 0.0 );

			// Exponent
			if( (i < n) && ((s[i] == 'e') || (s[i] == 'E')) )
			{
				int j = i + 1;

				if( (j < n) && ((s[j] == '+') || (s[j] == '-')) ) j++;

				if( (j < n) && char.IsDigit( s[j] ) )
				{
					while( (j < n) && char.IsDigit( s[j] ) ) j++;
					i = j;
				}
			}

			string num = s.Substring( start, i - start );

			if( num.EndsWith( "." ) )
				num += "0";

			if( double.TryParse( num, NumberStyles.Float, CultureInfo.InvariantCulture, out double r ) )
				return( r );

			return( 0.0 );
		}

		// strtoul( s, NULL, 0 ): base auto detected (0x = hex, leading 0 = octal), optional sign
		public static uint strtoul( string s )
		{
			if( s == null )
				return( 0 );

			int  i = 0, n = s.Length;
			bool neg = false;
			int  bas = 10;
			ulong v = 0;
			bool overflow = false;

			while( (i < n) && IsSpace( s[i] ) ) i++;

			if( (i < n) && ((s[i] == '+') || (s[i] == '-')) )
			{
				neg = (s[i] == '-');
				i++;
			}

			if( (i < n) && (s[i] == '0') )
			{
				if( (i+1 < n) && ((s[i+1] == 'x') || (s[i+1] == 'X')) && (i+2 < n) && Uri.IsHexDigit( s[i+2] ) )
				{
					bas = 16;
					i  += 2;
				}
				else
				{
					bas = 8;
				}
			}

			while( i < n )
			{
				int d;
				char c = s[i];

				if( (c >= '0') && (c <= '9') )       d = c - '0';
				else if( (c >= 'a') && (c <= 'z') )  d = c - 'a' + 10;
				else if( (c >= 'A') && (c <= 'Z') )  d = c - 'A' + 10;
				else break;

				if( d >= bas )
					break;

				v = (v * (ulong)bas) + (ulong)d;

				if( v > 0xffffffffUL )
					overflow = true;

				i++;
			}

			if( overflow )
				return( 0xffffffff );

			uint r = (uint)v;

			if( neg )
				r = (uint)(-(int)r);

			return( r );
		}
	}
}

namespace Iridium
{
	// ==============================================================================================================
	// 1:1 byte <-> char conversion (ISO-8859-1), so string offsets match the original byte offsets
	// ==============================================================================================================
	public class Latin1
	{
		public string GetString( byte[] data )
		{
			return( GetString( data, 0, data.Length ) );
		}

		public string GetString( byte[] data, int start, int len )
		{
			char[] c = new char[ len ];

			for( int i=0; i<len; i++ )
				c[ i ] = (char)data[ start + i ];

			return( new string( c ) );
		}

		public byte[] GetBytes( string s )
		{
			byte[] b = new byte[ s.Length ];

			for( int i=0; i<s.Length; i++ )
				b[ i ] = (byte)s[ i ];

			return( b );
		}
	}
}
