// --------------------------------------------------------------------------------------------------------------
// App.cpp methods from later phases. Each keeps the original name and signature with an empty body.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public partial class App
	{
		// Important menu item IDs (App.cpp)
		public enum MI : uint
		{
			MI_Start,
			MI_Exit,
			MI_Keyboard,
			MI_Proximity,
			MI_Music,
			MI_Music_Title,
			MI_Music_Name,
			MI_Music_Dread,
			MI_Music_L1,
			MI_Music_L2,
			MI_Music_L3,
			MI_Music_L4,
			MI_Music_L5,
			MI_Music_L6,
			MI_Music_End,
			MI_SFX,
			MI_VFX_Bank,
			MI_VFX,
			MI_Resolution,
			MI_Mode,
			MI_Charged,
			MI_Shake,
			MI_Smoke,
			MI_Upload,
			MI_Ctrl_Tips,
			MI_Key_Left,
			MI_Key_Right,
			MI_Key_Up,
			MI_Key_Down,
			MI_Key_Flip,
			MI_Key_Buy,
			MI_Key_Fire_1,
			MI_Key_Fire_2,
			MI_Key_Turbo,
			MI_Key_Pause,
			MI_Joypad,
			MI_Joypad_Left,
			MI_Joypad_Right,
			MI_Joypad_Up,
			MI_Joypad_Down,
			MI_Joypad_Flip,
			MI_Joypad_Buy,
			MI_Joypad_Fire_1,
			MI_Joypad_Fire_2,
			MI_Joypad_Turbo,
			MI_Joypad_Pause,
			MI_Tutorial,
			MI_Tutorial_1,
			MI_Tutorial_2,
			MI_Tutorial_3,
			MI_Standard,
			MI_Time_Attack,
			MI_Continue,
			MI_Easy,
			MI_Normal,
			MI_Hard,
			MI_Load_Slot_1,
			MI_Load_Slot_2,
			MI_Load_Slot_3,
			MI_Load_Slot_4,
			MI_Load_Slot_5,
			MI_Load_Slot_6,
			MI_Save_Slot_1,
			MI_Save_Slot_2,
			MI_Save_Slot_3,
			MI_Save_Slot_4,
			MI_Save_Slot_5,
			MI_Save_Slot_6,
			MI_Progress,
			MI_Item,
			MI_Buy,
			MI_Na
		}

		// STUB: Phase 4 - Setup_Menu builds every Menu_Group. Empty groups are made so the g_* ids used by
		// Setup_Frontend / Start_Shop / C_Quit can be read.
		public void Setup_Menu()
		{
			g_main       = new Menu_Group();
			g_options    = new Menu_Group();
			g_keyboard   = new Menu_Group();
			g_joypad     = new Menu_Group();
			g_music      = new Menu_Group();
			g_exit       = new Menu_Group();
			g_quit       = new Menu_Group();
			g_tutorial   = new Menu_Group();
			g_levels     = new Menu_Group();
			g_difficulty = new Menu_Group();
			g_continues  = new Menu_Group();
			g_shop       = new Menu_Group();
			g_saves      = new Menu_Group();

			// Set text on dynamic items (the volume ones matter before the menus exist: they set the scales)
			Setup_Music_Volume();
			Setup_SFX_Volume( false );
			Setup_VFX_Volume( false );
		}

		// STUB: Phase 4 - options menu handlers. Until Menu.cpp is ported, the three volume handlers apply the
		// value the menu item would start with (m_music.m_volume / m_sfx_volume / m_vfx_volume, from config.txt),
		// which is what the originals do at startup.
		public void Setup_Proximity()                       { }
		public void Setup_Music_Volume()                    { m_music.Set_Volume( m_music.m_volume ); }
		public void Setup_SFX_Volume( bool play = true )    { m_sfx_volume_scale = (float)m_sfx_volume / 10.0f; }
		public void Setup_VFX_Bank( bool play = true )      { }
		public void Setup_VFX_Volume( bool play = true )    { m_vfx_volume_scale = (float)m_vfx_volume / 10.0f; }
		public void Setup_Charged()                         { }
		public void Setup_Shake_Screen()                    { }
		public void Setup_Dynamic_Smoke()                   { }
		public void Setup_Keys()                            { }
		public void Setup_Joypad()                          { }

		// STUB: Phase 4 - front end screens
		public void Render_Title()          { }
		public void Update_Title()          { }
		public void Render_Main_Menu()      { }
		public void Update_Main_Menu()      { }
		public void Render_Instructions()   { }
		public void Update_Instructions()   { }
		public void Render_Story()          { }
		public void Update_Story()          { }
		public void Render_Backers()        { }
		public void Update_Backers()        { }
		public void Render_Hiscores()       { }
		public void Update_Hiscores()       { }
		public void Render_Name_Entry()     { }
		public void Update_Name_Entry()     { }
		public void Render_Credits()        { }
		public void Update_Credits()        { }

		// STUB: Phase 4 - level preview scroll (the screen stays black until fire / select is pressed)
		public void Render_Level_Intro()    { }

		// STUB: Phase 4 - HUD, radar, task info
		public void Render_HUD()                        { }
		public void Refresh_Task_Info( bool fresh )     { }

		// STUB: Phase 4 - game over, shop, completion
		public void Render_Game_Over()                  { }
		public void Update_Game_Over()                  { }
		public void Render_Shop( JEng_Window jwin )     { }
		public void Update_Shop()                       { }
		public void Render_Complete( JEng_Window jwin ) { }
		public void Update_Complete()                   { }
	}
}
