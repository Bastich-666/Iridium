// --------------------------------------------------------------------------------------------------------------
// Enemy_Preview (refactor Phase 5 step 4, previews): draws a placed enemy in the Scene view as the frame the game
// would draw, in place of the red-box gizmo. Level_Placed.OnDrawGizmos calls Draw; where there is no frame the box
// stays.
//
// A gizmo draw only: it creates no GameObject, changes no prefab or asset (the only things it makes are a cached
// mesh per sprite and one material, never saved), and does nothing in play, where the game draws the enemies
// itself. Builds leave it out (UNITY_EDITOR).
//
// The frame comes from the object's spawn component (Level_Spawn.Preview), which asks its type (Enemy_Type_Base.
// Preview) by default. Sizes: a type's size is in screen widths, as the game uses it; the preview turns it into
// the level's pixels with the game's tiles on screen at 16:9 (Level.Init: 22 tiles high, so 39 across), over the
// object's scale (its depth). The previews are flat: an object is drawn where it sits in its layer, not where the
// game's depth projection moves it.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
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
		public bool               m_right;		// S_Right: the handle is the frame's right edge (before rotation), else its centre
	}

	public static class Enemy_Preview
	{
		const float TOS_H       = 39.0f;			// tiles across the screen at 16:9 (Level.Init: (uint)(22 / (9/16)))
		const float TILE_PIXELS = 64.0f;			// a TMX tile, if the object is not in a level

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

#if UNITY_EDITOR
		static Material                               s_material;
		static Dictionary<UnityEngine.Sprite, Mesh>   s_meshes = new Dictionary<UnityEngine.Sprite, Mesh>();

		// ----------------------------------------------------------------------------------------------------------
		// Draws the spawn's frame, from OnDrawGizmos; false if it has none (the caller draws the box)
		public static bool Draw( Level_Spawn spawn )
		{
			if( Application.isPlaying )
				return( false );

			Preview_Frame f;

			if( !spawn.Preview( out f ) || (f.m_sprite == null) )
				return( false );

			v2d     o  = spawn.Preview_Offset();
			Vector3 at = new Vector3( o.x, -o.y, 0.0f );

			if( !Draw_Frame( spawn, f, at, spawn.Preview_Rot() ) )
				return( false );

			Preview_Frame child;

			if( spawn.Preview_Child( out child ) && (child.m_sprite != null) )
				Draw_Frame( spawn, child, at, 0.0f );

			return( true );
		}

		// One frame, its handle at 'at' (the object's local pixels, y up), rotated by rot (radians, anticlockwise)
		static bool Draw_Frame( Level_Spawn spawn, Preview_Frame f, Vector3 at, float rot )
		{
			Material mat  = Get_Material();
			Mesh     mesh = Get_Mesh( f.m_sprite );

			if( (mat == null) || (mesh == null) )
				return( false );

			// Size in the level's pixels. The object's scale is its depth: the game draws it the same size on the
			// screen at any depth and moves it, so in its own layer's pixels it is 1 / scale as big.
			Level_Map map    = spawn.GetComponentInParent<Level_Map>( true );
			float     tile   = (map != null) ? (float)map.m_tile_width : TILE_PIXELS;
			float     to_px  = f.m_pixels ? 1.0f : (TOS_H * tile);
			float     depth  = (spawn.m_scale > 0.0f) ? spawn.m_scale : 1.0f;
			float     width  = f.m_width * to_px / depth;
			float     height = f.m_height * to_px / depth;

			Bounds    b      = f.m_sprite.bounds;
			float     sx     = (b.size.x > 0.0f) ? (width / b.size.x) : 1.0f;
			float     sy     = ((height > 0.0f) && (b.size.y > 0.0f)) ? (height / b.size.y) : sx;

			Quaternion q      = Quaternion.Euler( 0.0f, 0.0f, rot * Mathf.Rad2Deg );
			Vector3    c      = new Vector3( b.center.x * sx, b.center.y * sy, 0.0f );
			Vector3    centre = at;

			// S_Right: the frame stands to the left of its handle, so its centre is half its width further left
			if( f.m_right )
				centre += q * new Vector3( -b.size.x * sx * 0.5f, 0.0f, 0.0f );

			Matrix4x4  m = spawn.transform.localToWorldMatrix *
						   Matrix4x4.TRS( centre - (q * c), q, new Vector3( sx, sy, 1.0f ) );	// whatever the sprite's pivot

			mat.mainTexture = f.m_sprite.texture;

			if( !mat.SetPass( 0 ) )
				return( false );

			Graphics.DrawMeshNow( mesh, m );

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		static Material Get_Material()
		{
			if( s_material == null )
			{
				Shader shader = Shader.Find( "Sprites/Default" );

				if( shader == null )
					return( null );

				s_material = new Material( shader );
				s_material.hideFlags = HideFlags.HideAndDontSave;
			}

			return( s_material );
		}

		// The sprite's own outline and UVs, as a SpriteRenderer would draw it
		static Mesh Get_Mesh( UnityEngine.Sprite sprite )
		{
			Mesh mesh;

			if( s_meshes.TryGetValue( sprite, out mesh ) && (mesh != null) )
				return( mesh );

			Vector2[] v2 = sprite.vertices;
			Vector3[] v3 = new Vector3[ v2.Length ];
			Color[]   co = new Color[ v2.Length ];
			ushort[]  t  = sprite.triangles;
			int[]     ti = new int[ t.Length ];

			for( int i=0; i<v2.Length; i++ )
			{
				v3[ i ] = v2[ i ];
				co[ i ] = Color.white;
			}

			for( int i=0; i<t.Length; i++ )
				ti[ i ] = t[ i ];

			mesh = new Mesh();
			mesh.hideFlags = HideFlags.HideAndDontSave;
			mesh.vertices  = v3;
			mesh.uv        = sprite.uv;
			mesh.colors    = co;
			mesh.triangles = ti;

			s_meshes[ sprite ] = mesh;

			return( mesh );
		}
#endif
	}
}
