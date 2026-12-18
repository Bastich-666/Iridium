// --------------------------------------------------------------------------------------------------------------
// Objects (refactor Phase 4c): the one place game objects (the player and the enemies) are made and given back.
// Every "new NME_x()" of the port goes through Make, and the two places the C++ deletes an object (App's
// Update_Objects and Clear_Objects) go through Release.
//
// An object is a component (Object is a MonoBehaviour) on a GameObject from Object_Pool. Make adds the component,
// which runs the field initialisers, then runs the constructor body (On_Make). Release removes the component and
// gives the GameObject back. Object compares by reference (see Object's == operator), so a reference the game
// still holds to a released object behaves as the dangling C++ pointer did as far as compares go, and its fields
// can still be read.
//
// Some objects never join the game's list (path walkers waiting to fly, assemblies and their parts that are not
// placed, silo children not yet launched): the C++ leaked them or freed them with their owner, the port left
// them to the garbage collector. Release_All_But gives back every live object but one (the player); Clear_Objects
// calls it, when the level that made them is left.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static class Objects
	{
		static HashSet<Object> s_live = new HashSet<Object>();		// made and not released

		public static int Live_Count()		{ return( s_live.Count ); }

		// ----------------------------------------------------------------------------------------------------------
		public static T Make<T>() where T : Object
		{
			GameObject go = Object_Pool.Take( typeof( T ).Name );
			T          o  = go.AddComponent<T>();

			s_live.Add( o );

			o.On_Make();

			return( o );
		}

		public static void Release( Object o )
		{
			if( !s_live.Remove( o ) )
				return;

			// Gone with its scene (Unity's null test, not Object's)
			if( (UnityEngine.Object)o == null )
				return;

			GameObject go = o.gameObject;

			if( Application.isPlaying )
				UnityEngine.Object.Destroy( o );
			else
				UnityEngine.Object.DestroyImmediate( o );

			Object_Pool.Give_Back( go );
		}

		// Every live object but keep
		public static void Release_All_But( Object keep )
		{
			List<Object> list = new List<Object>( s_live );

			foreach( Object o in list )
			{
				if( !ReferenceEquals( o, keep ) )
					Release( o );
			}
		}
	}
}
