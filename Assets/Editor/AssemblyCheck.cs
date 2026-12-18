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
// counter are the same for both. The dumper is SpawnCheck's (refactor Phase 3e).
//
// Returns the number of differences; the smoke test logs it. Run after the boot (it sets up every level).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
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
				Poly path = new Poly();

				path.Setup( 2 );
				path.Set_Point( 0, new v3d( 0.0f, 0.0f, 0.0f ) );
				path.Set_Point( 1, new v3d( app.m_level.m_pos_h * 4.0f, 0.0f, 0.0f ) );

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
							app.m_nme.Setup();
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

		static List<string> Load_Dump( App app, Poly path, Asm_Def d, bool from_file )
		{
			app.m_nme.Clear();
			Reset();

			NME_Asm a  = new NME_Asm();
			bool    ok = from_file ? AssemblyFileLoader.Load( a, path, d.m_file, 1.0f ) : a.Load( path, d.m_file, d, 1.0f );

			Dumper dump = new Dumper();

			dump.Objects( app, null );
			dump.Value( "loaded", ok, typeof( bool ) );
			dump.Value( "assembly", a, typeof( NME_Asm ) );

			app.m_nme.Clear();

			return( dump.m_lines );
		}

		// An assembly spawn set up as Spawn_Assembly.Spawn does (or with the file loader), what it made dumped and
		// taken out of the game's lists again
		static List<string> Spawn_Dump( App app, Spawn_Assembly s, bool from_file )
		{
			Object last = app.m_active;

			while( last.m_next != null )
				last = last.m_next;

			NME[]  list = app.m_nme.m_nme;
			bool[] used = new bool[ list.Length ];

			for( int i=0; i<list.Length; i++ )
				used[ i ] = (list[ i ] != null);

			Reset();

			NME_Asm a  = new NME_Asm();
			bool    ok = from_file ? AssemblyFileLoader.Setup( a, s ) : a.Setup( s );

			if( ok )
				app.m_nme.Add( a );

			Dumper dump = new Dumper();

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

		// ==========================================================================================================
		class Identity : IEqualityComparer<object>
		{
			public static readonly Identity s_instance = new Identity();

			public new bool Equals( object a, object b )    { return( ReferenceEquals( a, b ) ); }
			public int GetHashCode( object o )              { return( RuntimeHelpers.GetHashCode( o ) ); }
		}

		// ==========================================================================================================
		// Text dump of what a build made
		class Dumper
		{
			public List<string> m_lines = new List<string>();

			Dictionary<object, int> m_objects = new Dictionary<object, int>( Identity.s_instance );		// the game's object list
			Dictionary<object, int> m_seen    = new Dictionary<object, int>( Identity.s_instance );

			// Shared by both builds: named by identity (the same in both dumps)
			static ConditionalWeakTable<object, object> s_shared_ids = new ConditionalWeakTable<object, object>();
			static int                                  s_next_shared;

			static readonly HashSet<string> s_shared = new HashSet<string>
			{
				"App", "JEng_Window", "Sprite", "Texture", "Level", "Level_Data", "Level_Tiles", "Level_Tile_Layer", "NME_Handler",
				"Coll_Handler", "NME_Formation", "NME_Formations", "SFX", "Sound_Handler", "Music_Handler", "Player",
			};

			// ------------------------------------------------------------------------------------------------------
			// The game's object list, named by place; the fields of the objects after "after" (null: all of them)
			public void Objects( App app, Object after )
			{
				List<Object> list  = new List<Object>();
				int          first = (after == null) ? 0 : -1;

				for( Object o = app.m_active; o != null; o = o.m_next )
				{
					m_objects[ o ] = list.Count;
					list.Add( o );

					if( ReferenceEquals( o, after ) )
						first = list.Count;
				}

				m_lines.Add( "objects " + list.Count + " from " + first );

				for( int i=Math.Max( first, 0 ); i<list.Count; i++ )
				{
					Fields( "#" + i, list[ i ], list[ i ].GetType() );
					Drain();
				}
			}

			// ------------------------------------------------------------------------------------------------------
			// A value; objects it refers to are queued and dumped after it (no recursion: some are long chains)
			public void Value( string path, object v, Type type )
			{
				Inline( path, v );
				Drain();
			}

			// The fields of a shared object (the build's own data in it)
			public void Contents( string path, object v )
			{
				m_seen[ v ] = m_seen.Count;
				Fields( path, v, v.GetType() );
				Drain();
			}

			// ------------------------------------------------------------------------------------------------------
			Queue<object> m_queue = new Queue<object>();

			void Drain()
			{
				while( m_queue.Count > 0 )
				{
					object o = m_queue.Dequeue();
					string p = "@" + m_seen[ o ];

					if( o is IList list )
					{
						m_lines.Add( p + " = " + o.GetType().Name + " [" + list.Count + "]" );

						for( int i=0; i<list.Count; i++ )
							Inline( p + "[" + i + "]", list[ i ] );
					}
					else
					{
						Fields( p, o, o.GetType() );
					}
				}
			}

			void Inline( string path, object v )
			{
				if( v == null )
				{
					m_lines.Add( path + " = null" );
					return;
				}

				Type t = v.GetType();

				if( t == typeof( float ) )
				{
					m_lines.Add( path + " = f" + BitConverter.SingleToInt32Bits( (float)v ).ToString( "x8" ) );
					return;
				}

				if( t == typeof( double ) )
				{
					m_lines.Add( path + " = d" + BitConverter.DoubleToInt64Bits( (double)v ).ToString( "x16" ) );
					return;
				}

				if( t.IsPrimitive || t.IsEnum || (t == typeof( string )) )
				{
					m_lines.Add( path + " = " + v );
					return;
				}

				if( typeof( Delegate ).IsAssignableFrom( t ) )
					return;

				if( v is UnityEngine.Object uo )
				{
					m_lines.Add( path + " = unity " + t.Name + " " + (uo != null ? uo.name : "destroyed") );
					return;
				}

				if( (v is Object) && m_objects.TryGetValue( v, out int index ) )
				{
					m_lines.Add( path + " = #" + index );
					return;
				}

				if( !t.IsValueType && (s_shared.Contains( t.Name ) || t.Name.EndsWith( "_Types", StringComparison.Ordinal )) )
				{
					m_lines.Add( path + " = shared " + t.Name + " " + Shared_Id( v ) );
					return;
				}

				// Structs inline
				if( t.IsValueType )
				{
					Fields( path, v, t );
					return;
				}

				// Other objects: once each, by order of first reference
				if( !m_seen.TryGetValue( v, out int seen ) )
				{
					seen = m_seen.Count;
					m_seen[ v ] = seen;
					m_queue.Enqueue( v );
				}

				m_lines.Add( path + " = @" + seen + ((v is Object) ? " (object not in the list)" : "") );
			}

			// ------------------------------------------------------------------------------------------------------
			void Fields( string path, object v, Type t )
			{
				m_lines.Add( path + " : " + t.Name );

				for( Type b = t; (b != null) && (b != typeof( object )); b = b.BaseType )
				{
					foreach( FieldInfo f in b.GetFields( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly ) )
						Inline( path + "." + f.Name, f.GetValue( v ) );
				}
			}

			static int Shared_Id( object v )
			{
				if( !s_shared_ids.TryGetValue( v, out object id ) )
				{
					id = s_next_shared++;
					s_shared_ids.Add( v, id );
				}

				return( (int)id );
			}
		}
	}
}
