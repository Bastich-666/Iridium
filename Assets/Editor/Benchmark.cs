// --------------------------------------------------------------------------------------------------------------
// Benchmark: a stress run of the levels with a fixed clock and input. In each level the ship, fully armed and
// kept alive, is put down at every assembly and at the busiest groups of enemies, holding fire, with extra big
// explosions set off round it. Every frame is rendered through the game's cameras and each part of it is timed.
//
//   Unity.exe -batchmode -projectPath <project> -executeMethod Iridium.EditorTools.Benchmark.Run
//             [-benchLevels all|0,5,7] [-benchFrames 480] [-benchSpots 4] [-benchBlasts 30]
//             [-benchWidth 1920] [-benchHeight 1080]
//             -quit -logFile Logs/benchmark.log
//
// -benchFrames is the frames at each spot, -benchSpots the busy groups besides the assemblies, -benchBlasts the
// frames between the extra explosions (0: none).
//
// Run without -nographics. Every frame goes to Logs/benchmark/frames.csv and a summary per level is logged
// ("BENCH: ..."). Times are from the editor (Mono, safety checks on), so they are higher than a build's: compare
// them with each other, not with a frame budget.
//
//   update   App.Update and Late_Update (the game)
//   draw     App.Render (the sprite frames, the render backend and the object looks)
//   sync     the objects' transforms
//   cameras  the cameras' culling and draw submission
//   gpu      waiting for the GPU to finish the frame (a one pixel read back)
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using static Iridium.IMode;
using Debug = UnityEngine.Debug;

namespace Iridium.EditorTools
{
	public static class Benchmark
	{
		const string ROOT = "Logs/benchmark/";

		struct Sample
		{
			public double update, draw, sync, cameras, gpu;
			public double transforms, looks, effects;		// parts of sync
			public double background;						// the background's share of effects, run again to time it
			public int    allocs, draws, world_draws, world_quads, meshes_built, objects, shots, collections;

			public double Total() { return( update + draw + sync + cameras + gpu ); }
		}

		static string   s_levels = "all";
		static int      s_frames = 480, s_spots = 4, s_blasts = 30, s_width = 1920, s_height = 1080;
		static Button[] s_keys;
		static Recorder s_alloc;
		static Dictionary<string, (long ticks, long calls)> s_kinds = new Dictionary<string, (long ticks, long calls)>();
		static int      s_total_frames;

