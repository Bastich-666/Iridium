// --------------------------------------------------------------------------------------------------------------
// The game's sound output: the GameObject that carries the AudioSources, and the loaded sounds.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Iridium
{
	public class Game_Audio
	{
		GameObject m_host;

		// Effects and voices: one Sound per clip, so samples using the same clip share its channels
		readonly Dictionary<AudioClip,Sound> m_sounds = new Dictionary<AudioClip,Sound>();

		public Game_Audio()
		{
			m_host = new GameObject( "Iridium Audio" );

			if( Application.isPlaying )
				UnityEngine.Object.DontDestroyOnLoad( m_host );

			if( UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null )
				m_host.AddComponent<AudioListener>();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The shipped game's volume curve: DirectSound attenuation in whole hundredths of a dB, which comes to
		// volume ^ 2.5
		public static float Gain( float volume )
		{
			if( volume <= 0.0f )
				return( 0.0f );

			if( volume > 1.0f )
				volume = 1.0f;

			float attenuation = (long)( (float)Math.Log10( volume ) * -0.5f * -10000.0f );

			if( attenuation <= -10000.0f )
				return( 0.0f );

			return( Mathf.Pow( 10.0f, attenuation / 2000.0f ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public AudioSource Create_Source()
		{
			AudioSource src = m_host.AddComponent<AudioSource>();

			src.playOnAwake  = false;
			src.spatialBlend = 0.0f;

			return( src );
		}

		public static void Destroy( UnityEngine.Object o )
		{
			if( Application.isPlaying )
				UnityEngine.Object.Destroy( o );
			else
				UnityEngine.Object.DestroyImmediate( o );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// An effect or voice
		public Sound Load( AudioClip clip )
		{
			if( clip == null )
			{
				App.Log( "Unable to load sound (no clip)\n" );
				return( null );
			}

			if( !m_sounds.TryGetValue( clip, out Sound s ) )
				m_sounds.Add( clip, s = new Sound( this, clip, false ) );

			return( s );
		}

		// A music track. The caller Frees it when the track changes.
		public Sound Load_Music( AudioClip clip )
		{
			return( (clip != null) ? new Sound( this, clip, true ) : null );
		}

		// A music track from a file on disk (user_music.txt)
		public Sound Load_Music( string filename )
		{
			AudioClip clip = Find_Clip( filename );

			if( clip == null )
				App.Log( "Unable to open stream \"" + filename + "\"\n" );

			return( Load_Music( clip ) );
		}

		// Imported data first (the JEng resource file), then a plain file on disk
		static AudioClip Find_Clip( string filename )
		{
			AudioClip clip = JEng.Get_Asset( filename ) as AudioClip;

			if( clip != null )
				return( clip );

			string path = JEng.Disk_Path( filename );

			if( !File.Exists( path ) )
				path = filename;

			if( !File.Exists( path ) )
				return( null );

			AudioType at;

			switch( Path.GetExtension( path ).ToLowerInvariant() )
			{
				case ".ogg":   at = AudioType.OGGVORBIS;  break;
				case ".wav":   at = AudioType.WAV;        break;
				case ".mp3":   at = AudioType.MPEG;       break;
				default:       at = AudioType.UNKNOWN;    break;
			}

			// The original opens files synchronously, so wait for the request here
			using( UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip( "file:///" + Path.GetFullPath( path ).Replace( '\\', '/' ), at ) )
			{
				((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;
				UnityWebRequestAsyncOperation op = req.SendWebRequest();

				while( !op.isDone )
					System.Threading.Thread.Sleep( 1 );

				if( req.result != UnityWebRequest.Result.Success )
					return( null );

				return( DownloadHandlerAudioClip.GetContent( req ) );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Shutdown()
		{
			foreach( Sound s in m_sounds.Values )
				s.Free();

			m_sounds.Clear();

			if( m_host != null )
			{
				Destroy( m_host );
				m_host = null;
			}
		}
	}
}
