// --------------------------------------------------------------------------------------------------------------
// Enemy_Preview (refactor Phase 5 step 4, previews): shows a placed enemy (or a type variant opened on its own) in
// the Scene view as the frame the game would draw, in place of the red-box gizmo. On the family prefabs, so every
// variant and placed instance has it.
//
// Editor only: it puts the frame on a hidden child SpriteRenderer that is never saved (HideFlags), and does
// nothing in play, where the game draws the enemies itself (Render_Backend): nothing is drawn twice and the game
// is unchanged.
//
// The frame comes from the object's spawn component (Level_Spawn.Preview), which asks its type (Enemy_Type_Base.
// Preview) by default. Sizes: a type's size is in screen widths, as the game uses it; the preview turns it into
// the level's pixels with the game's tiles on screen at 16:9 (Level.Init: 22 tiles high, so 39 across), over the
// object's scale (its depth). The previews are flat: an object is drawn where it sits in its layer, not where the
// game's depth projection moves it.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	// What a preview draws: a Unity sprite (one cell of a sheet) and its width
	public struct Preview_Frame
	{
		public UnityEngine.Sprite m_sprite;
		public float              m_width;		// screen widths, or pixels if m_pixels
		public float              m_height;		// the same units, 0 to keep the sprite's aspect
		public bool               m_pixels;
	}

	[ExecuteAlways]
	public class Enemy_Preview : MonoBehaviour
	{
		const string CHILD       = "Preview";
		const float  TOS_H       = 39.0f;			// tiles across the screen at 16:9 (Level.Init: (uint)(22 / (9/16)))
		const float  TILE_PIXELS = 64.0f;			// a TMX tile, if the object is not in a level
		const int    ORDER       = 1000;			// above the Tilemaps

		[NonSerialized] SpriteRenderer m_renderer;

		// Drawing a frame (the spawn's gizmo box is left out)
		public bool Showing()
		{
			return( (m_renderer != null) && m_renderer.enabled && (m_renderer.sprite != null) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A cell of one of the game's sheets, as a Unity sprite (null if there is none)
		public static UnityEngine.Sprite Cell( string file, int cell )
		{
			if( string.IsNullOrEmpty( file ) )
				return( null );

			string               path    = GFX_Files.Path( file );
			SpriteSheet          sheet   = GameData.Get().Find_Sprite_Sheet( path );
			UnityEngine.Sprite[] sprites = (sheet != null) ? sheet.m_sprites : GameData.Get().Find_Sprite_Set( path )?.m_sprites;

			if( (sprites == null) || (cell < 0) || (cell >= sprites.Length) )
				return( null );

			return( sprites[ cell ] );
		}

		public static UnityEngine.Sprite Cell( GFX_Types gfx, int cell )
		{
			return( Cell( GFX_Files.File( gfx ), cell ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		void OnEnable()
		{
			Refresh();
		}

		void OnDisable()
		{
			if( m_renderer != null )
				m_renderer.enabled = false;
		}

		// After an inspector change (OnValidate may not change the hierarchy, so it waits a moment)
		public void Refresh_Later()
		{
#if UNITY_EDITOR
			UnityEditor.EditorApplication.delayCall += () =>
			{
				if( this != null )
					Refresh();
			};
#endif
		}

		// ----------------------------------------------------------------------------------------------------------
		public void Refresh()
		{
			if( Application.isPlaying )
				return;

			Level_Spawn     spawn = GetComponent<Level_Spawn>();
			Enemy_Type_Base type  = GetComponent<Enemy_Type_Base>();
			Preview_Frame   f     = new Preview_Frame();
			bool            ok    = false;

			if( spawn != null )
				ok = spawn.Preview( out f );
			else if( type != null )
				ok = type.Preview( null, out f );

			if( !ok || (f.m_sprite == null) )
			{
				if( m_renderer != null )
					m_renderer.enabled = false;

				return;
			}

			Make_Renderer();

			// Size in the level's pixels. The object's scale is its depth: the game draws it the same size on the
			// screen at any depth and moves it, so in its own layer's pixels it is 1 / scale as big.
			Level_Map map    = GetComponentInParent<Level_Map>( true );
			float     tile   = (map != null) ? (float)map.m_tile_width : TILE_PIXELS;
			float     to_px  = f.m_pixels ? 1.0f : (TOS_H * tile);
			float     depth  = ((spawn != null) && (spawn.m_scale > 0.0f)) ? spawn.m_scale : 1.0f;
			float     width  = f.m_width * to_px / depth;
			float     height = f.m_height * to_px / depth;

			Bounds    b      = f.m_sprite.bounds;
			float     sx     = (b.size.x > 0.0f) ? (width / b.size.x) : 1.0f;
			float     sy     = ((height > 0.0f) && (b.size.y > 0.0f)) ? (height / b.size.y) : sx;
			float     rot    = (spawn != null) ? (spawn.Preview_Rot() * Mathf.Rad2Deg) : 0.0f;
			Vector3   at     = Vector3.zero;

			if( (spawn != null) && spawn.Preview_Centred() )
				at = new Vector3( spawn.m_size.x * 0.5f, -spawn.m_size.y * 0.5f, 0.0f );

			Quaternion q = Quaternion.Euler( 0.0f, 0.0f, rot );
			Transform  t = m_renderer.transform;
			Vector3    c = new Vector3( b.center.x * sx, b.center.y * sy, 0.0f );

			t.localRotation = q;
			t.localScale    = new Vector3( sx, sy, 1.0f );
			t.localPosition = at - (q * c);		// centred on the object, whatever the sprite's pivot

			m_renderer.sprite       = f.m_sprite;
			m_renderer.sortingOrder = ORDER;
			m_renderer.enabled      = true;
		}

		// The hidden child that draws the frame
		void Make_Renderer()
		{
			if( m_renderer != null )
				return;

			Transform c = transform.Find( CHILD );

			if( (c != null) && ((c.gameObject.hideFlags & HideFlags.DontSave) != 0) )
			{
				m_renderer = c.GetComponent<SpriteRenderer>();

				if( m_renderer != null )
					return;
			}

			GameObject go = new GameObject( CHILD );

			go.hideFlags = HideFlags.HideAndDontSave;
			go.transform.SetParent( transform, false );

			m_renderer = go.AddComponent<SpriteRenderer>();
			m_renderer.hideFlags = HideFlags.HideAndDontSave;
		}
	}
}
