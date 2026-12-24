// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Misc/Token.h/.cpp
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System;

namespace Iridium
{
	// Base token data class
	public class IOTokenData
	{
		public string      m_string;
		public uint        m_token;
		public IOTokenData m_next;

		public IOTokenData()
		{
			m_string = null;
			m_token  = 0xffffffff;
			m_next   = null;
		}

		public IOTokenData( string s, uint t )
		{
			m_string = s;
			m_token  = t;
			m_next   = null;
		}

		public IOTokenData( IOToken iot, string s, uint t )
		{
			m_string = s;
			m_token  = t;
			m_next   = null;

			iot.Add( this );
		}
	}

	// IO Token control class
	public class IOToken
	{
		public IOTokenData m_list;

		public IOToken()
		{
			m_list = null;
		}

		// File token decoder
		public uint Match( string s )
		{
			IOTokenData h = m_list;

			while( h != null )
			{
				if( string.Equals( h.m_string, s, StringComparison.OrdinalIgnoreCase ) )
					return( h.m_token );

				h = h.m_next;
			}

			return( 0xffffffff );
		}

		public void Add( IOTokenData i )
		{
			if( m_list == null )
			{
				m_list = i;
				return;
			}

			IOTokenData h = m_list;

			while( h.m_next != null )
			{
				if( string.Equals( i.m_string, h.m_string, StringComparison.OrdinalIgnoreCase ) )
				{
					App.Error( false, "Token String:" + i.m_string + " already exisits" );
					return;
				}

				if( i.m_token == h.m_token )
				{
					App.Error( false, "Token ID:" + i.m_token + " (" + i.m_string + ") already exisits" );
					return;
				}

				h = h.m_next;
			}

			h.m_next = i;
		}

		public bool Remove( IOTokenData i )
		{
			if( m_list == i )
			{
				m_list = m_list.m_next;
				return( true );
			}

			IOTokenData h = m_list;

			while( h.m_next != null )
			{
				if( h.m_next == i )
				{
					h.m_next = i.m_next;
					return( true );
				}

				h = h.m_next;
			}

			return( false );
		}

		public string Find( uint token )
		{
			IOTokenData h = m_list;

			while( h != null )
			{
				if( h.m_token == token )
					return( h.m_string );

				h = h.m_next;
			}

			return( null );
		}

		// Helper: build a token list from (string, id) pairs, same as declaring static IOTokenData objects
		public static IOToken Build( params (string s, uint t)[] list )
		{
			IOToken tk = new IOToken();

			foreach( var e in list )
				new IOTokenData( tk, e.s, e.t );

			return( tk );
		}
	}
}

#endif
