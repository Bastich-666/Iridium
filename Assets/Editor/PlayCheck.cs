// --------------------------------------------------------------------------------------------------------------
// Play check (refactor Phase 4c): plays levels with a fixed clock, seed and input and dumps every object, field by
// field, at set frames, so a run after a change can be compared with a run recorded before it.
//
//   Unity.exe -batchmode -nographics -projectPath <project> -executeMethod Iridium.EditorTools.PlayCheck.Run
//             -playTag after [-playCompare base] [-playLevels all|0,5,7,t0] [-playFrames 2000]
//             -quit -logFile Logs/playcheck.log
//
//   -playTag      the run's name; its dumps go to Logs/playcheck/<tag>/ (gzipped text)
//   -playCompare  a tag recorded earlier; every dump is compared with it line by line
//   -playLevels   level indices (t0..t2 for the tutorials) or "all"; default 1-1, 2-2, 2-4, 3-1, 5-1
//   -playFrames   frames per level (default 2000)
//
// Rendering stage 7b: each dump also records the draw order (<name>.order.txt.gz): every renderer that would draw,
// back to front, named by what it shows rather than by its sorting numbers. A run compared with one that has these
// files is compared on them too.
//   -playShuffle  a seed: the objects step in their execution order, shuffled within each order (as Unity may run
//                 them), in place of list order. Differences from a list order run are expected.
//   -playWorldShot  also save the game's frame beside the world camera's view at each dump, and that view pulled
//                 back to four screens across (Logs/worldshot/;
//                 run without -nographics)
//
// Each frame is exactly 1/60 second on the manual clock (Timer.s_manual_clock) and runs as App.Update does
// (Begin_Frame, Update, Render, End_Frame). The keyboard is set after the frame's input sample: fire held with a
// short release every two seconds, and a fixed pattern on the arrow keys. The key map is the default one and the
// joypad is off, whatever config.txt holds. The player is kept alive (health 1) so every level runs its frames.
// User files go to a temp folder (as in the smoke test); the real save folder is never written.
//
// The dump is ObjectDumper's: the game's object list in order, then the enemy table. Logs the number of
// differences ("PLAYCHECK: ... differences"); a run of the same code twice must give 0.
//
// Refactor Phase 5: each frame also syncs the world as App.Update does, and each dump checks that the world, seen
// through the world camera, is the frame the game drew (Check_World; a mismatch counts as a difference).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Iridium.IMode;

namespace Iridium.EditorTools
{
	public static class PlayCheck
	{
		const string ROOT = "Logs/playcheck/";

		static readonly int[] s_dump_frames = { 1, 100, 250, 500, 1000, 1500, 2000 };

		static string   s_tag     = "play";
		static string   s_compare = null;
		static string   s_levels  = "0,5,7,8,16";
		static int      s_frames  = 2000;

		static int      s_differences, s_compared, s_dumps;
		static int      s_order_differences, s_order_lines, s_order_dumps;
		static int      s_transforms, s_transform_bad, s_layers, s_at_game_pos;		// Phase 5 world check
		static bool     s_world_shot;
		static System.Random s_shuffle;
		static Button[] s_keys;

