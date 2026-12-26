// --------------------------------------------------------------------------------------------------------------
// Object dumper (refactor Phases 3e, 4a, 4c): writes the game's objects to text, field by field, so two builds or
// two runs can be compared line by line. Used by AssemblyCheck and PlayCheck.
//
//   - The game's object list (App.m_objects) is named by place (#index).
//   - Floats and doubles are written as their bits, so a compare is exact.
//   - Tables shared by every build (App, Level, sprites, sounds and so on) are named by identity, not followed.
//   - Other objects are followed once each, in order of first reference, and named by that order (@n).
//   - Only the game's own fields are written: the walk up the base classes stops at Unity's types, so an Object
//     that is also a Unity component dumps the same fields as a plain class.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Iridium.EditorTools
{
	public class ObjectDumper
	{
		public List<string> m_lines = new List<string>();

		Dictionary<object, int> m_objects = new Dictionary<object, int>( Identity.s_instance );		// the game's object list
		Dictionary<object, int> m_seen    = new Dictionary<object, int>( Identity.s_instance );
		Queue<object>           m_queue   = new Queue<object>();

		// Shared by every build: named by identity (the same in every dump of one run)
		static ConditionalWeakTable<object, object> s_shared_ids = new ConditionalWeakTable<object, object>();
		static int                                  s_next_shared;

		static readonly HashSet<string> s_shared = new HashSet<string>
		{
			"App", "Game_Window", "Sprite", "Texture", "Level", "Level_Data", "Level_Tiles", "Level_Tile_Layer", "NME_Handler",
			"Coll_Handler", "NME_Formation", "NME_Formations", "SFX", "Sound_Handler", "Music_Handler", "Player",
		};

		static readonly Assembly s_unity = typeof( UnityEngine.Object ).Assembly;

		// ----------------------------------------------------------------------------------------------------------
		// Starts the shared names from 0 again (a run that is compared with another process's run)
		public static void Reset_Shared()
		{
			s_shared_ids  = new ConditionalWeakTable<object, object>();
			s_next_shared = 0;
		}

		// ----------------------------------------------------------------------------------------------------------
		// The game's object list, named by place; the fields of the objects after "after" (null: all of them)
		public void Objects( App app, Object after )
		{
			List<Object> list  = new List<Object>();
			int          first = ReferenceEquals( after, null ) ? 0 : -1;

			for( Object o = app.m_objects.m_first; !ReferenceEquals( o, null ); o = o.m_next )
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

		// ----------------------------------------------------------------------------------------------------------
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

		// ----------------------------------------------------------------------------------------------------------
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
			if( ReferenceEquals( v, null ) )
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

			// A path's curve (refactor Phase 5) by value: its sample table is thousands of points, and the flight shows
			// in the ships' positions
			if( v is Path_Curve pc )
			{
				m_lines.Add( path + " = Path_Curve n" + pc.Samples() + " f" + BitConverter.SingleToInt32Bits( pc.m_length ).ToString( "x8" ) +
				             " f" + BitConverter.SingleToInt32Bits( pc.m_unit ).ToString( "x8" ) );
				return;
			}

			// The game's objects first: once Object is a Unity component it is also a UnityEngine.Object
			if( (v is Object) && m_objects.TryGetValue( v, out int index ) )
			{
				m_lines.Add( path + " = #" + index );
				return;
			}

			if( (v is UnityEngine.Object uo) && !(v is Object) )
			{
				m_lines.Add( path + " = unity " + t.Name + " " + (uo != null ? uo.name : "destroyed") );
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

		// ----------------------------------------------------------------------------------------------------------
		void Fields( string path, object v, Type t )
		{
			m_lines.Add( path + " : " + t.Name );

			for( Type b = t; (b != null) && (b != typeof( object )) && (b.Assembly != s_unity); b = b.BaseType )
			{
				foreach( FieldInfo f in b.GetFields( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly ) )
				{
					// An object's own renderer (Phase 5) is presentation, not game state
					if( f.FieldType == typeof( Object_Look ) )
						continue;

					// Nor how the object is driven (Phase 5 step 5)
					if( (b == typeof( Object )) && ((f.Name == "m_listed") || (f.Name == "m_ticked") || (f.Name == "m_picture")) )
						continue;

					Inline( path + "." + f.Name, f.GetValue( v ) );
				}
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

		// ==========================================================================================================
		class Identity : IEqualityComparer<object>
		{
			public static readonly Identity s_instance = new Identity();

			public new bool Equals( object a, object b )    { return( ReferenceEquals( a, b ) ); }
			public int GetHashCode( object o )              { return( RuntimeHelpers.GetHashCode( o ) ); }
		}
	}
}
