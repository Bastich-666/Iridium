// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: sound and voice wrappers
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
//
// SHIPPED: in the FMOD-era source (April 2023, after release) Play / Loop / Stop / Playing go straight to the
// Sound, which skips the per sample volume from samples.txt that SFX applies. SFX keeps the DirectSound
// signature (channel = 255 = FREE_CHANNEL), so the shipped build went through it, and these call SFX too.
// Set_Frequency has no SFX method and stays on the Sound.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.SFX_Types;
using static Iridium.VFX_Types;

namespace Iridium
{
	public partial class App
	{
		public void Play( SFX_Types snd, float volume, int channel = 255 )
		{
			if( snd < MAX_SFX_Types )
			{
				m_sounds.m_sfx[ (int)snd ].Play( volume, channel );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public bool Playing( SFX_Types snd, int channel = 255 )
		{
			if( snd < MAX_SFX_Types )
			{
				return( m_sounds.m_sfx[ (int)snd ].Playing( channel ) );
			}

			return( false );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Loop( SFX_Types snd, float volume, int channel = 255 )
		{
			if( snd < MAX_SFX_Types )
			{
				m_sounds.m_sfx[ (int)snd ].Loop( volume, channel );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Stop( SFX_Types snd, int channel = 255 )
		{
			if( snd < MAX_SFX_Types )
			{
				m_sounds.m_sfx[ (int)snd ].Stop( channel );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Set_Frequency( SFX_Types snd, uint frequency, int channel = 255 )
		{
			if( snd < MAX_SFX_Types )
			{
				m_sounds.m_sfx[ (int)snd ].m_sound.Set_Frequency( frequency, channel );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Apply_Volumes()
		{
			m_audio.Set_Volume( Audio_Group.Music,   m_music.m_volume_scale );
			m_audio.Set_Volume( Audio_Group.Effects, m_sfx_volume_scale );
			m_audio.Set_Volume( Audio_Group.Voice,   m_vfx_volume_scale );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Play_Voice( VFX_Types snd )
		{
			if( m_last_voice < MAX_VFX_Types )
				m_voice.Stop( m_last_voice );

			if( snd < MAX_VFX_Types )
				m_voice.Play( snd );

			m_last_voice = snd;

			Con( "Play_Voice: " + (int)snd );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Stop_Voice( VFX_Types snd )
		{
			if( snd < MAX_VFX_Types )
				m_voice.Stop( snd );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Play_Explosion( float volume )
		{
			m_explosion_volume += volume;
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Update_Explosions()
		{
			if( m_explosion_volume > 0 )
			{
				float vol;

				if( m_explosion_volume > 1.0f )
					vol = 1.0f;
				else
					vol = m_explosion_volume;

				switch( rand() % 4 )
				{
					case  0:    Play( SFX_Boom_1, vol );    break;
					case  1:    Play( SFX_Boom_2, vol );    break;
					case  2:    Play( SFX_Boom_3, vol );    break;
					case  3:    Play( SFX_Boom_4, vol );    break;
				}

				m_explosion_volume = 0.0f;
			}
		}
	}
}
