// --------------------------------------------------------------------------------------------------------------
// The game's sound output: the GameObject that carries the AudioSources, the loaded sounds and the mixer.
// Each source plays at its own level (Gain of the call's volume times the sample's), and its mixer group at
// the option slider's (the same curve), so the two multiply to what the shipped game played.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Networking;

namespace Iridium
{
	// The mixer's groups, by name
	public enum Audio_Group { Master, Music, Effects, Voice }

	public class Game_Audio
	{
		GameObject m_host;

		readonly AudioMixer        m_mixer;
		readonly AudioMixerGroup[] m_groups = new AudioMixerGroup[ 4 ];
		readonly string[]          m_params = new string[ 4 ];		// the groups' exposed volumes

		// Effects and voices: one Sound per clip, so samples using the same clip share its channels
		readonly Dictionary<AudioClip,Sound> m_sounds = new Dictionary<AudioClip,Sound>();

		public Game_Audio()
		{
			m_host = new GameObject( "Iridium Audio" );

			if( Application.isPlaying )
				UnityEngine.Object.DontDestroyOnLoad( m_host );

			if( UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null )
				m_host.AddComponent<AudioListener>();

			m_mixer = GameData.Get().m_mixer;

			for( int i=0; i<m_groups.Length; i++ )
			{
				string name = ((Audio_Group)i).ToString();

				m_params[ i ] = name + " Volume";
				m_groups[ i ] = Array.Find( m_mixer.FindMatchingGroups( name ), g => g.name == name );
			}

			Set_Volume( Audio_Group.Master, 1.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A group's level as a linear gain. The mixer works in dB; -80 is its silence.
		public void Set_Gain( Audio_Group group, float gain )
		{
			m_mixer.SetFloat( m_params[ (int)group ], (gain > 0.0001f) ? 20.0f * Mathf.Log10( gain ) : -80.0f );
		}

		// A group's level as an option slider value 0..1, on the shipped volume curve
		public void Set_Volume( Audio_Group group, float volume )
		{
			Set_Gain( group, Gain( volume ) );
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
		public AudioSource Create_Source( Audio_Group group )
		{
			AudioSource src = m_host.AddComponent<AudioSource>();

			src.outputAudioMixerGroup = m_groups[ (int)group ];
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
		public Sound Load( AudioClip clip, Audio_Group group )
		{
			if( clip == null )
			{
				App.Log( "Unable to load sound (no clip)\n" );
				return( null );
			}

			if( !m_sounds.TryGetValue( clip, out Sound s ) )
				m_sounds.Add( clip, s = new Sound( this, clip, group ) );

			return( s );
		}

		// A music track. The caller Frees it when the track changes.
		public Sound Load_Music( AudioClip clip )
		{
			return( (clip != null) ? new Sound( this, clip, Audio_Group.Music ) : null );
		}

		// A music track from a file on disk (user_music.txt)
		public Sound Load_Music( string filename )
		{
			AudioClip clip = Find_Clip( filename );

			if( clip == null )
				App.Log( "Unable to open stream \"" + filename + "\"\n" );

			return( Load_Music( clip ) );
		}

		// A built in track named by its original path first, then a plain file on disk
		static AudioClip Find_Clip( string filename )
		{
			if( Game_Files.Normalise( filename ).StartsWith( "data/" ) )
			{
				string name = Path.GetFileNameWithoutExtension( filename );

				foreach( MusicTable.Track t in GameData.Get().m_music.m_tracks )
				{
					if( (t.m_clip != null) && string.Equals( t.m_clip.name, name, StringComparison.OrdinalIgnoreCase ) )
						return( t.m_clip );
				}
			}

			string path = Game_Files.Disk_Path( filename );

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
