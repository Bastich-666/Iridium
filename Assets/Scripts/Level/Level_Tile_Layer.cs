// --------------------------------------------------------------------------------------------------------------
// One tile layer of the current level during play (refactor Phase 3d): what TMX_TLayer_Ex was to the game once the
// map was loaded.
//
// The settings come from the prefab's Map_Tile_Layer (Iridium's layer property callback, applied at import). From
// the level's baked grids (Level_Grids, refactor Phase 3f): the columns that hold a value (for the section limits)
// and, for the two collision layers only, the TMX values (Check_Coll). The layer is drawn with its Tilemap in the
// current level's instance; the C++ section limits are kept (m_section_used, and tiles past the last section's
// margin are cleared from the instance).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.Tilemaps;
using static Iridium.SpriteDefs;
using static Iridium.Spr_PShaders;

namespace Iridium
{
	public class Level_Tile_Layer
	{
		// From the prefab
		public string  m_name;
		public bool    m_visible;
		public uint    m_width, m_height, m_sz;
		public uint[]  m_data;					// TMX values, collision layers only (Level_Grids), null for the others
		public bool[]  m_columns;				// per column: holds any value (Level_Grids.m_columns)
		public float   m_scale;
		public bool    m_add;
		public bool    m_glow;
		public v2d     m_freq1, m_freq2;
		public float   m_offset;
		public float   m_distort, m_amp1, m_amp2, m_speed1, m_speed2;

		// Drawing, set when the level's instance is made (Setup_Tilemap)
		public uint            m_num_h_sections;
		public bool[]          m_section_used;		// the sections the C++ would have built (any quads)
		public TilemapRenderer m_renderer;
		public Vector4         m_tile_map;			// Tilemap local units to the section vertex space (Render_Backend)
		public Texture         m_texture;
		public Mesh            m_glow_mesh;			// the tiles as one mesh for the glow pass (layers that glow)

		// Refactor Phase 5: the layer in the world copy of the level (Game_World), placed where the backend draws it
		public Transform       m_world;
		public Matrix4x4       m_world_local;		// the backend's Tilemap matrix at the last placement
		public float           m_world_scale;		// and the layer scale drawn with
		public int             m_world_frame = -1;	// Game_World.s_frame at the last placement
		public bool            m_world_placed;
		public Vector3         m_world_first_pos, m_world_first_scale;

