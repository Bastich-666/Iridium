// --------------------------------------------------------------------------------------------------------------
// A Unity texture with the name sheets share it by (the parts of JEng5 Texture.cpp / Texture Manager.cpp used by
// Iridium). The textures are the sprite assets' own references (refactor Phase 8).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public class Texture
	{
		string              m_filename;
		UnityEngine.Texture m_texture;

		public Texture() { }

		// A texture made at run time (Texture::Initialize( device, width, height, format, TF_Access ) in the
		// C++), used by the video stream
		public Texture( UnityEngine.Texture texture, string name )
		{
			m_filename = name;
			m_texture  = texture;
		}

		public bool Initialize( string filename, Texture2D asset )
		{
			m_filename = filename;
			m_texture  = asset;

			return( m_texture != null );
		}

		public UnityEngine.Texture Get_Texture() { return( m_texture ); }
		public string    Get_Filename()  { return( m_filename ); }
		public float     Get_Width()     { return( (float)m_texture.width ); }
		public float     Get_Height()    { return( (float)m_texture.height ); }

		public v2d Get_Size()
		{
			v2d sz = new v2d( (float)m_texture.width, (float)m_texture.height );

			return( sz );
		}
	}

	// ==============================================================================================================
	public static class Texture_Manager
	{
		static Dictionary<string, Texture> s_cache = new Dictionary<string, Texture>( StringComparer.OrdinalIgnoreCase );

		public static Texture Load( string filename, UnityEngine.Texture2D asset )
		{
			if( s_cache.TryGetValue( filename, out Texture t ) )
				return( t );

			t = new Texture();

			if( !t.Initialize( filename, asset ) )
				return( null );

			s_cache[ filename ] = t;

			return( t );
		}
	}
}
