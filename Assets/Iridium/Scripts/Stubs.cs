// --------------------------------------------------------------------------------------------------------------
// Phase 1 stand-ins for systems ported in later phases.
//
// Each class keeps the original name and only the members that Phase 1 code calls. Each will be replaced by a
// full port in its own file (and removed from here) when its phase is done. The enums are the real ones,
// copied exactly from the original headers.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.AppDefs;

namespace Iridium
{
	// ==============================================================================================================
	// Enums (exact copies, they move to their own files with their phase)
	// ==============================================================================================================

	// Zap.h (Phase 2)
	public enum ZMode
	{
		Z_Player,
		Z_NME,

		Z_Invalid
	}

	public enum ZType
	{
		Z_Blaster,
		Z_Plasma,
		Z_Laser,
		Z_Beam,

		Z_Enemy,

		Z_Rocket,
		Z_Missile,
		Z_Bomb,
		Z_Homing,

		Z_Unknown
	}

	// Upgrades.h (Phase 2)
	public enum UTypes
	{
		UT_Speed_Up,
		UT_Rear_Fire,
		UT_Angled_Fire,
		UT_Forward_Fire,
		UT_Extra_Shield,
		UT_Rockets,
		UT_Plasma,
		UT_Missiles,
		UT_Lasers,
		UT_Orb,
		UT_Pod_Rockets,
		UT_Pod_Missiles,
		UT_Pod_Beam,

		UT_Max
	}

	// Bonus.h (Phase 2)
	public enum BType
	{
		B_Credit,
		B_Health,
		B_Money,

		B_Unknown
	}

	// Samples.h (Phase 4)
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

	// Voice.h (Phase 4)
	public enum VFX_Types
	{
		VFX_Alien_presence_deteced,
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
		VFX_Incoming_targets,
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
		VFX_New_items_unlocked,
		VFX_Not_enough_credits,

		VFX_Orb_available,
		VFX_Orb_purchased,
		VFX_Orb_upgraded,
		VFX_Outrun_blast_wave,
		VFX_Plasma_available,
		VFX_Plasma_purchased,
		VFX_Plasma_upgraded,
		VFX_Proceed_to_exit,
		VFX_Proceed_with_caution,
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
		VFX_Unidentified_signals_detected,
		VFX_Warning,
		VFX_Game_Saved,

		MAX_VFX_Types
	}

	// Music Handler.h (Phase 4)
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
	// Phase 2
	// ==============================================================================================================

	// STUB: Phase 2 (Zap.cpp)
	public class Zap
	{
		public v2d   m_vec;
		public float m_damage;

		public void Destroy( float damage, bool explosion, v2d vec ) { }
	}

	// STUB: Phase 2 (Zap.cpp)
	public class Weapons
	{
		public void Clear()                 { }
		public Zap  Get()                   { return( null ); }
		public void Update( float tscale )  { }
		public void Render()                { }
		public void Checker()               { }
		public void Pause()                 { }
		public void Resume()                { }
	}

	// STUB: Phase 2 (Upgrades.cpp)
	public class Upgrade
	{
		public UTypes m_type;
		public uint   m_max_ammo;
	}

	// STUB: Phase 2 (Upgrades.cpp)
	public class UOption
	{
		public Upgrade m_upgrade;
		public uint    m_lvl, m_max, m_ammo;
	}

	// STUB: Phase 2 (Upgrades.cpp)
	public class Upgrades
	{
		public void    Init()                          { }
		public bool    Collect()                       { return( false ); }
		public void    Clear()                         { }
		public void    Default_Loadout()               { }
		public void    Tutorial_Loadout( uint level )  { }
		public UOption Get_Option( UTypes type )       { return( null ); }
		public void    Update()                        { }
		public uint    Get_Credits()                   { return( 0 ); }
		public void    Add_Credits( int credits )      { }
		public void    Set_Credits( int credits )      { }
		public void    Add_Option( UTypes type, uint lvl, uint max, uint ammo ) { }
	}

	// STUB: Phase 2 (Bonus.cpp)
	public class Awards
	{
		public void Clear()                 { }
		public void Update( float tscale )  { }
		public void Render()                { }
		public void Checker()               { }
		public void Add_Bonus( GFX_Types gfx_index, BType type, float value, v2d position, float sz, v2d vec ) { }
	}

	// STUB: Phase 2 (NME.cpp)
	public class NME_Handler
	{
		public Object[] m_nme = new Object[ MAX_NME ];

		public void Init()                  { }
		public void Setup()                 { }
		public void Update( float tscale )  { }
		public void Pause()                 { }
		public void Resume()                { }
	}

