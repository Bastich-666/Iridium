// --------------------------------------------------------------------------------------------------------------
// The parts of CFile only the editor importers use: CSV and XML splitting and the typed reads (refactor Phase 8).
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System;

namespace Iridium
{
	public partial class CFile
	{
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

		public bool End_Of_File()
		{
			if( m_data == null )
				return( true );

			if( m_offset < m_size )
				return( false );

			return( true );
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

		public string Get_Filename()    { return( m_name ); }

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
}

#endif