		// ----------------------------------------------------------------------------------------------------------
		public static void Run()
		{
			string[] args = Environment.GetCommandLineArgs();

			s_world_shot = Array.IndexOf( args, "-playWorldShot" ) >= 0;

			s_shuffle = null;

			for( int i=0; i<args.Length-1; i++ )
			{
				switch( args[ i ] )
				{
					case "-playShuffle":  s_shuffle = new System.Random( int.Parse( args[ i+1 ] ) ); break;
					case "-playTag":      s_tag     = args[ i+1 ];             break;
					case "-playCompare":  s_compare = args[ i+1 ];             break;
					case "-playLevels":   s_levels  = args[ i+1 ];             break;
					case "-playFrames":   s_frames  = int.Parse( args[ i+1 ] ); break;
				}
			}

			s_differences = 0;
			s_compared    = 0;
			s_dumps       = 0;

			s_order_differences = 0;
			s_order_lines       = 0;
			s_order_dumps       = 0;

			if( Directory.Exists( ROOT + s_tag ) )
				Directory.Delete( ROOT + s_tag, true );

			Directory.CreateDirectory( ROOT + s_tag );

			if( (s_compare != null) && !Directory.Exists( ROOT + s_compare ) )
			{
				Debug.LogError( "PLAYCHECK: no recorded run " + ROOT + s_compare );
				return;
			}

			SceneSetup.Open_Main();

			GameObject go = new GameObject( "PlayCheck App" );

			try
			{
				// Fixed frame times from the boot on
				Timer.s_manual_clock = Timer.Ticks_Per_Second();
				ObjectDumper.Reset_Shared();

				App app = go.AddComponent<App>();

				Invoke( app, "Awake" );

				// User files to a temp folder, fixed controls
				string tmp = Application.temporaryCachePath.Replace( '\\', '/' ) + "/playcheck_data/";

				if( Directory.Exists( tmp ) )
					Directory.Delete( tmp, true );

				Directory.CreateDirectory( tmp );

				typeof( Game_Files ).GetField( "s_path_data", BindingFlags.Static | BindingFlags.NonPublic ).SetValue( null, tmp );

				app.m_controls.m_map    = new Controls().m_map;
				app.m_controls.m_joypad = null;

				Debug.Log( "PLAYCHECK: tag " + s_tag + " compare " + (s_compare ?? "none") + " levels " + s_levels + " frames " + s_frames );

				foreach( string level in Level_List( app ) )
				{
					try
					{
						Play( app, level );
					}
					catch( Exception e )
					{
						Debug.LogError( "PLAYCHECK: " + level + " exception " + e );
						s_differences++;
					}
				}
			}
			catch( Exception e )
			{
				Debug.LogError( "PLAYCHECK: exception " + e );
				s_differences++;
			}
			finally
			{
				App app = go.GetComponent<App>();

				if( app != null )
				{
					try { app.m_sounds.Stop_All(); Invoke( app, "OnDestroy" ); } catch( Exception ) { }
				}

				if( (s_keyboard != null) && s_keyboard.added )
					InputSystem.RemoveDevice( s_keyboard );

				s_keyboard = null;

				UnityEngine.Object.DestroyImmediate( go );
				Timer.s_manual_clock = 0;
				Timer.Update();
			}

			Debug.Log( "PLAYCHECK: world " + s_transforms + " objects and " + s_layers + " tile layers seen through the world camera, " + s_transform_bad +
			           " not where the game drew them; " + s_at_game_pos + " objects at their game position; tile layer drift " + Game_World.s_layer_drift );

			if( s_compare != null )
				Debug.Log( "PLAYCHECK: " + s_tag + " vs " + s_compare + ": " + s_differences + " differences in " + s_compared + " lines (" + s_dumps + " dumps)" );

			if( s_compare != null )
				Debug.Log( "PLAYCHECK: draworder vs " + s_compare + ": " + s_order_differences + " differences in " + s_order_lines + " lines (" + s_order_dumps + " dumps)" );
			else
				Debug.Log( "PLAYCHECK: recorded " + s_tag + " (" + s_dumps + " dumps), " + s_differences + " errors" );
		}

		// ----------------------------------------------------------------------------------------------------------
		static List<string> Level_List( App app )
		{
			List<string> list = new List<string>();

			if( s_levels == "all" )
			{
				for( uint i=0; i<app.m_level.m_count; i++ )
					list.Add( i.ToString() );

				for( uint i=0; i<app.m_level.m_tutorials; i++ )
					list.Add( "t" + i );
			}
			else
			{
				foreach( string s in s_levels.Split( ',' ) )
					list.Add( s.Trim() );
			}

			return( list );
		}

