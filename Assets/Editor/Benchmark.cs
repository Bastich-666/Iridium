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
//
// Handheld measures, which hold whatever the machine: every 20th frame the pixels each camera's renderers cover, in
// whole screens (overdraw; transparent parts of a sprite count, as they cost the same), with the renderers on screen
// (roughly draw calls); the managed memory a frame's game work takes; and, once, the Android size of the textures
// GameData loads.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Tilemaps;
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
		static Dictionary<Type, (long ticks, long calls)> s_kinds = new Dictionary<Type, (long ticks, long calls)>();
		static int      s_total_frames;

		// What the renderers of one kind cover and how many there are, summed over the sampled frames
		static Dictionary<string, (double screens, long renderers)> s_cover = new Dictionary<string, (double screens, long renderers)>();
		static List<double> s_screens = new List<double>(), s_renderers = new List<double>();
		static long         s_alloc_frames;
		static long[]       s_alloc_bytes = new long[ 3 ];	// update, draw, sync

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

				Textures();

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
				Report_Cover();

				List<KeyValuePair<Type, (long ticks, long calls)>> kinds = new List<KeyValuePair<Type, (long ticks, long calls)>>( s_kinds );
				kinds.Sort( (x, y) => y.Value.ticks.CompareTo( x.Value.ticks ) );

				foreach( KeyValuePair<Type, (long ticks, long calls)> k in kinds )
					Debug.Log( string.Format( CultureInfo.InvariantCulture, "BENCH: looks of {0}: {1:0.###} ms a frame, {2:0} objects a frame",
					                          k.Key.Name, k.Value.ticks * 1000.0 / Stopwatch.Frequency / s_total_frames, k.Value.calls / (double)s_total_frames ) );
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

					long heap0 = GC.GetTotalMemory( false );

					Feed_Keys( window.Get_Input().Get_Keyboard(), frame );

					w.Restart();
					app.Update( window );
					app.Late_Update( window );
					s.update = w.Elapsed.TotalMilliseconds;

					long heap1 = GC.GetTotalMemory( false );

					w.Restart();
					app.Render( window );
					s.draw = w.Elapsed.TotalMilliseconds;

					long heap2 = GC.GetTotalMemory( false );

					Sync( ref s, w );

					window.End_Frame();

					// (only when nothing was collected meanwhile)
					long heap3 = GC.GetTotalMemory( false );

					if( (app.m_mode == C_Active) && (f >= 30) && (GC.CollectionCount( 0 ) == collections) )
					{
						s_alloc_bytes[ 0 ] += heap1 - heap0;
						s_alloc_bytes[ 1 ] += heap2 - heap1;
						s_alloc_bytes[ 2 ] += heap3 - heap2;
						s_alloc_frames++;
					}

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

					if( (f % 20) == 0 )
						Cover();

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

		// The pixels covered and the renderers on screen this frame, by kind
		static void Cover()
		{
			double      screens   = 0.0;
			long        renderers = 0;
			Renderer[]  all       = Resources.FindObjectsOfTypeAll<Renderer>();
			Plane[]     planes    = new Plane[ 6 ];

			foreach( Camera cam in Camera.allCameras )
			{
				GeometryUtility.CalculateFrustumPlanes( cam, planes );

				foreach( Renderer r in all )
				{
					if( EditorUtility.IsPersistent( r ) || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy ||
					    ((cam.cullingMask & (1 << r.gameObject.layer)) == 0) || !GeometryUtility.TestPlanesAABB( planes, r.bounds ) )
						continue;

					double area = 0.0;

					if( r is TilemapRenderer )
						area = Tile_Cover( cam, r.GetComponent<Tilemap>() );
					else if( r.TryGetComponent( out ParticleSystem particles ) )
						area = Particle_Cover( cam, particles );
					else if( r.TryGetComponent( out MeshFilter filter ) && (filter.sharedMesh != null) )
						area = Mesh_Cover( cam, r.transform, filter.sharedMesh );
					else
						area = Bounds_Cover( cam, r.bounds );

					string key = r.transform.root.name + " / " + Regex.Replace( r.name, "[0-9]+", "#" ) +
					             " (" + ((r.sharedMaterial != null) ? r.sharedMaterial.shader.name : "no material") + ")";

					if( r.transform.root.name.StartsWith( "World: " ) )
						key = "tile layers";

					s_cover.TryGetValue( key, out (double screens, long renderers) v );
					s_cover[ key ] = (v.screens + area, v.renderers + 1);

					screens += area;
					renderers++;
				}
			}

			s_screens.Add( screens );
			s_renderers.Add( renderers );
		}

		// Each particle as a square of its size (a stretched spark is longer and thinner: near enough)
		static double Particle_Cover( Camera cam, ParticleSystem particles )
		{
			ParticleSystem.Particle[] p = new ParticleSystem.Particle[ particles.particleCount ];
			int                       n = particles.GetParticles( p );
			bool                  local = particles.main.simulationSpace == ParticleSystemSimulationSpace.Local;
			double                 area = 0.0;

			for( int i=0; i<n; i++ )
			{
				Vector3 at   = local ? particles.transform.TransformPoint( p[ i ].position ) : p[ i ].position;
				float   half = p[ i ].GetCurrentSize( particles ) * 0.5f;
				Bounds  b    = new Bounds( at, new Vector3( half, half, 0.0f ) * 2.0f );

				area += Bounds_Cover( cam, b );
			}

			return( area );
		}

		static double Mesh_Cover( Camera cam, Transform t, Mesh mesh )
		{
			Vector3[] verts = mesh.vertices;
			Vector2[] view  = new Vector2[ verts.Length ];
			Matrix4x4 m     = t.localToWorldMatrix;
			double    area  = 0.0;

			for( int i=0; i<verts.Length; i++ )
				view[ i ] = cam.WorldToViewportPoint( m.MultiplyPoint3x4( verts[ i ] ) );

			for( int sub=0; sub<mesh.subMeshCount; sub++ )
			{
				int[] tris = mesh.GetTriangles( sub );

				for( int i=0; i+2<tris.Length; i+=3 )
					area += Clipped( view[ tris[ i ] ], view[ tris[ i+1 ] ], view[ tris[ i+2 ] ] );
			}

			return( area );
		}

		// The area of a triangle inside the screen (0..1 each way)
		static double Clipped( Vector2 a, Vector2 b, Vector2 c )
		{
			List<Vector2> poly = new List<Vector2>() { a, b, c };

			for( int edge=0; (edge<4) && (poly.Count > 0); edge++ )
			{
				List<Vector2> cut = new List<Vector2>();

				for( int i=0; i<poly.Count; i++ )
				{
					Vector2 p = poly[ i ], q = poly[ (i+1) % poly.Count ];
					float   dp = Inside( p, edge ), dq = Inside( q, edge );

					if( dp >= 0.0f )
						cut.Add( p );

					if( (dp >= 0.0f) != (dq >= 0.0f) )
						cut.Add( p + ((q - p) * (dp / (dp - dq))) );
				}

				poly = cut;
			}

			double twice = 0.0;

			for( int i=0; i<poly.Count; i++ )
			{
				Vector2 p = poly[ i ], q = poly[ (i+1) % poly.Count ];
				twice += (p.x * q.y) - (q.x * p.y);
			}

			return( Math.Abs( twice ) * 0.5 );
		}

		static float Inside( Vector2 p, int edge )
		{
			return( (edge == 0) ? p.x : (edge == 1) ? 1.0f - p.x : (edge == 2) ? p.y : 1.0f - p.y );
		}

		static double Bounds_Cover( Camera cam, Bounds b )
		{
			Vector2 lo = cam.WorldToViewportPoint( b.min ), hi = cam.WorldToViewportPoint( b.max );

			return( Math.Max( 0.0f, Math.Min( 1.0f, Math.Max( lo.x, hi.x ) ) - Math.Max( 0.0f, Math.Min( lo.x, hi.x ) ) ) *
			        Math.Max( 0.0f, Math.Min( 1.0f, Math.Max( lo.y, hi.y ) ) - Math.Max( 0.0f, Math.Min( lo.y, hi.y ) ) ) );
		}

		// The tiles of a layer that have something in them and are on the screen
		static double Tile_Cover( Camera cam, Tilemap map )
		{
			if( map == null )
				return( 0.0 );

			float      depth = map.transform.position.z - cam.transform.position.z;
			Vector3Int a     = map.WorldToCell( cam.ViewportToWorldPoint( new Vector3( 0, 0, depth ) ) );
			Vector3Int b     = map.WorldToCell( cam.ViewportToWorldPoint( new Vector3( 1, 1, depth ) ) );
			double     area  = 0.0;

			for( int x=Math.Min( a.x, b.x ); x<=Math.Max( a.x, b.x ); x++ )
			{
				for( int y=Math.Min( a.y, b.y ); y<=Math.Max( a.y, b.y ); y++ )
				{
					Vector3Int cell = new Vector3Int( x, y, 0 );

					if( !map.HasTile( cell ) )
						continue;

					Vector3 lo = map.CellToWorld( cell ), hi = map.CellToWorld( cell + new Vector3Int( 1, 1, 0 ) );
					Bounds  bb = new Bounds( lo, Vector3.zero );

					bb.Encapsulate( hi );
					area += Bounds_Cover( cam, bb );
				}
			}

			return( area );
		}

		static void Report_Cover()
		{
			if( s_screens.Count > 0 )
			{
				s_screens.Sort();
				s_renderers.Sort();

				double screens = 0.0, renderers = 0.0;

				foreach( double v in s_screens )
					screens += v;

				foreach( double v in s_renderers )
					renderers += v;

				int p95 = (int)((s_screens.Count - 1) * 0.95);

				Debug.Log( string.Format( CultureInfo.InvariantCulture, "BENCH: screens of pixels drawn {0:0.0}/{1:0.0}/{2:0.0}, renderers on screen {3:0}/{4:0}/{5:0} (mean/p95/max, {6} frames)",
				                          screens / s_screens.Count, s_screens[ p95 ], s_screens[ s_screens.Count-1 ],
				                          renderers / s_renderers.Count, s_renderers[ p95 ], s_renderers[ s_renderers.Count-1 ], s_screens.Count ) );

				List<KeyValuePair<string, (double screens, long renderers)>> kinds = new List<KeyValuePair<string, (double screens, long renderers)>>( s_cover );
				kinds.Sort( (x, y) => y.Value.screens.CompareTo( x.Value.screens ) );

				for( int i=0; i<Math.Min( 25, kinds.Count ); i++ )
					Debug.Log( string.Format( CultureInfo.InvariantCulture, "BENCH: cover {0:0.00} screens, {1:0.0} renderers: {2}",
					                          kinds[ i ].Value.screens / s_screens.Count, kinds[ i ].Value.renderers / (double)s_screens.Count, kinds[ i ].Key ) );
			}

			// A control, so a small figure can be believed
			long before = GC.GetTotalMemory( false );
			List<byte[]> keep = new List<byte[]>();

			for( int i=0; i<10000; i++ )
				keep.Add( new byte[ 64 ] );

			long frames = Math.Max( 1, s_alloc_frames );

			Debug.Log( "BENCH: managed memory taken a frame: update " + (s_alloc_bytes[ 0 ] / frames) + ", draw " + (s_alloc_bytes[ 1 ] / frames) + ", sync " +
			           (s_alloc_bytes[ 2 ] / frames) + " bytes (control: " + keep.Count + " arrays of 64 bytes read as " + (GC.GetTotalMemory( false ) - before) + ")" );
		}

		// The textures GameData references (Unity loads them all with it), at their Android import size
		static void Textures()
		{
			double total = 0.0;
			int    count = 0;
			Dictionary<string, double> formats = new Dictionary<string, double>();

			foreach( string path in AssetDatabase.GetDependencies( "Assets/Resources/GameData.asset", true ) )
			{
				if( !(AssetImporter.GetAtPath( path ) is TextureImporter importer) )
					continue;

				TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings( "Android" );

				importer.GetSourceTextureWidthAndHeight( out int w, out int h );

				int    max   = android.overridden ? android.maxTextureSize : importer.maxTextureSize;
				double scale = Math.Min( 1.0, max / (double)Math.Max( w, h ) );
				string name  = android.overridden ? android.format.ToString() : "default";
				double bpp   = name.Contains( "4x4" ) ? 8.0 : name.Contains( "6x6" ) ? 3.56 : name.Contains( "8x8" ) ? 2.0 : 32.0;
				double mb    = w * scale * h * scale * bpp / 8.0 * (importer.mipmapEnabled ? 4.0 / 3.0 : 1.0) / (1024.0 * 1024.0);

				total += mb;
				count++;

				formats.TryGetValue( name, out double f );
				formats[ name ] = f + mb;
			}

			StringBuilder text = new StringBuilder();

			foreach( KeyValuePair<string, double> f in formats )
				text.Append( string.Format( CultureInfo.InvariantCulture, " {0} {1:0} MB", f.Key, f.Value ) );

			Debug.Log( string.Format( CultureInfo.InvariantCulture, "BENCH: {0} textures loaded with GameData, about {1:0} MB on Android:{2}", count, total, text ) );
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

					if( !o.Off_Screen() )
						o.Update_Look();

					if( !ReferenceEquals( o.m_picture, null ) )
						o.m_picture.Apply( o );

					Type kind = o.GetType();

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
