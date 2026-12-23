// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 VLC Stream.cpp / VLC Stream.h, on Unity's VideoPlayer
//
// J-Eng-5 game libraries (c) J.S.Roberts 2002 - 2019
//
// The original decodes with libvlc into a system memory buffer (the Lock / Unlock / Display callbacks) and copies
// that buffer into a dynamic texture in Update(), so the texture only changes when Update() is called. Here the
// VideoPlayer decodes into m_source and Update() copies it into m_texture, which the sprite draws, keeping the
// same "refreshed by Update" behaviour.
//
// Audio: James confirmed the shipped game plays only the title music over the menus, so the video's own audio
// track is not output (audioOutputMode None).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.Video;
using static Iridium.SpriteDefs;

namespace Iridium
{
	public class VLC_Stream
	{
		public JEng_Window   m_jwin;

		VideoPlayer          m_mp;
		VideoClip            m_clip;

		public string        m_filename;

		RenderTexture        m_source;					// Decoder output (the libvlc buffer)
		RenderTexture        m_target;					// What the sprite draws (the TF_Access texture)
		Texture              m_texture;
		Sprite               m_sprite;

		public ulong         m_duration, m_position;
		public uint          m_width, m_height;

		bool                 m_seek_pending;
		bool                 m_wanted;					// Play() and no Stop() since
		float                m_seek_percentage;

		public VLC_Stream()
		{
			m_jwin    = null;
			m_mp      = null;
			m_texture = null;
			m_sprite  = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Initialize( JEng_Window jwin, string filename, bool loop )
		{
			// Store base window pointer
			m_jwin = jwin;

			m_filename = filename;

			m_clip = JEng.Get_Asset( filename ) as VideoClip;

			if( m_clip == null )
			{
				App.Log( "Unable to open video \"" + filename + "\"\n" );
				return;
			}

			// Create a media player playing environement
			GameObject go = new GameObject( "Video " + filename );
			go.transform.SetParent( App.app.transform, false );

			m_mp = go.AddComponent<VideoPlayer>();
			m_mp.playOnAwake       = false;
			m_mp.source            = VideoSource.VideoClip;
			m_mp.clip              = m_clip;
			m_mp.isLooping         = loop;					// --input-repeat=65536
			m_mp.renderMode        = VideoRenderMode.RenderTexture;
			m_mp.audioOutputMode   = VideoAudioOutputMode.None;
			m_mp.skipOnDrop        = true;
			m_mp.waitForFirstFrame = true;
			m_mp.prepareCompleted += Prepared;

			// get extra info
			m_duration = (ulong)(m_clip.length * 1000.0);
			m_width    = m_clip.width;
			m_height   = m_clip.height;

			// NOTE: the original starts playing here (libvlc_media_player_play), so the completion video decodes in the
			// background from start up until Play_Completion restarts it at position 0. Nothing is drawn from it
			// before then, so it is not started here.

			// Allocate a texture the correct size
			Setup( m_width, m_height );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( uint width, uint height )
		{
			m_width  = width;
			m_height = height;

			if( m_source != null )  m_source.Release();
			if( m_target != null )  m_target.Release();

			m_source = new RenderTexture( (int)m_width, (int)m_height, 0, RenderTextureFormat.ARGB32 );
			m_target = new RenderTexture( (int)m_width, (int)m_height, 0, RenderTextureFormat.ARGB32 );

			m_source.Create();
			m_target.Create();

			// Black until the first frame arrives
			RenderTexture prev = RenderTexture.active;
			RenderTexture.active = m_target;
			GL.Clear( false, true, Color.black );
			RenderTexture.active = prev;

			m_mp.targetTexture = m_source;

			m_texture = new Texture( m_target, m_filename );

			// Setup sprite
			if( m_sprite == null )
			{
				m_sprite = new Sprite( m_jwin );

				m_sprite.Allocate_Textures( 1 );
				m_sprite.Set_Texture( 0, m_texture );

				m_sprite.Allocate_Cells( 1 );
				m_sprite.Set_Cell( 0, new v2d(0,0), new v2d(1,1) );

				m_sprite.Allocate_Frames( 1 );
			}

			m_sprite.Set_Texture( 0, m_texture );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update()
		{
			if( m_mp == null )
				return;

			// A looping video that stopped by itself (seen when the Game view was resized) is started again
			if( m_wanted && m_mp.isLooping && m_mp.isPrepared && !m_mp.isPlaying )
				m_mp.Play();

			if( m_sprite != null )
			{
				// Map / memcpy / Unmap of the decoded frame
				Graphics.Blit( m_source, m_target );
			}

			m_position = (ulong)(m_mp.time * 1000.0);
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Sprite( v2d pos, v2d sz, float angle, RGBA colour, uint flags )
		{
			if( m_sprite != null )
			{
				sz.x  = 1.0f;
				sz.y  = (float)m_height / (float)m_width;
				sz.y /= m_jwin.Get_Swap_Chain().Get_Aspect();

				m_sprite.Add_Frame();
				m_sprite.Set_Frame( 0, 0, pos, sz, angle, colour, flags );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The full screen frame again, for a new output size (as App.Video sets it up)
		public void Layout()
		{
			if( m_sprite == null )
				return;

			v2d sz = new v2d( 1.0f, ((float)m_height / (float)m_width) / m_jwin.Get_Swap_Chain().Get_Aspect() );

			m_sprite.Set_Frame( 0, 0, new v2d(0.5f,0.5f), sz, 0.0f, RGBA.WHITE, S_Centre );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render( v2d pos, v2d sz, float angle, RGBA colour, uint flags )
		{
			if( m_sprite != null )
			{
				Setup_Sprite( pos, sz, angle, colour, flags );
				m_sprite.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clamp|S_Clear );
			}
		}

		public void Render( bool clear )
		{
			if( m_sprite != null )
				if( clear )
					m_sprite.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clamp|S_Clear );
				else
					m_sprite.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clamp );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play()
		{
			m_wanted = true;

			if( m_mp != null )
				m_mp.Play();
		}

		public void Stop()
		{
			m_wanted = false;

			if( m_mp != null )
			{
				m_mp.Stop();
				m_seek_pending = false;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Position( ulong position )
		{
			if( m_mp != null )
				Position( (float)((double)position / (m_clip.length * 1000.0)) );
		}

		// libvlc_media_player_set_position. The VideoPlayer can only seek once prepared, so a seek made straight
		// after Play() is applied when preparation completes.
		public void Position( float percentage )
		{
			if( m_mp == null )
				return;

			if( m_mp.isPrepared )
			{
				m_mp.time = percentage * m_clip.length;
			}
			else
			{
				m_seek_pending    = true;
				m_seek_percentage = percentage;
			}
		}

		void Prepared( VideoPlayer vp )
		{
			if( m_seek_pending )
			{
				m_seek_pending = false;
				vp.time = m_seek_percentage * m_clip.length;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Playing()
		{
			if( (m_mp != null) && m_mp.isPlaying )
				return( true );

			return( false );
		}

		public ulong Get_Duration()    { return( m_duration ); }
		public ulong Get_Position()    { return( m_position ); }
		public float Get_Percentage()  { return( (m_duration > 0) ? (float)m_position / (float)m_duration : 0.0f ); }
	}
}
