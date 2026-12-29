// --------------------------------------------------------------------------------------------------------------
// One tile layer of the current level during play (refactor Phase 3d): what TMX_TLayer_Ex was to the game once the
// map was loaded.
//
// The settings come from the prefab's Map_Tile_Layer (Iridium's layer property callback, applied at import). From
// the level's baked grids (Level_Grids, refactor Phase 3f): the columns that hold a value (for the section limits)
// and, for the two collision layers only, the TMX values (Check_Coll).
//
// The layer is drawn by its own TilemapRenderer in the level's instance, with an Iridium/Tile material (alpha or
// additive; heat distortion set on the renderer). Each frame the game says whether it shows (Show), which places
// it in the world; the frame's flush gives it its place in the draw order (Show), and hides the layers not drawn.
// A glowing layer has its halo as well (Tile_Glow). The C++ section limits are kept (m_section_used, and tiles
// past the last section's margin are cleared from the instance).
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;
using UnityEngine.Tilemaps;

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
		public Tilemap         m_map;				// its tiles (Level_Tiles.Rock_Under)
		public Vector4         m_tile_map;			// Tilemap local units to the section vertex space (xy scale, zw offset)
		public Tile_Glow       m_halo;				// the glow halo (layers that glow)

		MaterialPropertyBlock  m_props;				// layers that distort

		// Refactor Phase 5: the layer in the world copy of the level (Game_World), placed where it is drawn
		public Transform       m_world;
		public Matrix4x4       m_world_local;		// the Tilemap matrix at the last placement
		public float           m_world_scale;		// and the layer scale drawn with
		public int             m_world_frame = -1;	// Game_World.s_frame at the last placement
		public bool            m_world_placed;
		public Vector3         m_world_first_pos, m_world_first_scale;

		static readonly int ID_Heat         = Shader.PropertyToID( "_Heat" );
		static readonly int ID_HeatMap      = Shader.PropertyToID( "_HeatMap" );
		static readonly int ID_HeatFreq     = Shader.PropertyToID( "_HeatFreq" );
		static readonly int ID_HeatSpeedAmp = Shader.PropertyToID( "_HeatSpeedAmp" );
		static readonly int ID_HeatSize     = Shader.PropertyToID( "_HeatSize" );
		static readonly int ID_HeatTime     = Shader.PropertyToID( "_HeatTime" );
		static readonly int ID_GlowPlayer   = Shader.PropertyToID( "_GlowPlayer" );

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
			m_halo           = null;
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
		// draw_scale: the scale it is drawn with (the layer's and the level's bottom offset).
		public void Setup_Tilemap( Map_Tile_Layer world, float draw_scale )
		{
			App app = App.app;

			uint osw = app.m_level.m_tos_h;
			int  s;

			m_num_h_sections = m_width / osw;
			m_section_used   = new bool[ m_num_h_sections ];

			for( s=0; s<(int)m_num_h_sections; s++ )
			{
				int x1 = (s * (int)osw) - (int)osw;
				int x2 = (s * (int)osw) + (2 * (int)osw);

				if( x1 < 0            )    x1 = 0;
				if( x2 > (int)m_width )    x2 = (int)m_width;

				m_section_used[ s ] = Columns_Used( (uint)x1, (uint)x2 );
			}

			Tilemap tm = world.GetComponent<Tilemap>();

			// Tiles past the last section's margin
			int end = (int)((m_num_h_sections + 1) * osw);

			if( end < (int)m_width )
			{
				BoundsInt b = new BoundsInt( end, -(int)m_height, 0, (int)m_width - end, (int)m_height, 1 );

				tm.SetTilesBlock( b, new TileBase[ b.size.x * b.size.y ] );
			}

			m_map          = tm;
			m_world        = world.transform;
			m_world_frame  = -1;
			m_world_placed = false;

			// Tilemap local units to the section vertex space: a tile centre (x, y) was at (x, -y) tiles there
			v2d   sz   = app.m_window.Get_Size();
			float tw   = app.m_level.m_tile_width  * sz.x;
			float th   = app.m_level.m_tile_height * sz.y;
			float cell = tm.layoutGrid.cellSize.x;

			m_tile_map = new Vector4( tw / cell, th / cell, -0.5f * tw, 0.5f * th );

			Free_Halo();

			GameData data = GameData.Get();

			// Shown when drawn (the layers not drawn in a frame are turned off)
			m_renderer = world.GetComponent<TilemapRenderer>();
			m_renderer.sharedMaterial = m_add ? data.m_tile_add : data.m_tile;
			m_renderer.enabled        = false;

			m_props = null;

			if( m_distort > 0.0f )
			{
				m_props = new MaterialPropertyBlock();

				m_props.SetFloat ( ID_Heat,         1.0f );
				m_props.SetVector( ID_HeatMap,      m_tile_map );
				m_props.SetVector( ID_HeatFreq,     new Vector4( m_freq1.x, m_freq1.y, m_freq2.x, m_freq2.y ) );
				m_props.SetVector( ID_HeatSpeedAmp, new Vector4( m_speed1, m_speed2, m_amp1, m_amp2 ) );
				m_props.SetFloat ( ID_HeatSize,     0.005f * m_distort );
			}

			m_renderer.SetPropertyBlock( m_props );

			if( m_glow )
			{
				// The halo's width of the screen height, in the layer's tiles on screen
				float width = Tile_Glow.OUTLINE_WIDTH * sz.y;

				m_halo = new Tile_Glow( tm, new Vector2( width / (tw * draw_scale), width / (th * draw_scale) ), data.m_tile_glow, data.m_tile_glow_bake );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The level's instance is going: forget its renderer and the halo
		public void Release_Tilemap()
		{
			Free_Halo();

			m_renderer = null;
			m_world    = null;
		}

		void Free_Halo()
		{
			m_halo?.Release();
			m_halo = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5: the world copy of this layer goes where the game draws the layer (Game_World). It is still
		// in the world: the placement only depends on the layer's scale, which the play check confirms (s_layer_drift).
		void Place_World( v2d pos, float scale )
		{
			if( (m_world == null) || !Game_World.Active() )
				return;

			// The Tilemap's matrix in the C++ section's vertex space: output pixels about the screen's middle, y up.
			// pos: where the map's origin is drawn, in screens from the top left
			v2d screen = App.app.m_window.Get_Size();

			pos *= screen;
			pos -= (screen * 0.5f);

			m_world_local = Matrix4x4.TRS( new Vector3( pos.x + (scale * m_tile_map.z), -pos.y + (scale * m_tile_map.w), 1.0f ),
			                               Quaternion.identity, new Vector3( scale * m_tile_map.x, scale * m_tile_map.y, 1.0f ) );
			m_world_scale = scale;
			m_world_frame = Game_World.s_frame;

			Game_World.Place_Layer( m_world, m_world_local, scale, App.app.m_window.Get_Size() );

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
		// pass, index: which of the level's tile passes this is, and the layer's number, for its place in the draw order
		public void Show( float scale, bool glow, Draw_Order.Tile_Pass pass, int index )
		{
			App app = App.app;

			if( !m_visible || (m_renderer == null) )
				return;

			uint idx;
			v2d  sp;

			// 1.0 boundies are also screen boundries
			idx = (uint)app.m_pos.x;

			if( idx == m_num_h_sections )
				idx = m_num_h_sections - 1;

			if( (idx >= m_num_h_sections) || !m_section_used[ idx ] )
				return;

			sp    = app.m_pos;
			sp   *= scale;
			sp.y /= app.m_window.Get_Aspect();
			sp   -= new v2d(0.5f,0.5f);

			// JSR - DEBUG - GLITCH - gap along the bottom and right edges
			sp -= (new v2d(app.m_level.m_tile_width, app.m_level.m_tile_height) * 0.5f);

			Place_World( -sp, scale );

			// The warning glow, strongest near the player
			bool halo = glow && m_glow && (m_halo != null);

			if( halo )
			{
				v2d pos = app.m_player.m_osp;

				Shader.SetGlobalVector( ID_GlowPlayer, new Vector4( pos.x, pos.y, 0.0f, 0.0f ) );
			}

			// Its place in the draw order, the halo just under it
			Draw_Order.Tiles( pass, index, out Draw_Order.Place glow_place, out Draw_Order.Place place );

			m_halo?.Show( halo, glow_place );

			if( m_props != null )
			{
				m_props.SetFloat( ID_HeatTime, app.m_stimer.Elapsed_Seconds() + m_offset );
				m_renderer.SetPropertyBlock( m_props );
			}

			m_renderer.sortingLayerID = place.Layer_ID;
			m_renderer.sortingOrder   = place.order;
			m_renderer.enabled        = true;

			Level_Tiles.Drawn( this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Not drawn this frame
		public void Hide()
		{
			if( m_renderer != null )
				m_renderer.enabled = false;

			m_halo?.Show( false, default );
		}
	}
}
