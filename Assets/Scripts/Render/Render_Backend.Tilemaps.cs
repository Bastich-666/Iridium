// --------------------------------------------------------------------------------------------------------------
// Render backend, Tilemap draws (refactor Phase 3).
//
// A level's tile layers are the Tilemaps of its prefab (Assets/Levels). The game instantiates the current level
// (TMX_Map.Generate_Buffers) and puts it under the backend's root here. Where the C++ drew a tile layer section
// (TMX_TLayer_Ex.Render) the game records a Tilemap draw instead, with the world matrix and render state the
// section's Sprite.Render would have had. The backend then drives that layer's TilemapRenderer the way it drives
// its own MeshRenderer slots:
//   sortingOrder  - the draw's position in the frame
//   transform     - the section's world matrix, times the mapping from Tilemap local units to the section's
//                   vertex space (pixels at the time the level was set up, as the C++ baked its sections)
//   material      - the blend and Z mode's material (Iridium/Sprite), with the shader state in a property block
//                   (_TileMap gives the shader that mapping, for the heat shader and the v up sprite UVs)
// A glow draw (into the glow buffers) is drawn through the CommandBuffer with DrawRenderer. That uses the
// renderer's transform and property block when it runs, and the same layer is then drawn to the screen with
// others, so the buffer is run straight away at that point.
// TilemapRenderers that were not drawn in a frame are disabled.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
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
		static RenderTexture            s_current_rt;
		static List<TilemapRenderer>    s_tilemaps_glow  = new List<TilemapRenderer>();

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
		// The current level's instance goes under the root (JEng space)
		public static void Adopt( Transform t )
		{
			if( !Setup() )
				return;

			t.SetParent( s_root, false );
			t.localPosition = Vector3.zero;
			t.localRotation = Quaternion.identity;
			t.localScale    = Vector3.one;
		}

		// ----------------------------------------------------------------------------------------------------------
		// Record a Tilemap draw (world has no rotation: tile layers are never rotated)
		public static void Draw_Tilemap( TilemapRenderer r, Vector4 tile_map, Matrix4x4 world, Texture texture, RGBA colour, int blend, int zmode, bool filter, int mode )
		{
			if( r == null )
				return;

			Command c = new Command();

			c.type      = Cmd_Type.Draw;
			c.tilemap   = r;
			c.tile_map  = tile_map;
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
		static void Place_Tilemap( Command c )
		{
			Transform t = c.tilemap.transform;

			t.localPosition = new Vector3( c.world.m03 + (c.world.m00 * c.tile_map.z), c.world.m13 + (c.world.m11 * c.tile_map.w), c.world.m23 );
			t.localRotation = Quaternion.identity;
			t.localScale    = new Vector3( c.world.m00 * c.tile_map.x, c.world.m11 * c.tile_map.y, 1.0f );
		}

		static bool Draw_Tilemap_Screen( Command c, RenderTexture[] glow, int order )
		{
			TilemapRenderer r = c.tilemap;

			if( r == null )
				return( false );

			if( !s_tilemaps_drawn.Add( r ) )
				Warn( ref s_tilemap_warnings, "Tilemap " + r.name + " drawn to the screen twice in a frame" );

			Place_Tilemap( c );

			r.sharedMaterial = s_materials[ c.pass ];
			r.sortingOrder   = Math.Min( order, short.MaxValue );

			MaterialPropertyBlock p = Tilemap_Props( r );

			Set_Props( p, c, glow );
			p.SetVector( ID_TileMap, c.tile_map );
			r.SetPropertyBlock( p );

			if( !r.enabled )
				r.enabled = true;

			s_tilemap_draws++;

			return( true );
		}

		static void Draw_Tilemap_Glow( Command c, RenderTexture[] glow )
		{
			TilemapRenderer r = c.tilemap;

			if( r == null )
				return;

			// Same view as the screen camera, over the whole glow buffer
			Matrix4x4 view = s_camera.worldToCameraMatrix;
			Matrix4x4 proj = Matrix4x4.Ortho( -SCREEN_W * 0.5f, SCREEN_W * 0.5f, -SCREEN_H * 0.5f, SCREEN_H * 0.5f, s_camera.nearClipPlane, s_camera.farClipPlane );

			s_cmd.SetViewProjectionMatrices( view, proj );
			s_cmd.SetGlobalMatrix( ID_MatrixVP, GL.GetGPUProjectionMatrix( proj, true ) * view );

			Place_Tilemap( c );

			MaterialPropertyBlock p = Tilemap_Props( r );

			Set_Props( p, c, glow );
			p.SetVector( ID_TileMap, c.tile_map );
			r.SetPropertyBlock( p );

			if( !r.enabled )
				r.enabled = true;

			int blend = c.pass / 3;

			s_cmd.DrawRenderer( r, s_materials[ (blend * 3) + Z_Off ], 0, 0 );

			// Run it now, while the renderer holds this draw's transform and properties
			Graphics.ExecuteCommandBuffer( s_cmd );
			s_cmd.Clear();

			if( s_current_rt != null )
				s_cmd.SetRenderTarget( s_current_rt );

			s_tilemaps_glow.Add( r );
			s_tilemap_glow_draws++;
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
			s_current_rt         = null;

			s_tilemaps_drawn.Clear();
			s_tilemaps_glow.Clear();
		}

		// Disable the TilemapRenderers shown last frame, or only glowed in this one, that were not drawn to the screen
		static void End_Tilemaps()
		{
			foreach( TilemapRenderer r in s_tilemaps_glow )
			{
				if( (r != null) && !s_tilemaps_drawn.Contains( r ) && r.enabled )
					r.enabled = false;
			}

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
