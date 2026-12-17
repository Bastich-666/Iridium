// --------------------------------------------------------------------------------------------------------------
// Port of Samples.h / Samples.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: General sample IO and control
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using static Iridium.SFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public enum SFX_Types
	{
		SFX_Welcome,

		SFX_Boom_1,
		SFX_Boom_2,
		SFX_Boom_3,
		SFX_Boom_4,
		SFX_Boom_Reactor,
		SFX_Player_Shot_1,
		SFX_Player_Shot_2,
		SFX_Player_Shot_3,
		SFX_Player_Shot_3_Cannon,
		SFX_Player_Rockets,
		SFX_Player_Missiles,
		SFX_Player_Overload,
		SFX_Player_Jump,
		SFX_NME_Shot_1,
		SFX_NME_Shot_2,
		SFX_NME_Shot_3,
		SFX_NME_Rockets,
		SFX_NME_Launcher,
		SFX_NME_Lockon,
		SFX_Credit,
		SFX_NME_Barrier,
		SFX_NME_Engine,
		SFX_Player_Turbo,
		SFX_NME_Homing_Mine,

		SFX_Menu_Move,
		SFX_Menu_Select,

		MAX_SFX_Types
	}

	// ==============================================================================================================
	public class SFX
	{
		public Sound m_sound;
		public float m_base_volume;

		public SFX()
		{
			m_sound       = null;
			m_base_volume = 1.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Base_Volume( float base_volume )
		{
			m_base_volume = base_volume;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( string filename, float base_volume )
		{
			Sound_System ss = App.app.m_jwin.Get_Sound_System();

			m_sound       = ss.Load( filename, SType.ST_2D );
			m_base_volume = base_volume;

			if( m_sound != null )
				return( true );

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( AudioClip clip, float base_volume )
		{
			Sound_System ss = App.app.m_jwin.Get_Sound_System();

			m_sound       = ss.Load( clip, SType.ST_2D );
			m_base_volume = base_volume;

			if( m_sound != null )
				return( true );

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play( float volume, int channel = 255 )
		{
			if( m_sound != null )
			{
				m_sound.Select_Channel( channel );
				m_sound.Play( volume * m_base_volume, false );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Loop( float volume, int channel = 255 )
		{
			if( m_sound != null )
			{
				m_sound.Select_Channel( channel );
				m_sound.Play( volume * m_base_volume, true );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop( int channel = 255 )
		{
			if( m_sound != null )
			{
				m_sound.Select_Channel( channel );
				m_sound.Stop();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Playing( int channel = 255 )
		{
			if( m_sound != null )
			{
				m_sound.Select_Channel( channel );
				return( m_sound.Playing() );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Volume( float volume, int channel = 255 )
		{
			if( m_sound != null )
			{
				m_sound.Select_Channel( channel );
				m_sound.Set_Volume( volume * m_base_volume );
			}
		}
	}

	// ==============================================================================================================
	public class Sounds
	{
		public string m_title_music;
		public string m_name_entry_music;
		public string m_completion_music;

		public SFX[]  m_sfx = new SFX[ (int)MAX_SFX_Types ];

		public Sounds()
		{
			for( int i=0; i<m_sfx.Length; i++ )
				m_sfx[ i ] = new SFX();

			m_title_music      = null;
			m_name_entry_music = null;
			m_completion_music = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// From the sample table (imported from samples.txt). The original Save (writing samples.txt back out for
		// the console sample editor) had no caller and is gone: edit volumes in the SampleTable asset.
		public void Init()
		{
			SampleTable table = GameData.Get().m_samples;

			m_title_music      = table.m_title_music;
			m_name_entry_music = table.m_name_entry_music;
			m_completion_music = table.m_completion_music;

			foreach( SampleTable.Entry e in table.m_samples )
			{
				if( !m_sfx[ (int)e.m_type ].Load( e.m_clip, e.m_volume ) )
					App.Error( true, "Unable to load sample \"" + e.m_name + "\"\n" );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop_All()
		{
			for( uint i=0; i<(uint)MAX_SFX_Types; i++ )
				m_sfx[ i ].Stop();
		}
	}
}
