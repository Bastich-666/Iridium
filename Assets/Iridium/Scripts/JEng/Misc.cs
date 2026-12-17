// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Misc/Misc.h/.cpp (only the helpers Iridium calls) and Misc/Encryption.h/.cpp (Encrypt / Decrypt)
//
// J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public static class Misc
	{
		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// How many bits are set
		public static uint Number_Of_Bits( uint f )
		{
			uint i, mask, count=0;

			for( i=0; i<32; i++ )
			{
				mask = 1u << (int)i;
				if( (f & mask) != 0 )
				{
					count++;
				}
			}

			return( count );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// What is the least significant bit that is set
		public static uint Low_Bit( uint f )
		{
			uint i, mask;

			for( i=0; i<32; i++ )
			{
				mask = 1u << (int)i;
				if( (f & mask) != 0 )
				{
					return( i );
				}
			}

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// CRC-32C (Castagnoli)
		const uint POLY = 0x82f63b78;

		public static uint CRC32C( uint crc, byte[] buf, int offset, uint len )
		{
			int k;
			int p = offset;

			crc = ~crc;

			while( len-- > 0 )
			{
				crc ^= buf[ p++ ];

				for( k=0; k<8; k++ )
				{
					crc = ((crc & 1) != 0) ? (crc >> 1) ^ POLY : crc >> 1;
				}
			}

			return( ~crc );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Returns the index of substring in string, or -1 (the C++ returns a pointer or NULL)
		// Compares up to the length of the shorter string, so "dam" matches "damage"
		public static bool Match_String( string string1, string string2, bool match_case )
		{
			int i, l1, l2, l;

			l1 = string1.Length;
			l2 = string2.Length;
			l  = (l1 > l2) ? l2 : l1;

			if( match_case )
			{
				for( i=0; i<l; i++ )
					if( string1[i] != string2[i] )
						return( false );
			}
			else
			{
				for( i=0; i<l; i++ )
					if( char.ToUpperInvariant( string1[i] ) != char.ToUpperInvariant( string2[i] ) )
						return( false );
			}

			return( true );
		}

		public static int String_In_String( string str, string substring, bool match_case )
		{
			int s, a, b;

			if( substring.Length == 0 )
				return( 0 );

			for( s=0; s<str.Length; s++ )
			{
				if( match_case )
				{
					if( str[ s ] != substring[ 0 ] )
						continue;
				}
				else
				{
					if( char.ToLowerInvariant( str[ s ] ) != char.ToLowerInvariant( substring[ 0 ] ) )
						continue;
				}

				a = s;
				b = 0;

				while( true )
				{
					if( b == substring.Length )
						return( s );

					// End of string reached (the C++ compares against the terminator, which never matches)
					if( a == str.Length )
						break;

					if( match_case )
					{
						if( str[ a++ ] != substring[ b++ ] )
							break;
					}
					else
					{
						if( char.ToLowerInvariant( str[ a++ ] ) != char.ToLowerInvariant( substring[ b++ ] ) )
							break;
					}
				}
			}

			return( -1 );
		}

		// ==========================================================================================================
		// Encryption.cpp: simple bit shift + xor encryption
		// ==========================================================================================================
		public static void Encrypt( byte[] data, int start, uint size, uint key, bool offset = false )
		{
			uint i;
			byte a, b, c;

			for( i=0; i<size; i++ )
			{
				// Source
				a = data[ start + i ];

				// Offset data
				if( offset )
					a = (byte)(a + i * key);

				// Bit chop
				b = (byte)(a & 0xf);
				c = (byte)(a & 0xf0);
				a = (byte)((b << 4) | (c >> 4));

				// Floating window XOR
				b = (byte)(key * (i * 73));
				c = (byte)(key * (i * 13));
				a = (byte)(a ^ (b + c));

				// Insert
				data[ start + i ] = a;
			}
		}

		public static void Decrypt( byte[] data, int start, uint size, uint key, bool offset = false )
		{
			uint i;
			byte a, b, c;

			for( i=0; i<size; i++ )
			{
				// Source
				a = data[ start + i ];

				// Floating window XOR
				b = (byte)(key * (i * 73));
				c = (byte)(key * (i * 13));
				a = (byte)(a ^ (b + c));

				// Bit chop
				b = (byte)(a & 0xf);
				c = (byte)(a & 0xf0);
				a = (byte)((b << 4) | (c >> 4));

				// Offset data
				if( offset )
					a = (byte)(a - i * key);

				// Insert
				data[ start + i ] = a;
			}
		}
	}
}
