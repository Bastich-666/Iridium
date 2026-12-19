// --------------------------------------------------------------------------------------------------------------
// Port of App.h / App.cpp: members, constructor, WinMain boot, Init and the Update / Render dispatch
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Main application setup and control
//
// App is the single MonoBehaviour driver. Unity's Update() stands in for jeng->Run(): it begins the JEng frame
// then calls App::Update( jwin ) and App::Render( jwin ) exactly as the JEng window callbacks did.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using UnityEngine;
using static Iridium.AppDefs;
using static Iridium.SpriteDefs;
using static Iridium.IMode;
using static Iridium.GMode;
using static Iridium.FState;
using static Iridium.GFX_Types;
using static Iridium.VFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	// Sprite *m_gfx[ MAX_GFX_Types ], indexable by GFX_Types or a raw index like the C++ array
	public class GFX_Array
	{
		Sprite[] m_data = new Sprite[ (int)MAX_GFX_Types ];

		public Sprite this[ GFX_Types i ]  { get { return( m_data[ (int)i ] ); }  set { m_data[ (int)i ] = value; } }
		public Sprite this[ int i ]        { get { return( m_data[ i ] ); }       set { m_data[ i ] = value; } }
		public Sprite this[ uint i ]       { get { return( m_data[ i ] ); }       set { m_data[ i ] = value; } }
	}

	// ==============================================================================================================
	public partial class App : MonoBehaviour
	{
		// extern App *app;
		public static App app;

		public const string version = "v1.2";

		// Members (App.h order). D3D_Adapter, Resolutions and Mode are display setup handled by Unity.
		public JEng_Window      m_jwin;
		public JEng_Viewport    m_viewport;
		public bool             m_full, m_vsync, m_borderless;
		public int              m_device, m_display, m_hz;
		public Resolutions      m_resolutions;
		public Mode             m_res;
		public uint             m_splash_frame;
		public Sprite           m_splash;
		public Timer            m_splash_fade;
		public GFX_Array        m_gfx;
		public Sounds           m_sounds;
		public GMode            m_gmode;
		public uint             m_shake_screen;
		public uint             m_dynamic_smoke;
		public Menu_Group       g_main;
		public Menu_Group       g_options;
		public Menu_Group       g_keyboard;
		public Menu_Group       g_joypad;
		public Menu_Group       g_music;
		public Menu_Group       g_exit;
		public Menu_Group       g_quit;
		public Menu_Group       g_tutorial;
		public Menu_Group       g_levels;
		public Menu_Group       g_difficulty;
		public Menu_Group       g_continues;
		public Menu_Group       g_shop;
		public Menu_Group       g_saves;
		public Menu_Controller  m_menu;
		public uint             m_redefine;
		public uint             m_proximity;
		public uint             m_charged_notification_type;
		public v2d              m_logo_pos, m_logo_v1, m_logo_v2, m_logo_v3, m_logo_sz;
		public float            m_sfx_volume_scale, m_vfx_volume_scale;
		public uint             m_sfx_volume, m_vfx_volume;
		public bool             m_music_delayed;
		public Music_Handler    m_music;
		public IMode            m_mode, m_lmode;
		public Timer            m_timer, m_game_timer, m_fade_timer;
		public FState           m_fade_state;
		public uint             m_game_count, m_continue_gid;
		public v2d              m_pos,				// camera position usually centred on the player
		                        m_last_pos,
		                        m_vec;
		public uint             m_turbo_cell;
		public Timer            m_turbo_anim;
		public float            m_top_edge,
		                        m_bottom_edge,
		                        m_right_edge;
		public Timer            m_shake_timer;		// How long to shake the camera for
		public v2d              m_shake;			// Magnitude of the shake (scaled by time)
		public Controls         m_controls;
		public Sprite           m_font;
		public Sprite           m_glow_font;
		public Sprite           m_menu_font;
		public bool             m_pause;
		public bool             m_disable;
		public uint             m_cheats;
		public Hiscore          m_hiscore;
		public int              m_hisc_index;				// Leaderboard index or mask
		public int              m_hisc_col;					// Current letter being entered
		public float            m_hisc_y, m_hisc_spd;		// Leaderboard display position and speed
		public string           m_hisc_name;				// Currently name entered
		public uint             m_hisc_idx;					// Current letter onte name entry grid selected
		public int              m_menu_index, m_menu_item;
		public float[]          m_ref_axis;
		public Player           m_player;
		public Object           m_active;
		public Background       m_background;
		public NME_Handler      m_nme;
		public Weapons          m_weapons;
		public uint             m_awarded;
		public Awards           m_awards;
		public Level            m_level;
		public Explosions       m_explosions;
		public Smoke_Handler    m_smoke;
		public Shields          m_shields;
		public Shockwaves       m_shockwaves;
		public Coll_Handler     m_coll;
		public Timer            m_stimer;
		public float            m_last_shield, m_last_health, m_last_2nd, m_last_overload;
		public bool             m_no_hiscore;
		public uint             m_shop_sel, m_shop_offset;
		public Scroller         m_instructions;
		public Scroller         m_story;
		public Scroller         m_backer;
		public Scroller         m_credits;
		public Scroller         m_completion;
		public Save_Manager     m_states;
		public Sprite           m_task_font;
		public uint             m_task_pos;
		public Timer            m_task_text, m_task_flash;
		public string           m_task_buffer;
		public bool             m_task_cursor;
		public Voice            m_voice;
		public int              m_last_input;
		public Stat_Bars        m_stat_bars;
		public Video_Playback   m_video;
		public float            m_explosion_volume;
		public bool             m_tutorials_finished;
		public bool             m_tutorial;
		public VFX_Types        m_last_voice;

		// ==========================================================================================================
		// WinMain + new App
		void Awake()
		{
			app = this;

			JEng.Setup_Data_Path( "Nebula-Design", "Iridium" );
			JEng.Initialize( "config.txt" );

			Construct();
			Init();
		}

		// --------------------------------------------------------------------------------------------------------------
		// jeng->Run(): one window update per frame
		void Update()
		{
			if( m_jwin == null )
				return;

			m_jwin.Begin_Frame();

			Update( m_jwin );
			Render( m_jwin );

			// Refactor Phase 5: the GameObjects follow this frame's objects
			Objects.Sync_Transforms();

			// m_intuition->Render() runs after the viewports
			m_jwin.Get_Console().Render();

			m_jwin.End_Frame();
		}

		// --------------------------------------------------------------------------------------------------------------
		// jeng->Add_Window( m_device, m_display, resx, resy, m_full, m_hz, m_vsync, m_borderless, ... ): applies the
		// screen settings from config.txt. As in the original, the options menu only changes config.txt, so new
		// settings take effect the next time the game starts.
		//
		// In the editor the Game view owns the output, so nothing is changed and the current view size is used.
		void Open_Display( ref int resx, ref int resy )
		{
			// The JEng busy wait to m_hz frames a second
			Application.targetFrameRate = m_hz;

#if UNITY_EDITOR
			// Setting vSyncCount in the editor is saved into ProjectSettings, so it is left alone here
			resx = Screen.width;
			resy = Screen.height;
#else
			// Output (monitor) index. Unity orders displays its own way, which may not match the DXGI output order.
			System.Collections.Generic.List<DisplayInfo> displays = new System.Collections.Generic.List<DisplayInfo>();
			Screen.GetDisplayLayout( displays );

			if( (m_display > 0) && (m_display < displays.Count) )
				Screen.MoveMainWindowTo( displays[ (int)m_display ], Vector2Int.zero );

			// Borderless is a full screen window in Unity, scaled to the monitor, rather than a resx x resy window
			// with no frame
			FullScreenMode mode = m_full ? FullScreenMode.ExclusiveFullScreen : m_borderless ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

			RefreshRate rate = new RefreshRate();
			rate.numerator   = (uint)m_hz;
			rate.denominator = 1;

			Screen.SetResolution( resx, resy, mode, rate );

			// Present( m_vsync ? 1 : 0 )
			QualitySettings.vSyncCount = m_vsync ? 1 : 0;

			// Swap chain SampleDesc.Count is 4 with MSAA on, 1 with it off
			UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;

			if( urp != null )
				urp.msaaSampleCount = JEng.Get_MSAA() ? 4 : 1;
#endif
		}

		// --------------------------------------------------------------------------------------------------------------
		// ~App()
		void OnApplicationQuit()
		{
			if( m_controls != null )
				m_controls.Save();

			if( m_res != null )
			{
				string fname;

				JEng.Data_Path( out fname, "config.txt", false );

				try
				{
					using( StringWriter f = new StringWriter() )
					{
						f.NewLine = "\n";

						f.Write( "device            " + m_device                              + "\n" );
						f.Write( "display           " + m_display                             + "\n" );
						f.Write( "screen_width      " + m_res.m_w                             + "\n" );
						f.Write( "screen_height     " + m_res.m_h                             + "\n" );
						f.Write( "full_screen       " + (m_full            ? "true" : "false") + "\n" );
						f.Write( "vsync             " + (m_vsync           ? "true" : "false") + "\n" );
						f.Write( "borderless        " + (m_borderless      ? "true" : "false") + "\n" );
						f.Write( "hz                " + m_hz                                  + "\n" );
						f.Write( "MSAA              " + (JEng.Get_MSAA()   ? "true" : "false") + "\n" );

						m_music.Save( f );

						f.Write( "sfx_volume        " + m_sfx_volume                          + "\n" );

						f.Write( "voice_bank        " + m_voice.m_selected                    + "\n" );
						f.Write( "voice_volume      " + m_vfx_volume                          + "\n" );

						f.Write( "edge_hilight      " + m_proximity                           + "\n" );
						f.Write( "charged           " + m_charged_notification_type           + "\n" );
						f.Write( "shake_screen      " + m_shake_screen                        + "\n" );
						f.Write( "dynamic_smoke     " + m_dynamic_smoke                       + "\n" );

						f.Write( "games_played      " + (int)m_game_count                     + "\n" );
						f.Write( "tutorials         " + (m_tutorials_finished ? "true":"false") + "\n" );

						File.WriteAllBytes( fname, CFile.s_enc.GetBytes( f.ToString() ) );
					}
				}
				catch( Exception )
				{
				}
			}

			if( m_video != null )
				m_video.Free();

			// Member destructors: ~Save_Manager saves every used slot, ~Hiscore saves the tables
			if( m_states != null )
				m_states.Save( MAX_Save_States );

			if( m_hiscore != null )
				m_hiscore.Save();
		}

		// --------------------------------------------------------------------------------------------------------------
		// JEng shutdown: release the sound system (its AudioSources live on their own GameObject)
		void OnDestroy()
		{
			Render_Backend.Shutdown();

			if( (m_jwin != null) && (m_jwin.Get_Sound_System() != null) )
				m_jwin.Get_Sound_System().Shutdown();
		}

		// ==========================================================================================================
		// App::App()
		void Construct()
		{
			// Members constructed by value in the C++ class
			m_splash_fade  = new Timer();
			m_gfx          = new GFX_Array();
			m_sounds       = new Sounds();
			m_menu         = new Menu_Controller();
			m_music        = new Music_Handler();
			m_timer        = new Timer();
			m_game_timer   = new Timer();
			m_fade_timer   = new Timer();
			m_turbo_anim   = new Timer();
			m_shake_timer  = new Timer();
			m_controls     = new Controls();
			m_hiscore      = new Hiscore();
			m_ref_axis     = new float[ MAX_Ref_Axis ];
			m_player       = Objects.Make<Player>();
			m_background   = new Background();
			m_nme          = new NME_Handler();
			m_weapons      = new Weapons();
			m_awards       = new Awards();
			m_level        = new Level();
			m_explosions   = new Explosions();
			m_smoke        = new Smoke_Handler();
			m_shields      = new Shields();
			m_shockwaves   = new Shockwaves();
			m_coll         = new Coll_Handler();
			m_stimer       = new Timer();
			m_instructions = new Scroller();
			m_story        = new Scroller();
			m_backer       = new Scroller();
			m_credits      = new Scroller();
			m_completion   = new Scroller();
			m_states       = new Save_Manager();
			m_task_text    = new Timer();
			m_task_flash   = new Timer();
			m_voice        = new Voice();
			m_stat_bars    = new Stat_Bars();
			m_video        = new Video_Playback();
			m_resolutions  = new Resolutions();

			// Constructor body
			m_jwin         = null;
			m_viewport     = null;
			m_full         = false;
			m_vsync        = true;
			m_borderless   = false;
			m_device       = 0;
			m_display      = 0;
			m_hz           = 60;
			m_res          = null;
			m_splash_frame = 0;
			m_splash       = null;
			m_gmode        = GM_Unset;
			m_shake_screen = 2;
			m_dynamic_smoke = 1;

			g_main         = null;
			g_options      = null;
			g_keyboard     = null;
			g_joypad       = null;
			g_music        = null;
			g_exit         = null;
			g_quit         = null;
			g_tutorial     = null;
			g_levels       = null;
			g_difficulty   = null;
			g_continues    = null;
			g_shop         = null;
			g_saves        = null;

			m_redefine                  = 0;
			m_proximity                 = 0;
			m_charged_notification_type = 0;

			m_logo_pos     = new v2d(0.5f, 0.5f);
			m_logo_v1      = new v2d(7.2f, 13.3f);
			m_logo_v2      = new v2d(4.3f, 9.3f);
			m_logo_v3      = new v2d(1.7f, 3.2f);

			m_sfx_volume         = 4;
			m_vfx_volume         = 8;
			m_sfx_volume_scale   = 1.0f / (float)m_sfx_volume;
			m_vfx_volume_scale   = 1.0f / (float)m_vfx_volume;

			m_mode  = C_Active;
			m_lmode = C_Active;

			m_timer.Reset();
			m_game_timer.Reset();

			m_game_count   = 0;
			m_continue_gid = 0;

			m_pos      =
			m_last_pos =
			m_vec      = new v2d(0,0);

			m_turbo_cell = 0;
			m_turbo_anim.Reset();

			m_top_edge    = 0.0f;
			m_bottom_edge = 1.0f;
			m_right_edge  = 1.0f;

			m_shake_timer.Reset();
			m_shake = new v2d(0,0);

			m_font      = null;
			m_glow_font = null;
			m_menu_font = null;

			m_pause   = false;
			m_cheats  = 0;
			m_disable = false;

			m_hisc_index = -1;
			m_hisc_name  = "";

			m_menu_index = 0;
			m_menu_item  = 0;

			m_active = m_player;

			m_stimer.Reset();

			m_last_shield   =
			m_last_health   =
			m_last_2nd      =
			m_last_overload = -1.0f;

			m_task_font = null;
			m_task_pos  = 0;
			m_task_text.Reset();
			m_task_flash.Reset();
			m_task_buffer = "";
			m_task_cursor = false;

			m_explosion_volume = 0.0f;

			m_tutorials_finished = false;
			m_tutorial           = false;
			m_last_voice         = MAX_VFX_Types;
		}

		// ==========================================================================================================
		// Clip_Screen / Pixel2Percent / Safe_GFX_Loader (globals in App.cpp)
		public static bool Clip_Screen( v2d pos, v2d margin )
		{
			if( pos.x < -margin.x )          return( true );
			if( pos.y < -margin.y )          return( true );
			if( pos.x > (1.0f+margin.x) )    return( true );
			if( pos.y > (1.0f+margin.y) )    return( true );

			return( false );
		}

		public static v2d Pixel2Percent( v3d pixel )
		{
			v2d r;

			r = new v2d(pixel.x, pixel.z) / (float)app.m_level.m_pos_h;

			return( r );
		}

		public static Sprite Safe_GFX_Loader( string filename )
		{
			Sprite gfx = new Sprite( app.m_jwin );

			if( gfx.Load( filename ) )
				return( gfx );

			Error( false, "Faital Error!!!\nUnable to load sprite \"" + filename + "\"\n" );

			return( null );
		}

		// ==========================================================================================================
		public void Splash_Screen( uint frame = 0xffffffff )
		{
			if( frame != 0xffffffff )
				m_splash_frame = frame;

			// The C++ sets the viewport, renders and presents immediately (loading screen). Unity can't present
			// mid frame, so the draw is queued and replaced by the first real frame.
			if( m_splash != null )
				m_splash.Render( new v2d(0,0), new v2d(1,1), 0.0f, m_splash_frame, S_Filter|S_Top_Left );

			m_splash_frame++;

			uint nt = (m_splash != null) ? (uint)m_splash.Get_Num_Textures() : 1;

			if( m_splash_frame >= nt )
				m_splash_frame = nt-1;
		}

		// ==========================================================================================================
		// #define Get_Parameter( a )  param=config.Find(a);if(param==NULL)Error(true,"Unable to find config parameter \"%s\"\n",a);
		static Param Get_Parameter( Config config, string a )
		{
			Param param = config.Find( a );

			if( param == null )
				Error( true, "Unable to find config parameter \"" + a + "\"\n" );

			return( param );
		}

		// ==========================================================================================================
		public void Init()
		{
			int   resx = 1280, resy = 720;		// C# needs them set on the fatal error path
			Param param;

			Config config = JEng.config;

			// Find which device and which display to use (usually 0 and 0 as most people only have 1 screen)
			param = config.Find( "device" );
			m_device = (param != null) ? (int)param.m_dword : 0;

			param = config.Find( "display" );
			m_display = (param != null) ? (int)param.m_dword : 0;

			Log( "Reading m_display params..." );

			// VSync param although setting this seems to to the exact oppersite to what its ment to do
			param = config.Find( "vsync" );
			if( param != null )
				m_vsync = param.m_bool;

			// hz / FPS
			param = config.Find( "hz" );
			m_hz = (param != null) ? (int)param.m_dword : 60;

			Log( "Build resolution list for UI use..." );
			m_resolutions.Init();

			// Automatic screen selection mode
			param = config.Find( "auto_select_resolution" );

			if( (param != null) && param.m_bool )
			{
				m_full = true;

				if( (m_res = m_resolutions.Find( 1920, 1080 )) != null )
				{
					resx = 1920;
					resy = 1080;
				}

				else if( (m_res = m_resolutions.Find( 1680, 1050 )) != null )
				{
					resx = 1680;
					resy = 1050;
				}

				else if( (m_res = m_resolutions.Find( 1600, 900 )) != null )
				{
					resx = 1600;
					resy = 900;
				}

				else if( (m_res = m_resolutions.Find( 1360, 768 )) != null )
				{
					resx = 1360;
					resy = 768;
				}

				else if( (m_res = m_resolutions.Find( 1280, 720 )) != null )
				{
					resx = 1280;
					resy = 720;
				}

				else if( (m_res = m_resolutions.Find( 1024, 576 )) != null )
				{
					resx = 1024;
					resy = 576;
				}

				else if( (m_res = m_resolutions.Find( 720, 480 )) != null )
				{
					resx = 720;
					resy = 480;
				}

				else
				{
					App.Error( true, "Unable to find a suitable wide screen resolution!!!" );
				}
			}

			// Custom resolution
			else
			{
				param = Get_Parameter( config, "screen_width" );
				resx = (param != null) ? (int)param.m_dword : 1280;

				param = Get_Parameter( config, "screen_height" );
				resy = (param != null) ? (int)param.m_dword : 720;

				param = Get_Parameter( config, "full_screen" );
				m_full = param.m_bool;

				param = Get_Parameter( config, "borderless" );
				m_borderless = param.m_bool;

				m_res = m_resolutions.Find( resx, resy );
			}

			// The window itself is opened below (jeng->Add_Window), see Open_Display

			param = config.Find( "sfx_volume" );
			if( param != null )
				m_sfx_volume = param.m_dword;

			param = config.Find( "voice_volume" );
			if( param != null )
				m_vfx_volume = param.m_dword;

			param = config.Find( "edge_hilight" );
			if( param != null )
				m_proximity = param.m_dword;

			param = config.Find( "charged" );
			if( param != null )
				m_charged_notification_type = param.m_dword;

			param = config.Find( "shake_screen" );
			if( param != null )
				m_shake_screen = param.m_dword;

			param = config.Find( "Dynamic_Smoke" );
			if( param != null )
				m_dynamic_smoke = param.m_dword;

			param = config.Find( "games_played" );
			if( param != null )
				m_game_count = param.m_dword & 0xffffff;

			param = config.Find( "tutorials" );
			if( param != null )
				m_tutorials_finished = param.m_bool;

			Log( "OK\n" );

			// Open screen
			Log( "Opening display\n" );
			Log( "- device " + m_device + "\n" );
			Log( "- resolution " + resx + " x " + resy + "\n" );
			Log( "- " + (m_full ? "full screen" : m_borderless ? "borderless windowed" : "windowed") + "\n" );
			Log( "- " + m_hz + " hz\n" );
			Log( "- m_vsync " + (m_vsync ? "enabled" : "disabled") + "\n" );

			Open_Display( ref resx, ref resy );

			m_jwin = new JEng_Window( resx, resy, m_hz );

			Log( "Screen opened\n" );

			// Open a viewport (defaults to full screen)
			float vph = ((float)resx / 16.0f) * 9.0f;
			vph /= (float)resy;

			m_viewport = m_jwin.Get_Viewport( 0 );
			m_viewport.Set_Size( new v2d(1,vph) );

			// The console window is created with the JEng window in the original. It needs the sprite loader, so
			// it is initialised here, just before App hooks into it.
			Console console = m_jwin.Get_Console();
			console.Init( m_jwin );
			console.m_unknown = con_catch_all;
			con_cheat.Add( console );

			Log( "OK\n" );

			// Loading screen
			m_splash = Safe_GFX_Loader( "splash" );
			if( m_splash != null )
			{
				m_splash.Add_Frame();
				m_splash.Set_Frame( 0, 0, new v2d(0,0), new v2d(1,-1), 0.0f, RGBA.WHITE, S_Top_Left );
			}
			Splash_Screen( 0 );

			m_controls.Load();

			m_font      = Safe_GFX_Loader( "Iridium Font" );
			m_glow_font = Safe_GFX_Loader( "Iridium Font" );
			m_menu_font = Safe_GFX_Loader( "Iridium Font" );
			m_task_font = Safe_GFX_Loader( "Iridium Font" );

			Init_GFX();

			m_shop_sel    =
			m_shop_offset = 0;

			Splash_Screen(0);

			m_sounds.Init();

			Splash_Screen(1);

			m_voice.Init();

			Splash_Screen(1);

			param = config.Find( "voice_bank" );
			if( param != null )
				m_voice.Set_Bank( param.m_dword );

			Log( "::Init - voice_bank\n" );
			m_level.Init();
			Log( "::Init - 1\n" );
			m_background.Init();
			Log( "::Init - 2\n" );
			m_nme.Init();
			Log( "::Init - 3\n" );
			m_stat_bars.Init( m_gfx[ GFX_Stats ] );
			Log( "::Init - 4\n" );

			Splash_Screen(1);

			m_stimer.Reset();

			Log( "::Init - 5\n" );

			m_instructions.Init( "Iridium Font", "data/instructions.txt", 0.035f, 0.045f );
			m_story       .Init( "Iridium Font", "data/story.txt",        0.035f, 0.045f );
			m_backer      .Init( "Iridium Font", "data/backer.txt",       0.045f, 0.055f );
			m_credits     .Init( "Iridium Font", "data/credits.txt",      0.065f, 0.07f  );
			m_completion  .Init( "Iridium Font", "data/completion.txt",   0.05f,  0.065f );

			// Clear level and reset background to default
			m_level.m_current = null;

			Log( "::Init - 6\n" );

			Splash_Screen(1);

			// Setup OGG
			m_music.Init();

			// Setup menu
			Setup_Menu();

			// Default state
			m_mode  =
			m_lmode = C_Title;

			m_timer.Set_Seconds( 10.0f );

			m_stimer.Reset();

			m_video.Init();
			m_video.Play_Attract();
			m_music_delayed = true;

			Setup_Frontend( C_Title );

			m_splash_fade.Set_Seconds( 1.0f );

			Log( "::Init - Finished\n" );
		}

		// ==========================================================================================================
		public void Render( JEng_Window jwin )
		{
			// Render according to mode
			switch( m_mode )
			{
				case C_Title:
					Render_Title();
					break;

				case C_Main_Menu:
				case C_Define_Key:
				case C_Define_Input:
					Render_Main_Menu();
					break;

				case C_Instructions:
					Render_Instructions();
					break;

				case C_Story:
					Render_Story();
					break;

				case C_Backers:
					Render_Backers();
					break;

				case C_Hiscores_Normal:
				case C_Hiscores_Hard:
				case C_Hiscores_Nightmare:
				case C_Hiscores_Speed_1:
				case C_Hiscores_Speed_2:
				case C_Hiscores_Speed_3:
				case C_Hiscores_Speed_4:
				case C_Hiscores_Speed_5:
				case C_Hiscores_Speed_6:
					Render_Hiscores();
					break;

				case C_Name_Entry:
					Render_Name_Entry();
					break;

				case C_Credits:
					Render_Credits();
					break;

				case C_Level_Intro:
					Render_Level_Intro();
					break;

				case C_Get_Ready:
					Render_Get_Ready();
					break;

				case C_Active:
				case C_Die:
				case C_Delay:
					Render_Game( jwin );
					Render_HUD();
					break;

				case C_Dead:
					Render_Game( jwin );
					Render_Game_Over();
					break;

				case C_Quit:
					Render_Game( jwin );
					Render_HUD();

					m_menu.Render();

					m_gfx[ GFX_Menu_Background   ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_Menu_Buttons      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_Menu_Buttons_Wide ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_Menu_Value        ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_menu_font.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					break;

				case C_Shop:
					Render_Shop( jwin );
					break;

				case C_Complete:
					Render_Complete( jwin );
					break;
			}
		}

		// ==========================================================================================================
		public void Update( JEng_Window jwin )
		{
			DX_Keyboard kb;
			uint        id;

			m_controls.Update();

			switch( m_mode )
			{
				case C_Title:
				case C_Main_Menu:
				case C_Define_Key:
				case C_Define_Input:
				case C_Instructions:
				case C_Story:
				case C_Backers:
				case C_Hiscores_Normal:
				case C_Hiscores_Hard:
				case C_Hiscores_Nightmare:
				case C_Hiscores_Speed_1:
				case C_Hiscores_Speed_2:
				case C_Hiscores_Speed_3:
				case C_Hiscores_Speed_4:
				case C_Hiscores_Speed_5:
				case C_Hiscores_Speed_6:
				case C_Name_Entry:
				case C_Credits:
				case C_Complete:
					// Update background video
					m_video.Update();
					break;
			}

			switch( m_mode )
			{
				case C_Title:
					Update_Title();
					break;

				case C_Main_Menu:
				case C_Define_Key:
				case C_Define_Input:
					Update_Main_Menu();
					break;

				case C_Instructions:
					Update_Instructions();
					break;

				case C_Story:
					Update_Story();
					break;

				case C_Backers:
					Update_Backers();
					break;

				case C_Hiscores_Normal:
				case C_Hiscores_Hard:
				case C_Hiscores_Nightmare:
				case C_Hiscores_Speed_1:
				case C_Hiscores_Speed_2:
				case C_Hiscores_Speed_3:
				case C_Hiscores_Speed_4:
				case C_Hiscores_Speed_5:
				case C_Hiscores_Speed_6:
					Update_Hiscores();
					break;

				case C_Name_Entry:
					Update_Name_Entry();
					break;

				case C_Credits:
					Update_Credits();
					break;

				case C_Level_Intro:
					Update_Level_Intro();
					break;

				case C_Get_Ready:
					Update_Get_Ready();
					break;

				// C++ falls through from C_Active into C_Die / C_Delay (Steam_Integration off)
				case C_Active:
				case C_Die:
				case C_Delay:
					if( m_mode == C_Active )
					{
						kb = m_jwin.Get_Input().Get_Keyboard();

						if( (m_controls.m_pause == 1) || ((kb != null) && (kb.m_key[ DIK.DIK_ESCAPE ].Released() != 0)) )
						{
							m_mode = C_Quit;
							Pause();
							m_menu.m_moving = false;
							m_menu.Select( g_quit.m_id, true );
						}
					}

					Update_Game();
					break;

				case C_Dead:
					Update_Game_Over();
					break;

				case C_Shop:
					Update_Shop();
					break;

				case C_Complete:
					Update_Complete();
					break;

				case C_Quit:
					id = m_menu.Update( m_jwin, m_controls.m_simple );

					switch( (MI)id )
					{
						case MI.MI_Exit:
							Setup_Frontend( C_Title );
							Resume();
							break;

						case MI.MI_Keyboard:
							Setup_Keys();
							break;

						case MI.MI_Joypad:
							Setup_Joypad();
							break;

						case MI.MI_Na:
							m_mode = C_Active;
							Resume();
							break;

						case MI.MI_Proximity:
							Setup_Proximity();
							break;

						case MI.MI_Music:
							Setup_Music_Volume();
							break;

						case MI.MI_SFX:
							Setup_SFX_Volume();
							break;

						case MI.MI_VFX_Bank:
							Setup_VFX_Bank();
							break;

						case MI.MI_VFX:
							Setup_VFX_Volume();
							break;

						case MI.MI_Charged:
							Setup_Charged();
							break;

						case MI.MI_Shake:
							Setup_Shake_Screen();
							break;

						case MI.MI_Smoke:
							Setup_Dynamic_Smoke();
							break;
					}
					break;
			}
		}

		// ==========================================================================================================
		public void Update_Objects( float tscale )
		{
			Object l, o;

			// Update / Remove from the active list
			l = null;
			o = m_active;

			while( o != null )
			{
				o.Tick( tscale );

				if( m_level.m_current == null )
					break;

				if( o.m_remove )
				{
					if( l == null )
					{
						m_active = o.m_next;
						o.m_next = null;
						Objects.Release( o );		// delete o
						o = m_active;
					}
					else
					{
						l.m_next = o.m_next;
						o.m_next = null;
						Objects.Release( o );		// delete o
						o = l.m_next;
					}
				}
				else
				{
					l = o;
					o = o.m_next;
				}
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public Object Find_Object( uint id )
		{
			Object o;

			o = m_active;

			while( o != null )
			{
				if( o.m_id == id )
				{
					return( o );
				}

				o = o.m_next;
			}

			return( null );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Add_Object( Object o )
		{
			if( o.m_next != null )
			{
				Error( true, "Error!!! Adding object with next pointer already set!!!\n" );
			}

			if( m_active == null )
			{
				m_active = o;
			}
			else
			{
				Object h = m_active;

				while( h.m_next != null )
				{
					h = h.m_next;
				}

				h.m_next = o;
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Clear_Objects()
		{
			Object h, n;

			// Not first entry as thats the player
			h = m_active.m_next;

			// All other objects
			while( h != null )
			{
				n = h.m_next;
				h.m_next = null;
				Objects.Release( h );		// delete h
				h = n;
			}

			// Clear players next pointer
			m_active.m_next = null;

			// Refactor Phase 4c: and the objects the level made that never joined the list (see Objects)
			Objects.Release_All_But( m_active );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Setup_Frontend( IMode mode )
		{
			m_mode = mode;

			m_video.Play_Attract();

			Stop_All_Sounds();

			m_level.m_current = null;

			m_menu.Select( g_main.m_id, true );

			m_music.Play( MId.MId_Title );
			m_timer.Set_Seconds( 10.0f );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Stop_All_Sounds()
		{
			m_sounds.Stop_All();
		}

		// ==========================================================================================================
		// Sprite loading from App::Init
		void Init_GFX()
		{
			// Normal external texture loading
			m_gfx[ GFX_Background_Nebula       ] = Safe_GFX_Loader( "Background"               );
			m_gfx[ GFX_Background_Blob         ] = Safe_GFX_Loader( "Blob"                     );
			m_gfx[ GFX_Background_Stars        ] = Safe_GFX_Loader( "Background Stars"         );
			m_gfx[ GFX_Background_Objects      ] = Safe_GFX_Loader( "Background Objects"       );

			Splash_Screen(0);

			m_gfx[ GFX_Player_Jets             ] = Safe_GFX_Loader( "Player Jets"              );
			m_gfx[ GFX_Player_X360             ] = Safe_GFX_Loader( "Player X360"              );
			m_gfx[ GFX_Player_Y360             ] = Safe_GFX_Loader( "Player Y360"              );
			m_gfx[ GFX_Player_Blaster          ] = Safe_GFX_Loader( "Player Shot Blaster"      );
			m_gfx[ GFX_Player_Plasama          ] = Safe_GFX_Loader( "Player Shot Plasma"       );
			m_gfx[ GFX_Player_Laser            ] = Safe_GFX_Loader( "Player Shot Laser"        );
			m_gfx[ GFX_Player_Rocket           ] = Safe_GFX_Loader( "Rockets"                  );
			m_gfx[ GFX_Player_Orb              ] = Safe_GFX_Loader( "Orb"                      );
			m_gfx[ GFX_Player_OutRig           ] = Safe_GFX_Loader( "OutRig"                   );
			m_gfx[ GFX_Player_Beam             ] = Safe_GFX_Loader( "Bullet_Stretch"           );
			m_gfx[ GFX_Player_Enterance        ] = Safe_GFX_Loader( "Player entrance"          );

			m_gfx[ GFX_NME_Scorpion            ] = Safe_GFX_Loader( "Enemy_Scorpion"           );
			m_gfx[ GFX_NME_GreenViper          ] = Safe_GFX_Loader( "Enemy_GreenViper"         );
			m_gfx[ GFX_NME_Vulkron             ] = Safe_GFX_Loader( "Enemy_Vulkron"            );
			m_gfx[ GFX_NME_PacFlyer            ] = Safe_GFX_Loader( "Enemy_PacFlyer"           );
			m_gfx[ GFX_NME_ScorpionRazzor      ] = Safe_GFX_Loader( "Enemy_ScorpionRazzor"     );
			m_gfx[ GFX_NME_Stripper            ] = Safe_GFX_Loader( "Enemy_Stripper"           );

			Splash_Screen(0);

			m_gfx[ GFX_NME_StarBlade           ] = Safe_GFX_Loader( "Enemy_StarBlade"          );
			m_gfx[ GFX_NME_CYD_Spinner         ] = Safe_GFX_Loader( "Enemy_CYD_Spinner"        );
			m_gfx[ GFX_NME_AngelSpark          ] = Safe_GFX_Loader( "Enemy_AngelSpark"         );
			m_gfx[ GFX_NME_Brooder             ] = Safe_GFX_Loader( "Enemy_Brooder"            );
			m_gfx[ GFX_NME_Carper              ] = Safe_GFX_Loader( "Enemy_Carper"             );
			m_gfx[ GFX_NME_SpinSquid           ] = Safe_GFX_Loader( "Enemy_SpinSquid"          );
			m_gfx[ GFX_NME_DeathBride          ] = Safe_GFX_Loader( "Enemy_DeathBride"         );
			m_gfx[ GFX_NME_DestroyerDrone      ] = Safe_GFX_Loader( "Enemy_DestroyerDrone"     );
			m_gfx[ GFX_NME_Donny               ] = Safe_GFX_Loader( "Enemy_Donny"              );
			m_gfx[ GFX_NME_Drammer             ] = Safe_GFX_Loader( "Enemy_Drammer"            );
			m_gfx[ GFX_NME_Fizzer              ] = Safe_GFX_Loader( "Enemy_Fizzer"             );
			m_gfx[ GFX_NME_Nork                ] = Safe_GFX_Loader( "Enemy_Nork"               );
			m_gfx[ GFX_NME_FlyingGrazer        ] = Safe_GFX_Loader( "Enemy_FlyingGrazer"       );
			m_gfx[ GFX_NME_GroundScout         ] = Safe_GFX_Loader( "Enemy_GroundScout"        );
			m_gfx[ GFX_NME_Hizzorsaur          ] = Safe_GFX_Loader( "Enemy_Hizzorsaur"         );
			m_gfx[ GFX_NME_Jerry               ] = Safe_GFX_Loader( "Enemy_Jerry"              );
			m_gfx[ GFX_NME_KarStinger          ] = Safe_GFX_Loader( "Enemy_KarStinger"         );
			m_gfx[ GFX_NME_YellowTorpedo       ] = Safe_GFX_Loader( "Enemy_YellowTorpedo"      );

			Splash_Screen(0);

			m_gfx[ GFX_NME_Krak                ] = Safe_GFX_Loader( "Enemy_Krak"               );
			m_gfx[ GFX_NME_OceanScout          ] = Safe_GFX_Loader( "Enemy_OceanScout"         );
			m_gfx[ GFX_NME_OctoRan             ] = Safe_GFX_Loader( "Enemy_OctoRan"            );
			m_gfx[ GFX_NME_Pulsar              ] = Safe_GFX_Loader( "Enemy_Pulsar"             );
			m_gfx[ GFX_NME_Quadopper           ] = Safe_GFX_Loader( "Enemy_Quadopper"          );
			m_gfx[ GFX_NME_Vixx_Orton          ] = Safe_GFX_Loader( "Enemy_Vixx_Orton"         );
			m_gfx[ GFX_NME_QuadSquire          ] = Safe_GFX_Loader( "Enemy_QuadSquire"         );
			m_gfx[ GFX_NME_RingScorn           ] = Safe_GFX_Loader( "Enemy_RingScorn"          );
			m_gfx[ GFX_NME_RojanZipper         ] = Safe_GFX_Loader( "Enemy_RojanZipper"        );
			m_gfx[ GFX_NME_Vulcar              ] = Safe_GFX_Loader( "Enemy_Vulcar"             );
			m_gfx[ GFX_NME_Hoarder             ] = Safe_GFX_Loader( "Enemy_Hoarder"            );
			m_gfx[ GFX_NME_Shelley             ] = Safe_GFX_Loader( "Enemy_Shelley"            );
			m_gfx[ GFX_NME_Asteroid            ] = Safe_GFX_Loader( "Asteroid_1"               );
			m_gfx[ GFX_NME_Asteroid_2          ] = Safe_GFX_Loader( "Asteroid_2"               );
			m_gfx[ GFX_NME_Asteroid_3          ] = Safe_GFX_Loader( "Asteroid_3"               );

			m_gfx[ GFX_NME_Silo                ] = Safe_GFX_Loader( "NME Silo"                 );
			m_gfx[ GFX_NME_Silo_b              ] = Safe_GFX_Loader( "NME Silo"                 );
			m_gfx[ GFX_NME_Silo2               ] = Safe_GFX_Loader( "NME Silo"                 );
			m_gfx[ GFX_NME_Silo2_b             ] = Safe_GFX_Loader( "NME Silo"                 );

			Splash_Screen(0);

			m_gfx[ GFX_NME_Turret_Single       ] = Safe_GFX_Loader( "NME Turret Single"        );
			m_gfx[ GFX_NME_Turret_Double       ] = Safe_GFX_Loader( "NME Turret Double"        );
			m_gfx[ GFX_NME_Turret_Triple       ] = Safe_GFX_Loader( "NME Turret Triple"        );
			m_gfx[ GFX_NME_Turret_Gatling      ] = Safe_GFX_Loader( "NME Turret Gatling"       );
			m_gfx[ GFX_NME_Turret_Up           ] = Safe_GFX_Loader( "NME Turret Up"            );
			m_gfx[ GFX_NME_Turret_Down         ] = Safe_GFX_Loader( "NME Turret Down"          );
			m_gfx[ GFX_NME_Turret_Left         ] = Safe_GFX_Loader( "NME Turret Left"          );
			m_gfx[ GFX_NME_Turret_Right        ] = Safe_GFX_Loader( "NME Turret Right"         );
			m_gfx[ GFX_NME_Turret_Single_b     ] = Safe_GFX_Loader( "NME Turret Single"        );
			m_gfx[ GFX_NME_Turret_Double_b     ] = Safe_GFX_Loader( "NME Turret Double"        );
			m_gfx[ GFX_NME_Turret_Triple_b     ] = Safe_GFX_Loader( "NME Turret Triple"        );
			m_gfx[ GFX_NME_Turret_Gatling_b    ] = Safe_GFX_Loader( "NME Turret Gatling"       );
			m_gfx[ GFX_NME_Turret_Up_b         ] = Safe_GFX_Loader( "NME Turret Up"            );
			m_gfx[ GFX_NME_Turret_Down_b       ] = Safe_GFX_Loader( "NME Turret Down"          );
			m_gfx[ GFX_NME_Turret_Left_b       ] = Safe_GFX_Loader( "NME Turret Left"          );
			m_gfx[ GFX_NME_Turret_Right_b      ] = Safe_GFX_Loader( "NME Turret Right"         );
			m_gfx[ GFX_NME_Engine              ] = Safe_GFX_Loader( "Engine Big"               );
			m_gfx[ GFX_NME_Engine2             ] = Safe_GFX_Loader( "Engine Big"               );
			m_gfx[ GFX_NME_Pusher              ] = Safe_GFX_Loader( "Pusher"                   );
			m_gfx[ GFX_NME_Pusher2             ] = Safe_GFX_Loader( "Pusher"                   );
			m_gfx[ GFX_NME_Shot                ] = Safe_GFX_Loader( "NME Shot"                 );
			m_gfx[ GFX_NME_OrbOrange           ] = Safe_GFX_Loader( "Enemy_OrbOrange"          );
			m_gfx[ GFX_NME_OrbSilver           ] = Safe_GFX_Loader( "Enemy_OrbSilver"          );

			Splash_Screen(0);

			m_gfx[ GFX_NME_Homer_Back          ] = Safe_GFX_Loader( "NME Homer"                );
			m_gfx[ GFX_NME_Homer_Back2         ] = Safe_GFX_Loader( "NME Homer 2"              );
			m_gfx[ GFX_NME_Homer_Back3         ] = Safe_GFX_Loader( "NME Homer 3"              );
			m_gfx[ GFX_NME_Homer_Back_b        ] = Safe_GFX_Loader( "NME Homer"                );
			m_gfx[ GFX_NME_Homer_Back2_b       ] = Safe_GFX_Loader( "NME Homer 2"              );
			m_gfx[ GFX_NME_Homer_Back3_b       ] = Safe_GFX_Loader( "NME Homer 3"              );
			m_gfx[ GFX_NME_Pilon               ] = Safe_GFX_Loader( "NME Pilon"                );
			m_gfx[ GFX_NME_Pilon2              ] = Safe_GFX_Loader( "NME Pilon 2"              );
			m_gfx[ GFX_NME_Pilon3              ] = Safe_GFX_Loader( "NME Pilon 3"              );
			m_gfx[ GFX_NME_Pilon_b             ] = Safe_GFX_Loader( "NME Pilon"                );
			m_gfx[ GFX_NME_Pilon2_b            ] = Safe_GFX_Loader( "NME Pilon 2"              );
			m_gfx[ GFX_NME_Pilon3_b            ] = Safe_GFX_Loader( "NME Pilon 3"              );
			m_gfx[ GFX_NME_Laser_Wall          ] = Safe_GFX_Loader( "Laser Wall"               );
			m_gfx[ GFX_NME_Mines               ] = Safe_GFX_Loader( "Enemy_Mines"              );
			m_gfx[ GFX_NME_Mines_Homing        ] = Safe_GFX_Loader( "Enemy_Mines_Homing"       );
			m_gfx[ GFX_NME_Mines_Metal_Sphere  ] = Safe_GFX_Loader( "Enemy_Mines_Metal_Sphere" );
			m_gfx[ GFX_NME_Rocket              ] = Safe_GFX_Loader( "NME Rocket"               );
			m_gfx[ GFX_NME_Rocket2             ] = Safe_GFX_Loader( "NME Rocket 2"             );
			m_gfx[ GFX_NME_Rocket3             ] = Safe_GFX_Loader( "NME Rocket 3"             );
			m_gfx[ GFX_NME_Rocket4             ] = Safe_GFX_Loader( "NME Rocket 4"             );

			Splash_Screen(0);

			m_gfx[ GFX_NME_Greeble             ] = Safe_GFX_Loader( "NME Greeble"              );
			m_gfx[ GFX_NME_Greeble2            ] = Safe_GFX_Loader( "NME Greeble"              );

			NME_Structure.Init();

			m_gfx[ GFX_Shield                  ] = Safe_GFX_Loader( "Shield"                   );
			m_gfx[ GFX_Shield_Back             ] = Safe_GFX_Loader( "Shield"                   );
			m_gfx[ GFX_Shockwave               ] = Safe_GFX_Loader( "Shockwave"                );
			m_gfx[ GFX_Glow                    ] = Safe_GFX_Loader( "Blob"                     );
			m_gfx[ GFX_Glow_Back               ] = Safe_GFX_Loader( "Blob"                     );
			m_gfx[ GFX_Stats                   ] = Safe_GFX_Loader( "HUD_Bars"                 );
			m_gfx[ GFX_Title                   ] = Safe_GFX_Loader( "Title"                    );
			m_gfx[ GFX_Title                   ].Add_Frame();
			m_gfx[ GFX_Title                   ].Set_Frame( 0, 0, new v2d(0,0), new v2d(0.8f, -1.0f), 0.0f, RGBA.WHITE, S_Centre );

			Splash_Screen(0);

			m_gfx[ GFX_Menu_Buttons            ] = Safe_GFX_Loader( "Menu Buttons"             );
			m_gfx[ GFX_Menu_Buttons_Wide       ] = Safe_GFX_Loader( "Menu Buttons Wide"        );
			m_gfx[ GFX_Menu_Background         ] = Safe_GFX_Loader( "Menu Background"          );
			m_gfx[ GFX_Menu_Value              ] = Safe_GFX_Loader( "Menu Value"               );
			m_gfx[ GFX_Black                   ] = Safe_GFX_Loader( "Black"                    );
			m_gfx[ GFX_Directions              ] = Safe_GFX_Loader( "Directions"               );
			m_gfx[ GFX_Game_Over               ] = Safe_GFX_Loader( "Game Over"                );
			m_gfx[ GFX_Name_Entry_Background   ] = Safe_GFX_Loader( "Name Entry Screen"        );
			m_gfx[ GFX_Name_Entry_Background   ].Add_Frame();
			m_gfx[ GFX_Name_Entry_Background   ].Set_Frame( 0, 0, new v2d(0.5f,0.5f), new v2d(1.0f, 1.0f), 0.0f, RGBA.WHITE, S_Centre );
			m_gfx[ GFX_Name_Entry_L1           ] = Safe_GFX_Loader( "letter highlight 1"       );
			m_gfx[ GFX_Name_Entry_L3           ] = Safe_GFX_Loader( "letter highlight 3"       );

			m_gfx[ GFX_High_Score_Top          ] = Safe_GFX_Loader( "HiScore_Top"              );
			m_gfx[ GFX_High_Score_Top          ].Add_Frame();
			m_gfx[ GFX_High_Score_Top          ].Set_Frame( 0, 0, new v2d(0.5f,0.0f), new v2d(1.0f, -1.0f), 0.0f, RGBA.WHITE, S_Centre|S_Top );
			m_gfx[ GFX_High_Score_Hilight      ] = Safe_GFX_Loader( "HiScore_Hilight"          );

			m_gfx[ GFX_Bonus                   ] = Safe_GFX_Loader( "Bonus"                    );
			m_gfx[ GFX_Explosion               ] = Safe_GFX_Loader( "Explosion"                );
			m_gfx[ GFX_Explosion_Back          ] = Safe_GFX_Loader( "Explosion"                );

			Splash_Screen(0);

			m_gfx[ GFX_Smoke                   ] = Safe_GFX_Loader( "Smoke Particle"           );
			m_gfx[ GFX_Smoke_Back              ] = Safe_GFX_Loader( "Smoke Particle"           );

			// Dynamicly made each frame
			m_gfx[ GFX_Overlay_Edge            ] = Safe_GFX_Loader( "Edge Radar Icons"         );
			m_gfx[ GFX_Overlay_Highlight       ] = Safe_GFX_Loader( "Overlay Critical"         );
			m_gfx[ GFX_Score                   ] = Safe_GFX_Loader( "Score panel"              );
			m_gfx[ GFX_Lives                   ] = Safe_GFX_Loader( "Lives panel"              );
			m_gfx[ GFX_Ugd_Cash                ] = Safe_GFX_Loader( "cash panel"               );
			m_gfx[ GFX_Ugd_Bkg                 ] = Safe_GFX_Loader( "upgrade panel background" );
			m_gfx[ GFX_Ugd_Panel               ] = Safe_GFX_Loader( "upgrade panel outline"    );
			m_gfx[ GFX_Ugd_Hilight             ] = Safe_GFX_Loader( "upgrade panel hilight"    );
			m_gfx[ GFX_Ugd_Level               ] = Safe_GFX_Loader( "upgrade panel level"      );
			m_gfx[ GFX_Ugd_Progress            ] = Safe_GFX_Loader( "upgrade panel progress"   );
			m_gfx[ GFX_Ugd_Icons               ] = Safe_GFX_Loader( "upgrades"                 );
			m_gfx[ GFX_Ugd_Flash               ] = Safe_GFX_Loader( "upgrade panel flash"      );

			Splash_Screen(0);

			// Build level previewbackground
			m_gfx[ GFX_Preview_Bkg             ] = Safe_GFX_Loader( "tile background"          );
			m_gfx[ GFX_Preview_Bkg             ].Add_Frame();
			m_gfx[ GFX_Preview_Bkg             ].Set_Frame( 0, 0, new v2d(0.5f,0.5f), new v2d(1.0f, 1.0f), 0.0f, RGBA.WHITE, S_Centre );

			m_gfx[ GFX_Preview_Top             ] = Safe_GFX_Loader( "preview_gui_bottom"       );
			m_gfx[ GFX_Preview_Bottom          ] = Safe_GFX_Loader( "preview_gui_top"          );

			// Build shop background
			m_gfx[ GFX_Shop_Bkg                ] = Safe_GFX_Loader( "shop background"          );
			m_gfx[ GFX_Shop_Bkg                ].Add_Frame();
			m_gfx[ GFX_Shop_Bkg                ].Set_Frame( 0, 0, new v2d(0.5f,0.5f), new v2d(1.0f, 1.0f), 0.0f, RGBA.WHITE, S_Centre );

			m_gfx[ GFX_Shop_Levels             ] = Safe_GFX_Loader( "shop upgrade level"       );
		}
	}
}
