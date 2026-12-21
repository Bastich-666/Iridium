// --------------------------------------------------------------------------------------------------------------
// Enemy_Preview (refactor Phase 5 step 4, previews): draws a placed enemy in the Scene view as the frame the game
// would draw, in place of the red-box gizmo. Level_Placed.OnDrawGizmos calls Draw; where there is no frame the box
// stays.
//
// A gizmo draw only: it creates no GameObject, changes no prefab or asset (the only things it makes are a cached
// mesh per sprite and two materials, never saved), and does nothing in play, where the game draws the enemies
// itself. Builds leave it out (UNITY_EDITOR).
//
// The frame comes from the object's spawn component (Level_Spawn.Preview), which asks its type (Enemy_Type_Base.
// Preview) by default. Sizes: a type's size is in screen widths, as the game uses it; the preview turns it into
// the level's pixels with the game's tiles on screen at 16:9 (Level.Init: 22 tiles high, so 39 across), over the
// object's scale (its depth). The previews are flat: an object is drawn where it sits in its layer, not where the
// game's depth projection moves it.
//
// Laser walls: the beam between each pair of handles, the six layers NME_Laser_Wall.Render draws (widths and
// colours), added as the game adds them. Still: the cell is stretched along the beam, not scrolled or tiled.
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
		static Material                               s_additive;
		static bool                                   s_additive_tint;	// s_additive is the legacy additive shader (_TintColor, x2)
		static Dictionary<UnityEngine.Sprite, Mesh>   s_meshes = new Dictionary<UnityEngine.Sprite, Mesh>();

		// NME_Laser_Wall.Render's layers, in its draw order: width over m_size.x (0.05), and colour
		const float     BEAM_WIDTH = 0.05f;
		static readonly float[] BEAM_LAYER_W = { 3.6f * 1.045f, 1.6f * 1.03f, 0.8f * 1.06f, 3.6f, 1.6f * 1.03f, 0.8f * 1.06f };
		static readonly Color[] BEAM_LAYER_C =
		{
			new Color( 0.6f, 0.0f, 0.0f, 0.5f  ),
			new Color( 1.0f, 0.0f, 0.0f, 1.0f  ),
			new Color( 0.0f, 1.0f, 1.0f, 1.0f  ),
			new Color( 1.0f, 0.0f, 0.0f, 0.35f ),
			new Color( 0.2f, 0.6f, 0.0f, 1.0f  ),
			new Color( 0.0f, 0.5f, 0.5f, 1.0f  ),
		};

		// ----------------------------------------------------------------------------------------------------------
		// Draws the spawn's frame, from OnDrawGizmos; false if it has none (the caller draws the box)
		public static bool Draw( Level_Spawn spawn )
		{
			if( Application.isPlaying )
				return( false );

			Spawn_Laser_Wall wall = spawn as Spawn_Laser_Wall;

			if( wall != null )
				return( Draw_Beams( wall ) );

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
			Material mat = Get_Material();

			if( mat == null )
				return( false );

			// Size in the level's pixels. The object's scale is its depth: the game draws it the same size on the
			// screen at any depth and moves it, so in its own layer's pixels it is 1 / scale as big.
			float to_px  = f.m_pixels ? 1.0f : Screen_Pixels( spawn );
			float depth  = Depth( spawn );
			float width  = f.m_width * to_px / depth;
			float height = f.m_height * to_px / depth;

			return( Draw_Sprite( spawn, f.m_sprite, mat, at, rot, width, height, f.m_right ) );
		}

		// A laser wall: each section's beam between its two handles. Flat, so the length is the handles' distance;
		// the widths are screen widths over the wall's depth, as for a frame.
		static bool Draw_Beams( Spawn_Laser_Wall wall )
		{
			int n = wall.Point_Count();

			if( n < 2 )
				return( false );

			UnityEngine.Sprite sprite = Cell( GFX_Types.GFX_NME_Laser_Wall, 0 );
			Material           mat    = Get_Additive();

			if( (sprite == null) || (mat == null) )
				return( false );

			float w     = BEAM_WIDTH * Screen_Pixels( wall ) / Depth( wall );
			bool  drawn = false;

			for( int i=0; i<n - 1; i++ )
			{
				Vector2 pa = wall.Point( i ), pb = wall.Point( i + 1 );
				Vector3 a  = new Vector3( pa.x, -pa.y, 0.0f );
				Vector3 b  = new Vector3( pb.x, -pb.y, 0.0f );
				Vector3 d  = b - a;
				float   l  = d.magnitude;

				if( l <= 0.0f )
					continue;

				float rot = Mathf.Atan2( -d.x, d.y );		// the cell's length (its v) along a to b

				for( int k=0; k<BEAM_LAYER_W.Length; k++ )
				{
					Color c = BEAM_LAYER_C[ k ];

					if( s_additive_tint )
						mat.SetColor( "_TintColor", c * 0.5f );
					else
						mat.color = c;

					if( Draw_Sprite( wall, sprite, mat, (a + b) * 0.5f, rot, w * BEAM_LAYER_W[ k ], l, false ) )
						drawn = true;
				}
			}

			return( drawn );
		}

		// A sprite of width x height level pixels (height 0: the sprite's aspect), its handle at 'at' (the object's
		// local pixels, y up), rotated by rot (radians, anticlockwise)
		static bool Draw_Sprite( Level_Spawn spawn, UnityEngine.Sprite sprite, Material mat, Vector3 at, float rot, float width, float height, bool right )
		{
			Mesh mesh = Get_Mesh( sprite );

			if( mesh == null )
				return( false );

			Bounds     b      = sprite.bounds;
			float      sx     = (b.size.x > 0.0f) ? (width / b.size.x) : 1.0f;
			float      sy     = ((height > 0.0f) && (b.size.y > 0.0f)) ? (height / b.size.y) : sx;

			Quaternion q      = Quaternion.Euler( 0.0f, 0.0f, rot * Mathf.Rad2Deg );
			Vector3    c      = new Vector3( b.center.x * sx, b.center.y * sy, 0.0f );
			Vector3    centre = at;

			// S_Right: the frame stands to the left of its handle, so its centre is half its width further left
			if( right )
				centre += q * new Vector3( -b.size.x * sx * 0.5f, 0.0f, 0.0f );

			Matrix4x4  m = spawn.transform.localToWorldMatrix *
						   Matrix4x4.TRS( centre - (q * c), q, new Vector3( sx, sy, 1.0f ) );	// whatever the sprite's pivot

			mat.mainTexture = sprite.texture;

			if( !mat.SetPass( 0 ) )
				return( false );

			Graphics.DrawMeshNow( mesh, m );

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One screen width in the level's pixels, and the object's depth
		static float Screen_Pixels( Level_Spawn spawn )
		{
			Level_Map map  = spawn.GetComponentInParent<Level_Map>( true );
			float     tile = (map != null) ? (float)map.m_tile_width : TILE_PIXELS;

			return( TOS_H * tile );
		}

		static float Depth( Level_Spawn spawn )
		{
			return( (spawn.m_scale > 0.0f) ? spawn.m_scale : 1.0f );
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

		// Added, as the game draws the wall (S_Addition); alpha blended with the sprite shader if the legacy additive
		// shader is missing
		static Material Get_Additive()
		{
			if( s_additive == null )
			{
				Shader shader = Shader.Find( "Legacy Shaders/Particles/Additive" );

				s_additive_tint = (shader != null);

				if( shader == null )
					shader = Shader.Find( "Sprites/Default" );

				if( shader == null )
					return( null );

				s_additive = new Material( shader );
				s_additive.hideFlags = HideFlags.HideAndDontSave;
			}

			return( s_additive );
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
