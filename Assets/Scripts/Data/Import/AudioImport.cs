// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original samples.txt, voices.txt and music.txt readers, moved here from
// Samples.cs (Sounds::Init / Setup_Sample), Voice.cs (Voice::Init, Voice_Bank::Load / Load_Sample) and
// MusicHandler.cs (the music.txt part of Music_Handler::Init). Where the original loaded a sound, the
// import looks up the project AudioClip with the same path rules (the original loader): "data/sounds/" +
// name for samples and voices, the raw path for music.
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEngine;
using static Iridium.SFX_Types;
using static Iridium.VFX_Types;
using static Iridium.MId;

namespace Iridium
{
	public static class AudioImport
	{
		static AudioClip Clip( string path )
		{
			return( Game_Files.Get_Asset( path ) as AudioClip );
		}

		// ==========================================================================================================
		// Samples (Sounds::Init)
		// ==========================================================================================================
		static Config                    m_cfg;
		static List<SampleTable.Entry>   m_samples;

		static void Setup_Sample( SFX_Types a, string b )
		{
			Param  param;
			string fname;
			float  vol;

			param = m_cfg.Find( b );

			if( param != null )
			{
				vol   = param.Get_Float( 0 );
				fname = param.Get_String( 1 );

				SampleTable.Entry e = new SampleTable.Entry();

				e.m_type   = a;
				e.m_name   = b;
				e.m_volume = vol;
				e.m_clip   = Clip( "data/sounds/" + fname );

				if( e.m_clip == null )
					App.Error( true, "Unable to load sample \"" + b + "\"\n" );

				m_samples.Add( e );
			}
			else
			{
				App.Error( true, "Unable to find sample parameter \"" + b + "\"\n" );
			}
		}

		public static void Load_Samples( SampleTable table )
		{
			Config cfg = new Config();
			Param  param;

			if( !cfg.Load( "data/samples.txt" ) )
				App.Error( true, "Faild to open samples database file!\n" );

			table.m_title_music      = null;
			table.m_name_entry_music = null;
			table.m_completion_music = null;

			// Setup filename links for the OGG playback
			param = cfg.Find( "Music-Title" );
			if( param != null )
				table.m_title_music = param.m_data;

			param = cfg.Find( "Music-Name_Entry" );
			if( param != null )
				table.m_name_entry_music = param.m_data;

			param = cfg.Find( "Music-Completion" );
			if( param != null )
				table.m_completion_music = param.m_data;

			// Read and load file files
			m_cfg     = cfg;
			m_samples = new List<SampleTable.Entry>();

	//			Setup_Sample( SFX_Welcome,				  "Welcome"               );		// Use_Welcome_Sample is not defined
			Setup_Sample( SFX_Boom_1,				  "Boom_1"                );
			Setup_Sample( SFX_Boom_2,				  "Boom_2"                );
			Setup_Sample( SFX_Boom_3,				  "Boom_3"                );
			Setup_Sample( SFX_Boom_4,				  "Boom_4"                );
			Setup_Sample( SFX_Boom_Reactor,           "Boom_Reactor"          );
			Setup_Sample( SFX_Player_Shot_1,		  "Player_Shot_1"         );
			Setup_Sample( SFX_Player_Shot_2,		  "Player_Shot_2"         );
			Setup_Sample( SFX_Player_Shot_3,		  "Player_Shot_3"         );
			Setup_Sample( SFX_Player_Shot_3_Cannon,   "Player_Shot_3_Cannon"  );
			Setup_Sample( SFX_Player_Rockets,		  "Player_Rockets"        );
			Setup_Sample( SFX_Player_Missiles,		  "Player_Missiles"       );
			Setup_Sample( SFX_Player_Overload,        "Player_Overload"       );
			Setup_Sample( SFX_Player_Jump,            "Player_Jump"           );
			Setup_Sample( SFX_Player_Turbo,           "player_turbo"          );
			Setup_Sample( SFX_NME_Shot_1,			  "NME_Shot_1"            );
			Setup_Sample( SFX_NME_Shot_2,			  "NME_Shot_2"            );
			Setup_Sample( SFX_NME_Shot_3,			  "NME_Shot_3"            );
			Setup_Sample( SFX_NME_Rockets,			  "NME_Rockets"           );
			Setup_Sample( SFX_NME_Launcher,			  "NME_Launcher"          );
			Setup_Sample( SFX_NME_Lockon,             "NME_Lockon"            );
			Setup_Sample( SFX_NME_Homing_Mine,        "NME_homing_mine"       );
			Setup_Sample( SFX_NME_Engine,             "NME_Engine"            );
			Setup_Sample( SFX_NME_Barrier,            "NME_Barrier"           );
			Setup_Sample( SFX_Credit,				  "Credit"                );
			Setup_Sample( SFX_Menu_Move,              "Menu_Move"             );
			Setup_Sample( SFX_Menu_Select,            "Menu_Select"           );

			table.m_samples = m_samples.ToArray();

			m_cfg     = null;
			m_samples = null;
		}

