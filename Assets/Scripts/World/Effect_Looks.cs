// --------------------------------------------------------------------------------------------------------------
// Effect looks (refactor Phase 5 step 2): the renderers in the game world of the effects App draws itself (shields,
// shockwaves, awards, shots), one pooled GameObject per live effect, kept under one root, "Iridium Effects" (World
// layer). Each holds an Object_Look, begun with Begin_Effect.
//
// Update runs once a frame from Objects.Sync_Transforms, after the frame is drawn, so the looks read the same
// fields the draws used. Each effect system sets its looks there (Update_Look): a live effect takes a look and
// sets it, an effect that has ended gives its look back. Out of a level (the front end) every look is given back.
//
// The looks never call the game's rand(): they show what the effect's fields hold. The effects' Render still draws
// the flat screen, unchanged, until the Game view switches to the world camera.
//
// Outside play mode (the editor checks) the root is not saved with the scene.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static class Effect_Looks
	{
		static GameObject         s_root;
		static Stack<Object_Look> s_free = new Stack<Object_Look>();

		public static int s_made;			// GameObjects created
		public static int s_in_use;			// looks held by an effect

		// ----------------------------------------------------------------------------------------------------------
		// Every effect system's looks for this frame; shown is false out of a level (all are given back)
		public static void Update( bool shown )
		{
			App app = App.app;

			if( app == null )
				return;

			app.m_shields.Update_Look( shown );
			app.m_shockwaves.Update_Look( shown );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A look for an effect, named name in the Hierarchy
		public static Object_Look Take( string name )
		{
			Object_Look l = null;

			while( (s_free.Count > 0) && (l == null) )
				l = s_free.Pop();

			if( l == null )
			{
				GameObject go = new GameObject();

				go.hideFlags = HideFlags.DontSave;
				go.transform.SetParent( Root(), false );

				if( Game_World.World_Layer() >= 0 )
					go.layer = Game_World.World_Layer();

				l = go.AddComponent<Object_Look>();
				s_made++;
			}

			l.gameObject.name = name;
			l.gameObject.SetActive( true );
			s_in_use++;

			return( l );
		}

		// Give a look back (null, or one gone with its scene, is ignored)
		public static void Give_Back( Object_Look l )
		{
			if( l == null )
				return;

			l.Hide();
			l.gameObject.name = "Free";
			l.gameObject.SetActive( false );
			s_free.Push( l );
			s_in_use--;
		}

		// ----------------------------------------------------------------------------------------------------------
		static Transform Root()
		{
			if( s_root == null )
			{
				s_root = new GameObject( "Iridium Effects" );

				if( !Application.isPlaying )
					s_root.hideFlags = HideFlags.DontSave;

				if( Game_World.World_Layer() >= 0 )
					s_root.layer = Game_World.World_Layer();

				s_free.Clear();
			}

			return( s_root.transform );
		}
	}
}
