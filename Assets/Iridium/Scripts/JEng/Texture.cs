// --------------------------------------------------------------------------------------------------------------
// Port of the parts of JEng5 Texture.cpp / Texture Manager.cpp used by Iridium.
//
// The C++ tries "<texture path><name>" + .dds, .png, .jpg, .bmp in that order (from disk the first
// one found wins). DDS files were converted to PNG on import but are still indexed under their
// original .dds name, so the same priority applies.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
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

		// The sprite assets hold their textures; without one (the editor's .spr parse) the file is looked up by name
		public bool Initialize( string filename, Texture2D asset = null )
		{
			string[] formats = { ".dds", ".png", ".jpg", ".bmp" };

			m_filename = filename;
			m_texture  = asset;

			if( m_texture != null )
				return( true );

#if UNITY_EDITOR
			foreach( string ext in formats )
			{
				string fname = JEng.Get_Texture_Path() + filename + ext;

				m_texture = JEng.Get_Asset( fname ) as Texture2D;

				if( m_texture != null )
					break;
			}
#endif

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

		public static Texture Load( string filename, UnityEngine.Texture2D asset = null )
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
