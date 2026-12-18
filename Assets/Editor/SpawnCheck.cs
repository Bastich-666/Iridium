// --------------------------------------------------------------------------------------------------------------
// Spawn check (refactor Phase 3e): every level set up from the TMX map objects (the old setup, parsing their type
// strings) and from what the importer placed in the level prefab (Level_Spawn, Level_Coll, Level_Checkpoint,
// Level_Exit), in each difficulty, must give the same game: every object the setup made (the enemies and what
// they made: path walkers, assembly parts, asteroids ...), the collision polygons, the checkpoints and the exit,
// compared field by field (floats bit for bit).
//
// Each setup is dumped to text before the next one runs (setting a level up frees the previous level's objects):
// objects of the game's list are named by their place in it, other objects are followed (once each); tables
// shared by both setups (the *_Types rows, sprites, App ...) by identity. The random seed, the clock and the
// assembly name counter are the same for both setups.
//
// Returns the number of differences; the smoke test logs it. Run after the boot (it plays every level's setup).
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
	public static class SpawnCheck
	{
		static int s_differences;
		static int s_compared;

		public static int Check( App app )
		{
			s_differences = 0;
			s_compared    = 0;

			bool  from_tmx = Level.s_from_tmx;
			bool  tutorial = app.m_tutorial;
			GMode mode     = app.m_gmode;
			long  clock    = Timer.s_manual_clock;
			int   setups   = 0;

			try
			{
				// The level data (checkpoints, exit) made both ways
				foreach( LevelTable.Entry e in GameData.Get().m_levels.m_levels )
					Compare( e.m_name + " level data", Level_Data_Dump( e, true ), Level_Data_Dump( e, false ) );

				// Each level's setup, both ways, in each difficulty
				foreach( bool tut in new bool[] { false, true } )
				{
					app.m_tutorial = tut;

					uint count = tut ? app.m_level.m_tutorials : app.m_level.m_count;

					for( uint level=0; level<count; level++ )
					{
						foreach( GMode m in new GMode[] { GM_Easy, GM_Normal, GM_Hard } )
						{
							app.m_gmode = m;

							List<string> a = Setup_Dump( app, level, true );
							List<string> b = Setup_Dump( app, level, false );

							Compare( (tut ? "tutorial " : "level ") + level + " " + m, a, b );
							setups++;
						}
					}
				}
			}
			finally
			{
				Level.s_from_tmx     = from_tmx;
				app.m_tutorial       = tutorial;
				app.m_gmode          = mode;
				Timer.s_manual_clock = clock;
				Timer.Update();
			}

			Debug.Log( "CHECK: level setups from the prefabs vs the TMX objects: " + s_differences + " differences in " + s_compared + " lines (" + setups + " setups)" );

			return( s_differences );
		}

		// ----------------------------------------------------------------------------------------------------------
		static List<string> Level_Data_Dump( LevelTable.Entry e, bool from_tmx )
		{
			Level.s_from_tmx = from_tmx;

			Level_Data d = new Level_Data();
			d.Setup( e );

			Dumper dump = new Dumper();

			dump.Value( "checkpoints", d.m_num_check_points, typeof( uint ) );

			for( uint i=0; i<d.m_num_check_points; i++ )
				dump.Value( "cp" + i, d.m_check_data[ i ], typeof( Level_CP ) );

			dump.Value( "exit", d.m_tasks.m_exit, typeof( Poly ) );

			return( dump.m_lines );
		}

		static List<string> Setup_Dump( App app, uint level, bool from_tmx )
		{
			Level.s_from_tmx     = from_tmx;
			Timer.s_manual_clock = 1000000;
			Timer.Update();
			NSM.no_name_counter  = 0;
			MiscMath.srand( 1234 );

			app.m_level.Setup( level );
			app.m_coll.Setup();
			app.m_nme.Setup();

			Dumper dump = new Dumper();

			dump.Objects( app );
			dump.Contents( "coll", app.m_coll );
			dump.Value( "nme", app.m_nme.m_nme, typeof( NME[] ) );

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
						Debug.LogWarning( "CHECK: " + what + ": line " + i + "\n  tmx:    " + la + "\n  prefab: " + lb );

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
		// Text dump of what a setup made
		class Dumper
		{
			public List<string> m_lines = new List<string>();

			Dictionary<object, int> m_objects = new Dictionary<object, int>( Identity.s_instance );		// the game's object list
			Dictionary<object, int> m_seen    = new Dictionary<object, int>( Identity.s_instance );

			// Shared by both setups: named by identity (the same in both dumps)
			static ConditionalWeakTable<object, object> s_shared_ids = new ConditionalWeakTable<object, object>();
			static int                                  s_next_shared;

			static readonly HashSet<string> s_shared = new HashSet<string>
			{
				"App", "JEng_Window", "Sprite", "Texture", "Level", "Level_Data", "Level_Tiles", "Level_Tile_Layer", "NME_Handler",
				"Coll_Handler", "NME_Formation", "NME_Formations", "SFX", "Sound_Handler", "Music_Handler", "Player", "TMX_Map",
			};

			// ------------------------------------------------------------------------------------------------------
			public void Objects( App app )
			{
				List<Object> list = new List<Object>();

				for( Object o = app.m_active; o != null; o = o.m_next )
				{
					m_objects[ o ] = list.Count;
					list.Add( o );
				}

				m_lines.Add( "objects " + list.Count );

				for( int i=0; i<list.Count; i++ )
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

			// The fields of a shared object (the setup's own data in it)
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