		// ----------------------------------------------------------------------------------------------------------
		public static void Run()
		{
			string[] args = Environment.GetCommandLineArgs();

			for( int i=0; i<args.Length-1; i++ )
			{
				switch( args[ i ] )
				{
					case "-benchLevels":  s_levels = args[ i+1 ];              break;
					case "-benchFrames":  s_frames = int.Parse( args[ i+1 ] ); break;
					case "-benchSpots":   s_spots  = int.Parse( args[ i+1 ] ); break;
					case "-benchBlasts":  s_blasts = int.Parse( args[ i+1 ] ); break;
					case "-benchWidth":   s_width  = int.Parse( args[ i+1 ] ); break;
					case "-benchHeight":  s_height = int.Parse( args[ i+1 ] ); break;
				}
			}

			Directory.CreateDirectory( ROOT );

			StringBuilder csv = new StringBuilder( "level,frame,update,draw,sync,cameras,gpu,allocs,draws,world_draws,world_quads,meshes_built,objects,shots,collections\n" );

			GameObject    go  = new GameObject( "Benchmark App" );
			RenderTexture rt  = new RenderTexture( s_width, s_height, 24, RenderTextureFormat.ARGB32 );
			Texture2D     one = new Texture2D( 1, 1, TextureFormat.RGB24, false );

			s_alloc         = Recorder.Get( "GC.Alloc" );
			s_alloc.enabled = true;

			try
			{
				Timer.s_manual_clock = Timer.Ticks_Per_Second();

				App app = go.AddComponent<App>();

				Invoke( app, "Awake" );

				// User files to a temp folder, fixed controls
				string tmp = Application.temporaryCachePath.Replace( '\\', '/' ) + "/benchmark_data/";

				if( Directory.Exists( tmp ) )
					Directory.Delete( tmp, true );

				Directory.CreateDirectory( tmp );

				typeof( Game_Files ).GetField( "s_path_data", BindingFlags.Static | BindingFlags.NonPublic ).SetValue( null, tmp );

				app.m_controls.m_map    = new Controls().m_map;
				app.m_controls.m_joypad = null;

				Debug.Log( "BENCH: " + SystemInfo.processorType + ", " + SystemInfo.graphicsDeviceName + ", " + s_width + "x" + s_height + ", " + s_frames + " frames a spot" );

				List<uint> levels = new List<uint>();

				if( s_levels == "all" )
				{
					for( uint i=0; i<app.m_level.m_count; i++ )
						levels.Add( i );
				}
				else
				{
					foreach( string s in s_levels.Split( ',' ) )
						levels.Add( uint.Parse( s.Trim() ) );
				}

				List<Sample> all = new List<Sample>();

				foreach( uint level in levels )
				{
					List<Sample> samples = Play( app, level, rt, one, csv );

					Report( "level " + level, samples );
					all.AddRange( samples );
				}

				Report( "ALL", all );

				List<KeyValuePair<string, (long ticks, long calls)>> kinds = new List<KeyValuePair<string, (long ticks, long calls)>>( s_kinds );
				kinds.Sort( (x, y) => y.Value.ticks.CompareTo( x.Value.ticks ) );

				foreach( KeyValuePair<string, (long ticks, long calls)> k in kinds )
					Debug.Log( string.Format( CultureInfo.InvariantCulture, "BENCH: looks of {0}: {1:0.###} ms a frame, {2:0} objects a frame",
					                          k.Key, k.Value.ticks * 1000.0 / Stopwatch.Frequency / s_total_frames, k.Value.calls / (double)s_total_frames ) );
			}
			catch( Exception e )
			{
				Debug.LogError( "BENCH: exception " + e );
			}
			finally
			{
				File.WriteAllText( ROOT + "frames.csv", csv.ToString() );

				App app = go.GetComponent<App>();

				if( app != null )
				{
					try { app.m_sounds.Stop_All(); Invoke( app, "OnDestroy" ); } catch( Exception ) { }
				}

				UnityEngine.Object.DestroyImmediate( go );
				UnityEngine.Object.DestroyImmediate( one );
				rt.Release();
				UnityEngine.Object.DestroyImmediate( rt );

				Timer.s_manual_clock = 0;
				Timer.Update();
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		static List<Sample> Play( App app, uint level, RenderTexture rt, Texture2D one, StringBuilder csv )
		{
			app.m_gmode = GMode.GM_Normal;
			app.Start_Game( AppDefs.MAX_Save_States );

			app.m_player.m_level = (int)level;
			app.Setup_Level( level );

			// Every fourth level opens the shop first
			if( app.m_mode == C_Shop )
				app.Setup_Level( level );

			MiscMath.srand( 2103 );

			// Fully armed, through walls
			app.m_player.m_upgrades.Max_Loadout();
			app.m_cheats |= AppDefs.Cheat_Walls | AppDefs.Cheat_No_Score;

			s_keys = new Button[ 256 ];

			for( int i=0; i<256; i++ )
				s_keys[ i ] = new Button();

			List<v2d>    spots   = Busy_Spots( app );
			List<Sample> samples = new List<Sample>();
			Stopwatch    w       = new Stopwatch();
			System.Random random = new System.Random( 2103 );
			int          frame   = 0;

			Debug.Log( "BENCH: level " + level + " spots " + spots.Count );

			foreach( v2d spot in spots )
			{
				for( int f=0; f<s_frames; f++ )
				{
					frame++;

					// Skip the level preview and the get ready delay
					if( (app.m_mode == C_Level_Intro) && (frame >= 5) )
					{
						app.m_mode = C_Get_Ready;
						app.m_timer.Set_Seconds( 0.0f );
					}

					// Down at the spot, once the level is being played
					if( (f == 0) || ((frame < 90) && (app.m_mode != C_Active)) )
					{
						app.m_player.m_pos = spot;
						app.m_player.m_vec = new v2d( 0, 0 );
						app.Centre_Camera( spot );
					}

					app.m_player.m_health = 1.0f;

					if( (s_blasts > 0) && ((f % s_blasts) == 0) && (app.m_mode == C_Active) )
						Blast( app, random );

					Sample      s           = new Sample();
					Game_Window window      = app.m_window;
					int         collections = GC.CollectionCount( 0 );

					Timer.s_manual_clock += Timer.Ticks_Per_Second() / 60;

					window.Begin_Frame();

					Feed_Keys( window.Get_Input().Get_Keyboard(), frame );

					w.Restart();
					app.Update( window );
					app.Late_Update( window );
					s.update = w.Elapsed.TotalMilliseconds;

					w.Restart();
					app.Render( window );
					s.draw = w.Elapsed.TotalMilliseconds;

					Sync( ref s, w );

					window.End_Frame();

					w.Restart();
					Render_Cameras( rt );
					s.cameras = w.Elapsed.TotalMilliseconds;

					w.Restart();
					RenderTexture prev = RenderTexture.active;
					RenderTexture.active = rt;
					one.ReadPixels( new Rect( 0, 0, 1, 1 ), 0, 0 );
					RenderTexture.active = prev;
					s.gpu = w.Elapsed.TotalMilliseconds;
					s_total_frames++;

					s.allocs       = s_alloc.sampleBlockCount;
					s.collections  = GC.CollectionCount( 0 ) - collections;
					s.draws        = Render_Backend.s_draws;
					s.world_draws  = Render_Backend.s_world_draws;
					s.world_quads  = Render_Backend.s_world_quads;
					s.meshes_built = Render_Backend.s_meshes_built;
					s.objects      = Objects.Live_Count();
					s.shots        = Shots( app );

					// Only frames of play, and not the first ones after moving (the screen settling)
					if( (app.m_mode != C_Active) || (f < 30) )
						continue;

					samples.Add( s );

					csv.Append( string.Format( CultureInfo.InvariantCulture, "{0},{1},{2:0.000},{3:0.000},{4:0.000},{5:0.000},{6:0.000},{7},{8},{9},{10},{11},{12},{13},{14}\n",
					                           level, frame, s.update, s.draw, s.sync, s.cameras, s.gpu, s.allocs, s.draws, s.world_draws, s.world_quads, s.meshes_built, s.objects, s.shots, s.collections ) );
				}
			}

			return( samples );
		}

		// Where to put the ship: a little way left of each assembly, and of the groups with the most enemies on a
		// screen, no two within two screens of each other
		static List<v2d> Busy_Spots( App app )
		{
			List<v2d> enemies = new List<v2d>();
			List<v2d> spots   = new List<v2d>();

			for( Object o = app.m_objects.m_first; !ReferenceEquals( o, null ); o = o.m_next )
			{
				if( o is NME_Asm )
				{
					if( !Near( spots, o.m_pos.x - 0.35f ) )
						spots.Add( new v2d( o.m_pos.x - 0.35f, o.m_pos.y ) );
				}
				else if( o is NME )
					enemies.Add( o.m_pos );
			}

			for( int n=0; n<s_spots; n++ )
			{
				int best = -1, count = 0;

				for( int i=0; i<enemies.Count; i++ )
				{
					if( Near( spots, enemies[ i ].x - 0.35f ) )
						continue;

					int c = 0;

					foreach( v2d e in enemies )
						if( Math.Abs( e.x - enemies[ i ].x ) < 0.5f )
							c++;

					if( c > count )
					{
						count = c;
						best  = i;
					}
				}

				if( best < 0 )
					break;

				spots.Add( new v2d( enemies[ best ].x - 0.35f, enemies[ best ].y ) );
			}

			// A level with nothing placed: where the ship starts
			if( spots.Count == 0 )
				spots.Add( app.m_player.m_pos );

			return( spots );
		}

		static bool Near( List<v2d> spots, float x )
		{
			foreach( v2d s in spots )
				if( Math.Abs( s.x - x ) < 2.0f )
					return( true );

			return( false );
		}

		// A big explosion somewhere on the screen round the ship (as an assembly part going up)
		static void Blast( App app, System.Random random )
		{
			v2d pos = app.m_player.m_pos;

			pos.x += ((float)random.NextDouble() * 0.7f) - 0.1f;
			pos.y += ((float)random.NextDouble() * 0.6f) - 0.3f;

			app.Add_Explosion( GFX_Types.GFX_Explosion, GFX_Types.GFX_Glow, pos, new v2d(0,0), 12, new v2d(0.9f, 1.1f), 0.16f, 0.06f,
			                   new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), app.m_player.m_scale );
		}

		static int Shots( App app )
		{
			int n = 0;

			foreach( Zap z in app.m_weapons.m_zap )
				if( (z != null) && (z.m_gfx != null) )
					n++;

			return( n );
		}

		// Objects.Sync_Transforms, its three parts timed, and the looks timed by the kind of object
		static void Sync( ref Sample s, Stopwatch w )
		{
			bool active = Game_World.Active();

			if( active )
			{
				Game_World.Update_Camera();

				w.Restart();

				foreach( Object o in Objects.Live() )
					if( (UnityEngine.Object)o != null )
						o.Sync_Transform();

				s.transforms = w.Elapsed.TotalMilliseconds;

				w.Restart();

				foreach( Object o in Objects.Live() )
				{
					if( (UnityEngine.Object)o == null )
						continue;

					long t0 = Stopwatch.GetTimestamp();

					if( (o.m_look != null) && o.Off_Screen() )
						o.m_look.Hide();
					else
						o.Update_Look();

					string kind = o.GetType().Name;

					s_kinds.TryGetValue( kind, out (long ticks, long calls) v );
					s_kinds[ kind ] = (v.ticks + (Stopwatch.GetTimestamp() - t0), v.calls + 1);
				}

				s.looks = w.Elapsed.TotalMilliseconds;
			}

			w.Restart();
			Effect_Looks.Update( active );
			s.effects = w.Elapsed.TotalMilliseconds;

			// (into meshes already uploaded: the next frame clears them)
			w.Restart();
			App.app.m_background.Update_Look( active );
			s.background = w.Elapsed.TotalMilliseconds;

			Game_World.s_frame++;

			s.sync = s.transforms + s.looks + s.effects;
		}

		static void Render_Cameras( RenderTexture rt )
		{
			Camera[] cams = Camera.allCameras;
			Array.Sort( cams, (a, b) => a.depth.CompareTo( b.depth ) );

			foreach( Camera cam in cams )
			{
				// An overlay camera is drawn by its base camera's stack
				if( RenderCapture.Is_Overlay( cam ) )
					continue;

				RenderTexture old = cam.targetTexture;

				cam.targetTexture = rt;
				cam.Render();
				cam.targetTexture = old;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Report( string name, List<Sample> samples )
		{
			if( samples.Count == 0 )
			{
				Debug.Log( "BENCH: " + name + " no frames of play" );
				return;
			}

			int collections = 0;

			foreach( Sample s in samples )
				collections += s.collections;

			Debug.Log( "BENCH: " + name + " frames " + samples.Count +
			           " | total " + Stats( samples, s => s.Total() ) +
			           " | update " + Stats( samples, s => s.update ) +
			           " | draw " + Stats( samples, s => s.draw ) +
			           " | sync " + Stats( samples, s => s.sync ) +
			           " (transforms " + Stats( samples, s => s.transforms ) + ", looks " + Stats( samples, s => s.looks ) + ", effects " + Stats( samples, s => s.effects ) + ", of which background about " + Stats( samples, s => s.background ) + ")" +
			           " | cameras " + Stats( samples, s => s.cameras ) +
			           " | gpu " + Stats( samples, s => s.gpu ) +
			           " | screen draws " + Stats( samples, s => s.draws ) +
			           " | world draws " + Stats( samples, s => s.world_draws ) +
			           " | meshes built " + Stats( samples, s => s.meshes_built ) +
			           " | objects " + Stats( samples, s => s.objects ) +
			           " | shots " + Stats( samples, s => s.shots ) +
			           " | GCs " + collections );
		}

		// mean / 95th percentile / worst
		static string Stats( List<Sample> samples, Func<Sample, double> value )
		{
			List<double> v   = new List<double>( samples.Count );
			double       sum = 0.0;

			foreach( Sample s in samples )
			{
				v.Add( value( s ) );
				sum += value( s );
			}

			v.Sort();

			return( string.Format( CultureInfo.InvariantCulture, "{0:0.##}/{1:0.##}/{2:0.##}", sum / v.Count, v[ (int)((v.Count - 1) * 0.95) ], v[ v.Count - 1 ] ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Fire held with a short release, and a fixed pattern on the arrow keys (as the play check)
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

		static void Key( Key_States kb, int key, bool down )
		{
			s_keys[ key ].Update( down );
			kb.m_key[ key ].Set( s_keys[ key ].Held(), s_keys[ key ].Released() );
		}

		static void Invoke( App app, string method )
		{
			MethodInfo m = typeof( App ).GetMethod( method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null );

			m?.Invoke( app, null );
		}
	}
}
