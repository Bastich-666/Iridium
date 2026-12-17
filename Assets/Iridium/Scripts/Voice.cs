// --------------------------------------------------------------------------------------------------------------
// Port of Voice.h / Voice.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Voice set IO and control
// --------------------------------------------------------------------------------------------------------------

using static Iridium.VFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public enum VFX_Types
	{
//		VFX_Get_Ready,
//		VFX_Game_Over,
//		VFX_Entering_Shop,
//		VFX_Shields_Down,
//		VFX_Warning,
//		VFX_Speedup,
//		VFX_Rear_Shot,
//		VFX_Diagonal_Shot,
//		VFX_Blasters,
//		VFX_Shields,
//		VFX_Rockets,
//		VFX_Plasma,
//		VFX_Missiles,
//		VFX_Lasers,
//		VFX_Orb,
//		VFX_Rocket_Pod,
//		VFX_Missile_Pod,
//		VFX_Laser_Pod,

		VFX_Alien_presence_deteced,				// not used yet
		VFX_Blasters_available,
		VFX_Blasters_purchased,
		VFX_Blasters_upgraded,
		VFX_Diagonal_shot_available,
		VFX_Diagonal_shot_purchased,
		VFX_Diagonal_shot_upgraded,
		VFX_Entering_shop,
		VFX_Extra_life,
		VFX_Fully_charged,
		VFX_Game_over,
		VFX_Get_ready,
		VFX_Health_restored,
		VFX_Incoming_targets,					// not used yet
		VFX_Laser_cannon_available,
		VFX_Laser_cannon_purchased,
		VFX_Laser_cannon_upgraded,
		VFX_Lasers_available,
		VFX_Lasers_purchased,
		VFX_Lasers_upgraded,
		VFX_Level_complete,
		VFX_Misiles_available,
		VFX_Misiles_purchased,
		VFX_Misiles_upgraded,
		VFX_Missile_pod_available,
		VFX_Missile_pod_purchased,
		VFX_Missile_pod_upgraded,
		VFX_New_items_unlocked,					// not used yet
		VFX_Not_enough_credits,

		VFX_Orb_available,
		VFX_Orb_purchased,
		VFX_Orb_upgraded,
		VFX_Outrun_blast_wave,					// not used yet
		VFX_Plasma_available,
		VFX_Plasma_purchased,
		VFX_Plasma_upgraded,
		VFX_Proceed_to_exit,
		VFX_Proceed_with_caution,				// not used yet
		VFX_Rear_shot_available,
		VFX_Rear_shot_purchased,
		VFX_Rear_shot_upgraded,
		VFX_Rocket_pod_available,
		VFX_Rocket_pod_purchased,
		VFX_Rocket_pod_upgraded,
		VFX_Rockets_available,
		VFX_Rockets_purchased,
		VFX_Rockets_upgraded,
		VFX_Shields_available,
		VFX_Shields_down,
		VFX_Shields_purchased,
		VFX_Shields_up,
		VFX_Shields_upgraded,
		VFX_Speed_up_available,
		VFX_Speed_up_purchased,
		VFX_Speed_up_upgraded,
//		VFX_System_upgraded,
		VFX_Unidentified_signals_detected,		// not used yet
//		VFX_Upgrade_purchased,					// not used yet
		VFX_Warning,
//		VFX_Weapon_cool_down,					// not used yet
//		VFX_Weapon_overcharged,					// not used yet
//		VFX_Weapon_overload,					// not used yet
		VFX_Game_Saved,

		MAX_VFX_Types
	}

	// ==============================================================================================================
	public class Voice_Bank
	{
		public string  m_name;
		public Sound[] m_speach = new Sound[ (int)MAX_VFX_Types ];

		public Voice_Bank()
		{
			m_name = null;

			for( uint i=0; i<(uint)MAX_VFX_Types; i++ )
			{
				m_speach[ i ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// From the voice table (imported from voices.txt). Slots without a clip stay null, as in the original.
		public void Load( VoiceTable.Bank bank )
		{
			Sound_System ss = App.app.m_jwin.Get_Sound_System();

			m_name = bank.m_name;

			for( int i=0; i<(int)MAX_VFX_Types; i++ )
			{
				if( (bank.m_clips == null) || (i >= bank.m_clips.Length) || (bank.m_clips[ i ] == null) )
					continue;

				m_speach[ i ] = ss.Load( bank.m_clips[ i ], SType.ST_2D );

				if( m_speach[ i ] == null )
					App.Error( true, "Voice bank failed to load sample: " + bank.m_clips[ i ].name + " \n" );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop_All()
		{
			for( uint i=0; i<(uint)MAX_VFX_Types; i++ )
			{
				m_speach[ i ].Stop_All();
			}
		}
	}

	// ==============================================================================================================
	public class Voice
	{
		public uint         m_num_banks, m_selected;
		public Voice_Bank[] m_banks;
		public Voice_Bank   m_active;

		public Voice()
		{
			m_num_banks = 0;
			m_active    = null;
			m_selected  = 0xffffffff;
			m_banks     = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			VoiceTable table = GameData.Get().m_voices;
			uint       i;

			m_num_banks = (uint)table.m_banks.Length;

			m_banks = new Voice_Bank[ m_num_banks ];

			for( i=0; i<m_num_banks; i++ )
			{
				m_banks[ i ] = new Voice_Bank();
				m_banks[ i ].Load( table.m_banks[ i ] );
			}

			Set_Bank( 0 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Bank( uint bank )
		{
			if( bank < m_num_banks )
			{
				m_selected = bank;
				m_active   = m_banks[ m_selected ];
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play( VFX_Types sample )
		{
			if( m_active != null )
			{
				Sound vfx = m_active.m_speach[ (int)sample ];

				// SHIPPED: the source calls Play( volume, 0 ) where 0 is the FMOD loop flag. In the DirectSound
				// build that argument was the channel, so voices always play on channel 0.
				vfx.Select_Channel( 0 );
				vfx.Play( App.app.m_vfx_volume_scale, false );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop( VFX_Types sample )
		{
			Sound vfx = m_active.m_speach[ (int)sample ];

			vfx.Select_Channel( 0 );
			vfx.Stop();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Playing( VFX_Types sample )
		{
			Sound vfx = m_active.m_speach[ (int)sample ];

			vfx.Select_Channel( 0 );

			return( vfx.Playing() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop_All()
		{
			m_active.Stop_All();
		}
	}
}
