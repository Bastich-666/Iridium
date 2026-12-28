// --------------------------------------------------------------------------------------------------------------
// Effect looks: the renderers of the effects App draws itself, kept under one root, "Iridium Effects" (World layer):
//
//   - one picture per kind of effect (Effect_Set), a pooled copy of the Effect Picture prefab (Object_Picture): the
//     shots, shields, shockwaves, awards, explosion glows, smoke, charge and level background show their frames with
//     it, a SpriteRenderer each. An effect calls Keep or Frame with what it shows, in its Render;
//     out of a level (the name entry fireworks) Frame passes it to Screen_Pictures
//   - the background's star layers, a still mesh each that only moves (Star_Field): Stars
//   - explosions (the Thrusters 2 upgrade): one pooled particle burst per live explosion (Effect_Burst):
//     Take_Burst / Give_Back_Burst
//   - the screen ripple over each shockwave (Effect_Ripple): Take_Ripple / Give_Back_Ripple
//
// Update runs once a frame from Objects.Sync_Transforms, after the frame is drawn and ordered and the camera is in
// place: the pictures put their renderers there, the bursts and ripples are set from their effects' fields. Out of a
// level everything is hidden.
//
// Nothing here calls the game's rand(): the effects' Render picks what it needs.
//
// Outside play mode (the editor checks) the root is not saved with the scene.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	// The kinds of effect that have a picture
	public enum Effect_Set
	{
		Background, Shots, Shields, Shockwaves, Awards, Explosion_Glows, Smoke, Charge,
		Count
	}

	public static class Effect_Looks
	{
		static GameObject           s_root;
		static Object_Picture[]     s_pictures = new Object_Picture[ (int)Effect_Set.Count ];
		static Star_Field[]         s_stars    = new Star_Field[ Star_Layer.Max_SLayers ];
		static Stack<Effect_Burst>  s_bursts   = new Stack<Effect_Burst>();
		static Stack<Effect_Ripple> s_ripples  = new Stack<Effect_Ripple>();

		public static int s_quads;		// frames the pictures show this frame

		// ----------------------------------------------------------------------------------------------------------
		// Every effect's renderers for this frame; shown is false out of a level (all are hidden)
		public static void Update( bool shown )
		{
			App app = App.app;

			if( app == null )
				return;

			s_blast_count = 0;
			// (the scorch marks do not age on the respawn screen, where the player can wait as long as they like)
			bool held = (app.m_mode == IMode.C_Quit) || (app.m_mode == IMode.C_Level_Intro);

			Effect_Scorch.Tick( held ? 0.0f : Time.deltaTime );
			Shader.SetGlobalInt( ID_BlastCount, 0 );

			app.m_shockwaves.Update_Look( shown );
			// The copy of the picture the ripples read, only on a frame that has one
			Effect_Ripple.Screen_Copy( app.m_shockwaves.Rippling() );
			app.m_explosions.Update_Look( shown );

			s_quads = 0;

			foreach( Object_Picture p in s_pictures )
			{
				if( p == null )
					continue;

				if( shown )
				{
					p.Apply( true );
					s_quads += p.m_count;
				}
				else
					p.Clear();
			}

			foreach( Star_Field f in s_stars )
			{
				if( f != null )
					f.Apply( shown );
			}

			// Debris goes over the fireballs, as their sparks do
			Draw_Order.Place blasts = Draw_Order.Top( app.m_gfx[ GFX_Types.GFX_Explosion ] );

			Effect_Debris.Tick( (app.m_mode == IMode.C_Quit) ? 0.0f : Time.deltaTime, shown, Root(),
			                    new Draw_Order.Place( blasts.layer, blasts.order + 1 ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One picture of a cell of gfx for an effect of kind set, blended as batch_flags say, at the depth of game
		// scale scale. raise: places over the sheet's own in the draw order. Out of a level it is a screen picture
		public static void Frame( Effect_Set set, Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags,
		                          uint batch_flags, float scale, int raise = 0 )
		{
			if( !Game_World.Active() )
			{
				Screen_Pictures.Add_Effect( gfx, cell, pos, size, angle, colour, flags );
				return;
			}

			Object_Picture p = Picture( set );

			if( p != null )
				p.Show( gfx, cell, pos, size, angle, colour, flags, batch_flags, scale, raise );
		}

		// Frame for an effect whose renderers are set up once, and written only where they differ (Object_Picture.Keep)
		public static void Keep( Effect_Set set, Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags,
		                         uint batch_flags, float scale, int raise = 0 )
		{
			if( !Game_World.Active() )
			{
				Screen_Pictures.Add_Effect( gfx, cell, pos, size, angle, colour, flags );
				return;
			}

			Object_Picture p = Picture( set );

			if( p != null )
				p.Keep( gfx, cell, pos, size, angle, colour, flags, batch_flags, scale, raise );
		}

		// Frame for a cell the effect has moved over its texture (Sprite.Set_Cell); in a level only
		public static void Scrolled( Effect_Set set, Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags,
		                             uint batch_flags, float scale )
		{
			Object_Picture p = Picture( set );

			if( p != null )
				p.Show_Scrolled( gfx, cell, pos, size, angle, colour, flags, batch_flags, scale );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The smoke puffs' flipbook (James's texture, PUFF_TILES x PUFF_TILES)
		const int   PUFF_TILES = 5;
		const int   PUFF_FIRST = 5;		// the flipbook's thick, billowing frames (the first are dots, the last all
		const int   PUFF_LAST  = 16;	// but gone: the particle has its own fade)
		const float PUFF_SIZE  = 1.1f;	// a puff fills about this much less of its cell than the sprite it replaces

		static readonly Dictionary<Texture2D, UnityEngine.Sprite[]> s_puffs = new Dictionary<Texture2D, UnityEngine.Sprite[]>();

		// One smoke particle of sheet gfx as a puff, at progress 0..1 of its life, over the fireballs (James,
		// 2026-12-23), ground smoke too; their sparks go over the smoke. False: no flipbook (it is not in git)
		public static bool Puff( float progress, Sprite gfx, v2d pos, float size, float angle, RGBA colour, uint flags, float scale )
		{
			Material material = GameData.Get().m_smoke_puff;

			if( (material == null) || !(material.mainTexture is Texture2D texture) )
				return( false );

			Object_Picture p = Picture( Effect_Set.Smoke );

			if( p == null )
				return( false );

			int frame = PUFF_FIRST + (int)(Mathf.Clamp01( progress ) * (PUFF_LAST - PUFF_FIRST) + 0.5f);

			p.Show_Picture( Puff_Frames( texture )[ frame ], material, gfx, App.app.m_gfx[ GFX_Types.GFX_Explosion ], pos,
			                new v2d( size * PUFF_SIZE, -1 ), angle, colour, flags, Game_World.OVER, scale );
			return( true );
		}

		// The flipbook's frames as sprites, left to right from the top row
		static UnityEngine.Sprite[] Puff_Frames( Texture2D texture )
		{
			if( s_puffs.TryGetValue( texture, out UnityEngine.Sprite[] frames ) && (frames[ 0 ] != null) )
				return( frames );

			float w = texture.width  / (float)PUFF_TILES;
			float h = texture.height / (float)PUFF_TILES;

			frames = new UnityEngine.Sprite[ PUFF_TILES * PUFF_TILES ];

			for( int i=0; i<frames.Length; i++ )
			{
				Rect rect = new Rect( (i % PUFF_TILES) * w, (PUFF_TILES - 1 - (i / PUFF_TILES)) * h, w, h );

				frames[ i ]           = UnityEngine.Sprite.Create( texture, rect, new Vector2( 0.5f, 0.5f ), 100.0f, 0, SpriteMeshType.FullRect );
				frames[ i ].name      = texture.name + " " + i;
				frames[ i ].hideFlags = HideFlags.DontSave;
			}

			s_puffs[ texture ] = frames;

			return( frames );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Star layer id of the background this frame: its stars (screen positions, the sheet's cell cell, size wide),
		// scrolled by offset
		public static void Stars( int id, Sprite gfx, v2d[] stars, int cell, float size, v2d offset )
		{
			if( s_stars[ id ] == null )
				s_stars[ id ] = Star_Field.Make( id, Root() );

			s_stars[ id ].Show( gfx, stars, cell, size, offset );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The picture of effects of kind set (null if GameData has no prefab: run Iridium > Add Effect Picture)
		static Object_Picture Picture( Effect_Set set )
		{
			Transform root = Root();		// (a new root forgets the old pictures)
			int       i    = (int)set;

			if( s_pictures[ i ] == null )
			{
				Object_Picture prefab = GameData.Get().m_effect_picture;

				if( prefab == null )
					return( null );

				s_pictures[ i ]           = UnityEngine.Object.Instantiate( prefab, root );
				s_pictures[ i ].name      = set.ToString().Replace( '_', ' ' );
				s_pictures[ i ].hideFlags = HideFlags.DontSave;
			}

			return( s_pictures[ i ] );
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
		// Enhancement: an explosion lights what is round it this frame (the Object and Tile shaders). osp: where it is on screen,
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

		static Transform Root()
		{
			if( s_root == null )
			{
				s_root = new GameObject( "Iridium Effects" );

				if( !Application.isPlaying )
					s_root.hideFlags = HideFlags.DontSave;

				if( Game_World.World_Layer() >= 0 )
					s_root.layer = Game_World.World_Layer();

				System.Array.Clear( s_pictures, 0, s_pictures.Length );
				System.Array.Clear( s_stars, 0, s_stars.Length );
				s_bursts.Clear();
				s_ripples.Clear();
			}

			return( s_root.transform );
		}
	}
}
