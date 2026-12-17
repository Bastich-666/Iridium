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
		public void Load_Sample( CFile file, VFX_Types sample )
		{
			string       buf;
			Sound_System ss;

			ss = App.app.m_jwin.Get_Sound_System();

			if( file.Get_Line( out buf, 256 ) != 0 )
			{
				m_speach[ (int)sample ] = ss.Load( buf, SType.ST_2D );

				if( m_speach[ (int)sample ] == null )
					App.Error( true, "Voice bank failed to load sample: " + buf + " \n" );
			}
			else
				App.Error( true, "Voice bank file IO short? - " + file.Get_Filename() + " \n" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load( CFile file )
		{
			string buf;

			if( file.Get_Line( out buf, 256 ) != 0 )
			{
				m_name = buf;
			}

			Load_Sample( file, VFX_Alien_presence_deteced        );
			Load_Sample( file, VFX_Blasters_available            );
			Load_Sample( file, VFX_Blasters_purchased            );
			Load_Sample( file, VFX_Blasters_upgraded             );
			Load_Sample( file, VFX_Diagonal_shot_available       );
			Load_Sample( file, VFX_Diagonal_shot_purchased       );
			Load_Sample( file, VFX_Diagonal_shot_upgraded        );
			Load_Sample( file, VFX_Entering_shop                 );
			Load_Sample( file, VFX_Extra_life                    );
			Load_Sample( file, VFX_Fully_charged                 );
			Load_Sample( file, VFX_Game_over                     );
			Load_Sample( file, VFX_Get_ready                     );
			Load_Sample( file, VFX_Health_restored               );
			Load_Sample( file, VFX_Incoming_targets              );
			Load_Sample( file, VFX_Laser_cannon_available        );
			Load_Sample( file, VFX_Laser_cannon_purchased        );
			Load_Sample( file, VFX_Laser_cannon_upgraded         );
			Load_Sample( file, VFX_Lasers_available              );
			Load_Sample( file, VFX_Lasers_purchased              );
			Load_Sample( file, VFX_Lasers_upgraded               );
			Load_Sample( file, VFX_Level_complete                );
			Load_Sample( file, VFX_Misiles_available             );
			Load_Sample( file, VFX_Misiles_purchased             );
			Load_Sample( file, VFX_Misiles_upgraded              );
			Load_Sample( file, VFX_Missile_pod_available         );
			Load_Sample( file, VFX_Missile_pod_purchased         );
			Load_Sample( file, VFX_Missile_pod_upgraded          );
			Load_Sample( file, VFX_New_items_unlocked            );
			Load_Sample( file, VFX_Not_enough_credits            );
			Load_Sample( file, VFX_Orb_available                 );
			Load_Sample( file, VFX_Orb_purchased                 );
			Load_Sample( file, VFX_Orb_upgraded                  );
			Load_Sample( file, VFX_Outrun_blast_wave             );
			Load_Sample( file, VFX_Plasma_available              );
			Load_Sample( file, VFX_Plasma_purchased              );
			Load_Sample( file, VFX_Plasma_upgraded               );
			Load_Sample( file, VFX_Proceed_to_exit               );
			Load_Sample( file, VFX_Proceed_with_caution          );
			Load_Sample( file, VFX_Rear_shot_available           );
			Load_Sample( file, VFX_Rear_shot_purchased           );
			Load_Sample( file, VFX_Rear_shot_upgraded            );
			Load_Sample( file, VFX_Rocket_pod_available          );
			Load_Sample( file, VFX_Rocket_pod_purchased          );
			Load_Sample( file, VFX_Rocket_pod_upgraded           );
			Load_Sample( file, VFX_Rockets_available             );
			Load_Sample( file, VFX_Rockets_purchased             );
			Load_Sample( file, VFX_Rockets_upgraded              );
			Load_Sample( file, VFX_Shields_available             );
			Load_Sample( file, VFX_Shields_down                  );
			Load_Sample( file, VFX_Shields_purchased             );
			Load_Sample( file, VFX_Shields_up                    );
			Load_Sample( file, VFX_Shields_upgraded              );
			Load_Sample( file, VFX_Speed_up_available            );
			Load_Sample( file, VFX_Speed_up_purchased            );
			Load_Sample( file, VFX_Speed_up_upgraded             );
//			Load_Sample( file, VFX_System_upgraded               );
			Load_Sample( file, VFX_Unidentified_signals_detected );
//			Load_Sample( file, VFX_Upgrade_purchased             );
			Load_Sample( file, VFX_Warning                       );
//			Load_Sample( file, VFX_Weapon_cool_down              );
//			Load_Sample( file, VFX_Weapon_overcharged            );
//			Load_Sample( file, VFX_Weapon_overload               );
			Load_Sample( file, VFX_Game_Saved                    );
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
			CFile f = new CFile();

			if( !f.Load( "data/voices.txt" ) )
			{
				App.Error( true, "Faild to open voices database file!\n" );
			}

			string buf;
			uint   i;

			f.Get_Line( out buf, 256 );
			m_num_banks = (uint)CRT.atoi( buf );

			m_banks = new Voice_Bank[ m_num_banks ];

			for( i=0; i<m_num_banks; i++ )
			{
				m_banks[ i ] = new Voice_Bank();
				m_banks[ i ].Load( f );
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
