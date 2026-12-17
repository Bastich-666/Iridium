// --------------------------------------------------------------------------------------------------------------
// Port of the parts of JEng5 JEng.cpp / D3D Device.cpp used by Iridium:
//   JEng           - global engine (data paths, resource files, global config)
//   JEng_Window    - frame timer / time scale, swap chain, viewport, input
//   D3D_SwapChain  - size / aspect, depth clear
//   JEng_Viewport  - size / aspect
//
// The original 7z resource file is replaced by the imported project data (DataIndex asset).
// Disk paths (save data) live in Application.persistentDataPath (the original used
// "Saved Games/Nebula-Design/Iridium").
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using UnityEngine;

namespace Iridium
{
	// ==============================================================================================================
	// Global engine
	// ==============================================================================================================
	public static class JEng
	{
		static DataIndex s_index;
		static string    s_path_data = null;
		static string    s_path_texture = "data/textures/";

		// Global config (JEng.cpp: Config config)
		public static Config config = new Config();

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
			s_index = Resources.Load<DataIndex>( "DataIndex" );

			if( s_index == null )
				Debug.LogError( "JEng: DataIndex asset not found (run Iridium > Import Original Data)" );
			else
				s_index.Build();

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

		public static UnityEngine.Object Get_Asset( string filename )
		{
			if( s_index == null )
				return( null );

			return( s_index.Find( Normalise( filename ) ) );
		}

		public static byte[] Get_File( string filename )
		{
			UnityEngine.Object o = Get_Asset( filename );

			if( o is TextAsset ta )
				return( ta.bytes );

			if( o is SpriteSheet ss )
				return( ss.m_source );

			return( null );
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
			SpriteBatch.Clear_Depth( depth );
		}

		public void Clear_Render_Target( RGBA colour )
		{
			SpriteBatch.Clear_Colour( colour );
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

			SpriteBatch.s_viewport_size = new Vector2( m_size.x, m_size.y );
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
		Input         m_input;
		Console       m_console = new Console();
		Sound_System  m_sound;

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

			m_input = new Input();
			m_input.Initialize();

			m_sound = new Sound_System();
			if( !m_sound.Initialize( 1024 ) )
				App.Error( true, "Failed to initialize the sound system\n" );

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
		public Input         Get_Input()         { return( m_input ); }
		public Sound_System  Get_Sound_System()  { return( m_sound ); }
		public uint          Get_FPS()           { return( m_fps ); }
		public Console       Get_Console()       { return( m_console ); }

		public void Set_Slowdown( bool slow_down )  { m_slow_down = slow_down; }
		public void Set_Refresh_Hz( float hz )      { m_seconds_per_frame = 1.0f / (float)hz; }

		// --------------------------------------------------------------------------------------------------------------
		// Called once per frame before the game update (JEng_Window::Update)
		public void Begin_Frame()
		{
			// Track the real output size (the C++ swap chain size is fixed by the window)
			m_d3d_swap_chain.Set_Size( Screen.width, Screen.height );

			// New command list for this frame
			SpriteBatch.Begin_Frame();

			// Offscreen buffer (m_buffer->Clear( RGBA(0,0,0,0), 1.0f ))
			m_d3d_swap_chain.Clear_Render_Target( new RGBA( 0, 0, 0, 0 ) );
			m_d3d_swap_chain.Clear_Depth_Stencil( 1.0f );

			// Update the timer
			Update_Timer();

			// Update input
			m_input.Sample();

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
