// --------------------------------------------------------------------------------------------------------------
// Render backend, Tilemap draws (refactor Phase 3).
//
// A level's tile layers are the Tilemaps of its prefab (Assets/Levels). The game instantiates the current level in
// the world (Level_Tiles.Instantiate, Game_World). Where the C++ drew a tile layer section (Level_Tile_Layer.Render)
// the game records a Tilemap draw instead, with the world matrix and render state the section's Sprite.Render would
// have had, and puts the layer in the world where that draw shows it (Level_Tile_Layer.Place_World). The backend
// then gives the layer's TilemapRenderer the draw's state:
//   sortingOrder  - the draw's position in the frame
//   material      - the blend and Z mode's material (Iridium/Sprite) in world mode, with the shader state in a
//                   property block (_TileMap maps Tilemap local units to the section's vertex space, pixels at the
//                   time the level was set up, for the heat shader and the v up sprite UVs)
// A glow draw (into the glow buffers) draws the layer's tiles baked into one mesh (Bake_Tilemap, made when the
// level is set up for layers that glow) with the section's matrix, like any other glow draw.
// TilemapRenderers that were not drawn in a frame are disabled. (Phase 5 step 2: the backend's flat copy of the
// level, which drew the frame before the world camera did, is gone.)
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using static Iridium.SpriteDefs;

namespace Iridium
{
	public static partial class Render_Backend
	{
		public static int s_tilemap_draws;
		public static int s_tilemap_glow_draws;

		static HashSet<TilemapRenderer> s_tilemaps_drawn = new HashSet<TilemapRenderer>();
		static HashSet<TilemapRenderer> s_tilemaps_shown = new HashSet<TilemapRenderer>();

		static readonly int ID_TileMap = Shader.PropertyToID( "_TileMap" );

		// ----------------------------------------------------------------------------------------------------------
		// Sprite.Render's render state from its flags
		public static void Draw_State( uint flags, out int blend, out int zmode, out bool filter, out int mode )
		{
			if( (flags & S_Reverse_Z) != 0 )
				zmode = Z_Reverse;
			else if( (flags & S_Use_Z) == 0 )
				zmode = Z_Off;
			else
				zmode = Z_On;		// Left on by the previous Render (Turn_ZBuffer_On)

			if( (flags & S_Alpha) != 0 )
				blend = B_Alpha;
			else if( (flags & S_Addition) != 0 )
				blend = B_Add;
			else if( (flags & S_Subtraction) != 0 )
				blend = B_Sub;
			else
				blend = B_Opaque;

			filter = ((flags & S_Filter) != 0) ? true : false;
			mode   = ((flags & S_Clamp) != 0) ? SPR_Clamp : ((flags & S_Mirror) != 0) ? SPR_Miror : SPR_Wrap;
		}

