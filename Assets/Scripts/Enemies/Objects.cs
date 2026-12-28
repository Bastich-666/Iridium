// --------------------------------------------------------------------------------------------------------------
// Objects (refactor Phase 4c): the one place game objects (the player and the enemies) are made and given back.
// Every "new NME_x()" of the port goes through Make, and the two places the C++ deletes an object (now
// Game_Objects.Tick and Game_Objects.Clear) go through Release.
//
// An object is a component (Object is a MonoBehaviour) on a GameObject from Object_Pool: an instance of the
// class's prefab (GameData.m_enemies), or a plain GameObject for a class without one yet. Make always puts
// a fresh component on it (a new prefab instance loses the prefab's copy first; that copy is the inspector's
// template and is not read in play), so the object starts from its field initialisers and its constructor body
// (On_Make) exactly as it did with new. Release removes the component and gives the GameObject back.
//
// Object compares by reference (see Object's == operator), so a reference the game still holds to a released
// object behaves as the dangling C++ pointer did as far as compares go, and its fields can still be read.
//
// Some objects never join the game's list (path walkers waiting to fly, assemblies and their parts that are not
// placed, silo children not yet launched): the C++ leaked them or freed them with their owner, the port left
// them to the garbage collector. Release_All_But gives back every live object but one (the player); Game_Objects.Clear
// calls it, when the level that made them is left.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static class Objects
	{
		static HashSet<Object>            s_live   = new HashSet<Object>();					// made and not released
		static Dictionary<Object, Object> s_prefab = new Dictionary<Object, Object>();		// live object > its prefab

		static HashSet<Object>            s_placed = new HashSet<Object>();					// live on a level copy's object

		public static int Live_Count()		{ return( s_live.Count ); }
		public static int Placed_Count()	{ return( s_placed.Count ); }

		public static IEnumerable<Object> Live()	{ return( s_live ); }		// for the editor checks

		// ----------------------------------------------------------------------------------------------------------
		public static T Make<T>() where T : Object
		{
			Object     prefab = GameData.Get().Find_Enemy( typeof( T ) );
			GameObject go;

			if( !ReferenceEquals( prefab, null ) )
			{
				go = Object_Pool.Take( prefab, out bool fresh );

				if( fresh )
					UnityEngine.Object.DestroyImmediate( go.GetComponent<T>() );
			}
			else
			{
				go = Object_Pool.Take( typeof( T ).Name );
			}

			T o = go.AddComponent<T>();

			s_live.Add( o );

			if( !ReferenceEquals( prefab, null ) )
				s_prefab[ o ] = prefab;

			o.On_Make();

			return( o );
		}

		// An enemy placed in a level (refactor Phase 5 step 5): its component goes on its own object in the level
		// copy, not on a pooled one
		public static T Make<T>( GameObject on ) where T : Object
		{
			// The prefab's copy of the component is the inspector's template
			foreach( Object old in on.GetComponents<Object>() )
				UnityEngine.Object.DestroyImmediate( old );

			// Out from under the object layer's pixel scale: Sync_Transform writes the copy's own space
			on.transform.SetParent( on.transform.root, false );
			on.SetActive( true );

			if( on.TryGetComponent( out Level_Placed placed ) )
				placed.m_live = true;

			T o = on.AddComponent<T>();

			s_live.Add( o );
			s_placed.Add( o );

			o.On_Make();

			return( o );
		}

		public static void Release( Object o )
		{
			if( !s_live.Remove( o ) )
				return;

			if( s_placed.Remove( o ) )
			{
				if( (UnityEngine.Object)o != null )
				{
					GameObject on = o.gameObject;

					UnityEngine.Object.DestroyImmediate( o );
					on.SetActive( false );
				}

				return;
			}

			s_prefab.TryGetValue( o, out Object prefab );
			s_prefab.Remove( o );

			// Gone with its scene (Unity's null test, not Object's)
			if( (UnityEngine.Object)o == null )
				return;

			GameObject go = o.gameObject;

			// At once, so the GameObject can take its next component in the same frame
			UnityEngine.Object.DestroyImmediate( o );

			Object_Pool.Give_Back( go, prefab );
		}

		// Refactor Phase 5: the world camera follows the game camera and every live object's transform follows its
		// game fields (Object.Sync_Transform), the objects in the game's list and the ones waiting outside it.
		// Called once a frame from App.Update, after the frame is drawn, so it reads the same m_osp the draws used.
		// Nothing moves while no level is in the world (the front end).
		public static void Sync_Transforms()
		{
			if( Game_World.Active() )
			{
				Game_World.Update_Camera();

				// The level, the effects and the objects where they are seen
				if( Draw_Order.Game_Drawn )
					App.app.Show_Game();

				foreach( Object o in s_live )
				{
					// Gone with its scene (Unity's null test, not Object's)
					if( (UnityEngine.Object)o == null )
						continue;

					o.Sync_Transform();

					// From here on it is what the object shows of its own
					if( !ReferenceEquals( o.m_picture, null ) )
						o.m_picture.m_view = Draw_Order.View.Own;

					o.Show_Flash();

					// Far off the screen nothing is shown
					if( !o.Off_Screen() )
						o.Update_Look();

					if( !ReferenceEquals( o.m_picture, null ) )
						o.m_picture.End_Frame();
				}
			}

			// The effects App draws itself, given back out of a level
			Effect_Looks.Update( Game_World.Active() );

			Game_World.s_frame++;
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