		// ==========================================================================================================
		// Voices (Voice::Init, Voice_Bank::Load, Voice_Bank::Load_Sample)
		// ==========================================================================================================
		static void Load_Sample( CFile file, VoiceTable.Bank bank, VFX_Types sample )
		{
			string buf;

			if( file.Get_Line( out buf, 256 ) != 0 )
			{
				bank.m_clips[ (int)sample ] = Clip( "data/sounds/" + buf );

				if( bank.m_clips[ (int)sample ] == null )
					App.Error( true, "Voice bank failed to load sample: " + buf + " \n" );
			}
			else
				App.Error( true, "Voice bank file IO short? - " + file.Get_Filename() + " \n" );
		}

		static void Load_Bank( CFile file, VoiceTable.Bank bank )
		{
			string buf;

			if( file.Get_Line( out buf, 256 ) != 0 )
			{
				bank.m_name = buf;
			}

			Load_Sample( file, bank, VFX_Alien_presence_deteced        );
			Load_Sample( file, bank, VFX_Blasters_available            );
			Load_Sample( file, bank, VFX_Blasters_purchased            );
			Load_Sample( file, bank, VFX_Blasters_upgraded             );
			Load_Sample( file, bank, VFX_Diagonal_shot_available       );
			Load_Sample( file, bank, VFX_Diagonal_shot_purchased       );
			Load_Sample( file, bank, VFX_Diagonal_shot_upgraded        );
			Load_Sample( file, bank, VFX_Entering_shop                 );
			Load_Sample( file, bank, VFX_Extra_life                    );
			Load_Sample( file, bank, VFX_Fully_charged                 );
			Load_Sample( file, bank, VFX_Game_over                     );
			Load_Sample( file, bank, VFX_Get_ready                     );
			Load_Sample( file, bank, VFX_Health_restored               );
			Load_Sample( file, bank, VFX_Incoming_targets              );
			Load_Sample( file, bank, VFX_Laser_cannon_available        );
			Load_Sample( file, bank, VFX_Laser_cannon_purchased        );
			Load_Sample( file, bank, VFX_Laser_cannon_upgraded         );
			Load_Sample( file, bank, VFX_Lasers_available              );
			Load_Sample( file, bank, VFX_Lasers_purchased              );
			Load_Sample( file, bank, VFX_Lasers_upgraded               );
			Load_Sample( file, bank, VFX_Level_complete                );
			Load_Sample( file, bank, VFX_Misiles_available             );
			Load_Sample( file, bank, VFX_Misiles_purchased             );
			Load_Sample( file, bank, VFX_Misiles_upgraded              );
			Load_Sample( file, bank, VFX_Missile_pod_available         );
			Load_Sample( file, bank, VFX_Missile_pod_purchased         );
			Load_Sample( file, bank, VFX_Missile_pod_upgraded          );
			Load_Sample( file, bank, VFX_New_items_unlocked            );
			Load_Sample( file, bank, VFX_Not_enough_credits            );
			Load_Sample( file, bank, VFX_Orb_available                 );
			Load_Sample( file, bank, VFX_Orb_purchased                 );
			Load_Sample( file, bank, VFX_Orb_upgraded                  );
			Load_Sample( file, bank, VFX_Outrun_blast_wave             );
			Load_Sample( file, bank, VFX_Plasma_available              );
			Load_Sample( file, bank, VFX_Plasma_purchased              );
			Load_Sample( file, bank, VFX_Plasma_upgraded               );
			Load_Sample( file, bank, VFX_Proceed_to_exit               );
			Load_Sample( file, bank, VFX_Proceed_with_caution          );
			Load_Sample( file, bank, VFX_Rear_shot_available           );
			Load_Sample( file, bank, VFX_Rear_shot_purchased           );
			Load_Sample( file, bank, VFX_Rear_shot_upgraded            );
			Load_Sample( file, bank, VFX_Rocket_pod_available          );
			Load_Sample( file, bank, VFX_Rocket_pod_purchased          );
			Load_Sample( file, bank, VFX_Rocket_pod_upgraded           );
			Load_Sample( file, bank, VFX_Rockets_available             );
			Load_Sample( file, bank, VFX_Rockets_purchased             );
			Load_Sample( file, bank, VFX_Rockets_upgraded              );
			Load_Sample( file, bank, VFX_Shields_available             );
			Load_Sample( file, bank, VFX_Shields_down                  );
			Load_Sample( file, bank, VFX_Shields_purchased             );
			Load_Sample( file, bank, VFX_Shields_up                    );
			Load_Sample( file, bank, VFX_Shields_upgraded              );
			Load_Sample( file, bank, VFX_Speed_up_available            );
			Load_Sample( file, bank, VFX_Speed_up_purchased            );
			Load_Sample( file, bank, VFX_Speed_up_upgraded             );
//			Load_Sample( file, bank, VFX_System_upgraded               );
			Load_Sample( file, bank, VFX_Unidentified_signals_detected );
//			Load_Sample( file, bank, VFX_Upgrade_purchased             );
			Load_Sample( file, bank, VFX_Warning                       );
//			Load_Sample( file, bank, VFX_Weapon_cool_down              );
//			Load_Sample( file, bank, VFX_Weapon_overcharged            );
//			Load_Sample( file, bank, VFX_Weapon_overload               );
			Load_Sample( file, bank, VFX_Game_Saved                    );
		}

