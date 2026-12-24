// --------------------------------------------------------------------------------------------------------------
// The game's window: the output size and viewport, the frame's time step, input and the console (from JEng5
// JEng_Window, D3D_SwapChain and JEng_Viewport; refactor Phase 8d). The glow buffers are in Render/Window_Glow.cs.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using UnityEngine;

namespace Iridium
{
	public partial class Game_Window
	{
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
		// Output size in pixels, and the viewport (0-1 of the output, the letterbox)
		int   m_width, m_height;
		v2d   m_viewport_size   = new v2d(1,1);
		float m_viewport_aspect = 1.0f;

		public v2d Get_Size()
		{
			return( new v2d( (float)m_width, (float)m_height ) );
		}

		// Note: the output's aspect is height / width (the viewport aspect is width / height)
		public float Get_Aspect()
		{
			return( (float)m_height / (float)m_width );
		}

		public void Set_Viewport_Size( v2d size )
		{
			m_viewport_size = size;

			v2d sz = Get_Size() * m_viewport_size;

			m_viewport_aspect = sz.x / sz.y;

			Render_Backend.Set_Viewport( new v2d(0,0), m_viewport_size );
		}

		public v2d   Get_Viewport_Size()   { return( m_viewport_size ); }
		public float Get_Viewport_Aspect() { return( m_viewport_aspect ); }

		// --------------------------------------------------------------------------------------------------------------
		Input_Devices m_input;
		Console       m_console = new Console();

		// Frame timing
		uint   m_frame_count;
		uint   m_fps;
		Timer  m_fps_timer;
		Timer  m_frame_timer;
		float  m_seconds_per_frame;
		float  m_time_scale;
		bool   m_slow_down;

		public Game_Window( int width, int height, int hz )
		{
			m_width  = width;
			m_height = height;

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

		public Input_Devices Get_Input()         { return( m_input ); }
		public uint          Get_FPS()           { return( m_fps ); }
		public Console       Get_Console()       { return( m_console ); }

		public void Set_Slowdown( bool slow_down )  { m_slow_down = slow_down; }
		public void Set_Refresh_Hz( float hz )      { m_seconds_per_frame = 1.0f / (float)hz; }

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
			Render_Backend.Render_Frame( Get_Size() );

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
			m_width  = Screen.width;
			m_height = Screen.height;

			// New command list for this frame
			Render_Backend.Begin_Frame();
			Reset_Render_Target();
			Setup_Glow_Buffers();

			// Offscreen buffer (m_buffer->Clear( RGBA(0,0,0,0), 1.0f ))
			Render_Backend.Clear_Colour( new RGBA( 0, 0, 0, 0 ) );
			Render_Backend.Clear_Depth( 1.0f );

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
