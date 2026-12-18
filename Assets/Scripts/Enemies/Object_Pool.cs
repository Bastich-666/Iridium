// --------------------------------------------------------------------------------------------------------------
// Object pool (refactor Phase 4c): the GameObjects the game's objects (the player and the enemies) live on, kept
// under one root, "Iridium Objects". Objects.Make takes a GameObject from here and adds the object's component to
// it; Objects.Release takes the component off again and gives the GameObject back.
//
// Only GameObjects are reused. Each object is a new component, so it starts from its field initialisers and
// On_Make exactly as the plain class did with new.
//
// Outside play mode (the editor checks) the root is not saved with the scene.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static class Object_Pool
	{
		static GameObject       s_root;
		static Stack<GameObject> s_free = new Stack<GameObject>();

		public static int s_made;			// GameObjects created
		public static int s_in_use;			// GameObjects holding an object

		// ----------------------------------------------------------------------------------------------------------
		public static GameObject Take( string name )
		{
			GameObject go = null;

			while( (s_free.Count > 0) && (go == null) )
				go = s_free.Pop();				// a GameObject destroyed with its scene is skipped

			if( go == null )
			{
				go = new GameObject();
				go.transform.SetParent( Root(), false );
				s_made++;
			}

			go.name = name;
			go.SetActive( true );
			s_in_use++;

			return( go );
		}

		public static void Give_Back( GameObject go )
		{
			go.SetActive( false );
			go.name = "Free";
			s_free.Push( go );
			s_in_use--;
		}

		// ----------------------------------------------------------------------------------------------------------
		static Transform Root()
		{
			if( s_root == null )
			{
				s_root = new GameObject( "Iridium Objects" );

				if( !Application.isPlaying )
					s_root.hideFlags = HideFlags.DontSave;

				s_free.Clear();
			}

			return( s_root.transform );
		}
	}
}