		public Level_Tile_Layer()
		{
			m_name    = null;
			m_visible = true;
			m_width   =
			m_height  =
			m_sz      = 0;
			m_data    = null;
			m_columns = null;
			m_scale   = 1.0f;
			m_add     = false;
			m_glow    = false;
			m_distort = 0.0f;
			m_freq1   = new v2d(0.1f, 0.4f);
			m_freq2   = new v2d(0.0f, 0.0f);
			m_amp1    = 1.0f;
			m_amp2    = 1.0f;
			m_speed1  = 10.0f;
			m_speed2  = 10.0f;
			m_offset  = 0.0f;

			m_num_h_sections = 0;
			m_section_used   = null;
			m_renderer       = null;
			m_tile_map       = Vector4.zero;
			m_texture        = null;
			m_glow_mesh      = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Level_Tile_Layer( Map_Tile_Layer m, bool[] columns ) : this()
		{
			m_name    = Level_Map.N( m.m_name );
			m_visible = m.m_visible;
			m_width   = m.m_width;
			m_height  = m.m_height;
			m_sz      = m.m_sz;
			m_columns = columns;
			m_scale   = m.m_scale;
			m_add     = m.m_add;
			m_glow    = m.m_glow;
			m_freq1   = new v2d( m.m_freq1.x, m.m_freq1.y );
			m_freq2   = new v2d( m.m_freq2.x, m.m_freq2.y );
			m_offset  = m.m_offset_ex;
			m_distort = m.m_distort;
			m_amp1    = m.m_amp1;
			m_amp2    = m.m_amp2;
			m_speed1  = m.m_speed1;
			m_speed2  = m.m_speed2;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Whether TMX_TLayer::Count_Quads( x1, 0, x2, height ) is above 0: any cell with a value in the columns
		// x1 .. x2 - 1 (the same limits), from the baked column flags
		public bool Columns_Used( uint x1, uint x2 )
		{
			uint x;

			if( x2 >= m_width  ) x2 = m_width;

			if( x1 >= m_width  ) return( false );
			if( m_height == 0  ) return( false );

			if( x1 >= x2 ) return( false );

			for( x=x1; x<x2; x++ )
			{
				if( m_columns[ x ] )
					return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Draw with the layer's Tilemap in the level's instance. The C++ built a section sprite per screen width of
		// tiles (Generate_Buffers) and Render drew the section under the camera, so its limits are kept: a section
		// is drawn only if it has quads (with a margin of one section each side), and tiles past the last section's
		// margin are never drawn. The section vertex space (pixels of the swap chain when the level was set up)
		// gives the Tilemap's scale. One difference: the C++ drew 90 and 270 degree tiles square (tile width on
		// both sides); a Tilemap gives them the cell's size.
		public void Setup_Tilemap( Texture texture, Map_Tile_Layer layer, Map_Tile_Layer world )
		{
			App app = App.app;

			uint osw = app.m_level.m_tos_h;
			int  s;

			m_num_h_sections = m_width / osw;
			m_section_used   = new bool[ m_num_h_sections ];
			m_texture        = texture;

			for( s=0; s<(int)m_num_h_sections; s++ )
			{
				int x1 = (s * (int)osw) - (int)osw;
				int x2 = (s * (int)osw) + (2 * (int)osw);

				if( x1 < 0            )    x1 = 0;
				if( x2 > (int)m_width )    x2 = (int)m_width;

				m_section_used[ s ] = Columns_Used( (uint)x1, (uint)x2 );
			}

			Tilemap tm = layer.GetComponent<Tilemap>();

			// Tiles past the last section's margin
			int end = (int)((m_num_h_sections + 1) * osw);

			if( end < (int)m_width )
			{
				BoundsInt b = new BoundsInt( end, -(int)m_height, 0, (int)m_width - end, (int)m_height, 1 );

				tm.SetTilesBlock( b, new TileBase[ b.size.x * b.size.y ] );

				// The world copy shows what is drawn
				if( world != null )
					world.GetComponent<Tilemap>().SetTilesBlock( b, new TileBase[ b.size.x * b.size.y ] );
			}

			m_world        = (world != null) ? world.transform : null;

			// The world copy is drawn with the same state as this layer's screen draw (Phase 5)
			if( world != null )
				Render_Backend.Pair_World_Tilemap( layer.GetComponent<TilemapRenderer>(), world.GetComponent<TilemapRenderer>() );
			m_world_frame  = -1;
			m_world_placed = false;

			// Tilemap local units to the section vertex space: a tile centre (x, y) was at (x, -y) tiles there
			v2d   sz   = app.m_jwin.Get_Swap_Chain().Get_Size();
			float tw   = app.m_level.m_tile_width  * sz.x;
			float th   = app.m_level.m_tile_height * sz.y;
			float cell = tm.layoutGrid.cellSize.x;

			m_tile_map = new Vector4( tw / cell, th / cell, -0.5f * tw, 0.5f * th );

			m_renderer = layer.GetComponent<TilemapRenderer>();
			m_renderer.enabled = false;

			Free_Glow_Mesh();

			if( m_glow )
				m_glow_mesh = Render_Backend.Bake_Tilemap( tm );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The level's instance is going: forget its renderer and the glow mesh
		public void Release_Tilemap()
		{
			Free_Glow_Mesh();

			m_renderer = null;
			m_world    = null;
		}

		void Free_Glow_Mesh()
		{
			if( m_glow_mesh != null )
			{
				if( Application.isPlaying )
					UnityEngine.Object.Destroy( m_glow_mesh );
				else
					UnityEngine.Object.DestroyImmediate( m_glow_mesh );

				m_glow_mesh = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A section draw (what Sprite.Render did with the same arguments)
		void Render_Section( v2d pos, v2d size, uint flags )
		{
			Render_Backend.Draw_State( flags, out int blend, out int zmode, out bool filter, out int mode );

			Matrix4x4 world = Render_Backend.World_Matrix( App.app.m_jwin, pos, size, 0.0f, flags, 1.0f );

			Render_Backend.Draw_Tilemap( m_renderer, m_glow_mesh, m_tile_map, world, m_texture, RGBA.WHITE, blend, zmode, filter, mode );

			Place_World( world, size.x );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5: the world copy of this layer goes where this draw puts the layer (Game_World). It is still
		// in the world: the placement only depends on the layer's scale, which the play check confirms (s_layer_drift).
		void Place_World( Matrix4x4 world, float scale )
		{
			if( (m_world == null) || !Game_World.Active() )
				return;

			m_world_local = Render_Backend.Tilemap_Local( world, m_tile_map );
			m_world_scale = scale;
			m_world_frame = Game_World.s_frame;

			Game_World.Place_Layer( m_world, m_world_local, scale, App.app.m_jwin.Get_Swap_Chain().Get_Size() );

			if( !m_world_placed )
			{
				m_world_placed      = true;
				m_world_first_pos   = m_world.localPosition;
				m_world_first_scale = m_world.localScale;
			}
			else
			{
				float d = Mathf.Max( (m_world.localPosition - m_world_first_pos).magnitude, (m_world.localScale - m_world_first_scale).magnitude );

				if( d > Game_World.s_layer_drift )
					Game_World.s_layer_drift = d;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render( float scale, bool add, bool glow )
		{
			App app = App.app;

			if( !m_visible || (m_renderer == null) )
				return;

			uint   idx;
			float  t;
			v2d    sp, v1, v2, v3, v4, sz;
			RGBA   clr;

			// 1.0 boundies are also screen boundries
			idx = (uint)app.m_pos.x;

			if( idx == m_num_h_sections )
				idx = m_num_h_sections - 1;

			if( idx < m_num_h_sections )
			{
				if( m_section_used[ idx ] )
				{
					// Distort
					if( m_distort > 0.0f )
					{
						t  = app.m_stimer.Elapsed_Seconds() + m_offset;
						v1 = m_freq1;
						v2 = m_freq2;
						v3 = new v2d(m_speed1,m_speed2);
						v4 = new v2d(m_amp1, m_amp2);
						sz = new v2d(0.005f, 0.005f) * m_distort;

						Sprite_Shader.Set_Time( t );
						Sprite_Shader.Set_Pixel_Parameters();
						Sprite_Shader.Set_Pixel_Shader( SPS_Heat );
						Sprite_Shader.Set_Size( sz.x, sz.y );
						Sprite_Shader.Set_Values( v1, v2, v3, v4 );
					}

					sp    = app.m_pos;
					sp   *= scale;
					sp.y /= app.m_jwin.Get_Swap_Chain().Get_Aspect();
					sp   -= new v2d(0.5f,0.5f);

					// JSR - DEBUG - GLITCH - gap along the bottom and right edges
					sp -= (new v2d(app.m_level.m_tile_width, app.m_level.m_tile_height) * 0.5f);

					// Outer glow ???
					if( glow && m_glow )
					{
						clr = RGBA.RED;

						// Refactor (James): the Thrusters 2 style outline instead of the blurred glow. The layer goes into the
						// glow buffer at its screen size (the buffer covers the whole screen), not the C++ eighth.
						app.m_jwin.Glow_Setup();
						Render_Section( -sp, new v2d(scale, scale), S_Alpha|S_Filter|S_Reverse_Z|S_Clamp );

						v2d pos = app.m_player.m_osp;
						app.m_jwin.Glow_Outline( clr, pos );
					}

					// Addition
					if( add )
						Render_Section( -sp, new v2d(scale, scale), S_Addition|S_Filter|S_Clamp );

					// Normal
					else
						Render_Section( -sp, new v2d(scale, scale), S_Alpha|S_Filter|S_Reverse_Z|S_Clamp );

					// Distorted
					if( m_distort > 0.0f )
						Sprite_Shader.Set_Pixel_Shader( SPS_Normal );
				}
			}
		}
	}
}
