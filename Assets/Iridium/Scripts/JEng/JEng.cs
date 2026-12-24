// --------------------------------------------------------------------------------------------------------------
// Port of the parts of JEng5 JEng.cpp / D3D Device.cpp used by Iridium:
//   JEng           - global engine (data paths, resource files, global config)
//   JEng_Window    - frame timer / time scale, swap chain, viewport, input
//   D3D_SwapChain  - size / aspect, depth clear
//   JEng_Viewport  - size / aspect
//
// The original 7z resource file is replaced by the imported project data: the game holds direct references in
// GameData and the tables; the editor importers look files up by their original path (Get_Asset).
// Disk paths (save data) live in Application.persistentDataPath (the original used
// "Saved Games/Nebula-Design/Iridium").
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using UnityEngine;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	// Global engine
	// ==============================================================================================================
	public static class JEng
	{
		static string    s_path_data = null;
		static string    s_path_texture = "data/textures/";

		// Global config (JEng.cpp: Config config)
		public static Config config = new Config();

		// JEng::m_timer, reset when the engine starts (Get_Seconds_Active)
		static Timer s_timer;

		public static float Get_Seconds_Active()
		{
			if( s_timer == null )
			{
				Timer.Update();
				s_timer = new Timer();
				s_timer.Reset();
			}

			return( s_timer.Elapsed_Seconds() );
		}

		// JEng::Close: the main loop exits on the next update (m_shutdown)
		public static bool m_shutdown = false;

		public static void Close()
		{
			m_shutdown = true;

#if UNITY_EDITOR
			UnityEditor.EditorApplication.isPlaying = false;
#else
			Application.Quit();
#endif
		}

		// --------------------------------------------------------------------------------------------------------------
		public static void Initialize( string config_to_use )
		{
			Get_Seconds_Active();

			// Load system config file
			string config_with_path;

			Data_Path( out config_with_path, config_to_use, true );

			config.Load( config_with_path );

			// Multi-Sample Anti-Aliasing (only stored and written back to config.txt; Unity owns the swap chain)
			Param p = config.Find( "MSAA" );
			if( p != null )
				m_msaa = p.m_bool;
		}

		static bool m_msaa = true;

		public static bool Get_MSAA()
		{
			return( m_msaa );
		}

		// --------------------------------------------------------------------------------------------------------------
		public static void Setup_Data_Path( string category, string application )
		{
			// Unity user data folder stands in for "Saved Games/<category>/<application>/"
			s_path_data = Application.persistentDataPath.Replace( '\\', '/' ) + "/";

			try
			{
				Directory.CreateDirectory( s_path_data );
			}
			catch( Exception )
			{
			}
		}

		public static void Data_Path( out string buf, string filename, bool test )
		{
			if( s_path_data == null )
				Setup_Data_Path( "Nebula-Design", "Iridium" );

			buf = s_path_data + filename;

			if( test )
			{
				if( CFile.Size( buf ) == 0 )
					buf = "data\\" + filename;
			}
		}

		public static string Get_Texture_Path()
		{
			return( s_path_texture );
		}

		public static void Set_Texture_Path( string path )
		{
			s_path_texture = path;
		}

		// --------------------------------------------------------------------------------------------------------------
		// Resource file access (stands in for the 7z resource)
		// --------------------------------------------------------------------------------------------------------------
		public static string Normalise( string path )
		{
			if( path == null )
				return( "" );

			string p = path.Replace( '\\', '/' ).ToLowerInvariant();

			// Collapse "./" and "dir/../"
			string[] parts = p.Split( '/' );
			System.Collections.Generic.List<string> outp = new System.Collections.Generic.List<string>();

			foreach( string s in parts )
			{
				if( (s == ".") || (s.Length == 0) )
					continue;

				if( (s == "..") && (outp.Count > 0) && (outp[ outp.Count-1 ] != "..") )
				{
					outp.RemoveAt( outp.Count-1 );
					continue;
				}

				outp.Add( s );
			}

			return( string.Join( "/", outp ) );
		}

#if UNITY_EDITOR
		// Editor only: the imported original files by their original path ("data/..."), as the importers look them up.
		// Assets/Iridium/Data keeps the original paths (a .dds is stored as .dds.png); the videos are in
		// Assets/Iridium/Video. The game itself does not use this: it holds references.
		static System.Collections.Generic.Dictionary<string,string> s_files;

		public static void Forget_Assets()
		{
			s_files = null;
		}

		public static UnityEngine.Object Get_Asset( string filename )
		{
			if( s_files == null )
			{
				s_files = new System.Collections.Generic.Dictionary<string,string>();

				foreach( string root in new[] { "Assets/Iridium/Data", "Assets/Iridium/Video" } )
				{
					foreach( string guid in UnityEditor.AssetDatabase.FindAssets( "", new[] { root } ) )
					{
						string path = UnityEditor.AssetDatabase.GUIDToAssetPath( guid );

						if( UnityEditor.AssetDatabase.IsValidFolder( path ) )
							continue;

						string rel = path.Substring( root.Length + 1 );

						if( rel.EndsWith( ".dds.png", StringComparison.OrdinalIgnoreCase ) )
							rel = rel.Substring( 0, rel.Length - 4 );

						s_files[ Normalise( "data/" + rel ) ] = path;
					}
				}
			}

			return( s_files.TryGetValue( Normalise( filename ), out string found ) ?
			        UnityEditor.AssetDatabase.LoadMainAssetAtPath( found ) : null );
		}

		// Editor data import (Iridium > Import Data Tables): when set, "data/..." files are read from this folder on
		// disk (the original game folder, read only) instead of the project data
		public static string s_import_root = null;
#endif

		public static byte[] Get_File( string filename )
		{
#if UNITY_EDITOR
			if( s_import_root != null )
			{
				string path = Path.Combine( s_import_root, Normalise( filename ) );

				return( File.Exists( path ) ? File.ReadAllBytes( path ) : null );
			}
#endif

			TextAsset text = GameData.Get().Find_Text( Normalise( filename ) );

			return( (text != null) ? text.bytes : null );
		}

		public static uint Get_File_Size( string filename )
		{
			byte[] d = Get_File( filename );

			return( (d != null) ? (uint)d.Length : 0 );
		}

		// Disk path for a (possibly relative) filename
		public static string Disk_Path( string filename )
		{
			if( string.IsNullOrEmpty( filename ) )
				return( "" );

			if( Path.IsPathRooted( filename ) )
				return( filename );

			if( s_path_data == null )
				Setup_Data_Path( "Nebula-Design", "Iridium" );

			return( s_path_data + filename.Replace( '\\', '/' ) );
		}
	}

	// ==============================================================================================================
	// Swap chain
	// ==============================================================================================================
	public class D3D_SwapChain
	{
		int m_width, m_height;

		public void Set_Size( int width, int height )
		{
			m_width  = width;
			m_height = height;
		}

		// Pixel size
		public v2d Get_Size()
		{
			return( new v2d( (float)m_width, (float)m_height ) );
		}

		// Note: swap chain aspect is height / width (the viewport aspect is width / height)
		public float Get_Aspect()
		{
			return( (float)m_height / (float)m_width );
		}

		public void Clear_Depth_Stencil( float depth )
		{
			Render_Backend.Clear_Depth( depth );
		}

		public void Clear_Render_Target( RGBA colour )
		{
			Render_Backend.Clear_Colour( colour );
		}

		// Render target stack. The targets are m_buffer and the two glow buffers (Render_Backend.T_*).
		int   m_current_render_target = Render_Backend.T_Buffer;
		int[] m_rt_stack = new int[ 8 ];
		int   m_rts_index;

		public void Reset_Render_Target()
		{
			m_current_render_target = Render_Backend.T_Buffer;
			m_rts_index             = 0;
		}

		public void Set_Render_Target( int target )
		{
			m_current_render_target = target;

			Render_Backend.Set_Target( target );
		}

		public void Push_Render_Target()
		{
			m_rt_stack[ m_rts_index++ ] = m_current_render_target;
		}

		public void Pop_Render_Target( bool restore )
		{
			if( m_rts_index == 0 )
			{
				App.Error( true, "Render Target stack is empty!!!" );
				return;
			}

			int rt = m_rt_stack[ --m_rts_index ];

			if( restore )
				Set_Render_Target( rt );
			else
				m_current_render_target = rt;
		}
	}

	// ==============================================================================================================
	// Viewport
	// ==============================================================================================================
	public class JEng_Viewport
	{
		JEng_Window m_jwin;
		v2d         m_size;
		float       m_aspect;

		public JEng_Viewport( JEng_Window jwin )
		{
			m_jwin   = jwin;
			m_size   = new v2d(1,1);
			m_aspect = 1.0f;
		}

		public void Set_Size( v2d size )
		{
			m_size   = size;
			m_aspect = m_size.x / m_size.y;

			v2d sz = m_jwin.Get_Swap_Chain().Get_Size() * m_size;

			m_aspect = sz.x / sz.y;

			Render_Backend.Set_Viewport( new v2d(0,0), m_size );
		}

		public v2d Get_Size()
		{
			return( m_size );
		}

		public float Get_Aspect()
		{
			return( m_aspect );
		}
	}

	// ==============================================================================================================
	// Window
	// ==============================================================================================================
	public class JEng_Window
	{
		D3D_SwapChain m_d3d_swap_chain;
		JEng_Viewport m_viewport;
		Input_Devices         m_input;
		Console       m_console = new Console();

		// Frame timing
		uint   m_frame_count;
		uint   m_fps;
		Timer  m_fps_timer;
		Timer  m_frame_timer;
		float  m_seconds_per_frame;
		float  m_time_scale;
		bool   m_slow_down;

		public JEng_Window( int width, int height, int hz )
		{
			m_d3d_swap_chain = new D3D_SwapChain();
			m_d3d_swap_chain.Set_Size( width, height );

			m_viewport = new JEng_Viewport( this );

			m_input = new Input_Devices();
			m_input.Initialize();

			m_frame_count       = 0;
			m_fps               = 0;
			m_fps_timer         = new Timer();
			m_frame_timer       = new Timer();
			m_time_scale        = 1.0f;
			m_slow_down         = true;
			m_seconds_per_frame = 1.0f / (float)hz;

			m_fps_timer.Reset();
			m_frame_timer.Reset();
		}

		public D3D_SwapChain Get_Swap_Chain()    { return( m_d3d_swap_chain ); }
		public JEng_Viewport Get_Viewport( uint index ) { return( m_viewport ); }
		public Input_Devices         Get_Input()         { return( m_input ); }
		public uint          Get_FPS()           { return( m_fps ); }
		public Console       Get_Console()       { return( m_console ); }

		public void Set_Slowdown( bool slow_down )  { m_slow_down = slow_down; }
		public void Set_Refresh_Hz( float hz )      { m_seconds_per_frame = 1.0f / (float)hz; }

		// --------------------------------------------------------------------------------------------------------------
		// Glow buffers (JEng_Window::Initialize). "Quarter size" in the comments, but the C++ makes them an eighth
		// of the screen size (>> 3). Render_Backend makes the render textures (one pair per glow sequence in a frame);
		// here the two buffers are markers in the draw list, and the size follows the output size.
		// --------------------------------------------------------------------------------------------------------------
		Sprite        m_gfx;
		Texture[]     m_glow = new Texture[ 2 ];
		int           m_glow_w, m_glow_h;

		void Setup_Glow_Buffers()
		{
			v2d sz = m_d3d_swap_chain.Get_Size();
			int hw = Math.Max( 1, (int)sz.x >> 2 );		// refactor: quarter size (was an eighth) for the glow outline
			int hh = Math.Max( 1, (int)sz.y >> 2 );

			if( (m_gfx != null) && (hw == m_glow_w) && (hh == m_glow_h) )
				return;

			m_glow_w = hw;
			m_glow_h = hh;

			Render_Backend.Set_Glow_Size( hw, hh );

			for( int i=0; i<2; i++ )
			{
				if( m_glow[ i ] == null )
					m_glow[ i ] = new Texture( i );
			}

			// Setup a sprite so offscreen rendering (Glow effect) can be draw back to screen. Texture 0 is m_buffer,
			// which Iridium never draws through this sprite (the port has no handle to it here).
			if( m_gfx == null )
			{
				m_gfx = new Sprite( this );
				m_gfx.Allocate_Textures( 3 );
				m_gfx.Allocate_Frames( 8 );
				m_gfx.Allocate_Cells( 1 );
				m_gfx.Set_Cell( 0, new v2d(0,0), new v2d(1,1) );
			}

			m_gfx.Set_Texture( 0, null );
			m_gfx.Set_Texture( 1, m_glow[0] );
			m_gfx.Set_Texture( 2, m_glow[1] );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Glow_Setup()
		{
			m_d3d_swap_chain.Push_Render_Target();

			m_d3d_swap_chain.Set_Render_Target( Render_Backend.T_Glow_0 );

			m_d3d_swap_chain.Clear_Render_Target( new RGBA(0,0,0,0) );
			m_d3d_swap_chain.Clear_Depth_Stencil( 1.0f );
		}

		public void Glow_Render( uint loops, RGBA colour, v2d position )
		{
			uint i;

			Sprite_Shader.Set_Size( (float)m_glow_w, (float)m_glow_h );

			// Set frame according to buffer size (quater)
			m_gfx.Clear_Frames();
			m_gfx.Set_Frame( -1, 0, new v2d(0,0), new v2d(1,1), 0.0f, RGBA.WHITE, S_Top_Left );

			// Loop blur
			for( i=0; i<loops; i++ )
			{
				// Horizontal blur
				Sprite_Shader.Clear_Textures();

				m_d3d_swap_chain.Set_Render_Target( Render_Backend.T_Glow_1 );

				Sprite_Shader.Set_Vertex_Shader( Spr_VShaders.SVS_Blur_H );
				Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Blur_More );
				m_gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, 1, S_Top_Left|S_Alpha|S_Clamp );

				// Vertical blur
				Sprite_Shader.Clear_Textures();

				m_d3d_swap_chain.Set_Render_Target( Render_Backend.T_Glow_0 );

				Sprite_Shader.Set_Vertex_Shader( Spr_VShaders.SVS_Blur_V );
				Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Blur_More );
				m_gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, 2, S_Top_Left|S_Alpha|S_Clamp );
			}

			// Enlarge glow back to screen
			// Restore render targets etc
			Sprite_Shader.Clear_Textures();

			m_d3d_swap_chain.Pop_Render_Target( true );

			// Set frame according to buffer size (quater)
			m_gfx.Clear_Frames();
			m_gfx.Set_Frame( -1, 0, new v2d(0,0), new v2d(1,1), 0.0f, RGBA.WHITE, S_Top_Left );

			// Render
			Sprite_Shader.Set_Vertex_Shader( Spr_VShaders.SVS_Normal );
			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Colour );
			Sprite_Shader.Set_Time( JEng.Get_Seconds_Active() );
			Sprite_Shader.Set_Size( m_d3d_swap_chain.Get_Size().x, m_d3d_swap_chain.Get_Size().y );
			Sprite_Shader.Set_Position( position );

			m_gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, 1, S_Top_Left|S_Addition|S_Filter|S_Clamp, colour );

			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Normal );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Refactor (James): the tile layer glow as a soft outline just outside the layer drawn into the glow buffer
		// (after Glow_Setup), in place of Glow_Render's blur. After Thrusters 2's sprite outline glow (Sprites/Outline
		// Glow); the colour and the fade in near the player are the original glow's.
		public const float OUTLINE_WIDTH    = 56.0f / 1080.0f;		// halo width, of the screen height
		public const float OUTLINE_SOFTNESS = 1.0f;					// 0 hard edge, 1 fades to nothing at the outer edge

		public void Glow_Outline( RGBA colour, v2d position )
		{
			v2d sz = m_d3d_swap_chain.Get_Size();

			Sprite_Shader.Clear_Textures();

			m_d3d_swap_chain.Pop_Render_Target( true );

			m_gfx.Clear_Frames();
			m_gfx.Set_Frame( -1, 0, new v2d(0,0), new v2d(1,1), 0.0f, RGBA.WHITE, S_Top_Left );

			Sprite_Shader.Set_Vertex_Shader( Spr_VShaders.SVS_Normal );
			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Outline );
			Sprite_Shader.Set_Size( sz.x, sz.y );
			Sprite_Shader.Set_Position( position );
			Sprite_Shader.Set_Values( new v2d( OUTLINE_WIDTH * (sz.y / sz.x), OUTLINE_WIDTH ), new v2d( OUTLINE_SOFTNESS, 0.0f ), new v2d(0,0), new v2d(0,0) );

			m_gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, 1, S_Top_Left|S_Addition|S_Filter|S_Clamp, colour );

			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Normal );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Screen dump via print screen / sys request key: "screen_grab <window id>-<nnn>.jpg" in the current
		// folder, numbered past any that already exist
		// --------------------------------------------------------------------------------------------------------------
		public void Save_To_Disk( string filename )
		{
			string fname;
			int    frame = 0;

			fname = string.Format( "{0} {1}-{2:000}.jpg", filename, 0, frame++ );

			while( File.Exists( fname ) )
				fname = string.Format( "{0} {1}-{2:000}.jpg", filename, 0, frame++ );

			App.app.StartCoroutine( Grab_Screen( fname ) );
		}

		static System.Collections.IEnumerator Grab_Screen( string fname )
		{
			yield return new WaitForEndOfFrame();

			Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();

			try
			{
				File.WriteAllBytes( fname, t.EncodeToJPG() );
			}
			catch( Exception e )
			{
				App.Log( "Unable to save \"" + fname + "\": " + e.Message + "\n" );
			}

			UnityEngine.Object.Destroy( t );
		}

		// Called once per frame after the game render (the end of JEng_Window::Update)
		public void End_Frame()
		{
			// Draw this frame's commands (refactor Phase 2: Unity renderers in place of the D3D present)
			Render_Backend.Render_Frame( m_d3d_swap_chain.Get_Size() );

			Key_States kb = Get_Input().Get_Keyboard();

			if( (kb != null) && kb.m_key[ DIK.DIK_SYSRQ ].Pressed() )
			{
				Save_To_Disk( "screen_grab" );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		// Called once per frame before the game update (JEng_Window::Update)
		public void Begin_Frame()
		{
			// Track the real output size (the C++ swap chain size is fixed by the window)
			m_d3d_swap_chain.Set_Size( Screen.width, Screen.height );

			// New command list for this frame
			Render_Backend.Begin_Frame();
			m_d3d_swap_chain.Reset_Render_Target();
			Setup_Glow_Buffers();

			// Offscreen buffer (m_buffer->Clear( RGBA(0,0,0,0), 1.0f ))
			m_d3d_swap_chain.Clear_Render_Target( new RGBA( 0, 0, 0, 0 ) );
			m_d3d_swap_chain.Clear_Depth_Stencil( 1.0f );

			// Update the timer
			Update_Timer();

			// Update input
			m_input.Sample();

			// While the console is open the mouse buttons are its own (Get_State is true when it is closed)
			if( !m_console.Get_State() )
				m_input.Get_Mouse()?.Clear();

			// Update Intuition (the console is the only Intuition window Iridium uses)
			m_console.Update();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Update_Timer()
		{
			Timer.Update();

			// Calculate frame rate
			m_frame_count++;

			if( m_fps_timer.Expired() )
			{
				m_fps_timer.Set_Seconds( 1.0f );

				m_fps = m_frame_count;

				m_frame_count = 0;
			}

			if( m_seconds_per_frame > 0.0f )
			{
				// The C++ busy waits here until 1/hz has passed (m_slow_down). In Unity the frame
				// rate is limited by Application.targetFrameRate instead (set by App).

				// Calculate time scale
				if( m_frame_count > 1 )
				{
					float sec = m_frame_timer.Elapsed_Seconds();

					m_time_scale = sec / m_seconds_per_frame;
				}

				// Avoid first rate time scale jump
				// ORIGINAL BUG: m_frame_count is reset every second by the fps counter above, so one frame
				// per second also gets a time scale of exactly 1 whatever the real frame time was.
				else
				{
					m_time_scale = 1.0f;
				}

				m_frame_timer.Reset();
			}
			else
			{
				m_time_scale = 1.0f;
			}
		}

		public float Get_Time_Scale()
		{
			float adjust = m_seconds_per_frame / (1.0f / 60.0f);

			return( m_time_scale * adjust );
		}

		public float Get_Seconds_Per_Frame()
		{
			return( m_seconds_per_frame );
		}

		public void Set_Frame_Rate( int hz )
		{
			m_seconds_per_frame = 1.0f / (float)hz;
		}
	}
}
