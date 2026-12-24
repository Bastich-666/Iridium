// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Misc/File.h/.cpp (CFile)
//
// Byte level port of the tokeniser. Data is kept as bytes and strings are built with a 1:1 byte to
// char mapping (Latin-1) so every offset and length matches the original.
//
// Loading: the original first looks in the 7z resource (jeng->Get_File) then on disk. Here the
// resource is the imported project data (JEng.Get_File: the text files linked in GameData) and disk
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

	public class CFile
	{
		string  m_name;
		uint    m_offset;
		uint    m_size;
		byte[]  m_data;
		bool    m_mem;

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
			m_mem    = false;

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
			uint len = JEng.Get_File_Size( filename );

			if( len > 0 )
				return( len );

			// Disk based file
			string path = JEng.Disk_Path( filename );

			if( !File.Exists( path ) )
				return( 0 );

			return( (uint)new FileInfo( path ).Length );
		}

		public static bool Exists( string filename )
		{
			if( JEng.Get_File_Size( filename ) > 0 )
				return( true );

			return( File.Exists( JEng.Disk_Path( filename ) ) );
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
		public static uint Get_CSV( byte[] data, uint bas, uint length, int index, out string buf, uint size )
		{
			uint offset, start, len;
			byte l;
			bool end;

			buf    = "";
			offset = 0;
			start  = 0;
			len    = 0;

			while( index >= 0 )
			{
				start = offset;

				while( offset <= length )
				{
					l = At( data, bas, offset );

					if( offset == length )
						end = true;
					else
						end = End_Char( l, CF_Mode.CFM_CSV );

					// end of string if end char
					if( end )
					{
						// Copy String
						if( index == 0 )
						{
							len = offset - start;

							// Crop to buffer size if too big
							// ORIGINAL BUG: crops to size, not size-1 (writes one byte past the buffer in C++)
							if( len > size-1 )
								len = size;

							buf = Copy( data, bas + start, len );
						}

						offset += 1;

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
		public static uint Get_XML( byte[] data, uint bas, uint length, int index, out string buf, uint size )
		{
			uint offset, start, len;
			byte l;
			bool end;

			buf    = "";
			offset = 0;
			start  = 0;
			len    = 0;

			while( index >= 0 )
			{
				// Look for start character '<'
				l = At( data, bas, offset );

				while( (offset < length) && (l != '<') )
				{
					offset += 1;
					l = At( data, bas, offset );
				}

				offset += 1;
				start   = offset;

				// Find end character '>'
				while( offset <= length )
				{
					l = At( data, bas, offset );

					if( offset == length )
						end = true;
					else
						end = End_Char( l, CF_Mode.CFM_XML );

					// end of string if end char
					if( end )
					{
						// Copy String
						if( index == 0 )
						{
							len = offset - start;

							// ORIGINAL BUG: crops to size, not size-1
							if( len > size-1 )
								len = size;

							buf = Copy( data, bas + start, len );
						}

						offset += 1;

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

				case CF_Mode.CFM_CSV:
					rs = Get_CSV( data, bas, length, index, out buf, size );
					break;

				case CF_Mode.CFM_XML:
					rs = Get_XML( data, bas, length, index, out buf, size );
					break;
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

		public void Clear( byte val )
		{
			for( int i=0; i<m_data.Length; i++ )
				m_data[ i ] = val;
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

			len = JEng.Get_File_Size( filename );

			if( len > 0 )
			{
				m_name = filename;

				byte[] d = JEng.Get_File( filename );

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
				byte[] d = File.ReadAllBytes( JEng.Disk_Path( filename ) );
				Array.Copy( d, m_data, Math.Min( d.Length, (int)m_size ) );
			}
			catch( Exception )
			{
				return( false );
			}

			m_name = filename;

			return( true );
		}

		public bool Create( byte[] ram, uint bytes, CF_Mode mode = CF_Mode.CFM_Standard )
		{
			m_mode   = mode;
			m_mem    = true;
			m_data   = ram;
			m_size   = bytes;
			m_offset = 0;

			return( true );
		}

		public bool Save( string filename )
		{
			return( Save( filename, 0, m_size ) );
		}

		public bool Save( string filename, uint offset, uint bytes )
		{
			if( m_data == null )
				return( false );

			try
			{
				using( FileStream f = new FileStream( JEng.Disk_Path( filename ), FileMode.Create, FileAccess.Write ) )
				{
					f.Write( m_data, (int)offset, (int)bytes );
				}
			}
			catch( Exception )
			{
				return( false );
			}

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

		public bool End_Of_File()
		{
			if( m_data == null )
				return( true );

			if( m_offset < m_size )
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

		public bool Get_Bool( out bool b )
		{
			b = false;

			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );

			b = string.Equals( tmp, "true", StringComparison.OrdinalIgnoreCase );

			return( true );
		}

		public bool Get_Float( out float f )
		{
			f = 0.0f;

			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );

			f = (float)CRT.atof( tmp );

			return( true );
		}

		public bool Get_v3d( ref v3d v )
		{
			string tmp;

			if( Get_String( out tmp, 256 ) == 0 )
				return( false );
			v.x = (float)CRT.atof( tmp );

			if( Get_String( out tmp, 256 ) == 0 )
				return( false );
			v.y = (float)CRT.atof( tmp );

			if( Get_String( out tmp, 256 ) == 0 )
				return( false );
			v.z = (float)CRT.atof( tmp );

			return( true );
		}

		public bool Get_v2d( ref v2d v )
		{
			string tmp;

			if( Get_String( out tmp, 256 ) == 0 )
				return( false );
			v.x = (float)CRT.atof( tmp );

			if( Get_String( out tmp, 256 ) == 0 )
				return( false );
			v.y = (float)CRT.atof( tmp );

			return( true );
		}

		public bool Get_Int( out int v )
		{
			v = 0;

			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );

			v = CRT.atoi( tmp );

			return( true );
		}

		public bool Get_DWORD( out uint v )
		{
			v = 0;

			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );

			v = (uint)CRT.atoi( tmp );

			return( true );
		}

		public bool Get_Colour( ref RGBA c )
		{
			float r, g, b;

			if( !Get_Float( out r ) )  return( false );
			if( !Get_Float( out g ) )  return( false );
			if( !Get_Float( out b ) )  return( false );

			c.x = (r > 1.0f) ? (r / 255.0f) : r;
			c.y = (g > 1.0f) ? (g / 255.0f) : g;
			c.z = (b > 1.0f) ? (b / 255.0f) : b;

			return( true );
		}

		public bool Get_ColourA( ref RGBA c )
		{
			float r, g, b, a;

			if( !Get_Float( out r ) )  return( false );
			if( !Get_Float( out g ) )  return( false );
			if( !Get_Float( out b ) )  return( false );
			if( !Get_Float( out a ) )  return( false );

			c.x = (r > 1.0f) ? (r / 255.0f) : r;
			c.y = (g > 1.0f) ? (g / 255.0f) : g;
			c.z = (b > 1.0f) ? (b / 255.0f) : b;
			c.w = (a > 1.0f) ? (a / 255.0f) : a;

			return( true );
		}

		public bool Get_u8( out byte v )
		{
			v = 0;
			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );
			v = (byte)CRT.atoi( tmp );
			return( true );
		}

		public bool Get_u16( out ushort v )
		{
			v = 0;
			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );
			v = (ushort)CRT.atoi( tmp );
			return( true );
		}

		// strtoul is used instead of atoi as that messes up the sign bit *facepalm*
		public bool Get_u32( out uint v )
		{
			v = 0;
			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );
			v = CRT.strtoul( tmp );
			return( true );
		}

		public bool Get_s32( out int v )
		{
			v = 0;
			if( Get_String( out string tmp, 256 ) == 0 )
				return( false );
			v = CRT.atoi( tmp );
			return( true );
		}

		public byte Peek( uint pos = 0xffffffff )
		{
			byte l = 0;

			if( pos == 0xffffffff )
			{
				l = At( m_data, 0, m_offset );
				m_offset++;
			}
			else
			{
				// ORIGINAL BUG: checks pos but reads m_offset
				if( pos < m_size )
					l = At( m_data, 0, m_offset );
			}

			return( l );
		}

		public uint FRead( byte[] dest, uint sz )
		{
			if( (m_offset + sz) > m_size )
				sz = m_size - m_offset;

			if( sz > 0 )
			{
				Array.Copy( m_data, (int)m_offset, dest, 0, (int)sz );
				m_offset += sz;
			}

			return( sz );
		}

		public byte[] Get_Pointer()     { return( m_data ); }
		public uint   Get_Size()        { return( m_size ); }
		public string Get_Filename()    { return( m_name ); }
		public uint   Get_Position()    { return( m_offset ); }
		public void   Set_Position( uint pos ) { m_offset = pos; }
		public void   Keep_Memory( bool keep ) { m_mem = keep; }

		// Skip any end chars
		public void Skip_White_Space( bool all )
		{
			// The C++ uses a signed char, so bytes >= 128 count as < 32 in "all" mode
			sbyte l = (sbyte)At( m_data, 0, m_offset );

			if( all )
			{
				while( (m_offset < m_size) && (l < 32) )
					l = (sbyte)At( m_data, 0, ++m_offset );
			}
			else
			{
				while( (m_offset < m_size) && ((l>=9) && (l<=13)) )
					l = (sbyte)At( m_data, 0, ++m_offset );
			}
		}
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
