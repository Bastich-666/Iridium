// --------------------------------------------------------------------------------------------------------------
// Assembly check (refactor Phase 4a, 4b): the game's assemblies built from the prefabs (Asm_Def, Iridium > Import
// Assemblies) against the original loader reading the original .ass files (AssemblyFileLoader, the editor copy of
// the loader the game had until 4b), compared field by field (floats bit for bit):
//   - every imported assembly loaded on its own (zoom 1, a straight path), with the objects its loading made
//     (silos make their children);
//   - every assembly spawn of every level, in each difficulty: the level is set up (from the prefabs), then each
//     of its assembly spawns is set up again both ways from the same state (the levels' zoom, paths and settings),
//     and what each made is compared and taken out of the game's lists before the next.
//
// Each build is dumped to text before the next one runs (a dump follows every object once; the game's object list
// is named by place; tables shared by both builds by identity). The random seed, the clock and the assembly name
// counter are the same for both. The dumper is ObjectDumper (SpawnCheck's in refactor Phase 3e).
//
// Returns the number of differences; the smoke test logs it. Run after the boot (it sets up every level).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using static Iridium.GMode;

namespace Iridium.EditorTools
{
	public static class AssemblyCheck
	{
		static int s_differences;
		static int s_compared;

		public static int Check( App app )
		{
			s_differences = 0;
			s_compared    = 0;

			bool  tutorial  = app.m_tutorial;
			GMode mode      = app.m_gmode;
			long  clock     = Timer.s_manual_clock;
			int   loads     = 0, spawns = 0, setups = 0;

			try
			{
				// Each assembly on its own
				// A straight path four screens long (refactor Phase 5: a Unity spline, as the levels' paths)
				UnityEngine.Splines.Spline line = new UnityEngine.Splines.Spline();

				line.Add( new UnityEngine.Splines.BezierKnot( new Unity.Mathematics.float3( 0.0f, 0.0f, 0.0f ) ), UnityEngine.Splines.TangentMode.AutoSmooth );
				line.Add( new UnityEngine.Splines.BezierKnot( new Unity.Mathematics.float3( app.m_level.m_pos_h * 4.0f, 0.0f, 0.0f ) ), UnityEngine.Splines.TangentMode.AutoSmooth );

				Path_Curve path = new Path_Curve( line, new v2d( 0.0f, 0.0f ), (float)app.m_level.m_pos_h, false );

				foreach( Asm_Def d in GameData.Get().m_assemblies )
				{
					List<string> a = Load_Dump( app, path, d, true );
					List<string> b = Load_Dump( app, path, d, false );

					Compare( "assembly " + d.m_file, a, b );
					loads++;
				}

				// Each level's assembly spawns, both ways, in each difficulty
				foreach( bool tut in new bool[] { false, true } )
				{
					app.m_tutorial = tut;

					uint count = tut ? app.m_level.m_tutorials : app.m_level.m_count;

					for( uint level=0; level<count; level++ )
					{
						foreach( GMode m in new GMode[] { GM_Easy, GM_Normal, GM_Hard } )
						{
							app.m_gmode = m;

							Reset();

							app.m_level.Setup( level );
							app.m_coll.Setup();
							app.m_spawner.Setup();
							setups++;

							int k = 0;

							foreach( Spawn_Assembly s in app.m_level.m_tiles.m_map.GetComponentsInChildren<Spawn_Assembly>( true ) )
							{
								List<string> a = Spawn_Dump( app, s, true );
								List<string> b = Spawn_Dump( app, s, false );

								Compare( (tut ? "tutorial " : "level ") + level + " " + m + " assembly spawn " + k + " (" + s.m_assembly + ")", a, b );
								spawns++;
								k++;
							}
						}
					}
				}
			}
			finally
			{
				app.m_tutorial       = tutorial;
				app.m_gmode          = mode;
				Timer.s_manual_clock = clock;
				Timer.Update();
			}

			Debug.Log( "CHECK: assemblies from the prefabs vs the .ass files: " + s_differences + " differences in " + s_compared +
			           " lines (" + loads + " assemblies, " + spawns + " level spawns in " + setups + " level setups)" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Reset()
		{
			Timer.s_manual_clock = 1000000;
			Timer.Update();
			NSM.no_name_counter  = 0;
			MiscMath.srand( 1234 );
		}

		static List<string> Load_Dump( App app, Path_Curve path, Asm_Def d, bool from_file )
		{
			app.m_spawner.Clear();
			Reset();

			NME_Asm a  = Objects.Make<NME_Asm>();
			bool    ok = from_file ? AssemblyFileLoader.Load( a, path, d.m_file, 1.0f ) : a.Load( path, d.m_file, d, 1.0f );

			ObjectDumper dump = new ObjectDumper();

			dump.Objects( app, null );
			dump.Value( "loaded", ok, typeof( bool ) );
			dump.Value( "assembly", a, typeof( NME_Asm ) );

			app.m_spawner.Clear();

			return( dump.m_lines );
		}

		// An assembly spawn set up as Spawn_Assembly.Spawn does (or with the file loader), what it made dumped and
		// taken out of the game's lists again
		static List<string> Spawn_Dump( App app, Spawn_Assembly s, bool from_file )
		{
			Object last = app.m_objects.m_first;

			while( last.m_next != null )
				last = last.m_next;

			NME[]  list = app.m_spawner.m_nme;
			bool[] used = new bool[ list.Length ];

			for( int i=0; i<list.Length; i++ )
				used[ i ] = (list[ i ] != null);

			Reset();

			NME_Asm a  = Objects.Make<NME_Asm>();
			bool    ok = from_file ? AssemblyFileLoader.Setup( a, s ) : a.Setup( s );

			if( ok )
				app.m_spawner.Add( a );

			ObjectDumper dump = new ObjectDumper();

			dump.Objects( app, last );
			dump.Value( "set up", ok, typeof( bool ) );
			dump.Value( "assembly", a, typeof( NME_Asm ) );

			// Take out what it made
			for( Object o = last.m_next; o != null; )
			{
				Object next = o.m_next;

				app.m_smoke.Remove_Emitter( o );
				o.m_next = null;
				o        = next;
			}

			last.m_next = null;

			for( int i=0; i<list.Length; i++ )
			{
				if( !used[ i ] )
					list[ i ] = null;
			}

			return( dump.m_lines );
		}

		// ----------------------------------------------------------------------------------------------------------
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
						Debug.LogWarning( "CHECK: " + what + ": line " + i + "\n  file:   " + la + "\n  prefab: " + lb );

					// The rest of a dump is offset after a difference in its length; one report is enough
					if( a.Count != b.Count )
						return;
				}
			}
		}
	}
}