		// One level from its start, with dumps at the set frames
		static void Play( App app, string level )
		{
			string name;

			if( level.StartsWith( "t", StringComparison.Ordinal ) )
			{
				uint index = uint.Parse( level.Substring( 1 ) );

				name = "tutorial" + index;
				app.Start_Tutorial( index );
			}
			else
			{
				uint index = uint.Parse( level );

				name = "level" + index;

				app.m_gmode = GMode.GM_Normal;
				app.Start_Game( AppDefs.MAX_Save_States );

				app.m_player.m_level = (int)index;
				app.Setup_Level( index );

				// Every fourth level opens the shop first; leaving it sets the level up again (as Exit Shop does)
				if( app.m_mode == C_Shop )
					app.Setup_Level( index );

				// As Start_Game does after its level set up
				MiscMath.srand( 2103 );
			}

			s_keys = new Button[ 256 ];

			for( int i=0; i<256; i++ )
				s_keys[ i ] = new Button();

			int next = 0;

			for( int frame=1; frame<=s_frames; frame++ )
			{
				// Skip the level preview and the get ready delay (as the smoke test does)
				if( (app.m_mode == C_Level_Intro) && (frame >= 5) )
				{
					app.m_mode = C_Get_Ready;
					app.m_timer.Set_Seconds( 0.0f );
				}

				// Keep the player alive so every level runs its frames
				app.m_player.m_health = 1.0f;

				Frame( app, frame );

				while( (next < s_dump_frames.Length) && (s_dump_frames[ next ] < frame) )
					next++;

				// (a longer run also dumps every 250 frames past the listed ones, where the assemblies come)
				bool later = (frame > s_dump_frames[ s_dump_frames.Length-1 ]) && ((frame % 250) == 0);

				if( ((next < s_dump_frames.Length) && (s_dump_frames[ next ] == frame)) || (frame == s_frames) || later )
					Dump( app, name + "_" + frame.ToString( "0000" ) );
			}

			int count = 0;

			for( Object o = app.m_objects.m_first; !ReferenceEquals( o, null ); o = o.m_next )
				count++;

			Debug.Log( "PLAYCHECK: " + name + " after " + s_frames + " frames: mode " + app.m_mode + " player " + app.m_player.m_pos.x + "," + app.m_player.m_pos.y +
			           " cam " + app.m_pos.x + "," + app.m_pos.y + " score " + app.m_player.m_score + " objects " + count +
			           " (live " + Objects.Live_Count() + ", placed " + Objects.Placed_Count() + ", pool GameObjects " + Object_Pool.s_made + ", in use " + Object_Pool.s_in_use + "; effect frames " + Effect_Looks.s_quads + "; tile layers " + Level_Tiles.s_tile_draws + ", halo quads " + Tile_Glow.s_shown + ")" );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One game frame of exactly 1/60 second, as App.Update runs it, with the fixed input
		static void Frame( App app, int frame )
		{
			Timer.s_manual_clock += Timer.Ticks_Per_Second() / 60;

			Game_Window window = app.m_window;

			window.Begin_Frame();

			Feed_Keys( window.Get_Input().Get_Keyboard(), frame );
			Feed_Device( frame );

			app.Update( window );
			if( (s_shuffle != null) && Game_Clock.s_running )
				Step_Shuffled( app );

			app.Late_Update( window );

			Screen_Pictures.Begin_Frame();		// as App.LateUpdate
			app.Render( window );
			Screen_Pictures.End_Frame();

			Objects.Sync_Transforms();

			window.End_Frame();
		}

		// Fire (right shift in the default map) held, released for 10 frames every 120; up and down on a 4 second
		// cycle; right and left now and then
		static void Step_Shuffled( App app )
		{
			List<(int order, int roll, Object o)> list = new List<(int, int, Object)>();

			for( Object o = app.m_objects.m_first; !ReferenceEquals( o, null ); o = o.m_next )
			{
				DefaultExecutionOrder a = o.GetType().GetCustomAttribute<DefaultExecutionOrder>();

				list.Add( ((a != null) ? a.order : 0, s_shuffle.Next(), o) );
			}

			list.Sort( (x, y) => (x.order != y.order) ? x.order.CompareTo( y.order ) : x.roll.CompareTo( y.roll ) );

			foreach( (int order, int roll, Object o) e in list )
				e.o.Step();
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Feed_Keys( Key_States kb, int frame )
		{
			int v = frame % 240;
			int h = frame % 400;

			Key( kb, (int)DIK.DIK_RSHIFT, (frame % 120) < 110 );
			Key( kb, (int)DIK.DIK_UP,     v < 60 );
			Key( kb, (int)DIK.DIK_DOWN,   (v >= 120) && (v < 180) );
			Key( kb, (int)DIK.DIK_RIGHT,  h < 50 );
			Key( kb, (int)DIK.DIK_LEFT,   (h >= 200) && (h < 240) );
		}

		// The same keys on a made up keyboard, for what reads the Input System
		static Keyboard s_keyboard;

		static void Feed_Device( int frame )
		{
			if( (s_keyboard == null) || !s_keyboard.added )
				s_keyboard = InputSystem.AddDevice<Keyboard>();

			s_keyboard.MakeCurrent();

			KeyboardState state = new KeyboardState();

			foreach( uint dik in new[] { DIK.DIK_RSHIFT, DIK.DIK_UP, DIK.DIK_DOWN, DIK.DIK_RIGHT, DIK.DIK_LEFT } )
				state.Set( DIK.s_to_key[ dik ], s_keys[ dik ].Held() != 0 );

			InputState.Change( s_keyboard, state );
		}

		// The input sample clears the keyboard headless, so the held count is kept here
		static void Key( Key_States kb, int key, bool down )
		{
			s_keys[ key ].Update( down );
			kb.m_key[ key ].Set( s_keys[ key ].Held(), s_keys[ key ].Released() );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Dump( App app, string name )
		{
			ObjectDumper dump = new ObjectDumper();

			dump.Value( "mode", app.m_mode, typeof( IMode ) );
			dump.Value( "camera", app.m_pos, typeof( v2d ) );
			dump.Objects( app, null );
			dump.Value( "nme", app.m_spawner.m_nme, typeof( NME[] ) );

			s_dumps++;

			Check_World( app, name );
			if( s_world_shot )
				World_Shot( app, name );

			Write( ROOT + s_tag + "/" + name + ".txt.gz", dump.m_lines );

			Draw_Order_Dump( name );

			if( s_compare != null )
			{
				string other = ROOT + s_compare + "/" + name + ".txt.gz";

				if( !File.Exists( other ) )
				{
					Debug.LogWarning( "PLAYCHECK: " + name + " missing in " + s_compare );
					s_differences++;
					return;
				}

				Compare( name, Read( other ), dump.m_lines );
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// The world's draw order, as URP's 2D renderer sorts it with a perspective camera: by sorting layer, order in
		// layer, queue, then distance from the camera (not depth alone), farthest first. A line starting "=" has
		// nothing to set it apart from the one before (drawn in either order)
		static void Draw_Order_Dump( string name )
		{
			List<(int layer, int order, int queue, float depth, string what)> list = new List<(int, int, int, float, string)>();

			Vector3 eye = Game_World.World_Camera().transform.position;

			// (FindObjectsByType leaves out what is marked DontSave, as most of these are)
			foreach( Renderer r in Resources.FindObjectsOfTypeAll<Renderer>() )
			{
				if( !r.gameObject.scene.IsValid() || !r.gameObject.activeInHierarchy || !r.enabled || r.forceRenderingOff ||
				    (r.gameObject.layer != Game_World.World_Layer()) )
					continue;

				Vector3 middle = (r is ParticleSystemRenderer) ? r.transform.position : r.bounds.center;

				list.Add( (SortingLayer.GetLayerValueFromID( r.sortingLayerID ), r.sortingOrder,
				           (r.sharedMaterial != null) ? r.sharedMaterial.renderQueue : 0, -(middle - eye).sqrMagnitude, What( r )) );
			}

			list.Sort( (a, b) =>
			{
				int c = a.layer.CompareTo( b.layer );

				if( c == 0 )  c = a.order.CompareTo( b.order );
				if( c == 0 )  c = a.queue.CompareTo( b.queue );
				if( c == 0 )  c = a.depth.CompareTo( b.depth );
				if( c == 0 )  c = string.CompareOrdinal( a.what, b.what );

				return( c );
			} );

			List<string> lines = new List<string>( list.Count );

			for( int i=0; i<list.Count; i++ )
			{
				bool tie = (i > 0) && (list[ i ].layer == list[ i-1 ].layer) &&
				           (list[ i ].order == list[ i-1 ].order) && (list[ i ].queue == list[ i-1 ].queue) &&
				           (list[ i ].depth == list[ i-1 ].depth);

				lines.Add( (tie ? "= " : "  ") + list[ i ].what );
			}

			Write( ROOT + s_tag + "/" + name + ".order.txt.gz", lines );

			if( s_compare == null )
				return;

			string other = ROOT + s_compare + "/" + name + ".order.txt.gz";

			if( !File.Exists( other ) )
				return;

			List<string> was = Read( other );

			was.RemoveAll( l => l.Contains( "/Screen Picture " ) );
			int          n   = Math.Max( was.Count, lines.Count );

			s_order_dumps++;
			s_order_lines += n;

			for( int i=0; i<n; i++ )
			{
				string la = (i < was.Count)   ? was[ i ]   : "(end)";
				string lb = (i < lines.Count) ? lines[ i ] : "(end)";

				if( la != lb )
				{
					s_differences++;

					if( s_order_differences++ < 20 )
						Debug.LogWarning( "PLAYCHECK: draw order " + name + ": line " + i + " of " + was.Count + "/" + lines.Count +
						                  "\n  " + s_compare + ": " + la + "\n  " + s_tag + ": " + lb );

					// Everything after a moved line differs; one report a dump is enough
					return;
				}
			}
		}

		// What a renderer shows, the same from run to run: not where the charge's flicker (which follows the clock) or
		// the debris (which has its own random numbers) put theirs
		static string What( Renderer r )
		{
			Transform t      = r.transform;
			string    shader = (r.sharedMaterial != null) ? r.sharedMaterial.shader.name : "no material";
			bool      charge = false;

			for( Transform p = t; p != null; p = p.parent )
				charge |= (p.name == "Charge");

			Bounds b     = r.bounds;
			string place = " at " + b.center.x.ToString( "F3" ) + "," + b.center.y.ToString( "F3" ) +
			               " size " + b.size.x.ToString( "F3" ) + "," + b.size.y.ToString( "F3" );

			if( r is SpriteRenderer s )
			{
				string picture = (s.sprite != null) ? (s.sprite.texture.name + "/" + s.sprite.name) : "no sprite";

				if( charge )
					return( "charge " + picture + " " + shader );

				return( "sprite " + picture + " " + shader + " " + ColorUtility.ToHtmlStringRGBA( s.color ) + place );
			}

			if( r is ParticleSystemRenderer )
				return( "particles " + t.name + " " + shader + " at " + t.position.x.ToString( "F3" ) + "," + t.position.y.ToString( "F3" ) +
				        " size " + t.lossyScale.x.ToString( "F3" ) );

			MeshFilter filter = r.GetComponent<MeshFilter>();
			string     mesh   = ((filter != null) && (filter.sharedMesh != null)) ? filter.sharedMesh.name : r.GetType().Name;
			string     owner  = (t.parent != null) ? (t.parent.name + "/" + t.name) : t.name;

			return( "mesh " + owner + " " + mesh + " " + shader + ((t.name == "Debris") ? "" : place) );
		}

		static void Compare( string what, List<string> a, List<string> b )
		{
			int n = Math.Max( a.Count, b.Count );

			s_compared += n;

			for( int i=0; i<n; i++ )
			{
				string la = (i < a.Count) ? a[ i ] : "(end)";
				string lb = (i < b.Count) ? b[ i ] : "(end)";

				if( la != lb )
				{
					if( s_differences++ < 20 )
						Debug.LogWarning( "PLAYCHECK: " + what + ": line " + i + "\n  " + s_compare + ": " + la + "\n  " + s_tag + ": " + lb );

					// The rest of a dump is offset after a difference in its length; one report is enough
					if( a.Count != b.Count )
						return;
				}
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// Refactor Phase 5: the world must look, through the world camera, like the frame the game drew. Every live
		// object's transform must project onto its m_osp (with its m_rot), and every tile layer drawn this frame
		// must project where the backend drew it. A mismatch counts as a difference, so the run fails. Also counted
		// (not failed): the objects that are exactly at their game position (Game_World.From_Game, as the level's
		// markers are placed), which is every object drawn the enemies' way (NME::OSP).
		static void Check_World( App app, string name )
		{
			if( !Game_World.Active() )
				return;

			Camera cam = Game_World.World_Camera();
			int    bad = 0;

			foreach( Object o in Objects.Live() )
			{
				if( (UnityEngine.Object)o == null )
					continue;

				Transform t  = o.transform;
				Vector3   vp = cam.WorldToViewportPoint( t.position );
				float     tol = 1e-4f * Mathf.Max( 1.0f, Mathf.Max( Mathf.Abs( o.m_osp.x ), Mathf.Abs( o.m_osp.y ) ) );
				float     dx  = vp.x - o.m_osp.x;
				float     dy  = (1.0f - vp.y) - o.m_osp.y;

				s_transforms++;

				if( (Mathf.Abs( dx ) > tol) || (Mathf.Abs( dy ) > tol) || (vp.z <= 0.0f) ||
				    (Quaternion.Angle( t.localRotation, Quaternion.Euler( 0.0f, 0.0f, o.m_rot * Mathf.Rad2Deg ) ) > 0.01f) )
				{
					if( bad++ < 5 )
						Debug.LogWarning( "PLAYCHECK: " + name + " " + o.GetType().Name + " " + o.m_id + " seen at " + vp.x + "," + (1.0f - vp.y) +
						                  " (z " + vp.z + ") rot " + t.localEulerAngles.z + ", drawn at " + o.m_osp.x + "," + o.m_osp.y +
						                  " rot " + (o.m_rot * Mathf.Rad2Deg) );
				}

				if( (t.position - Game_World.From_Game( o.m_pos, Game_World.Depth_K( o.m_scale ) )).magnitude < 1e-3f * Game_World.Units() )
					s_at_game_pos++;
			}

			// The tile layers drawn this frame: two points of each layer, seen through the world camera and as drawn
			v2d swap = app.m_window.Get_Size();

			foreach( Level_Tile_Layer l in app.m_level.m_tiles.m_layers )
			{
				if( (l == null) || (l.m_world == null) || (l.m_world_frame != Game_World.s_frame - 1) )
					continue;

				s_layers++;

				foreach( Vector3 local in new Vector3[] { Vector3.zero, new Vector3( 37.0f, -11.0f, 0.0f ) } )
				{
					Vector3 drawn = l.m_world_local.MultiplyPoint3x4( local );
					Vector3 vp    = cam.WorldToViewportPoint( l.m_world.TransformPoint( local ) );
					float   dx    = vp.x - (0.5f + (drawn.x / swap.x));
					float   dy    = vp.y - (0.5f + (drawn.y / swap.y));

					if( (Mathf.Abs( dx ) > 1e-4f) || (Mathf.Abs( dy ) > 1e-4f) || (vp.z <= 0.0f) )
					{
						if( bad++ < 5 )
							Debug.LogWarning( "PLAYCHECK: " + name + " tile layer " + l.m_name + " point " + local + " seen at " + vp + ", drawn at " +
							                  (0.5f + (drawn.x / swap.x)) + "," + (0.5f + (drawn.y / swap.y)) );
					}
				}
			}

			if( bad > 0 )
			{
				Debug.LogError( "PLAYCHECK: " + name + " " + bad + " things in the world are not where the game drew them" );
				s_differences   += bad;
				s_transform_bad += bad;
			}
		}

		// -playWorldShot: Logs/worldshot/<dump>.png, the backend's frame beside the world camera's view of the World
		// layer, with the live objects (red) and the level's markers (green) dotted on it. Needs a graphics device.
		static void World_Shot( App app, string name )
		{
			if( !Game_World.Active() )
				return;

			int w = Screen.width, h = Screen.height;

			// The Game view's picture: every camera in depth order (the world camera and the screen over it)
			Texture2D a = Grab_All( w, h );

			Camera wc = Game_World.World_Camera();
			Texture2D bt = Grab( wc, w, h, 1 << Game_World.World_Layer() );

			foreach( Object o in Objects.Live() )
				if( (UnityEngine.Object)o != null )
					Dot( bt, wc, o.transform.position, Color.red );

			int markers = 0;
			foreach( Level_Placed lp in UnityEngine.Object.FindObjectsByType<Level_Placed>( FindObjectsInactive.Include, FindObjectsSortMode.None ) )
			{
				if( lp.gameObject.layer != Game_World.World_Layer() )
					continue;

				Dot( bt, wc, lp.transform.position, Color.green );
				markers++;
			}

			// Pulled back to see four screens across (what is off the screen as well)
			Vector3 cp = wc.transform.position;
			wc.transform.position = cp + new Vector3( 0, 0, -3.0f * Game_World.Units() );
			Texture2D far = Grab( wc, w, h, 1 << Game_World.World_Layer() );
			wc.transform.position = cp;

			Texture2D both = new Texture2D( w * 3, h, TextureFormat.RGB24, false );
			both.SetPixels( 0, 0, w, h, a.GetPixels() );
			both.SetPixels( w, 0, w, h, bt.GetPixels() );
			both.SetPixels( w * 2, 0, w, h, far.GetPixels() );
			both.Apply();
			Directory.CreateDirectory( "Logs/worldshot" );
			File.WriteAllBytes( "Logs/worldshot/" + name + ".png", both.EncodeToPNG() );

			UnityEngine.Object.DestroyImmediate( a );
			UnityEngine.Object.DestroyImmediate( bt );
			UnityEngine.Object.DestroyImmediate( far );
			UnityEngine.Object.DestroyImmediate( both );

			Transform pr = GameObject.Find( "Iridium Objects" ) != null ? GameObject.Find( "Iridium Objects" ).transform : null;
			Debug.Log( "WORLDSHOT: " + name + " markers " + markers + " cam " + wc.transform.position + " fov " + wc.fieldOfView + " aspect " + wc.aspect +
			           " G " + Game_World.Units() + " pool root " + (pr != null ? pr.position + " " + pr.lossyScale : "none") + " player " + app.m_player.transform.position );
		}

		static Texture2D Grab_All( int w, int h )
		{
			RenderTexture rt = new RenderTexture( w, h, 24, RenderTextureFormat.ARGB32 );

			Camera[] cams = Camera.allCameras;
			System.Array.Sort( cams, (x, y) => x.depth.CompareTo( y.depth ) );

			foreach( Camera cam in cams )
			{
				if( RenderCapture.Is_Overlay( cam ) )
					continue;

				RenderTexture old = cam.targetTexture;

				cam.targetTexture = rt;
				cam.Render();
				cam.targetTexture = old;
			}

			RenderTexture prev = RenderTexture.active;
			RenderTexture.active = rt;
			Texture2D tex = new Texture2D( w, h, TextureFormat.RGB24, false );
			tex.ReadPixels( new Rect( 0, 0, w, h ), 0, 0 );
			tex.Apply();
			RenderTexture.active = prev;
			rt.Release();
			UnityEngine.Object.DestroyImmediate( rt );
			return( tex );
		}

		static Texture2D Grab( Camera cam, int w, int h, int mask )
		{
			RenderTexture rt = new RenderTexture( w, h, 24, RenderTextureFormat.ARGB32 );
			RenderTexture old = cam.targetTexture;
			int oldmask = cam.cullingMask;
			if( mask != -1 ) cam.cullingMask = mask;
			cam.targetTexture = rt;
			cam.Render();
			cam.targetTexture = old;
			cam.cullingMask = oldmask;
			RenderTexture prev = RenderTexture.active;
			RenderTexture.active = rt;
			Texture2D tex = new Texture2D( w, h, TextureFormat.RGB24, false );
			tex.ReadPixels( new Rect( 0, 0, w, h ), 0, 0 );
			tex.Apply();
			RenderTexture.active = prev;
			rt.Release();
			UnityEngine.Object.DestroyImmediate( rt );
			return( tex );
		}

		static void Dot( Texture2D t, Camera cam, Vector3 p, Color c )
		{
			Vector3 v = cam.WorldToViewportPoint( p );
			if( v.z <= 0.0f ) return;
			int x = (int)(v.x * t.width), y = (int)(v.y * t.height);
			for( int i=-2; i<=2; i++ )
				for( int j=-2; j<=2; j++ )
					if( (x+i >= 0) && (x+i < t.width) && (y+j >= 0) && (y+j < t.height) )
						t.SetPixel( x+i, y+j, c );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Write( string path, List<string> lines )
		{
			using( FileStream f = File.Create( path ) )
			using( GZipStream z = new GZipStream( f, System.IO.Compression.CompressionLevel.Fastest ) )
			using( StreamWriter w = new StreamWriter( z, new UTF8Encoding( false ) ) )
			{
				foreach( string l in lines )
					w.WriteLine( l );
			}
		}

		static List<string> Read( string path )
		{
			List<string> lines = new List<string>();

			using( FileStream f = File.OpenRead( path ) )
			using( GZipStream z = new GZipStream( f, CompressionMode.Decompress ) )
			using( StreamReader r = new StreamReader( z, Encoding.UTF8 ) )
			{
				string l;

				while( (l = r.ReadLine()) != null )
					lines.Add( l );
			}

			return( lines );
		}

		// ----------------------------------------------------------------------------------------------------------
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