		public static void Load_Voices( VoiceTable table )
		{
			CFile f = new CFile();

			if( !f.Load( "data/voices.txt" ) )
			{
				App.Error( true, "Faild to open voices database file!\n" );
			}

			string buf;
			uint   i, num_banks;

			f.Get_Line( out buf, 256 );
			num_banks = (uint)CRT.atoi( buf );

			table.m_banks = new VoiceTable.Bank[ num_banks ];

			for( i=0; i<num_banks; i++ )
			{
				table.m_banks[ i ]         = new VoiceTable.Bank();
				table.m_banks[ i ].m_clips = new AudioClip[ (int)MAX_VFX_Types ];

				Load_Bank( f, table.m_banks[ i ] );
			}
		}

		// ==========================================================================================================
		// Music (the music.txt part of Music_Handler::Init)
		// ==========================================================================================================
		public static void Load_Music( MusicTable table )
		{
			CFile f = new CFile();

			if( !f.Load( "data/music.txt" ) )
				App.Error( true, "Unable to open base music list!\n" );

			uint   i;
			string title, path;

			table.m_tracks = new MusicTable.Track[ (int)MId_User ];

			for( i=0; i<(uint)MId_User; i++ )
			{
				f.Get_String( out title, 256 );
				f.Get_String( out path, 256 );

				table.m_tracks[ i ]         = new MusicTable.Track();
				table.m_tracks[ i ].m_title = title;
				table.m_tracks[ i ].m_clip  = Clip( path );

				if( table.m_tracks[ i ].m_clip == null )
					App.Error( true, "Unable to find music track \"" + path + "\"\n" );
			}
		}
	}
}

#endif
