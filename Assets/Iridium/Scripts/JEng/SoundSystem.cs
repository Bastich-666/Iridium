// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Sound System.h / Sound System.cpp
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// Description: Sound Class Definition
//
// The source we have was moved from DirectSound to FMOD in April 2023, after the shipped exe (Sep 2022), which
// imports DSOUND.dll. The class layout and API follow the FMOD-era source (Sound_System cache, Sound, Channel,
// Select_Channel then Play), but the channel rules and volume curve are the shipped DirectSound ones from
// JEng5/_backup/SFX (Sound 2d.cpp, Sound System.cpp, DS_Ogg.cpp):
//
//   - a 2d sound has MAX_CHANNELS (32) duplicate buffers
//   - channel FREE_CHANNEL (0xff, the default everywhere) plays on the next channel that isn't playing,
//     stops ALL channels, and Set_Volume / Set_Frequency / Playing act on the last channel played
//   - volume goes through Convert_Volume_2dB (DirectSound hundredths of a dB), so gain = volume ^ 2.5
//   - a channel keeps the frequency it was last given (a DirectSound duplicate buffer is not reset by Play)
//   - streams (DS_Ogg) are one channel
//
// Taken literally, the FMOD version makes every default channel (255) sound silent (the index is past the
// 4 channels it allocates), which is not how the game sounded.
//
// Unity side: each channel is an AudioSource on one host GameObject, created the first time it is used.
// SetFrequency( Hz ) becomes pitch = Hz / the clip's sample rate.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Iridium
{
	// Sound types
	public enum SType
	{
		ST_Stream,
		ST_2D,
		ST_3D,

		SND_INVALID
	}

	public static class SoundDefs
	{
		// Sound flags
		public const uint SF_Loop     = 1;		// Auto advance channnel index
		public const uint SF_RAW_Path = 2;		// When loading do not add any path data

		// DirectSound channel rules (Sound 2d.h)
		public const int  MAX_CHANNELS    = 32;
		public const int  ALL_CHANNELS    = 0xff;
		public const int  FREE_CHANNEL    = 0xff;
		public const int  INVALID_CHANNEL = 0xfe;
		public const int  NO_FREE_CHANNEL = 0xfd;

		public const long DSBVOLUME_MIN   = -10000;
		public const long DSBVOLUME_MAX   = 0;

		// ----------------------------------------------------------------------------------------------------------
		// From the DirectSound Sound System.cpp
		public static float Convert_Volume_2dB( float percentage )
		{
			long  vol;
			float val;

			if( percentage <= 0.0f )
			{
				vol = DSBVOLUME_MIN;
			}
			else
			{
				if( percentage > 1.0f )
				{
					percentage = 1.0f;
				}

				val = (float)Math.Log10( percentage ) * -0.5f;
				vol = (long)( val * (float)DSBVOLUME_MIN );
			}

			return( (float)vol );
		}

		// Port helper: DirectSound attenuation (hundredths of a dB) to a linear AudioSource volume
		public static float DB_To_Gain( float vol )
		{
			if( vol <= (float)DSBVOLUME_MIN )
				return( 0.0f );

			return( Mathf.Pow( 10.0f, vol / 2000.0f ) );
		}
	}

	// ==============================================================================================================
	// One DirectSound duplicate buffer
	// ==============================================================================================================
	public class Channel
	{
		public AudioClip   m_play;
		public AudioSource m_channel;

		public Channel()
		{
			m_play    = null;
			m_channel = null;
		}

		// Port helper: DirectSound duplicates exist from load; the AudioSource is made on first use
		bool Create( Sound sound )
		{
			if( m_channel != null )
				return( true );

			if( sound.m_sound == null )
				return( false );

			m_play          = sound.m_sound;
			m_channel       = sound.m_system.Create_Source();
			m_channel.clip  = m_play;
			m_channel.pitch = 1.0f;

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play( Sound sound, float volume, bool loop )
		{
			if( !Create( sound ) )
				return;

			// Stop it just incase
			m_channel.Stop();

			// Set volume
			Set_Volume( volume );

			// Reset position to beginning and play it
			m_channel.loop = loop;
			m_channel.time = 0.0f;
			m_channel.Play();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop()
		{
			if( m_channel != null )
				m_channel.Stop();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Volume( float volume )
		{
			if( m_channel != null )
				m_channel.volume = SoundDefs.DB_To_Gain( SoundDefs.Convert_Volume_2dB( volume ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_Volume()
		{
			if( m_channel == null )
				return( 0.0f );

			// Inverse of the gain curve
			return( (m_channel.volume > 0.0f) ? Mathf.Pow( m_channel.volume, 1.0f / 2.5f ) : 0.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Frequency( Sound sound, float freq )
		{
			if( !Create( sound ) )
				return;

			if( m_play.frequency > 0 )
				m_channel.pitch = freq / (float)m_play.frequency;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_Frequency( Sound sound )
		{
			if( (m_channel == null) || (m_play == null) )
				return( sound.Get_Base_Frequency() );

			return( (float)(uint)(m_channel.pitch * (float)m_play.frequency) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Playing()
		{
			if( m_channel == null )
				return( false );

			return( m_channel.isPlaying );
		}

		// Release the AudioSource
		public void Release()
		{
			if( m_channel != null )
			{
				m_channel.Stop();

				if( Application.isPlaying )
					UnityEngine.Object.Destroy( m_channel );
				else
					UnityEngine.Object.DestroyImmediate( m_channel );

				m_channel = null;
			}
		}
	}

	// ==============================================================================================================
	// ==============================================================================================================
	public class Sound
	{
		public Sound_System m_system;
		public SType        m_type;
		public uint         m_flags;
		public string       m_filename;
		public uint         m_num_channels;
		public int          m_selected;			// Channel given to the last Select_Channel (the DirectSound channel argument)
		public int          m_last_channel;		// DirectSound m_last_channel
		public Channel[]    m_channel;
		public AudioClip    m_sound;
		public float        m_base_frequency;
		public int          m_priority;
		public float        m_base_volume;

		public Sound( Sound_System system )
		{
			m_system         = system;
			m_type           = SType.SND_INVALID;
			m_flags          = 0;
			m_filename       = null;
			m_num_channels   = 0;
			m_selected       = SoundDefs.FREE_CHANNEL;
			m_last_channel   = SoundDefs.INVALID_CHANNEL;
			m_channel        = null;
			m_sound          = null;
			m_base_frequency = 0.0f;
			m_priority       = 0;
			m_base_volume    = 1.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Loader
		public bool Load( string filename, SType type, uint flags, uint max_channels )
		{
			m_filename = filename;
			m_type     = type;
			m_flags    = flags;

			switch( m_type )
			{
				case SType.ST_Stream:
					m_sound = Find_Clip( m_filename, true );

					if( m_sound == null )
					{
						App.Log( "Unable to open stream \"" + m_filename + "\"\n" );
						return( false );
					}

					// DS_Ogg: one streaming buffer
					max_channels = 1;
					break;

				case SType.ST_2D:
				case SType.ST_3D:
					m_sound = Find_Clip( m_filename, false );

					if( m_sound == null )
					{
						App.Log( "Unable to load sound \"" + m_filename + "\"\n" );
						return( false );
					}

					// CSound_2d: MAX_CHANNELS duplicate buffers whatever was asked for
					max_channels = SoundDefs.MAX_CHANNELS;
					break;
			}

			Setup_Channels( max_channels );

			return( true );
		}

		// Load from a project AudioClip (the data tables) instead of a file name. Same channel rules as Load.
		public bool Load( AudioClip clip, SType type, uint flags, uint max_channels )
		{
			m_filename = (clip != null) ? clip.name : null;
			m_type     = type;
			m_flags    = flags;
			m_sound    = clip;

			if( m_sound == null )
			{
				App.Log( "Unable to load sound (no clip)\n" );
				return( false );
			}

			switch( m_type )
			{
				case SType.ST_Stream:
					max_channels = 1;
					break;

				case SType.ST_2D:
				case SType.ST_3D:
					max_channels = SoundDefs.MAX_CHANNELS;
					break;
			}

			Setup_Channels( max_channels );

			return( true );
		}

		void Setup_Channels( uint max_channels )
		{
			m_base_frequency = (m_sound != null) ? (float)m_sound.frequency : 0.0f;
			m_priority       = 128;

			m_num_channels = max_channels;
			m_channel      = new Channel[ m_num_channels ];

			for( uint i=0; i<m_num_channels; i++ )
				m_channel[ i ] = new Channel();
		}

		// Imported data first (the JEng resource file), then a plain file on disk (user music)
		static AudioClip Find_Clip( string filename, bool stream )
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
				((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = stream;

				UnityWebRequestAsyncOperation op = req.SendWebRequest();

				while( !op.isDone )
					System.Threading.Thread.Sleep( 1 );

				if( req.result != UnityWebRequest.Result.Success )
					return( null );

				return( DownloadHandlerAudioClip.GetContent( req ) );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Free()
		{
			m_filename = null;

			if( m_channel != null )
			{
				for( uint i=0; i<m_channel.Length; i++ )
					m_channel[ i ].Release();

				m_channel = null;
			}

			if( m_sound != null )
			{
				m_sound = null;

				m_system.Remove( this );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// FMOD-era callers select the channel first; DirectSound took it as an argument to each call
		public void Select_Channel( int channel )
		{
			m_selected = channel;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Get_Num_Channels()
		{
			return( m_num_channels );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		int Find_Free_Channel()
		{
			int i,c;

			if( m_last_channel >= (int)m_num_channels )
				m_last_channel = 0;

			for( i=0; i<(int)m_num_channels; i++ )
			{
				c = (m_last_channel + i) % (int)m_num_channels;

				if( !m_channel[ c ].Playing() )
					return( c );
			}

			return( SoundDefs.NO_FREE_CHANNEL );
		}

		// Channel for Set_Volume / Set_Frequency / Playing: the selected one, or the last played
		int Current_Channel()
		{
			int channel = (m_type == SType.ST_Stream) ? 0 : m_selected;

			if( channel == SoundDefs.FREE_CHANNEL )
				channel = m_last_channel;

			// ORIGINAL BUG: DirectSound indexes m_duplicate[ INVALID_CHANNEL ] (past the array) when nothing has
			// played yet. Treated here as no channel.
			if( (channel < 0) || (channel >= (int)m_num_channels) )
				return( -1 );

			return( channel );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// CSound_2d::Play / Loop and CDirectSoundOgg::Play
		public void Play( float volume, bool loop )
		{
			if( m_channel == null )
				return;

			int channel = (m_type == SType.ST_Stream) ? 0 : m_selected;

			if( channel == SoundDefs.FREE_CHANNEL )
				channel = Find_Free_Channel();

			if( channel == SoundDefs.NO_FREE_CHANNEL )
				return;

			if( (channel < 0) || (channel >= (int)m_num_channels) )
				return;

			m_last_channel = channel;

			m_channel[ channel ].Play( this, volume * m_base_volume, loop );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop()
		{
			if( m_channel == null )
				return;

			int channel = (m_type == SType.ST_Stream) ? SoundDefs.ALL_CHANNELS : m_selected;

			if( (channel < 0) || (channel >= (int)m_num_channels) )
			{
				for( uint i=0; i<m_num_channels; i++ )
					m_channel[ i ].Stop();
			}
			else
			{
				m_channel[ channel ].Stop();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop_All()
		{
			if( m_channel == null )
				return;

			for( uint i=0; i<m_num_channels; i++ )
				m_channel[ i ].Stop();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Volume( float volume )
		{
			if( m_channel == null )
				return;

			int channel = Current_Channel();

			if( channel < 0 )
				return;

			m_channel[ channel ].Set_Volume( volume * m_base_volume );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_Volume()
		{
			if( m_channel == null )
				return( 0.0f );

			int channel = Current_Channel();

			if( channel < 0 )
				return( 0.0f );

			return( m_channel[ channel ].Get_Volume() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Frequency( float freq )
		{
			if( m_channel == null )
				return;

			int channel = Current_Channel();

			if( channel < 0 )
				return;

			// DWORD frequency
			m_channel[ channel ].Set_Frequency( this, (float)(uint)freq );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_Frequency()
		{
			if( m_channel == null )
				return( 0.0f );

			int channel = Current_Channel();

			if( channel < 0 )
				return( 0.0f );

			return( m_channel[ channel ].Get_Frequency( this ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void   Set_Base_Volume( float volume )  { m_base_volume = volume; }
		public float  Get_Base_Volume()                { return( m_base_volume ); }
		public string Get_Filename()                   { return( m_filename ); }
		public SType  Get_Type()                       { return( m_type ); }
		public uint   Get_Flags()                      { return( m_flags ); }
		public float  Get_Base_Frequency()             { return( m_base_frequency ); }

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_Duration()
		{
			if( m_sound != null )
				return( m_sound.length );

			return( 0.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Playing()
		{
			if( m_channel == null )
				return( false );

			int channel = Current_Channel();

			if( channel < 0 )
				return( false );

			return( m_channel[ channel ].Playing() );
		}
	}

	// ==============================================================================================================
	// Class definition
	// ==============================================================================================================
	public class Sound_System
	{
		GameObject m_system;

		// Cache
		uint       m_cahce_size;
		Sound[]    m_samples;

		public Sound_System()
		{
			m_system     = null;
			m_cahce_size = 0;
			m_samples    = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Initialize( uint max_sounds )
		{
			m_system = new GameObject( "JEng Sound System" );

			if( Application.isPlaying )
				UnityEngine.Object.DontDestroyOnLoad( m_system );

			// Unity only outputs audio through an AudioListener (DirectSound needs nothing like it)
			if( UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null )
				m_system.AddComponent<AudioListener>();

			m_cahce_size = max_sounds;
			m_samples    = new Sound[ m_cahce_size ];

			for( uint i=0; i<m_cahce_size; i++ )
				m_samples[ i ] = null;

			return( true );
		}

		// Port helper: a new AudioSource stands in for a DirectSound buffer
		public AudioSource Create_Source()
		{
			AudioSource src = m_system.AddComponent<AudioSource>();

			src.playOnAwake  = false;
			src.spatialBlend = 0.0f;

			return( src );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Add( Sound sound )
		{
			for( uint i=0; i<m_cahce_size; i++ )
				if( m_samples[ i ] == null )
				{
					m_samples[ i ] = sound;
					return( true );
				}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Remove( Sound sound )
		{
			for( uint i=0; i<m_cahce_size; i++ )
				if( m_samples[ i ] == sound )
				{
					m_samples[ i ] = null;
					return( true );
				}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Sound Find( string filename, SType type, uint flags = SoundDefs.SF_Loop )
		{
			Sound  s;
			string f;

			for( uint i=0; i<m_cahce_size; i++ )
			{
				s = m_samples[ i ];

				if( s != null )
					if( s.Get_Type() == type )
						if( s.Get_Flags() == flags )
						{
							f = s.Get_Filename();

							if( (f != null) && (CRT._strcmpi( f, filename ) == 0) )
								return( s );
						}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Clip versions of Find / Load for the data tables. A clip is cached like a file: samples using the same
		// clip share one Sound and so its channels.
		public Sound Find( AudioClip clip, SType type, uint flags = SoundDefs.SF_Loop )
		{
			Sound s;

			for( uint i=0; i<m_cahce_size; i++ )
			{
				s = m_samples[ i ];

				if( s != null )
					if( s.Get_Type() == type )
						if( s.Get_Flags() == flags )
							if( (clip != null) && (s.m_sound == clip) )
								return( s );
			}

			return( null );
		}

		public Sound Load( AudioClip clip, SType type, uint flags = SoundDefs.SF_Loop, uint num_channels = 4 )
		{
			Sound s;

			if( (s = Find( clip, type, flags )) != null )
			{
				App.Log( "Sound \"" + clip.name + "\" found in sample cache... OK\n" );
				return( s );
			}

			s = new Sound( this );

			if( !Add( s ) )
			{
				s.Free();
				return( null );
			}

			if( !s.Load( clip, type, flags, num_channels ) )
			{
				Remove( s );
				s.Free();
				return( null );
			}

			return( s );
		}

		public Sound Load( string filename, SType type, uint flags = SoundDefs.SF_Loop, uint num_channels = 4 )
		{
			Sound  s;
			string path;

			if( (flags & SoundDefs.SF_RAW_Path) != 0 )
				path = filename;
			else
				path = "data/sounds/" + filename;

			// A cached sound is shared, so SFX using the same file share its channels
			if( (s = Find( path, type, flags )) != null )
			{
				App.Log( "Sound \"" + filename + "\" found in sample cache... OK\n" );
				return( s );
			}

			// Alloc
			s = new Sound( this );

			if( !Add( s ) )
			{
				s.Free();
				return( null );
			}

			// Load
			if( !s.Load( path, type, flags, num_channels ) )
			{
				// The FMOD source deletes the sound but leaves the dangling pointer in the cache. Removed here.
				Remove( s );
				s.Free();
				return( null );
			}

			// All good
			return( s );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop()
		{
			for( uint i=0; i<m_cahce_size; i++ )
				if( m_samples[ i ] != null )
					m_samples[ i ].Stop_All();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Shutdown()
		{
			for( uint i=0; i<m_cahce_size; i++ )
				if( m_samples[ i ] != null )
				{
					m_samples[ i ].Free();
					m_samples[ i ] = null;
				}

			if( m_system != null )
			{
				if( Application.isPlaying )
					UnityEngine.Object.Destroy( m_system );
				else
					UnityEngine.Object.DestroyImmediate( m_system );

				m_system = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update()
		{
		}
	}
}
