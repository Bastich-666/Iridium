// --------------------------------------------------------------------------------------------------------------
// Render backend, the frame's tile layers (refactor Phase 2) and the letterbox viewport.
//
// The tile layers drawn are added here during App.Update; Render_Frame (Render_Backend.cs) shows them at the end of
// the update. Where each draws is Draw_Order's (rendering stage 7b).
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static partial class Render_Backend
	{
		struct Tile_Draw
		{
			public Level_Tile_Layer layer;
			public bool             halo;		// with its warning glow
		}

		static List<Tile_Draw> s_commands = new List<Tile_Draw>( 64 );

		// Viewport (the letterbox, 0-1 of the output with a top left origin)
		static Vector2        s_viewport_pos  = new Vector2( 0, 0 );
		static Vector2        s_viewport_size = new Vector2( 1, 1 );

		// ----------------------------------------------------------------------------------------------------------
		public static void Set_Viewport( v2d pos, v2d size )
		{
			s_viewport_pos  = new Vector2( pos.x,  pos.y );
			s_viewport_size = new Vector2( size.x, size.y );
		}

		public static void Begin_Frame()
		{
			s_commands.Clear();
			Draw_Order.Begin_Frame();
		}

		// ----------------------------------------------------------------------------------------------------------
		// A tile layer shows this frame (halo: with its warning glow, just under it)
		public static void Draw_Tiles( Level_Tile_Layer layer, bool halo )
		{
			s_commands.Add( new Tile_Draw { layer = layer, halo = halo } );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A tile layer's draw matrix from its place and scale
		public static Matrix4x4 World_Matrix( Game_Window window, v2d pos, v2d size, float angle, uint flags, float depth )
		{
			v2d sz = window.Get_Size();

			// Convert % to pixels unless already in pixels
			if( (flags & SpriteDefs.S_Pixels) == 0 )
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

		// A tile layer's draw matrix (no rotation) times the mapping from Tilemap units to the C++ section's vertex
		// space: where Game_World places the layer
		public static Matrix4x4 Tilemap_Local( Matrix4x4 world, Vector4 tile_map )
		{
			return( Matrix4x4.TRS( new Vector3( world.m03 + (world.m00 * tile_map.z), world.m13 + (world.m11 * tile_map.w), world.m23 ), Quaternion.identity, new Vector3( world.m00 * tile_map.x, world.m11 * tile_map.y, 1.0f ) ) );
		}
	}
}
