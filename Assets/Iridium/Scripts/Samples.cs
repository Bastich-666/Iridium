// --------------------------------------------------------------------------------------------------------------
// Port of Samples.h / Samples.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: General sample IO and control
// --------------------------------------------------------------------------------------------------------------

using System.IO;
using System.Text;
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
		Config m_cfg;

		void Setup_Sample( SFX_Types a, string b )
		{
			Param  param;
			string fname;
			float  vol;

			param = m_cfg.Find( b );

			if( param != null )
			{
				vol   = param.Get_Float( 0 );
				fname = param.Get_String( 1 );

				if( !m_sfx[ (int)a ].Load( fname, vol ) )
					App.Error( true, "Unable to load sample \"" + b + "\"\n" );
			}
			else
			{
				App.Error( true, "Unable to find sample parameter \"" + b + "\"\n" );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			Config cfg = new Config();
			Param  param;

			if( !cfg.Load( "data/samples.txt" ) )
				App.Error( true, "Faild to open samples database file!\n" );

			// Setup filename links for the OGG playback
			param = cfg.Find( "Music-Title" );
			if( param != null )
				m_title_music = param.m_data;

			param = cfg.Find( "Music-Name_Entry" );
			if( param != null )
				m_name_entry_music = param.m_data;

			param = cfg.Find( "Music-Completion" );
			if( param != null )
				m_completion_music = param.m_data;

			// Read and load file files
			m_cfg = cfg;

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

			m_cfg = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		StringBuilder m_out;

		void Write_Parameter( SFX_Types a, string b )
		{
			// _splitpath_s: file name without folder or extension
			string fname = Path.GetFileNameWithoutExtension( m_sfx[ (int)a ].m_sound.Get_Filename() );

			m_out.Append( b + " { " + m_sfx[ (int)a ].m_base_volume.ToString( "F2", System.Globalization.CultureInfo.InvariantCulture ) + " \"" + fname + ".wav\" }\n" );
		}

		// Console sample editor only. The original writes data/samples.txt next to the exe; the port writes it
		// to the user data folder (the shipped data is read only).
		public void Save()
		{
			string filename = JEng.Disk_Path( "data/samples.txt" );

			m_out = new StringBuilder();

//			Write_Parameter( SFX_Welcome,				"Welcome"               );		// Use_Welcome_Sample is not defined

			Write_Parameter( SFX_Boom_1,                "Boom_1"                );
			Write_Parameter( SFX_Boom_2,                "Boom_2"                );
			Write_Parameter( SFX_Boom_3,                "Boom_3"                );
			Write_Parameter( SFX_Boom_4,                "Boom_4"                );
			Write_Parameter( SFX_Boom_Reactor,          "Boom_Reactor"          );

			Write_Parameter( SFX_Player_Shot_1,         "Player_Shot_1"         );
			Write_Parameter( SFX_Player_Shot_2,         "Player_Shot_2"         );
			Write_Parameter( SFX_Player_Shot_3,         "Player_Shot_3"         );
			Write_Parameter( SFX_Player_Shot_3_Cannon,  "Player_Shot_3_Cannon"  );
			Write_Parameter( SFX_Player_Rockets,        "Player_Rockets"        );
			Write_Parameter( SFX_Player_Missiles,       "Player_Missiles"       );
			Write_Parameter( SFX_Player_Overload,       "Player_Overload"       );
			Write_Parameter( SFX_Player_Jump,           "Player_Jump"           );
			Write_Parameter( SFX_Player_Turbo,          "player_turbo"          );

			Write_Parameter( SFX_NME_Shot_1,            "NME_Shot_1"            );
			Write_Parameter( SFX_NME_Shot_2,            "NME_Shot_2"            );
			Write_Parameter( SFX_NME_Shot_3,            "NME_Shot_3"            );
			Write_Parameter( SFX_NME_Rockets,           "NME_Rockets"           );
			Write_Parameter( SFX_NME_Launcher,          "NME_Launcher"          );
			Write_Parameter( SFX_NME_Lockon,            "NME_Lockon"            );
			Write_Parameter( SFX_NME_Homing_Mine,       "NME_homing_mine"       );
			Write_Parameter( SFX_NME_Engine,            "NME_Engine"            );
			Write_Parameter( SFX_NME_Barrier,           "NME_Barrier"           );

			Write_Parameter( SFX_Credit,                "Credit"                );

			Write_Parameter( SFX_Menu_Move,             "Menu_Move"             );
			Write_Parameter( SFX_Menu_Select,           "Menu_Select"           );

			try
			{
				Directory.CreateDirectory( Path.GetDirectoryName( filename ) );
				File.WriteAllBytes( filename, CFile.s_enc.GetBytes( m_out.ToString() ) );
			}
			catch( System.Exception )
			{
			}

			m_out = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop_All()
		{
			for( uint i=0; i<(uint)MAX_SFX_Types; i++ )
				m_sfx[ i ].Stop();
		}
	}
}