	// STUB: Phase 2 (NME Structure.cpp)
	public static class NME_Structure
	{
		public static void Init()                       { }
		public static void Render_All( bool ground )    { }
	}

	// ==============================================================================================================
	// Phase 3
	// ==============================================================================================================

	// STUB: Phase 3 (NME Assembly.cpp)
	public class NME_Asm : Object
	{
		public float  m_crash;
		public bool   m_gravity_crash;
		public float  m_efficiency;

		public virtual v2d Get_Checkpoint() { return( m_pos ); }
	}

	// STUB: Phase 3 (Explosions.cpp)
	public class Explosions
	{
		public void Init()                  { }
		public void Update( float tscale )  { }
		public void Render()                { }
		public void Pause()                 { }
		public void Resume()                { }
		public void Add( GFX_Types explosion_gfx, GFX_Types glow_gfx, float rate, v2d location, v2d size, v2d vec, float scale, float delay_seconds = 0.0f, bool relative = true ) { }
	}

	// STUB: Phase 3 (Smoke.cpp)
	public class Smoke_Handler
	{
		public void Clear()                 { }
		public void Update( float tscale )  { }
		public void Render()                { }
		public void Pause()                 { }
		public void Resume()                { }
	}

	// STUB: Phase 3 (Shields.cpp)
	public class Shields
	{
		public void Update( float tscale )  { }
		public void Render()                { }
		public void Add( GFX_Types gfx, float rate, Object location ) { }
	}

	// STUB: Phase 3 (Shockwave.cpp)
	public class Shockwaves
	{
		public void Update( float tscale )  { }
		public void Render()                { }
		public void Pause()                 { }
		public void Resume()                { }
		public void Add( GFX_Types gfx, float rate, v2d location, v2d vec, v2d size, float scale, bool relative = true ) { }
	}

	// ==============================================================================================================
	// Phase 4
	// ==============================================================================================================

	// STUB: Phase 4 (JEng5 Sound System.cpp)
	public class Sound
	{
		public void Select_Channel( int channel )          { }
		public void Play( float volume, bool loop )        { }
		public bool Playing()                              { return( false ); }
		public void Stop()                                 { }
		public void Set_Frequency( uint frequency )        { }
	}

	// STUB: Phase 4 (Samples.cpp)
	public class SFX
	{
		public Sound m_sound = new Sound();

		public void Play( float volume ) { }
		public void Stop()               { }
	}

	// STUB: Phase 4 (Samples.cpp)
	public class Sounds
	{
		public SFX[] m_sfx;

		public Sounds()
		{
			m_sfx = new SFX[ (int)SFX_Types.MAX_SFX_Types ];

			for( int i=0; i<m_sfx.Length; i++ )
				m_sfx[ i ] = new SFX();
		}

		public void Init()      { }
		public void Stop_All()  { }
	}

	// STUB: Phase 4 (Voice.cpp)
	public class Voice
	{
		public uint m_selected;

		public void Init()                  { }
		public void Set_Bank( uint bank )   { }
		public void Play( VFX_Types snd )   { }
		public void Stop( VFX_Types snd )   { }
		public void Stop_All()              { }
	}

	// STUB: Phase 4 (Music Handler.cpp)
	public class Music_Handler
	{
		public void Init()          { }
		public void Play( MId id )  { }
	}

	// STUB: Phase 4 (Menu.cpp)
	public class Menu_Group
	{
		public uint m_id;
	}

	// STUB: Phase 4 (Menu.cpp)
	public class Menu_Controller
	{
		public bool m_moving;

		public void Select( uint id, bool instant ) { }
		public uint Update( JEng_Window jwin, uint simple ) { return( 0xffffffff ); }
		public void Render() { }
		public void Menu_On() { }
	}

	// STUB: Phase 4 (Hiscore.cpp)
	public class Hiscore
	{
	}

	// STUB: Phase 4 (Scroller.cpp)
	public class Scroller
	{
		public void Init( string font, string filename, float scale, float spacing ) { }
		public void Start( float pos ) { }
	}

	// STUB: Phase 4 (State.cpp)
	public class Save_Manager
	{
		public bool Restore( uint slot ) { return( false ); }
		public void Save( uint slot )    { }
	}

	// STUB: Phase 4 (App.cpp Stat_Bars)
	public class Stat_Bars
	{
		public void Init( Sprite gfx ) { }
	}

	// ==============================================================================================================
	// Phase 5
	// ==============================================================================================================

	// STUB: Phase 5 (App.cpp Video_Playback)
	public class Video_Playback
	{
		public void Init()             { }
		public void Free()             { }
		public void Stop()             { }
		public void Play_Attract()     { }
		public void Play_Completion()  { }
		public void Update()           { }
		public void Render()           { }
	}
}
