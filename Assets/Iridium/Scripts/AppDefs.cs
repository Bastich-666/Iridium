// --------------------------------------------------------------------------------------------------------------
// Port of the enums and defines from App.h and Object.h
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
//
// The C++ enums are unscoped, so files use "using static Iridium.IMode;" etc. to keep the original spelling.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	// ==============================================================================================================
	// App.h
	// ==============================================================================================================
	public enum IMode
	{
		C_Title,
		C_Main_Menu,
		C_Define_Key,
		C_Define_Input,
		C_Instructions,
		C_Story,
		C_Backers,
		C_Hiscores_Normal,
		C_Hiscores_Hard,
		C_Hiscores_Nightmare,
		C_Hiscores_Speed_1,
		C_Hiscores_Speed_2,
		C_Hiscores_Speed_3,
		C_Hiscores_Speed_4,
		C_Hiscores_Speed_5,
		C_Hiscores_Speed_6,
		// Steam_Integration modes (C_Leaderboard_*, C_Overlay_Open) are out of scope
		C_Name_Entry,
		C_Credits,

		C_Level_Intro,
		C_Get_Ready,

		C_Active,
		C_Die,
		C_Delay,
		C_Dead,
		C_Shop,
		C_Complete,
		C_Quit
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public enum GFX_Types
	{
		GFX_Background_Nebula,
		GFX_Background_Blob,
		GFX_Background_Stars,
		GFX_Background_Objects,

		GFX_Score,
		GFX_Lives,

		GFX_Ugd_Cash,
		GFX_Ugd_Bkg,
		GFX_Ugd_Panel,
		GFX_Ugd_Hilight,
		GFX_Ugd_Level,
		GFX_Ugd_Progress,
		GFX_Ugd_Icons,
		GFX_Ugd_Flash,

		GFX_Stats,

		GFX_Title,
		GFX_Menu_Buttons,
		GFX_Menu_Buttons_Wide,
		GFX_Menu_Background,
		GFX_Menu_Value,
		GFX_Black,
		GFX_Directions,
		GFX_Game_Over,
		GFX_Name_Entry_Background,
		GFX_Name_Entry_L1,
		GFX_Name_Entry_L3,

		// Demo_Version only: GFX_Demo_Complete, GFX_Demo_Complete_Bkg

		GFX_High_Score_Top,
		GFX_High_Score_Hilight,

		GFX_Player_Jets,
		GFX_Player_X360,
		GFX_Player_Y360,
		GFX_Player_Blaster,
		GFX_Player_Plasama,
		GFX_Player_Laser,
		GFX_Player_Rocket,
		GFX_Player_Orb,
		GFX_Player_OutRig,
		GFX_Player_Beam,
		GFX_Player_Enterance,

		// NME Craft direct index so these need to be a sequential craft type list
		GFX_NME_Scorpion,
		GFX_NME_GreenViper,
		GFX_NME_Vulkron,
		GFX_NME_PacFlyer,
		GFX_NME_ScorpionRazzor,
		GFX_NME_Stripper,

		GFX_NME_StarBlade,
		GFX_NME_CYD_Spinner,
		GFX_NME_AngelSpark,
		GFX_NME_Brooder,
		GFX_NME_Carper,
		GFX_NME_SpinSquid,

		GFX_NME_DeathBride,
		GFX_NME_DestroyerDrone,
		GFX_NME_Donny,
		GFX_NME_Drammer,
		GFX_NME_Fizzer,
		GFX_NME_Nork,

		GFX_NME_FlyingGrazer,
		GFX_NME_GroundScout,
		GFX_NME_Hizzorsaur,
		GFX_NME_Jerry,
		GFX_NME_KarStinger,
		GFX_NME_YellowTorpedo,

		GFX_NME_Krak,
		GFX_NME_OceanScout,
		GFX_NME_OctoRan,
		GFX_NME_Pulsar,
		GFX_NME_Quadopper,
		GFX_NME_Vixx_Orton,

		GFX_NME_QuadSquire,
		GFX_NME_RingScorn,
		GFX_NME_RojanZipper,
		GFX_NME_Vulcar,
		GFX_NME_Hoarder,
		GFX_NME_Shelley,

		GFX_NME_Asteroid,
		GFX_NME_Asteroid_2,
		GFX_NME_Asteroid_3,

		// NME Misc
		GFX_NME_Engine,
		GFX_NME_Engine2,
		GFX_NME_Pusher,
		GFX_NME_Pusher2,
		GFX_NME_Shot,
		GFX_NME_Laser_Wall,

		// NME Weapons
		GFX_NME_OrbOrange,
		GFX_NME_OrbSilver,

		// Silo
		GFX_NME_Silo,
		GFX_NME_Silo_b,
		GFX_NME_Silo2,
		GFX_NME_Silo2_b,

		// Ground turrets
		GFX_NME_Turret_Single,
		GFX_NME_Turret_Double,
		GFX_NME_Turret_Triple,
		GFX_NME_Turret_Gatling,
		GFX_NME_Turret_Up,
		GFX_NME_Turret_Down,
		GFX_NME_Turret_Left,
		GFX_NME_Turret_Right,

		// Assembly turrets
		GFX_NME_Turret_Single_b,
		GFX_NME_Turret_Double_b,
		GFX_NME_Turret_Triple_b,
		GFX_NME_Turret_Gatling_b,
		GFX_NME_Turret_Up_b,
		GFX_NME_Turret_Down_b,
		GFX_NME_Turret_Left_b,
		GFX_NME_Turret_Right_b,

		// Ground Launcher
		GFX_NME_Homer_Back,
		GFX_NME_Homer_Back2,
		GFX_NME_Homer_Back3,

		// Assembly Launcher
		GFX_NME_Homer_Back_b,
		GFX_NME_Homer_Back2_b,
		GFX_NME_Homer_Back3_b,

		// Ground Launcher Overlay
		GFX_NME_Pilon,
		GFX_NME_Pilon2,
		GFX_NME_Pilon3,

		// Assembly Launcher Overlay
		GFX_NME_Pilon_b,
		GFX_NME_Pilon2_b,
		GFX_NME_Pilon3_b,

		// NME Mine direct index so these need to be a sequential mine type list
		GFX_NME_Mines,
		GFX_NME_Mines_Homing,
		GFX_NME_Mines_Metal_Sphere,

		// NME Greeble bits
		GFX_NME_Greeble,
		GFX_NME_Greeble2,

		// Rockets!!!
		GFX_NME_Rocket,
		GFX_NME_Rocket2,
		GFX_NME_Rocket3,
		GFX_NME_Rocket4,

		GFX_Shield,
		GFX_Shield_Back,

		GFX_Shockwave,

		GFX_Glow,
		GFX_Glow_Back,

		GFX_Bonus,

		GFX_Explosion,
		GFX_Explosion_Back,

		GFX_Smoke,
		GFX_Smoke_Back,

		GFX_Overlay_Edge,
		GFX_Overlay_Highlight,

		GFX_Preview_Bkg,
		GFX_Preview_Top,
		GFX_Preview_Bottom,

		GFX_Shop_Bkg,
		GFX_Shop_Levels,

		GFX_NME_EXTRAS_01_SHADOW,
		GFX_NME_EXTRAS_02_SHADOW,
		GFX_NME_EXTRAS_03_SHADOW,
		GFX_NME_EXTRAS_04_SHADOW,
		GFX_NME_EXTRAS_05_SHADOW,
		GFX_NME_EXTRAS_06_SHADOW,
		GFX_NME_EXTRAS_07_SHADOW,
		GFX_NME_EXTRAS_08_SHADOW,
		GFX_NME_EXTRAS_09_SHADOW,
		GFX_NME_EXTRAS_10_SHADOW,
		GFX_NME_EXTRAS_11_SHADOW,
		GFX_NME_EXTRAS_12_SHADOW,
		GFX_NME_EXTRAS_13_SHADOW,
		GFX_NME_EXTRAS_14_SHADOW,
		GFX_NME_EXTRAS_15_SHADOW,
		GFX_NME_EXTRAS_16_SHADOW,
		GFX_NME_EXTRAS_17_SHADOW,
		GFX_NME_EXTRAS_18_SHADOW,
		GFX_NME_EXTRAS_19_SHADOW,
		GFX_NME_EXTRAS_20_SHADOW,
		GFX_NME_EXTRAS_21_SHADOW,
		GFX_NME_EXTRAS_22_SHADOW,
		GFX_NME_EXTRAS_23_SHADOW,
		GFX_NME_EXTRAS_24_SHADOW,
		GFX_NME_EXTRAS_25_SHADOW,
		GFX_NME_EXTRAS_26_SHADOW,
		GFX_NME_EXTRAS_27_SHADOW,
		GFX_NME_EXTRAS_28_SHADOW,
		GFX_NME_EXTRAS_29_SHADOW,
		GFX_NME_EXTRAS_30_SHADOW,
		GFX_NME_EXTRAS_31_SHADOW,
		GFX_NME_EXTRAS_32_SHADOW,

		GFX_NME_EXTRAS_01,
		GFX_NME_EXTRAS_02,
		GFX_NME_EXTRAS_03,
		GFX_NME_EXTRAS_04,
		GFX_NME_EXTRAS_05,
		GFX_NME_EXTRAS_06,
		GFX_NME_EXTRAS_07,
		GFX_NME_EXTRAS_08,
		GFX_NME_EXTRAS_09,
		GFX_NME_EXTRAS_10,
		GFX_NME_EXTRAS_11,
		GFX_NME_EXTRAS_12,
		GFX_NME_EXTRAS_13,
		GFX_NME_EXTRAS_14,
		GFX_NME_EXTRAS_15,
		GFX_NME_EXTRAS_16,
		GFX_NME_EXTRAS_17,
		GFX_NME_EXTRAS_18,
		GFX_NME_EXTRAS_19,
		GFX_NME_EXTRAS_20,
		GFX_NME_EXTRAS_21,
		GFX_NME_EXTRAS_22,
		GFX_NME_EXTRAS_23,
		GFX_NME_EXTRAS_24,
		GFX_NME_EXTRAS_25,
		GFX_NME_EXTRAS_26,
		GFX_NME_EXTRAS_27,
		GFX_NME_EXTRAS_28,
		GFX_NME_EXTRAS_29,
		GFX_NME_EXTRAS_30,
		GFX_NME_EXTRAS_31,
		GFX_NME_EXTRAS_32,

		MAX_GFX_Types
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public enum FState
	{
		Fade_In,
		Fade_Out,
		Fade_Finished
	}

	public enum GMode
	{
		GM_Easy,
		GM_Normal,
		GM_Hard,
		GM_Speed,
		GM_Unset
	}

	// ==============================================================================================================
	// Object.h
	// ==============================================================================================================
	public enum OType
	{
		O_Player,
		O_NME_Launcher,
		O_NME_Turret,
		O_NME_Engine,
		O_NME_Pusher,
		O_NME_Silo,
		O_NME_Path_Walker,
		O_NME_Path,
		O_NME_Laser_Wall,
		O_NME_Mine,
		O_NME_Greeble,
		O_NME_Asm_Object,
		O_NME_Asm,
		O_NME_Asteroid,
		O_NME_Asteroid_Spawner,
		O_NME_Structure,
		O_NME_Rocket,
		O_Invalid
	}

	// ==============================================================================================================
	// #defines
	// ==============================================================================================================
	public static class AppDefs
	{
		// App.h
		public const int  MAX_Scroll_Lines = 3;
		public const int  MAX_Ref_Axis     = 8;
		public const int  MAX_Ref_Buttons  = 16;

		public const uint Cheat_Unlocked   = 1;
		public const uint Cheat_Damage     = 2;
		public const uint Cheat_Credits    = 4;
		public const uint Cheat_Lives      = 8;
		public const uint Cheat_Walls      = 16;
		public const uint Cheat_No_Score   = 32;
		public const uint Cheat_No_GUI     = 64;

		public const uint Cheat_Cash       = 128;

		// Object.h
		public const int  MAX_Inform       = 8;

		// NME.h
		public const int  MAX_NME          = 1024;

		// Hiscore.h
		public const int  MAX_SPEED_TABLES = 6;

		// State.h
		public const uint MAX_Save_States  = 6;
	}
}