		// Sprite.Render's world matrix
		public static Matrix4x4 World_Matrix( JEng_Window jwin, v2d pos, v2d size, float angle, uint flags, float depth )
		{
			v2d sz = jwin.Get_Swap_Chain().Get_Size();

			// Convert % to pixels unless already in pixels
			if( (flags & S_Pixels) == 0 )
				pos *= sz;

			// Offset to top left
			pos -= (sz * 0.5f);

			// Create shader vertex matrix
			// CMatrix::Setup( world, v3d(pos.x, -pos.y, depth), v3d(0.0f, 0.0f, angle), v3d(size.x, size.y, 1.0f), XYZ )
			// world = S * Rz * T (row vectors). Stored here in column vector form for the shader.
			float s = 0.0f, c = 1.0f;

			if( angle != 0.0f )
			{
				s = MathF.Sin( angle );
				c = MathF.Cos( angle );
			}

			Matrix4x4 world = Matrix4x4.identity;

			world.m00 = size.x * c;     world.m01 = -size.y * s;    world.m02 = 0.0f;    world.m03 = pos.x;
			world.m10 = size.x * s;     world.m11 =  size.y * c;    world.m12 = 0.0f;    world.m13 = -pos.y;
			world.m20 = 0.0f;           world.m21 = 0.0f;           world.m22 = 1.0f;    world.m23 = depth;
			world.m30 = 0.0f;           world.m31 = 0.0f;           world.m32 = 0.0f;    world.m33 = 1.0f;

			return( world );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Record a Tilemap draw (world has no rotation: tile layers are never rotated)
		public static void Draw_Tilemap( TilemapRenderer r, Mesh glow_mesh, Vector4 tile_map, Matrix4x4 world, Texture texture, RGBA colour, int blend, int zmode, bool filter, int mode )
		{
			if( r == null )
				return;

			Command c = new Command();

			c.type      = Cmd_Type.Draw;
			c.tilemap   = r;
			c.tile_map  = tile_map;
			c.tile_mesh = glow_mesh;
			c.world     = world;
			c.texture   = (texture != null) ? texture.Get_Texture() : null;
			c.glow      = (texture != null) ? texture.Get_Glow_Buffer() : -1;
			c.colour    = colour;
			c.uv_offset = Vector2.zero;
			c.pass      = (blend * 3) + zmode;
			c.sampler   = (filter ? 3 : 0) + mode;

			Capture_Shader( ref c );

			s_commands.Add( c );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The section's world matrix times the Tilemap units to section vertex space mapping (no rotation)
		static Matrix4x4 Tilemap_Local( Command c )
		{
			return( Tilemap_Local( c.world, c.tile_map ) );
		}

		// The same from a draw's world matrix and Tilemap mapping (Game_World places a layer's world copy with it)
		public static Matrix4x4 Tilemap_Local( Matrix4x4 world, Vector4 tile_map )
		{
			return( Matrix4x4.TRS( new Vector3( world.m03 + (world.m00 * tile_map.z), world.m13 + (world.m11 * tile_map.w), world.m23 ), Quaternion.identity, new Vector3( world.m00 * tile_map.x, world.m11 * tile_map.y, 1.0f ) ) );
		}

		// The layer in the level's world copy (Level_Tile_Layer.Place_World puts it where the draw goes) gets the
		// draw's state in world mode and its place in the order
		static bool Draw_Tilemap_World( Command c, RenderTexture[] glow, int order )
		{
			TilemapRenderer r = c.tilemap;

			if( r == null )
				return( false );

			if( !s_tilemaps_drawn.Add( r ) )
				Warn( ref s_tilemap_warnings, "Tilemap " + r.name + " drawn twice in a frame" );

			r.sharedMaterial = s_materials[ c.pass ];
			r.sortingOrder   = Math.Min( order, short.MaxValue );

			MaterialPropertyBlock p = Tilemap_Props( r );

			Set_Props( p, c, glow );
			p.SetVector( ID_TileMap, c.tile_map );
			p.SetFloat( ID_World, 1.0f );
			r.SetPropertyBlock( p );

			if( !r.enabled )
				r.enabled = true;

			s_tilemap_draws++;

			return( true );
		}

		static void Draw_Tilemap_Glow( Command c, RenderTexture[] glow )
		{
			if( c.tile_mesh == null )
			{
				Warn( ref s_tilemap_warnings, "Tilemap " + ((c.tilemap != null) ? c.tilemap.name : "?") + " drawn into a glow buffer without a glow mesh" );
				return;
			}

			// Same view as the screen camera, over the whole glow buffer
			Matrix4x4 view = s_camera.worldToCameraMatrix;
			Matrix4x4 proj = Screen_Projection();

			s_cmd.SetViewProjectionMatrices( view, proj );
			s_cmd.SetGlobalMatrix( ID_MatrixVP, GL.GetGPUProjectionMatrix( proj, true ) * view );

			Set_Props( s_glow_props, c, glow );
			s_glow_props.SetVector( ID_TileMap, c.tile_map );

			int blend = c.pass / 3;

			s_cmd.DrawMesh( c.tile_mesh, s_root.localToWorldMatrix * Tilemap_Local( c ), s_materials[ (blend * 3) + Z_Off ], 0, 0, s_glow_props );

			s_tilemap_glow_draws++;
		}

		// ----------------------------------------------------------------------------------------------------------
		// A Tilemap's tiles as one mesh in its local units, as the TilemapRenderer draws them: the glow pass draws
		// this with its own matrix, as the renderer is drawn to the screen in the same frame
		public static Mesh Bake_Tilemap( Tilemap tm )
		{
			List<Vector3> pos = new List<Vector3>();
			List<Color>   col = new List<Color>();
			List<Vector2> uv  = new List<Vector2>();
			List<int>     idx = new List<int>();

			BoundsInt b = tm.cellBounds;

			foreach( Vector3Int p in b.allPositionsWithin )
			{
				UnityEngine.Sprite spr = tm.GetSprite( p );

				if( spr == null )
					continue;

				Matrix4x4 m      = tm.GetTransformMatrix( p );
				Vector3   centre = tm.CellToLocalInterpolated( p + tm.tileAnchor );
				Color     clr    = tm.color * tm.GetColor( p );
				int       first  = pos.Count;

				Vector2[] v = spr.vertices;
				Vector2[] t = spr.uv;
				ushort[]  i = spr.triangles;

				for( int j=0; j<v.Length; j++ )
				{
					pos.Add( centre + m.MultiplyPoint3x4( v[ j ] ) );
					col.Add( clr );
					uv.Add ( t[ j ] );
				}

				for( int j=0; j<i.Length; j++ )
					idx.Add( first + i[ j ] );
			}

			Mesh mesh = new Mesh();

			mesh.name        = "Iridium glow " + tm.name;
			mesh.hideFlags   = HideFlags.DontSave;
			mesh.indexFormat = (pos.Count > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16;

			mesh.SetVertices ( pos );
			mesh.SetColors   ( col );
			mesh.SetUVs      ( 0, uv );
			mesh.SetTriangles( idx, 0, false );
			mesh.bounds = s_bounds;

			return( mesh );
		}

		// ----------------------------------------------------------------------------------------------------------
		static Dictionary<TilemapRenderer, MaterialPropertyBlock> s_tilemap_props = new Dictionary<TilemapRenderer, MaterialPropertyBlock>();

		public static int s_tilemap_warnings;

		static MaterialPropertyBlock Tilemap_Props( TilemapRenderer r )
		{
			if( !s_tilemap_props.TryGetValue( r, out MaterialPropertyBlock p ) )
			{
				p = new MaterialPropertyBlock();
				s_tilemap_props.Add( r, p );
			}

			return( p );
		}

		static void Begin_Tilemaps()
		{
			s_tilemap_draws      = 0;
			s_tilemap_glow_draws = 0;

			s_tilemaps_drawn.Clear();
		}

		// Disable the TilemapRenderers shown last frame that were not drawn to the screen
		static void End_Tilemaps()
		{
			foreach( TilemapRenderer r in s_tilemaps_shown )
			{
				if( (r != null) && !s_tilemaps_drawn.Contains( r ) && r.enabled )
					r.enabled = false;
			}

			HashSet<TilemapRenderer> t = s_tilemaps_shown;

			s_tilemaps_shown = s_tilemaps_drawn;
			s_tilemaps_drawn = t;

			// Forget destroyed renderers (a level instance replaced)
			if( s_tilemap_props.Count > 0 )
			{
				List<TilemapRenderer> gone = null;

				foreach( TilemapRenderer r in s_tilemap_props.Keys )
				{
					if( r == null )
						(gone ??= new List<TilemapRenderer>()).Add( r );
				}

				if( gone != null )
				{
					foreach( TilemapRenderer r in gone )
						s_tilemap_props.Remove( r );
				}
			}
		}
	}
}
