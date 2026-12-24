// --------------------------------------------------------------------------------------------------------------
// Port of Music Handler.h / Music Handler.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Generic menu system
//
// Enable_User_Music is defined in the original build, so the user track links and user_music.txt are ported.
// user_music.txt is read from the user data folder (the original reads it next to the exe).
// Custom music (user tracks and choosing which track plays where) is Windows only. Other platforms play the
// default tracks.
// --------------------------------------------------------------------------------------------------------------

using System.IO;
using UnityEngine;
using static Iridium.MId;

namespace Iridium
{
	// ==============================================================================================================
	public enum MId
	{
		MId_Title,
		MId_Name,
		MId_Dreadnought,
		MId_Level_1,
		MId_Level_2,
		MId_Level_3,
		MId_Level_4,
		MId_Level_5,
		MId_Level_6,
		MId_Finish,

		MId_User
	}

	// ==============================================================================================================
	public class Audio_Track
	{
		public string m_title;
		public string m_path;
		public AudioClip m_clip;			// Built in tracks (music table); user tracks load m_path from disk

		public Audio_Track()
		{
			m_title = null;
			m_path  = null;
			m_clip  = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set( string title, string path )
		{
			m_title = title;
			m_path  = path;
		}

		public void Set( string title, AudioClip clip )
		{
			m_title = title;
			m_path  = (clip != null) ? clip.name : null;
			m_clip  = clip;
		}
	}

	// ==============================================================================================================
	public class Music_Handler
	{
		public const uint MAX_Audio_Track = 32;

		// User tracks and the track choices in the music menu
	#if UNITY_STANDALONE_WIN
		public static readonly bool CUSTOM_MUSIC = true;
	#else
		public static readonly bool CUSTOM_MUSIC = false;
	#endif

		// tracks names
		// First #MId_User entries are the fixed default tracks
		public uint          m_count;
		public Audio_Track[] m_tracks = new Audio_Track[ MAX_Audio_Track ];

		// Current track indexes
		public uint[]        m_links = new uint[ (int)MId_User ];

		// playback params
		public uint          m_volume;
		public float         m_volume_scale;
		public string        m_last;
		public bool          m_delayed;
		public Sound         m_stream;

		public Music_Handler()
		{
			uint i;

			m_count = 0;

			for( i=0; i<MAX_Audio_Track; i++ )
				m_tracks[ i ] = null;

			for( i=0; i<(uint)MId_User; i++ )
				m_links[ i ] = i;

			m_volume       = 8;
			m_volume_scale = 1.0f / (float)m_volume;

			m_last    = "";
			m_delayed = false;

			// NOTE: m_stream is not initialised in the original constructor (it only works because the App global
			// is zero initialised)
			m_stream = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			CFile f = new CFile();

			string title, path;

			// Built in tracks from the music table (imported from music.txt)
			foreach( MusicTable.Track t in GameData.Get().m_music.m_tracks )
				Add_Track( t.m_title, t.m_clip );

			Config config = Game_Files.config;
			Param  param;

			param = config.Find( "music_volume" );
			m_volume       = (param != null) ? param.m_dword : 8;
			m_volume_scale = (float)m_volume / 10.0f;

			// The links stay at the default tracks
			if( !CUSTOM_MUSIC )
				return;

			// Enable_User_Music
			param = config.Find( "music_title" );
			m_links[ (int)MId_Title ] = (param != null) ? param.m_dword : 0;

			param = config.Find( "music_name" );
			m_links[ (int)MId_Name ] = (param != null) ? param.m_dword : 1;

			param = config.Find( "music_dreadnought" );
			m_links[ (int)MId_Dreadnought ] = (param != null) ? param.m_dword : 2;

			param = config.Find( "music_level_1" );
			m_links[ (int)MId_Level_1 ] = (param != null) ? param.m_dword : 3;

			param = config.Find( "music_level_2" );
			m_links[ (int)MId_Level_2 ] = (param != null) ? param.m_dword : 4;

			param = config.Find( "music_level_3" );
			m_links[ (int)MId_Level_3 ] = (param != null) ? param.m_dword : 5;

			param = config.Find( "music_level_4" );
			m_links[ (int)MId_Level_4 ] = (param != null) ? param.m_dword : 6;

			param = config.Find( "music_level_5" );
			m_links[ (int)MId_Level_5 ] = (param != null) ? param.m_dword : 7;

			param = config.Find( "music_level_6" );
			m_links[ (int)MId_Level_6 ] = (param != null) ? param.m_dword : 8;

			param = config.Find( "music_finish" );
			m_links[ (int)MId_Finish ] = (param != null) ? param.m_dword : 9;

			f.Free();

			if( !f.Load( "user_music.txt" ) )
				return;

			while( f.Get_String( out title, 256 ) > 0 )
			{
				f.Get_String( out path, 256 );

				if( CFile.Size( path ) > 0 )
					Add_Track( title, path );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Save( TextWriter f )
		{
			f.Write( "music_volume      " + m_volume                           + "\n" );

			// Enable_User_Music
			f.Write( "music_title       " + m_links[ (int)MId_Title       ] + "\n" );
			f.Write( "music_name        " + m_links[ (int)MId_Name        ] + "\n" );
			f.Write( "music_dreadnought " + m_links[ (int)MId_Dreadnought ] + "\n" );
			f.Write( "music_level_1     " + m_links[ (int)MId_Level_1     ] + "\n" );
			f.Write( "music_level_2     " + m_links[ (int)MId_Level_2     ] + "\n" );
			f.Write( "music_level_3     " + m_links[ (int)MId_Level_3     ] + "\n" );
			f.Write( "music_level_4     " + m_links[ (int)MId_Level_4     ] + "\n" );
			f.Write( "music_level_5     " + m_links[ (int)MId_Level_5     ] + "\n" );
			f.Write( "music_level_6     " + m_links[ (int)MId_Level_6     ] + "\n" );
			f.Write( "music_finish      " + m_links[ (int)MId_Finish      ] + "\n" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play( MId track_id )
		{
			if( (uint)track_id >= (uint)MId_User )
				return;

			Audio_Track track = m_tracks[ m_links[ (int)track_id ] ];

			if( CRT._strcmpi( track.m_path, m_last ) != 0 )
			{
				m_last = track.m_path;

				Game_Audio audio = App.app.m_audio;

				if( audio != null )
				{
					if( m_stream != null )
					{
						m_stream.Stop();
						m_stream.Free();
						m_stream = null;
					}

					if( track.m_clip != null )
						m_stream = audio.Load_Music( track.m_clip );
					else
						m_stream = audio.Load_Music( m_last );

					if( m_stream != null )
					{
						// SHIPPED: the FMOD-era source plays at 1.0f, so the music volume option only applies after
						// it is changed. The shipped build called music->Play( m_last, m_volume_scale ) (still in the
						// source, commented out).
						m_stream.Play( 1.0f, true );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Volume( float volume )
		{
			m_volume       = (uint)volume;
			m_volume_scale = (float)m_volume / 10.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Track( string title, AudioClip clip )
		{
			if( m_count >= MAX_Audio_Track )
				return;

			m_tracks[ m_count ] = new Audio_Track();
			m_tracks[ m_count ].Set( title, clip );

			m_count++;
		}

		public void Add_Track( string title, string path )
		{
			if( m_count >= MAX_Audio_Track )
				return;

			m_tracks[ m_count ] = new Audio_Track();
			m_tracks[ m_count ].Set( title, path );

			m_count++;
		}
	}
}
