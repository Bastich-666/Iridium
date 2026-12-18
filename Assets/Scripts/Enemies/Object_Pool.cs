// --------------------------------------------------------------------------------------------------------------
// Object pool (refactor Phase 4c): the GameObjects the game's objects (the player and the enemies) live on, kept
// under one root, "Iridium Objects". Objects.Make takes a GameObject from here and puts the object's component on
// it; Objects.Release takes the component off again and gives the GameObject back.
//
// An enemy class with a prefab (GameData.m_enemies) gets an instance of its prefab, reused for the same prefab
// only. A class without one yet gets a plain GameObject.
//
// Outside play mode (the editor checks) the root is not saved with the scene.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static class Object_Pool
	{
		static GameObject                          s_root;
		static Stack<GameObject>                   s_free   = new Stack<GameObject>();
		static Dictionary<Object, Stack<GameObject>> s_prefab = new Dictionary<Object, Stack<GameObject>>();

		public static int s_made;			// GameObjects created
		public static int s_in_use;			// GameObjects holding an object

		// ----------------------------------------------------------------------------------------------------------
		// A plain GameObject
		public static GameObject Take( string name )
		{
			GameObject go = Pop( s_free );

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

		// An instance of an enemy prefab; fresh is true for a new instance (it still has the prefab's component)
		public static GameObject Take( Object prefab, out bool fresh )
		{
			Transform root = Root();

			if( !s_prefab.TryGetValue( prefab, out Stack<GameObject> free ) )
				s_prefab[ prefab ] = free = new Stack<GameObject>();

			GameObject go = Pop( free );

			fresh = (go == null);

			if( fresh )
			{
				go = UnityEngine.Object.Instantiate( prefab.gameObject, root, false );
				s_made++;
			}

			go.name = prefab.name;
			go.SetActive( true );
			s_in_use++;

			return( go );
		}

		public static void Give_Back( GameObject go, Object prefab )
		{
			go.SetActive( false );

			if( ReferenceEquals( prefab, null ) )
			{
				go.name = "Free";
				s_free.Push( go );
			}
			else
			{
				if( !s_prefab.TryGetValue( prefab, out Stack<GameObject> free ) )
					s_prefab[ prefab ] = free = new Stack<GameObject>();

				go.name = prefab.name + " (free)";
				free.Push( go );
			}

			s_in_use--;
		}

		// ----------------------------------------------------------------------------------------------------------
		// A GameObject destroyed with its scene is skipped
		static GameObject Pop( Stack<GameObject> free )
		{
			GameObject go = null;

			while( (free.Count > 0) && (go == null) )
				go = free.Pop();

			return( go );
		}

		static Transform Root()
		{
			if( s_root == null )
			{
				s_root = new GameObject( "Iridium Objects" );

				if( !Application.isPlaying )
					s_root.hideFlags = HideFlags.DontSave;

				s_free.Clear();
				s_prefab.Clear();
			}

			return( s_root.transform );
		}
	}
}
