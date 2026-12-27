// --------------------------------------------------------------------------------------------------------------
// Render backend, the draw order: the frame's list of places (refactor Phase 2).
//
// The sheet marks and the tile layers are added here during App.Update, in the order the C++ drew them.
// Render_Frame (Render_Backend.cs) turns them into sorting orders at the end of the update.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static partial class Render_Backend
	{
		public enum Cmd_Type
		{
			Mark,		// a place in the draw order kept for the renderers of a sheet (Object_Picture)
			Tiles,		// a tile layer's place in the draw order (Level_Tile_Layer)
		}

		public struct Command
		{
			public Cmd_Type         type;

			// Mark
			public Sprite           sprite;
			public bool             shadow;
			public int              span;		// sorting orders kept

			// Tiles
			public Level_Tile_Layer layer;
			public bool             halo;		// with its warning glow
		}

		static List<Command>  s_commands = new List<Command>( 1024 );

		// Viewport (the letterbox, 0-1 of the output with a top left origin)
		static Vector2        s_viewport_pos  = new Vector2( 0, 0 );
		static Vector2        s_viewport_size = new Vector2( 1, 1 );

		// ----------------------------------------------------------------------------------------------------------
		public static void Set_Viewport( v2d pos, v2d size )
		{
			s_viewport_pos  = new Vector2( pos.x,  pos.y );
			s_viewport_size = new Vector2( size.x, size.y );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A sheet's marks: the places in the frame's draw order where its pictures are drawn, and where its shadows
		// are. An object's renderers (Object_Picture) sort at the sheet's next mark after the object showed them
		struct Sheet_Mark
		{
			public int  order;
			public bool shadow;
		}

		class Sheet_Marks
		{
			public int              flush;		// the last Flush that refilled it
			public List<Sheet_Mark> marks = new List<Sheet_Mark>( 2 );
		}

		static readonly Dictionary<Sprite, Sheet_Marks> s_marks       = new Dictionary<Sprite, Sheet_Marks>();
		static readonly Dictionary<Sprite, int>         s_mark_counts = new Dictionary<Sprite, int>();

		static int s_flush;

		// The sorting orders a sheet's mark keeps for what one object shows of that sheet, later ones over earlier
		public const int SHEET_SPAN = 16;

		// span: the sorting orders kept from here for one object's pictures of this draw
		public static void Mark( Sprite gfx, bool shadow, int span = SHEET_SPAN )
		{
			Command c = new Command();

			c.type   = Cmd_Type.Mark;
			c.sprite = gfx;
			c.shadow = shadow;
			c.span   = shadow ? 1 : Math.Max( span, 1 );

			s_commands.Add( c );

			s_mark_counts[ gfx ] = Mark_Count( gfx ) + 1;
		}

		// The marks gfx has had so far this frame
		public static int Mark_Count( Sprite gfx )
		{
			return( s_mark_counts.TryGetValue( gfx, out int n ) ? n : 0 );
		}

		// Flush: the mark's place in this frame's order. A sheet not marked this frame keeps its last places
		static void Place_Mark( Sprite gfx, bool shadow, int order )
		{
			if( !s_marks.TryGetValue( gfx, out Sheet_Marks m ) )
				s_marks.Add( gfx, m = new Sheet_Marks() );

			if( m.flush != s_flush )
			{
				m.marks.Clear();
				m.flush = s_flush;
			}

			m.marks.Add( new Sheet_Mark { order = Math.Min( order, short.MaxValue ), shadow = shadow } );
		}

		// Where a frame of gfx shown when the sheet had had 'count' marks would be drawn (body), and its shadow
		// (-1: none). A frame shown before a mark goes by the next one: it has a shadow only if the shadow pass is
		// what comes next, before the sheet's own place. One shown after them all (a picture that does not come from
		// the draw passes) goes by the sheet's last places.
		// False: the sheet has no place this frame, so the frame is not drawn
		public static bool Marked_Order( Sprite gfx, int count, out int body, out int shadow )
		{
			body   = 0;
			shadow = -1;

			if( !s_marks.TryGetValue( gfx, out Sheet_Marks m ) || (m.flush != s_flush) )
				return( false );

			int n = m.marks.Count;

			if( count < n )
			{
				if( m.marks[ count ].shadow )
					shadow = m.marks[ count ].order;

				for( int i=count; i<n; i++ )
				{
					if( !m.marks[ i ].shadow )
					{
						body = m.marks[ i ].order;
						return( true );
					}
				}
			}

			foreach( Sheet_Mark mark in m.marks )
			{
				if( !mark.shadow )
					body = mark.order;
				else if( count >= n )
					shadow = mark.order;
			}

			return( true );
		}

		// The place gfx's pictures are drawn at (the last, if more than once), for what stands in for the sheet as a
		// whole; 0 for a sheet with no place
		public static int Sheet_Order( Sprite gfx )
		{
			if( (gfx == null) || !s_marks.TryGetValue( gfx, out Sheet_Marks m ) )
				return( 0 );

			for( int i=m.marks.Count-1; i>=0; i-- )
			{
				if( !m.marks[ i ].shadow )
					return( m.marks[ i ].order );
			}

			return( 0 );
		}

		public static void Begin_Frame()
		{
			s_commands.Clear();
			s_mark_counts.Clear();

			s_game_picture = false;
		}

		// Refactor Phase 5 step 2: App.Render_Game ran this frame (the game's picture, which in a level the world camera
		// shows)
		static bool s_game_picture;

		public static void Game_Picture()
		{
			s_game_picture = true;
		}

		// ----------------------------------------------------------------------------------------------------------
		// A tile layer shows this frame, here in the draw order (halo: with its warning glow, just under it)
		public static void Draw_Tiles( Level_Tile_Layer layer, bool halo )
		{
			Command c = new Command();

			c.type  = Cmd_Type.Tiles;
			c.layer = layer;
			c.halo  = halo;

			s_commands.Add( c );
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
