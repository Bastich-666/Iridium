// --------------------------------------------------------------------------------------------------------------
// Render capture (development aid): boots App outside play mode, steps to a few fixed scenes and saves what
// the camera renders to Logs/capture/<tag>_<scene>.png. Used to compare renderers by eye.
//
//   Unity.exe -batchmode -projectPath <project> -executeMethod Iridium.EditorTools.RenderCapture.Run
//             -captureTag before -quit -logFile Logs/capture.log
//
// Needs a graphics device, so run it without -nographics. Frame timing is real time, so two runs reach
// similar but not identical game states.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using System.Reflection;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;
using static Iridium.IMode;

namespace Iridium.EditorTools
{
	public static class RenderCapture
	{
		static string s_tag = "capture";
		static Camera s_camera;
		static int    s_probe_level = -1, s_probe_shot, s_probe_x = -1, s_probe_y;

		public static void Run()
		{
			string[] args = Environment.GetCommandLineArgs();

			for( int i=0; i<args.Length-1; i++ )
				if( args[ i ] == "-captureTag" )
					s_tag = args[ i+1 ];

			// -captureProbe level,shot,x,y (pixel from the top left)
			for( int i=0; i<args.Length-1; i++ )
			{
				if( args[ i ] == "-captureProbe" )
				{
					string[] p = args[ i+1 ].Split( ',' );
					s_probe_level = int.Parse( p[ 0 ] );
					s_probe_shot  = int.Parse( p[ 1 ] );
					s_probe_x     = int.Parse( p[ 2 ] );
					s_probe_y     = int.Parse( p[ 3 ] );
				}
			}

			Directory.CreateDirectory( "Logs/capture" );

			GameObject go = new GameObject( "Capture App" );

			try
			{
				s_camera = Camera.main;

				if( s_camera == null )
				{
					GameObject cgo = new GameObject( "Capture Camera" );
					cgo.tag            = "MainCamera";
					s_camera           = cgo.AddComponent<Camera>();
					s_camera.clearFlags      = CameraClearFlags.SolidColor;
					s_camera.backgroundColor = Color.black;
					s_camera.orthographic    = true;
					cgo.transform.position   = new Vector3( 0, 0, -10 );
				}

				// Fixed frame times from here on (see Frame)
				Timer.s_manual_clock = Timer.Ticks_Per_Second();

				App app = go.AddComponent<App>();

				Invoke( app, "Awake" );

				Debug.Log( "CAPTURE: screen " + Screen.width + "x" + Screen.height + " tag " + s_tag );

				// Title
				Step( app, 60 );
				Capture( "title" );

				// Hiscores (clip rectangle)
				app.Setup_Frontend( C_Hiscores_Normal );
				Step( app, 60 );
				Capture( "hiscores" );

				// Level 1-1 (glow layers), level 2-2 (heat), level 2-4 (assembly)
				Play_Level( app, 0, new int[] { 10, 30, 60, 300, 1200 } );
				Play_Level( app, 5, new int[] { 10, 30, 60, 300, 1200 } );
				Play_Level( app, 7, new int[] { 10, 30, 60, 300, 900, 1500 } );

				// Two explosions as a destroyed enemy makes them, in level 1-1
				Play_Explosions( app, new int[] { 3, 12, 24, 40, 120 } );
				Play_Smoke( app, new int[] { 40, 80, 130 } );
				Capture_Menus( app );
				Play_Level( app, 0, new int[] { 120 } );
				app.m_shields.Init();
				app.m_shields.Add( GFX_Types.GFX_Shield, 0.35f, app.m_player );
				app.m_player.m_health = 1.0f;
				Frame( app );
				Capture( "shield_1" );
				for( int i=0; i<12; i++ )
					app.m_shields.Add( GFX_Types.GFX_Shield, 0.35f, app.m_player );
				Frame( app );
				Capture( "shield_13" );
				app.m_shields.Init();
				app.m_player.m_weapon = ZType.Z_Blaster;
				for( int i=0; i<120; i++ )
					Frame( app );
				app.m_controls.m_overload_charging = true;
				app.m_controls.m_overload_value    = 1.0f;
				Effect_Charge.Render();		// shown here: the frame's controls let the charge go
				app.m_pause = true;			// drawn without moving on
				Frame( app );
				Capture( "charge_full" );
				app.m_pause = false;
				app.m_controls.m_overload_charging = false;
				app.m_controls.m_overload          = 1;
				for( int i=0; i<8; i++ )
				{
					app.m_player.Main_Gun( true );
					Frame( app );
					app.m_controls.m_overload = 1;
				}
				Capture( "hot_shots" );
				Play_Level( app, 0, new int[] { 200 } );
				app.m_mode       = IMode.C_Level_Intro;
				app.m_fade_state = FState.Fade_Finished;
				Frame( app );
				Capture( "intro" );
				app.m_logo_pos = new v2d( 0.5f, 0.4f );		// where the logo comes to rest
				Frame( app );
				Capture( "intro_rest" );
				app.m_mode = IMode.C_Dead;
				Frame( app );
				Capture( "game_over" );
				Capture_Screens( app );
			}
			catch( Exception e )
			{
				Debug.LogError( "CAPTURE: exception " + e );
			}
			finally
			{
				App app = go.GetComponent<App>();

				if( app != null )
				{
					try { app.m_sounds.Stop_All(); Invoke( app, "OnDestroy" ); } catch( Exception ) { }
				}

				UnityEngine.Object.DestroyImmediate( go );
				Timer.s_manual_clock = 0;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Play_Level( App app, uint level, int[] shots )
		{
			app.m_gmode = GMode.GM_Normal;
			app.Start_Game( AppDefs.MAX_Save_States );

			app.m_player.m_level = (int)level;
			app.Setup_Level( level );

			int frame = 0;

			foreach( int shot in shots )
			{
				for( ; frame<shot; frame++ )
				{
					// Skip the level preview and the get ready delay (as the smoke test does)
					if( (app.m_mode == C_Level_Intro) && (frame >= 5) )
					{
						app.m_mode = C_Get_Ready;
						app.m_timer.Set_Seconds( 0.0f );
					}

					// Keep the player alive so the camera keeps scrolling
					app.m_player.m_health = 1.0f;

					Frame( app );
				}

				Capture( "level" + level + "_" + shot );

				if( (s_probe_level == (int)level) && (s_probe_shot == shot) )
					Probe();
			}
		}

		// An air explosion right of the player and a ground one below that, captured after the given frames
		static float s_debris;

		static void Play_Explosions( App app, int[] shots )
		{
			Play_Level( app, 0, new int[] { 120 } );

			Player p = app.m_player;

			app.Add_Explosion( GFX_Types.GFX_Explosion, GFX_Types.GFX_Glow, p.m_pos + new v2d( 0.2f, -0.08f ), new v2d(0,0), 6,
			                   new v2d(0.9f, 1.1f), 0.1f, 0.01f, new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), p.m_scale );
			app.Add_Explosion( GFX_Types.GFX_Explosion_Back, GFX_Types.GFX_Glow_Back, p.m_pos + new v2d( 0.2f, 0.12f ), new v2d(0,0), 3,
			                   new v2d(0.9f, 1.1f), 0.0f, 0.005f, new v2d(0.00005f, 0.0001f), new v2d(0.085f,-1), 1.0f );

			int frame = 0;

			foreach( int shot in shots )
			{
				for( ; frame<shot; frame++ )
				{
					p.m_health = 1.0f;
					Frame( app );
				}

				Effect_Debris.Tick( shot / 150.0f - s_debris, false, null, 0 );		// (Time stands still here)
				s_debris = shot / 150.0f;
				Frame( app );
				Capture( "boom_" + shot );
			}
		}

		// A smoke emitter on each side of depth 1.06 (the smoke and ground smoke batches), right of the player
		static void Play_Smoke( App app, int[] shots )
		{
			Play_Level( app, 0, new int[] { 120 } );

			Player p = app.m_player;

			// (Add_Emitter for a fixed place never finds a slot, an original quirk: the slots are set up here)
			app.m_smoke.m_emitters[ 0 ].Setup( 0.1f, p.m_pos + new v2d( 0.3f, -0.08f ), new v2d( 0.06f, 0.06f ), 1.1f );
			app.m_smoke.m_emitters[ 1 ].Setup( 0.1f, p.m_pos + new v2d( 0.3f, 0.12f ), new v2d( 0.04f, 0.04f ), 1.0f );
			app.m_smoke.m_emitter_max = 2;

			// And one on an enemy in view, as a destroyed greeble or turret adds its own
			foreach( NME n in app.m_spawner.m_nme )
			{
				if( (n != null) && !n.m_clipped && (n.m_osp.x > 0.55f) && (n.m_osp.x < 0.95f) && (n.m_osp.y > 0.2f) && (n.m_osp.y < 0.7f) )
				{
					bool added = app.m_smoke.Add_Emitter( 0.25f, n ) != null;
					Debug.Log( "CAPTURE: smoke on " + n.GetType().Name + " " + added );
					break;
				}
			}

			int frame = 0;

			foreach( int shot in shots )
			{
				for( ; frame<shot; frame++ )
				{
					p.m_health = 1.0f;
					Frame( app );
				}

				Capture( "smoke_" + shot );
			}
		}

		// The scrolling text pages part way through, and name entry's fireworks
		static void Capture_Screens( App app )
		{
			app.Setup_Frontend( C_Main_Menu );
			app.m_splash_fade.Set_Seconds( 0.0f );

			app.Start_Story();
			app.m_story.m_pos = -0.2f;
			Step( app, 2 );
			Capture( "story" );
			app.Start_Backers();
			app.m_backer.m_pos = -0.4f;
			Step( app, 2 );
			Capture( "backers" );
			app.Start_Instructions();
			app.m_instructions.m_pos = -0.2f;
			Step( app, 2 );
			Capture( "instructions" );
			app.Start_Credits();
			app.m_credits.m_pos = -0.3f;
			Step( app, 2 );
			Capture( "credits" );
			app.m_mode = C_Complete;
			app.m_completion.Start( -120.0f );
			app.m_completion.m_pos = -0.1f;
			Step( app, 2 );
			Capture( "complete" );

			app.m_gmode        = GMode.GM_Normal;
			app.m_hisc_index   = 2;
			app.m_continue_gid = 0;
			app.Setup_Name_Entry();
			for( int i=0; i<8; i++ )
			{
				v2d v = new v2d( 0.0f, 0.001f );
				v.Rotate( i * 0.8f );
				app.m_explosions.Add( GFX_Types.GFX_Explosion, GFX_Types.GFX_Glow, 1.0f / 60.0f, new v2d(0.5f,0.5f) + (v * 60.0f),
				                      new v2d(0.2f,-1), v, 1.0f, 0.0f, false );
			}
			app.m_shockwaves.Add( GFX_Types.GFX_Shockwave, 0.6f, new v2d(0.5f,0.5f), new v2d(0,0), new v2d(1.0f,-1), 0.1f, false );
			Step( app, 6 );
			Capture( "fireworks_1" );
			Step( app, 12 );
			Capture( "fireworks_2" );
		}

		// The options screen and the pause menu (their item lists)
		static void Capture_Menus( App app )
		{
			app.Setup_Frontend( C_Main_Menu );
			Step( app, 40 );
			Capture( "main_menu" );
			app.m_splash_fade.Set_Seconds( 1.0f );
			Step( app, 30 );
			Capture( "main_fade" );
			app.m_splash_fade.Set_Seconds( 0.0f );
			Step( app, 10 );
			app.m_menu.Select( app.g_options.m_id, true );
			Step( app, 40 );
			Capture( "options" );

			Play_Level( app, 0, new int[] { 60 } );
			app.m_menu.Select( app.g_quit.m_id, true );
			app.m_mode = C_Quit;
			Step( app, 40 );
			Capture( "pause" );

			// Shop, with money for some upgrades, part way through its slide in too, and the save slots
			Play_Level( app, 0, new int[] { 10 } );
			app.m_player.m_level = 4;
			app.m_mode           = C_Shop;
			app.Start_Shop();
			Step( app, 7 );
			Capture( "shop_slide" );
			Step( app, 40 );
			Capture( "shop" );
			app.m_menu.Select( app.g_saves.m_id, true );
			Step( app, 40 );
			Capture( "saves" );

			// Key and pad setup
			app.Setup_Main_Menu();
			app.m_menu.Select( app.g_keyboard.m_id, true );
			Step( app, 40 );
			Capture( "keys" );
			app.m_menu.Select( app.g_joypad.m_id, true );
			Step( app, 40 );
			Capture( "pad" );

			// Hiscores scrolled, so rows pass under the column titles
			app.Setup_Frontend( C_Hiscores_Normal );
			Step( app, 40 );
			app.m_hisc_y = -1.03f;
			Step( app, 1 );
			Capture( "hiscores_scrolled" );

			// Name entry, with a letter and then a wide key selected
			app.m_gmode        = GMode.GM_Normal;
			app.m_hisc_index   = 2;
			app.m_continue_gid = 0;
			app.Setup_Name_Entry();
			app.m_hisc_name    = "ABC";
			Step( app, 30 );
			Capture( "name_entry" );
			app.m_hisc_idx = 40;
			Step( app, 2 );
			Capture( "name_entry_wide" );
		}

		static void Step( App app, int frames )
		{
			for( int i=0; i<frames; i++ )
			{
				Frame( app );
			}
		}

		// Compares two capture sets: -compareTags before,after. Logs the pixels that differ for each scene and saves
		// Logs/capture/diff_<scene>.png (the first image dimmed, differing pixels in magenta). Needs no graphics.
		public static void Compare()
		{
			string[] args = Environment.GetCommandLineArgs();
			string   a = "before", b = "after";

			for( int i=0; i<args.Length-1; i++ )
			{
				if( args[ i ] == "-compareTags" )
				{
					string[] t = args[ i+1 ].Split( ',' );
					a = t[ 0 ];
					b = t[ 1 ];
				}
			}

			foreach( string path in Directory.GetFiles( "Logs/capture", a + "_*.png" ) )
			{
				string scene = Path.GetFileNameWithoutExtension( path ).Substring( a.Length + 1 );
				string other = "Logs/capture/" + b + "_" + scene + ".png";

				if( !File.Exists( other ) )
				{
					Debug.Log( "COMPARE: " + scene + " missing " + other );
					continue;
				}

				Texture2D ta = new Texture2D( 2, 2 );
				Texture2D tb = new Texture2D( 2, 2 );
				ta.LoadImage( File.ReadAllBytes( path ) );
				tb.LoadImage( File.ReadAllBytes( other ) );

				if( (ta.width != tb.width) || (ta.height != tb.height) )
				{
					Debug.Log( "COMPARE: " + scene + " sizes differ" );
					continue;
				}

				Color32[] pa = ta.GetPixels32();
				Color32[] pb = tb.GetPixels32();
				Color32[] pd = new Color32[ pa.Length ];
				int       differ = 0, max = 0;
				long      total = 0;

				for( int i=0; i<pa.Length; i++ )
				{
					int d = Math.Max( Math.Abs( pa[ i ].r - pb[ i ].r ), Math.Max( Math.Abs( pa[ i ].g - pb[ i ].g ), Math.Abs( pa[ i ].b - pb[ i ].b ) ) );

					total += d;
					max    = Math.Max( max, d );

					if( d > 24 )
					{
						differ++;
						pd[ i ] = new Color32( 255, 0, 255, 255 );
					}
					else
					{
						pd[ i ] = new Color32( (byte)(pa[ i ].r / 3), (byte)(pa[ i ].g / 3), (byte)(pa[ i ].b / 3), 255 );
					}
				}

				Texture2D td = new Texture2D( ta.width, ta.height, TextureFormat.RGBA32, false );
				td.SetPixels32( pd );
				td.Apply();
				File.WriteAllBytes( "Logs/capture/diff_" + scene + ".png", td.EncodeToPNG() );

				Debug.Log( "COMPARE: " + scene + " pixels over 24/255 apart " + differ + " of " + pa.Length +
				           " (" + (100.0f * differ / pa.Length).ToString( "0.00" ) + "%), mean " + ((float)total / pa.Length).ToString( "0.00" ) + ", max " + max );

				UnityEngine.Object.DestroyImmediate( ta );
				UnityEngine.Object.DestroyImmediate( tb );
				UnityEngine.Object.DestroyImmediate( td );
			}
		}

		// One game frame of exactly 1/60 second on the manual clock, so every run reaches the same game state
		static void Frame( App app )
		{
			Timer.s_manual_clock += Timer.Ticks_Per_Second() / 60;

			app.Run_Frame();
		}

		// ----------------------------------------------------------------------------------------------------------
		public static bool Is_Overlay( Camera cam )
		{
			return( cam.TryGetComponent( out UnityEngine.Rendering.Universal.UniversalAdditionalCameraData d ) &&
			        (d.renderType == UnityEngine.Rendering.Universal.CameraRenderType.Overlay) );
		}

		// Refactor Phase 6: the UI panel over the cameras' picture. Outside play mode nothing repaints it, so it
		// is asked to here (UIElementsRuntimeUtility is internal)
		static void Draw_UI( RenderTexture rt )
		{
			PanelSettings settings = UI_Screen.Settings;

			if( settings == null )
				return;

			const BindingFlags all  = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
			Type               util = typeof( UIDocument ).Assembly.GetType( "UnityEngine.UIElements.UIElementsRuntimeUtility" );

			settings.targetTexture = rt;

			util.GetMethod( "UpdatePanels", all ).Invoke( null, null );

			foreach( object panel in (System.Collections.IEnumerable)util.GetMethod( "GetSortedPlayerPanels", all ).Invoke( null, null ) )
			{
				util.GetMethod( "RepaintPanel", all ).Invoke( null, new object[] { panel } );
				util.GetMethod( "RenderPanel",  all ).Invoke( null, new object[] { panel, false } );
			}

			settings.targetTexture = null;
		}

		static void Capture( string name )
		{
			int w = Screen.width, h = Screen.height;

			RenderTexture rt = new RenderTexture( w, h, 24, RenderTextureFormat.ARGB32 );

			// Every camera in depth order (the letterbox camera, then the game)
			Camera[] cams = Camera.allCameras;
			Array.Sort( cams, (a, b) => a.depth.CompareTo( b.depth ) );

			foreach( Camera cam in cams )
			{
				// An overlay camera (the screen over the world, Phase 5) is drawn by its base camera's stack
				if( Is_Overlay( cam ) )
					continue;

				RenderTexture old = cam.targetTexture;

				cam.targetTexture = rt;
				cam.Render();
				cam.targetTexture = old;
			}

			Draw_UI( rt );

			RenderTexture prev = RenderTexture.active;
			RenderTexture.active = rt;

			Texture2D tex = new Texture2D( w, h, TextureFormat.RGB24, false );
			tex.ReadPixels( new Rect( 0, 0, w, h ), 0, 0 );
			tex.Apply();

			RenderTexture.active = prev;

			string path = "Logs/capture/" + s_tag + "_" + name + ".png";
			File.WriteAllBytes( path, tex.EncodeToPNG() );

			UnityEngine.Object.DestroyImmediate( tex );
			rt.Release();
			UnityEngine.Object.DestroyImmediate( rt );

			Debug.Log( "CAPTURE: saved " + path + " (" + Render_Backend.Commands.Count + " commands)" + ((s_probe_x >= 0) ? (" probe pixel " + Render_Pixel( s_probe_x, s_probe_y )) : "") );
		}

		// Renders the frame again with the draws switched on one at a time and logs the probe pixel after each,
		// so the draw that changes it can be found
		static void Probe()
		{
			Transform root = GameObject.Find( "Iridium Render" )?.transform;

			if( root == null )
				return;

			// Commands in the frame
			var commands = Render_Backend.Commands;

			for( int i=0; i<commands.Count; i++ )
			{
				Render_Backend.Command c = commands[ i ];

				Debug.Log( "PROBE: cmd " + i + " " + c.type +
				           ((c.type == Render_Backend.Cmd_Type.Draw) ? (" '" + c.sprite.Get_Name() + "' quads " + c.quads + " pass " + c.pass + " vs " + c.vshader + " ps " + c.pshader +
				                                                    " tex " + ((c.texture != null) ? c.texture.name : "none") + " colour " + c.colour + " clip " + c.clip +
				                                                    " pos " + c.world.m03 + "," + c.world.m13 + "," + c.world.m23 + " scale " + c.world.m00 + "," + c.world.m11) : "") +
				           ((c.type == Render_Backend.Cmd_Type.Tiles) ? (" '" + c.layer.m_name + "' halo " + c.halo) : "") +
				           ((c.type == Render_Backend.Cmd_Type.Clear_Depth) ? (" " + c.depth) : "") );
			}

			int n = root.childCount;
			bool[] was = new bool[ n ];
			MaterialPropertyBlock mpb = new MaterialPropertyBlock();

			for( int i=0; i<n; i++ )
			{
				MeshRenderer r = root.GetChild( i ).GetComponent<MeshRenderer>();
				was[ i ]  = r.enabled;
				r.enabled = false;
			}

			for( int k=-1; k<n; k++ )
			{
				MeshRenderer r = null;

				if( k >= 0 )
				{
					r = root.GetChild( k ).GetComponent<MeshRenderer>();

					if( !was[ k ] )
						continue;

					r.enabled = true;
				}

				Color px = Render_Pixel( s_probe_x, s_probe_y );

				string info = "";

				if( r != null )
				{
					r.GetPropertyBlock( mpb );
					UnityEngine.Texture t = mpb.GetTexture( "_MainTex" );
					info = " order " + r.sortingOrder + " mat " + r.sharedMaterial.name + " mesh " + r.GetComponent<MeshFilter>().sharedMesh.name +
					       " ps " + mpb.GetInt( "_PShader" ) + " tex " + ((t != null) ? t.name : "none") +
					       " pos " + r.transform.localPosition + " scale " + r.transform.localScale;
				}

				Debug.Log( "PROBE: after " + k + info + " pixel " + px );
			}

			for( int i=0; i<n; i++ )
				root.GetChild( i ).GetComponent<MeshRenderer>().enabled = was[ i ];
		}

		static Color Render_Pixel( int x, int y )
		{
			int w = Screen.width, h = Screen.height;

			RenderTexture rt = RenderTexture.GetTemporary( w, h, 24, RenderTextureFormat.ARGB32 );

			Camera[] cams = Camera.allCameras;
			Array.Sort( cams, (a, b) => a.depth.CompareTo( b.depth ) );

			foreach( Camera cam in cams )
			{
				// An overlay camera (the screen over the world, Phase 5) is drawn by its base camera's stack
				if( Is_Overlay( cam ) )
					continue;

				RenderTexture old = cam.targetTexture;

				cam.targetTexture = rt;
				cam.Render();
				cam.targetTexture = old;
			}

			RenderTexture prev = RenderTexture.active;
			RenderTexture.active = rt;

			Texture2D tex = new Texture2D( 1, 1, TextureFormat.RGBA32, false );
			tex.ReadPixels( new Rect( x, h - 1 - y, 1, 1 ), 0, 0 );
			tex.Apply();

			Color c = tex.GetPixel( 0, 0 );

			RenderTexture.active = prev;
			RenderTexture.ReleaseTemporary( rt );
			UnityEngine.Object.DestroyImmediate( tex );

			return( c );
		}

		static void Invoke( App app, string method )
		{
			MethodInfo m = typeof( App ).GetMethod( method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null );

			if( m == null )
				return;

			try
			{
				m.Invoke( app, null );
			}
			catch( TargetInvocationException e )
			{
				System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture( e.InnerException ).Throw();
			}
		}
	}
}
