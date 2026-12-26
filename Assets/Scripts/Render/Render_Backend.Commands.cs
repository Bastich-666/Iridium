// --------------------------------------------------------------------------------------------------------------
// Render backend, the recording half: the frame's draw list (refactor Phase 2).
//
// Sprite.Render, Clear_Depth / Clear_Colour / Set_Target append commands
// here during App.Update, in the order the C++ drew them. Render_Frame (Render_Backend.cs) turns them into Unity
// renderers at the end of the update.
//
// Each draw copies its sprite's vertices into this frame's snapshot array, so later edits to the sprite in the
// same frame cannot change draws already recorded. Sprite_Shader's state is captured with each draw, which is
// when the C++ uploads it.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Iridium
{
	public static partial class Render_Backend
	{
		// Z modes
		public const int Z_Off     = 0;
		public const int Z_On      = 1;
		public const int Z_Reverse = 2;

		// Render targets (the screen and Game_Window's two glow buffers)
		public const int T_Buffer  = 0;
		public const int T_Glow_0  = 1;
		public const int T_Glow_1  = 2;

		// Blend modes
		public const int B_Opaque  = 0;
		public const int B_Alpha   = 1;
		public const int B_Add     = 2;
		public const int B_Sub     = 3;

		// Sampler address modes (Spr_Mode)
		public const int SPR_Wrap  = 0;
		public const int SPR_Clamp = 1;
		public const int SPR_Miror = 2;

		public enum Cmd_Type
		{
			Draw,
			Clear_Depth,
			Clear_Colour,
			Set_Target,
			Mark,		// a place in the draw order kept for the renderers of a sheet (Object_Picture)
		}

		public struct Command
		{
			public Cmd_Type       type;

			// Draw
			public Sprite         sprite;
			public int            base_vertex;  // into Vertices
			public int            quads;
			public Matrix4x4      world;
			public UnityEngine.Texture texture;
			public int            glow;         // texture is glow buffer 0 / 1 (-1 = a real texture)
			public Color          colour;
			public Vector2        uv_offset;
			public int            pass;         // blend * 3 + zmode
			public int            sampler;      // (filter ? 3 : 0) + mode
			public float          min_alpha;

			// Sprite_Shader state at the time of the draw
			public int            vshader;
			public int            pshader;
			public Vector4        clip;         // x1, y1, x2, y2 (pixels, x1 < 0 = off)
			public float          time;
			public Vector4        pos_size;     // pos.xy, size.xy
			public Vector4        v12;          // v1.xy, v2.xy
			public Vector4        v34;          // v3.xy, v4.xy
			public int            flags;
			public int            data;
			public UnityEngine.Texture lightmap;

			// Tilemap draw (refactor Phase 3): drawn with this renderer instead of a sprite's vertices
			public TilemapRenderer tilemap;
			public Vector4        tile_map;     // Tilemap local units to the C++ section's vertex space (scale.xy, offset.zw)
			public Mesh           tile_mesh;    // its tiles as one mesh, for glow passes

			// Refactor Phase 5: some of its quads were added by objects (their owners, from base_vertex / 4)
			public bool           owned;

			// Set_Target
			public int            target;       // T_Buffer, T_Glow_0, T_Glow_1

			// Clears
			public float          depth;
			public Color          clear_colour;
		}

		static List<Command>  s_commands = new List<Command>( 4096 );
		static Sprite_VType[] s_vertices = new Sprite_VType[ 65536 ];
		static int            s_vertex_count;

		// Viewport (the letterbox, 0-1 of the output with a top left origin) and glow buffer size (Game_Window)
		static Vector2        s_viewport_pos  = new Vector2( 0, 0 );
		static Vector2        s_viewport_size = new Vector2( 1, 1 );
		static int            s_glow_w = 1, s_glow_h = 1;

		public static List<Command>  Commands => s_commands;
		public static Sprite_VType[] Vertices => s_vertices;

		// ----------------------------------------------------------------------------------------------------------
		public static void Set_Viewport( v2d pos, v2d size )
		{
			s_viewport_pos  = new Vector2( pos.x,  pos.y );
			s_viewport_size = new Vector2( size.x, size.y );
		}

		public static void Set_Glow_Size( int w, int h )
		{
			s_glow_w = w;
			s_glow_h = h;
		}

		// ----------------------------------------------------------------------------------------------------------
		// A sheet's marks: the places in the frame's draw order where its batch draws it, and where it draws its
		// shadows. An object's renderers (Object_Picture) stand in for the frames it used to add to the batch, so they
		// sort where those frames would have been drawn: at the sheet's next mark after the object showed them
		struct Sheet_Mark
		{
			public int  order;
			public bool shadow;
		}

		class Sheet_Marks
		{
			public int                                      flush;		// the last Flush that refilled it
			public System.Collections.Generic.List<Sheet_Mark> marks = new System.Collections.Generic.List<Sheet_Mark>( 2 );
		}

		static readonly System.Collections.Generic.Dictionary<Sprite, Sheet_Marks> s_marks       = new System.Collections.Generic.Dictionary<Sprite, Sheet_Marks>();
		static readonly System.Collections.Generic.Dictionary<Sprite, int>         s_mark_counts = new System.Collections.Generic.Dictionary<Sprite, int>();

		static int s_flush;

		// The sorting orders a sheet's mark keeps for what one object shows of that sheet, later ones over earlier
		public const int SHEET_SPAN = 16;

		// span: the sorting orders kept from here for one object's pictures of this draw
		public static void Mark( Sprite gfx, bool shadow, int span = SHEET_SPAN )
		{
			Command c = new Command();

			c.type   = Cmd_Type.Mark;
			c.sprite = gfx;
			c.flags  = shadow ? 1 : 0;
			c.quads  = shadow ? 1 : Math.Max( span, 1 );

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

			m.marks.Add( new Sheet_Mark { order = System.Math.Min( order, short.MaxValue ), shadow = shadow } );
		}

		// Where a frame of gfx shown when the sheet had had 'count' marks would be drawn (body), and its shadow
		// (-1: none). A frame shown before a mark goes by the next one: it has a shadow only if the shadow pass is
		// what comes next, before the batch is drawn and cleared. One shown after them all (a picture that does not
		// come from the draw passes) goes by the sheet's last places.
		// False: the sheet's batch is not drawn this frame, so neither is the frame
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

		// The place gfx's batch is drawn at (the last, if more than once), for what stands in for it as a whole
		static int Sheet_Order( Sprite gfx, int fallback )
		{
			if( (gfx == null) || !s_marks.TryGetValue( gfx, out Sheet_Marks m ) )
				return( fallback );

			for( int i=m.marks.Count-1; i>=0; i-- )
			{
				if( !m.marks[ i ].shadow )
					return( m.marks[ i ].order );
			}

			return( fallback );
		}

		public static void Begin_Frame()
		{
			s_commands.Clear();
			s_mark_counts.Clear();
			s_vertex_count = 0;

			s_game_first = -1;
			s_game_end   = -1;
		}

		// Refactor Phase 5 step 2: the commands App.Render_Game records (the game's picture). In a level the world
		// camera shows them (their copies in the game world), and the screen keeps only what comes after (the HUD,
		// game over, the quit menu)
		static int s_game_first = -1, s_game_end = -1;

		public static void Begin_Game_Picture()
		{
			s_game_first = s_commands.Count;
			s_game_end   = -1;
		}

		public static void End_Game_Picture()
		{
			if( s_game_first >= 0 )
				s_game_end = s_commands.Count;
		}

		public static void Clear_Depth( float depth )
		{
			Command c = new Command();

			c.type  = Cmd_Type.Clear_Depth;
			c.depth = depth;

			s_commands.Add( c );
		}

		public static void Set_Target( int target )
		{
			Command c = new Command();

			c.type   = Cmd_Type.Set_Target;
			c.target = target;

			s_commands.Add( c );
		}

		public static void Clear_Colour( RGBA colour )
		{
			Command c = new Command();

			c.type         = Cmd_Type.Clear_Colour;
			c.clear_colour = colour;

			s_commands.Add( c );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Sprite_Shader's state, which the C++ uploads with each draw
		static void Capture_Shader( ref Command c )
		{
			c.min_alpha = Sprite_Shader.m_min_alpha;
			c.vshader   = (int)Sprite_Shader.m_vshader;
			c.pshader   = (int)Sprite_Shader.m_pshader;
			c.clip      = new Vector4( Sprite_Shader.m_x1, Sprite_Shader.m_y1, Sprite_Shader.m_x2, Sprite_Shader.m_y2 );
			c.time      = Sprite_Shader.m_time;
			c.pos_size  = new Vector4( Sprite_Shader.m_pos.x, Sprite_Shader.m_pos.y, Sprite_Shader.m_size.x, Sprite_Shader.m_size.y );
			c.v12       = new Vector4( Sprite_Shader.m_value1.x, Sprite_Shader.m_value1.y, Sprite_Shader.m_value2.x, Sprite_Shader.m_value2.y );
			c.v34       = new Vector4( Sprite_Shader.m_value3.x, Sprite_Shader.m_value3.y, Sprite_Shader.m_value4.x, Sprite_Shader.m_value4.y );
			c.flags     = (int)Sprite_Shader.m_flags;
			c.data      = Sprite_Shader.m_data;
			c.lightmap  = (Sprite_Shader.m_lightmap != null) ? Sprite_Shader.m_lightmap.Get_Texture() : null;
		}

		// ----------------------------------------------------------------------------------------------------------
		public static void Draw( Sprite spr, int quads, Matrix4x4 world, Texture texture, RGBA colour, v2d uv_offset, int blend, int zmode, bool filter, int mode )
		{
			if( quads <= 0 )
				return;

			Command c = new Command();

			c.type      = Cmd_Type.Draw;
			c.quads     = quads;
			c.world     = world;
			c.texture   = (texture != null) ? texture.Get_Texture() : null;
			c.glow      = (texture != null) ? texture.Get_Glow_Buffer() : -1;
			c.colour    = colour;
			c.uv_offset = uv_offset;
			c.pass      = (blend * 3) + zmode;
			c.sampler   = (filter ? 3 : 0) + mode;
			Capture_Shader( ref c );

			// Snapshot the vertices
			int verts = quads * 4;

			if( s_vertex_count + verts > s_vertices.Length )
			{
				int sz = s_vertices.Length;

				while( sz < s_vertex_count + verts )
					sz *= 2;

				Array.Resize( ref s_vertices, sz );
			}

			Array.Copy( spr.m_vbuffer, 0, s_vertices, s_vertex_count, verts );

			c.owned         = Snapshot_Owners( spr, quads, s_vertex_count / 4 );

			c.sprite        = spr;
			c.base_vertex   = s_vertex_count;
			s_vertex_count += verts;

			s_commands.Add( c );
		}
	}
}
