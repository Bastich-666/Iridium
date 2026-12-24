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
		int                 m_glow_buffer = -1;

		public Texture() { }

		// A texture made at run time (Texture::Initialize( device, width, height, format, TF_Access ) in the
		// C++), used by the video stream
		public Texture( UnityEngine.Texture texture, string name )
		{
			m_filename = name;
			m_texture  = texture;
		}

		// Stands for one of JEng_Window's glow buffers (0 or 1) in the draw list. Render_Backend draws each glow
		// sequence into render textures of its own, so this has no texture of its own (refactor Phase 2).
		public Texture( int glow_buffer )
		{
			m_filename    = "JEng_Glow_" + glow_buffer;
			m_glow_buffer = glow_buffer;
		}

		public bool Initialize( string filename, Texture2D asset )
		{
			m_filename = filename;
			m_texture  = asset;

			return( m_texture != null );
		}

		public UnityEngine.Texture Get_Texture() { return( m_texture ); }
		public string    Get_Filename()  { return( m_filename ); }
		public int       Get_Glow_Buffer() { return( m_glow_buffer ); }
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
