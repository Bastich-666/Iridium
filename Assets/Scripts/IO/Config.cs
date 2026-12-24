// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Misc/Config.h/.cpp
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using System.Text;

namespace Iridium
{
	public class PData
	{
		public string m_data;
		public uint   m_dword;
		public float  m_float;
		public bool   m_bool;
		public PData  m_child;

		public PData()
		{
			m_data  = null;
			m_dword = 0;
			m_float = 0.0f;
			m_bool  = false;
			m_child = null;
		}

		public void Setup( string data )
		{
			if( data == null )
				return;

			m_data = data;

			m_dword = (uint)CRT.atoi( m_data );
			m_float = (float)CRT.atof( m_data );

			// Note: m_bool is only ever set, never cleared
			if( string.Equals( "true", m_data, StringComparison.OrdinalIgnoreCase ) || (m_dword > 0) )
				m_bool = true;
		}

		public void Add( string data )
		{
			if( m_child == null )
			{
				m_child = new PData();
				m_child.Setup( data );
			}
			else
			{
				PData h = m_child;

				while( h.m_child != null )
					h = h.m_child;

				h.m_child = new PData();
				h.m_child.Setup( data );
			}
		}
	}

	// ------------------------------------------------------------------------------------------------------------------
	public class Param : PData
	{
		public string m_name;
		public Param  m_next;

		public Param()
		{
			m_name = null;
			m_next = null;
		}

		public void Setup( string name, string data )
		{
			m_name = name;

			if( data != null )
				base.Setup( data );
		}

		public uint Get_Max_Param()
		{
			uint  i = 0;
			PData p = this;

			while( p != null )
			{
				i++;
				p = p.m_child;
			}

			return( i );
		}

		public PData Get_PData( uint i )
		{
			if( i == 0 )
				return( this );

			PData p = this;

			while( (p != null) && (i > 0) )
			{
				p = p.m_child;
				i--;
			}

			return( p );
		}

		public string Get_String( uint i )
		{
			PData p = Get_PData( i );

			if( p != null )
				return( p.m_data );

			return( null );
		}

		public float Get_Float( uint i )
		{
			PData p = Get_PData( i );

			if( p != null )
				return( p.m_float );

			return( 0.0f );
		}

		public uint Get_DWORD( uint i )
		{
			PData p = Get_PData( i );

			if( p != null )
				return( p.m_dword );

			return( 0 );
		}

		public bool Get_Bool( uint i )
		{
			PData p = Get_PData( i );

			if( p != null )
				return( p.m_bool );

			return( false );
		}

		public RGBA Get_RGBA( uint i )
		{
			RGBA  clr = new RGBA();
			PData p;
			uint  o;

			o = i * 4;

			p = Get_PData( o );
			clr.x = p.m_float;

			p = Get_PData( o + 1 );
			clr.y = p.m_float;

			p = Get_PData( o + 2 );
			clr.z = p.m_float;

			p = Get_PData( o + 3 );
			clr.w = p.m_float;

			return( clr );
		}
	}

	// ------------------------------------------------------------------------------------------------------------------
	public class Config
	{
		public Param m_root;

		public Config()
		{
			m_root = null;
		}

		public void Free()
		{
			m_root = null;
		}

		static char C( string s, int i )
		{
			return( (s != null) && (i < s.Length) ? s[i] : '\0' );
		}

		public bool Load( string filename )
		{
			CFile f = new CFile();

			if( !f.Load( filename ) )
				return( false );

			Free();

			uint   fp;
			string name = "", data = "", tmp;

			while( true )
			{
				// Get file offset
				fp = f.Get_Position();

				// Get parameter name
				if( f.Get_String( out tmp, 2048 ) == 0 )
					break;
				name = tmp;

				// Skip comments
				if( (C(name,0) == '/') && (C(name,1) == '/') )
				{
					f.Set_Position( fp );
					f.Get_Line( out tmp, 2048 );
					continue;
				}

				// Get data (the C++ buffer keeps its old contents if nothing was read)
				if( f.Get_String( out tmp, 2048 ) != 0 )
					data = tmp;

				// Add group of parameters
				if( C(data,0) == '{' )
				{
					while( true )
					{
						// ORIGINAL BUG: the C++ loops forever if the file ends before the closing '}'.
						// The port stops at the end of the file instead of hanging.
						if( f.Get_String( out tmp, 2048 ) == 0 )
							break;
						data = tmp;

						if( C(data,0) == '}' )
							break;

						Add( name, data );
					}
				}

				// Add single parameter
				else
				{
					Add( name, data );
				}
			}

			return( true );
		}

		public void Save( string filename )
		{
			// ORIGINAL BUG: the C++ never fclose()s the file (data is flushed at process exit). The port
			// closes the file so the data is actually written.
			StringBuilder sb = new StringBuilder();

			Param h;
			PData d;

			h = m_root;

			while( h != null )
			{
				if( h.m_name != null )
				{
					sb.Append( h.m_name.PadRight( 32 ) );

					d = h.m_child;

					// List
					// Note: only the children are written, the first value (in the Param itself) is lost
					if( d != null )
					{
						sb.Append( "{" );

						while( d != null )
						{
							if( Contains_Space( d.m_data ) )
								sb.Append( "  \"" + d.m_data + "\"" );
							else
								sb.Append( "  " + d.m_data );

							d = d.m_child;
						}

						sb.Append( " }\n" );
					}

					// Singular
					else
					{
						if( Contains_Space( h.m_data ) )
							sb.Append( "\"" + h.m_data + "\"\n" );
						else
							sb.Append( h.m_data + "\n" );
					}
				}

				h = h.m_next;
			}

			try
			{
				File.WriteAllBytes( Game_Files.Disk_Path( filename ), CFile.s_enc.GetBytes( sb.ToString() ) );
			}
			catch( Exception )
			{
			}
		}

		public Param Find( string name )
		{
			Param h = m_root;

			while( h != null )
			{
				if( (h.m_name != null) && string.Equals( h.m_name, name, StringComparison.OrdinalIgnoreCase ) )
					return( h );

				h = h.m_next;
			}

			return( null );
		}

		public bool Add( string name, string data )
		{
			Param f = Find( name );

			if( f != null )
			{
				f.Add( data );
				return( true );
			}

			Param n = new Param();

			n.Setup( name, data );

			if( m_root == null )
			{
				m_root = n;
			}
			else
			{
				Param p = m_root;

				while( p.m_next != null )
					p = p.m_next;

				p.m_next = n;
			}

			return( true );
		}

		public bool Contains_Space( string text )
		{
			if( text == null )
				return( false );

			return( text.IndexOf( ' ' ) >= 0 );
		}
	}
}
