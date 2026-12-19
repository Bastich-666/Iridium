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
// Each frame is exactly 1/60 second on the manual clock (Timer.s_manual_clock) and runs as App.Update does
// (Begin_Frame, Update, Render, End_Frame). The keyboard is set after the frame's input sample: fire held with a
// short release every two seconds, and a fixed pattern on the arrow keys. The key map is the default one and the
// joypad is off, whatever config.txt holds. The player is kept alive (health 1) so every level runs its frames.
// User files go to a temp folder (as in the smoke test); the real save folder is never written.
//
// The dump is ObjectDumper's: the game's object list in order, then the enemy table. Logs the number of
// differences ("PLAYCHECK: ... differences"); a run of the same code twice must give 0.
//
// Refactor Phase 5: each frame also syncs the transforms as App.Update does, and each dump checks that every live
// object's transform follows its game fields (a mismatch counts as a difference).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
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
		static int      s_transforms, s_transform_bad;		// Phase 5 transform sync check
		static Button[] s_keys;

		// ----------------------------------------------------------------------------------------------------------
		public static void Run()
		{
			string[] args = Environment.GetCommandLineArgs();

			for( int i=0; i<args.Length-1; i++ )
			{
				switch( args[ i ] )
				{
					case "-playTag":      s_tag     = args[ i+1 ];             break;
					case "-playCompare":  s_compare = args[ i+1 ];             break;
					case "-playLevels":   s_levels  = args[ i+1 ];             break;
					case "-playFrames":   s_frames  = int.Parse( args[ i+1 ] ); break;
				}
			}

			s_differences = 0;
			s_compared    = 0;
			s_dumps       = 0;

			if( Directory.Exists( ROOT + s_tag ) )
				Directory.Delete( ROOT + s_tag, true );

			Directory.CreateDirectory( ROOT + s_tag );

			if( (s_compare != null) && !Directory.Exists( ROOT + s_compare ) )
			{
				Debug.LogError( "PLAYCHECK: no recorded run " + ROOT + s_compare );
				return;
			}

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

				typeof( JEng ).GetField( "s_path_data", BindingFlags.Static | BindingFlags.NonPublic ).SetValue( null, tmp );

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

				UnityEngine.Object.DestroyImmediate( go );
				Timer.s_manual_clock = 0;
				Timer.Update();
			}

			Debug.Log( "PLAYCHECK: transforms " + s_transforms + " checked, " + s_transform_bad + " not following their objects" );

			if( s_compare != null )
				Debug.Log( "PLAYCHECK: " + s_tag + " vs " + s_compare + ": " + s_differences + " differences in " + s_compared + " lines (" + s_dumps + " dumps)" );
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

				if( ((next < s_dump_frames.Length) && (s_dump_frames[ next ] == frame)) || (frame == s_frames) )
					Dump( app, name + "_" + frame.ToString( "0000" ) );
			}

			int count = 0;

			for( Object o = app.m_active; !ReferenceEquals( o, null ); o = o.m_next )
				count++;

			Debug.Log( "PLAYCHECK: " + name + " after " + s_frames + " frames: mode " + app.m_mode + " player " + app.m_player.m_pos.x + "," + app.m_player.m_pos.y +
			           " cam " + app.m_pos.x + "," + app.m_pos.y + " score " + app.m_player.m_score + " objects " + count +
			           " (live " + Objects.Live_Count() + ", pool GameObjects " + Object_Pool.s_made + ", in use " + Object_Pool.s_in_use + ")" );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One game frame of exactly 1/60 second, as App.Update runs it, with the fixed input
		static void Frame( App app, int frame )
		{
			Timer.s_manual_clock += Timer.Ticks_Per_Second() / 60;

			JEng_Window jwin = app.m_jwin;

			jwin.Begin_Frame();

			Feed_Keys( jwin.Get_Input().Get_Keyboard(), frame );

			app.Update( jwin );
			app.Render( jwin );

			Objects.Sync_Transforms();

			jwin.Get_Console().Render();
			jwin.End_Frame();
		}

		// Fire (right shift in the default map) held, released for 10 frames every 120; up and down on a 4 second
		// cycle; right and left now and then
		static void Feed_Keys( DX_Keyboard kb, int frame )
		{
			int v = frame % 240;
			int h = frame % 400;

			Key( kb, (int)DIK.DIK_RSHIFT, (frame % 120) < 110 );
			Key( kb, (int)DIK.DIK_UP,     v < 60 );
			Key( kb, (int)DIK.DIK_DOWN,   (v >= 120) && (v < 180) );
			Key( kb, (int)DIK.DIK_RIGHT,  h < 50 );
			Key( kb, (int)DIK.DIK_LEFT,   (h >= 200) && (h < 240) );
		}

		// The input sample clears the keyboard headless, so the held count is kept here
		static void Key( DX_Keyboard kb, int key, bool down )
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
			dump.Value( "nme", app.m_nme.m_nme, typeof( NME[] ) );

			s_dumps++;

			Check_Transforms( name );

			Write( ROOT + s_tag + "/" + name + ".txt.gz", dump.m_lines );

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
		// Refactor Phase 5: every live object's transform must follow its game fields (Object.Sync_Transform). A
		// mismatch counts as a difference, so the run fails.
		static void Check_Transforms( string name )
		{
			int bad = 0;

			foreach( Object o in Objects.Live() )
			{
				if( (UnityEngine.Object)o == null )
					continue;

				Transform  t   = o.transform;
				Vector3    pos = Render_Backend.Game_To_World( o.m_osp );
				Quaternion rot = Quaternion.Euler( 0.0f, 0.0f, o.m_rot * Mathf.Rad2Deg );

				s_transforms++;

				if( (t.localPosition != pos) || (Quaternion.Angle( t.localRotation, rot ) > 0.01f) ||
				    (t.localScale != new Vector3( o.m_scale, o.m_scale, o.m_scale )) )
				{
					if( bad++ < 5 )
						Debug.LogWarning( "PLAYCHECK: " + name + " transform of " + o.GetType().Name + " " + o.m_id + " at " + t.localPosition +
						                  " rot " + t.localEulerAngles.z + " scale " + t.localScale.x + ", fields give " + pos + " rot " +
						                  (o.m_rot * Mathf.Rad2Deg) + " scale " + o.m_scale );
				}
			}

			if( bad > 0 )
			{
				Debug.LogError( "PLAYCHECK: " + name + " " + bad + " transforms do not follow their objects" );
				s_differences   += bad;
				s_transform_bad += bad;
			}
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
