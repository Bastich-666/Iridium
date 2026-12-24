// --------------------------------------------------------------------------------------------------------------
// One sound and the AudioSources (channels) that play it.
//
// The rules are the shipped game's (DirectSound, JEng5):
//   - an effect or voice has 32 channels, music has one
//   - channel ANY (the default) plays on the next channel that isn't playing and stops all of them, while
//     Set_Volume / Set_Frequency / Playing act on the last channel played
//   - gain = volume ^ 2.5 (Game_Audio.Gain); the option sliders are on the mixer groups
//   - a channel keeps the frequency it was last given; frequency in Hz becomes AudioSource.pitch
// A channel's AudioSource is made the first time it is used.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Sound
	{
		public const int ANY          = 0xff;
		public const int MAX_CHANNELS = 32;

		public readonly AudioClip     m_clip;
		public readonly AudioSource[] m_sources;
		public int                    m_last = -1;		// the last channel played

		readonly Game_Audio m_audio;
		readonly Audio_Group m_group;
		readonly bool        m_music;					// one channel, restarted by every Play

		public Sound( Game_Audio audio, AudioClip clip, Audio_Group group )
		{
			m_audio   = audio;
			m_clip    = clip;
			m_group   = group;
			m_music   = group == Audio_Group.Music;
			m_sources = new AudioSource[ m_music ? 1 : MAX_CHANNELS ];
		}

		public string Name => m_clip.name;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		AudioSource Create( int channel )
		{
			if( m_sources[ channel ] == null )
			{
				m_sources[ channel ]      = m_audio.Create_Source( m_group );
				m_sources[ channel ].clip = m_clip;
			}

			return( m_sources[ channel ] );
		}

		int Free_Channel()
		{
			int first = ((m_last < 0) || (m_last >= m_sources.Length)) ? 0 : m_last;

			for( int i=0; i<m_sources.Length; i++ )
			{
				int c = (first + i) % m_sources.Length;

				if( (m_sources[ c ] == null) || !m_sources[ c ].isPlaying )
					return( c );
			}

			return( -1 );
		}

		// The channel meant by 'channel' for volume, frequency and Playing, or -1
		int Current( int channel )
		{
			if( m_music )
				return( 0 );

			if( channel == ANY )
				channel = m_last;

			return( ((channel >= 0) && (channel < m_sources.Length)) ? channel : -1 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play( float volume, bool loop, int channel = ANY )
		{
			if( m_music )
				channel = 0;
			else if( channel == ANY )
				channel = Free_Channel();

			if( (channel < 0) || (channel >= m_sources.Length) )
				return;

			m_last = channel;

			AudioSource src = Create( channel );

			src.Stop();
			src.volume = Game_Audio.Gain( volume );
			src.loop   = loop;
			src.time   = 0.0f;
			src.Play();
		}

		// Any channel outside the range (ANY) stops all of them
		public void Stop( int channel = ANY )
		{
			if( !m_music && (channel >= 0) && (channel < m_sources.Length) )
			{
				if( m_sources[ channel ] != null )
					m_sources[ channel ].Stop();

				return;
			}

			foreach( AudioSource src in m_sources )
				if( src != null )
					src.Stop();
		}

		public bool Playing( int channel = ANY )
		{
			int c = Current( channel );

			return( (c >= 0) && (m_sources[ c ] != null) && m_sources[ c ].isPlaying );
		}

		public void Set_Volume( float volume, int channel = ANY )
		{
			int c = Current( channel );

			if( (c >= 0) && (m_sources[ c ] != null) )
				m_sources[ c ].volume = Game_Audio.Gain( volume );
		}

		// Whole Hz, as the DirectSound call takes
		public void Set_Frequency( float freq, int channel = ANY )
		{
			int c = Current( channel );

			if( (c >= 0) && (m_clip.frequency > 0) )
				Create( c ).pitch = (float)(uint)freq / (float)m_clip.frequency;
		}

		public float Get_Frequency( int channel = ANY )
		{
			int c = Current( channel );

			if( c < 0 )
				return( 0.0f );

			if( m_sources[ c ] == null )
				return( m_clip.frequency );

			return( (float)(uint)(m_sources[ c ].pitch * (float)m_clip.frequency) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Removes the channels' AudioSources
		public void Free()
		{
			for( int i=0; i<m_sources.Length; i++ )
				if( m_sources[ i ] != null )
				{
					m_sources[ i ].Stop();
					Game_Audio.Destroy( m_sources[ i ] );
					m_sources[ i ] = null;
				}
		}
	}
}
