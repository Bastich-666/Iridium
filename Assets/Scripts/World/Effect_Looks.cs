// --------------------------------------------------------------------------------------------------------------
// Effect looks (refactor Phase 5 step 2): the renderers in the game world of the effects App draws itself, kept
// under one root, "Iridium Effects" (World layer). James chose (2026-12-19):
//
//   - one pooled GameObject per live effect, holding an Object_Look begun with Begin_Effect (shields, shockwaves,
//     awards, shots): Take / Give_Back
//   - explosions (the Thrusters 2 upgrade): one pooled particle burst per live explosion (Effect_Burst):
//     Take_Burst / Give_Back_Burst
//   - one renderer per sprite batch for the smoke, which the upgrade replaces later: an Effect_Mesh rebuilt every
//     frame with every live effect's quads: Mesh
//   - the level background (nebula, blobs, background objects, star layers) the same way, at the back of the
//     world (Game_World.BACKGROUND_K)
//
// Update runs once a frame from Objects.Sync_Transforms, after the frame is drawn, so the looks read the same
// fields the draws used. Each effect system sets its looks there (Update_Look): a live effect takes a look and
// sets it, an effect that has ended gives its look back. Out of a level (the front end) every look is given back
// and every mesh is empty.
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
		static GameObject                      s_root;
		static Stack<Object_Look>              s_free   = new Stack<Object_Look>();
		static Dictionary<Sprite, Effect_Mesh> s_meshes = new Dictionary<Sprite, Effect_Mesh>();
		static Stack<Effect_Burst>             s_bursts = new Stack<Effect_Burst>();
		static Stack<Effect_Ripple>            s_ripples = new Stack<Effect_Ripple>();

		public static int s_made;			// GameObjects created
		public static int s_in_use;			// looks held by an effect
		public static int s_mesh_quads;		// quads in the effect meshes this frame

		// ----------------------------------------------------------------------------------------------------------
		// Every effect system's looks for this frame; shown is false out of a level (all are given back)
		public static void Update( bool shown )
		{
			App app = App.app;

			if( app == null )
				return;

			foreach( Effect_Mesh m in s_meshes.Values )
			{
				if( m != null )
					m.Begin();
			}


			s_blast_count = 0;
			// (the scorch marks do not age on the respawn screen, where the player can wait as long as they like)
			bool held = (app.m_mode == IMode.C_Quit) || (app.m_mode == IMode.C_Level_Intro);

			Effect_Scorch.Tick( held ? 0.0f : Time.deltaTime );
			Shader.SetGlobalInt( ID_BlastCount, 0 );

			app.m_background.Update_Look( shown );
			app.m_shields.Update_Look( shown );
			app.m_shockwaves.Update_Look( shown );
			// The copy of the picture the ripples read, only on a frame that has one
			Effect_Ripple.Screen_Copy( app.m_shockwaves.Rippling() );
			app.m_explosions.Update_Look( shown );
			app.m_awards.Update_Look( shown );
			app.m_smoke.Update_Look( shown );
			app.m_weapons.Update_Look( shown );
			Effect_Charge.Update( shown );

			s_mesh_quads = 0;

			foreach( Effect_Mesh m in s_meshes.Values )
			{
				if( m != null )
				{
					m.End();
					s_mesh_quads += m.m_quads;
				}
			}

			// Debris goes over the fireballs, as their sparks do
			Effect_Debris.Tick( (app.m_mode == IMode.C_Quit) ? 0.0f : Time.deltaTime, shown, Root(),
			                    Render_Backend.Look_Order( app.m_gfx[ GFX_Types.GFX_Explosion ], app.m_gfx[ GFX_Types.GFX_Explosion ] ) + 1 );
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
		// A particle burst for an explosion (null if GameData has no prefab)
		public static Effect_Burst Take_Burst()
		{
			Effect_Burst b = null;

			while( (s_bursts.Count > 0) && (b == null) )
				b = s_bursts.Pop();

			if( b == null )
				b = Effect_Burst.Make( GameData.Get().m_explosion_burst, Root() );

			if( b != null )
				b.gameObject.SetActive( true );

			return( b );
		}

		public static void Give_Back_Burst( Effect_Burst b )
		{
			if( b == null )
				return;

			b.gameObject.SetActive( false );
			s_bursts.Push( b );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Enhancement: an explosion lights what is round it this frame (Iridium/Sprite). osp: where it is on screen,
		// size: its width in screen widths, progress: 0..1 of the explosion, screen: the swap chain size in pixels
		const int MAX_BLASTS = 8;

		static readonly int ID_Blasts     = Shader.PropertyToID( "_Blasts" );
		static readonly int ID_BlastCount = Shader.PropertyToID( "_BlastCount" );

		static Vector4[] s_blasts = new Vector4[ MAX_BLASTS ];
		static int       s_blast_count;

		public static void Flash( v2d osp, float size, float progress, v2d screen )
		{
			progress = Mathf.Clamp01( progress );

			// Up almost at once, then dying away and spreading a little
			float strength = Mathf.Clamp( size * 18.0f, 0.3f, 1.0f ) * Mathf.Clamp01( progress * 12.0f ) * (1.0f - progress) * (1.0f - progress);
			float radius   = (0.09f + (size * 1.8f)) * (0.8f + (0.3f * progress)) * screen.x;
			int   slot     = s_blast_count;

			if( strength <= 0.01f )
				return;

			if( slot == MAX_BLASTS )		// the weakest gives way
			{
				slot = 0;

				for( int i=1; i<MAX_BLASTS; i++ )
				{
					if( s_blasts[ i ].w < s_blasts[ slot ].w )
						slot = i;
				}

				if( s_blasts[ slot ].w >= strength )
					return;
			}
			else
				s_blast_count++;

			s_blasts[ slot ] = new Vector4( osp.x * screen.x, osp.y * screen.y, radius, strength );

			Shader.SetGlobalVectorArray( ID_Blasts, s_blasts );
			Shader.SetGlobalInt( ID_BlastCount, s_blast_count );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A screen ripple for a shockwave (null if GameData has no material)
		public static Effect_Ripple Take_Ripple()
		{
			Effect_Ripple r = null;

			while( (s_ripples.Count > 0) && (r == null) )
				r = s_ripples.Pop();

			if( r == null )
				r = Effect_Ripple.Make( GameData.Get().m_ripple, Root() );

			if( r != null )
				r.gameObject.SetActive( true );

			return( r );
		}

		public static void Give_Back_Ripple( Effect_Ripple r )
		{
			if( r == null )
				return;

			r.gameObject.SetActive( false );
			s_ripples.Push( r );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The mesh for sprite batch gfx this frame (made the first time, named name, drawn with batch_flags); add
		// quads with its Frame. Only between the Begin and End of Update
		public static Effect_Mesh Mesh( Sprite gfx, uint batch_flags, string name )
		{
			if( s_meshes.TryGetValue( gfx, out Effect_Mesh m ) && (m != null) )
				return( m );

			m = Effect_Mesh.Make( gfx, batch_flags, name, Root() );
			m.Begin();

			s_meshes[ gfx ] = m;

			return( m );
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
				s_meshes.Clear();
				s_bursts.Clear();
				s_ripples.Clear();
			}

			return( s_root.transform );
		}
	}
}
