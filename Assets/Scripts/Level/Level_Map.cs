// --------------------------------------------------------------------------------------------------------------
// The root of a level prefab (refactor Phase 3): what was a TMX map in data/levels.
//
// The prefab is a Grid with a Map_Tile_Layer (Tilemap) per TMX tile layer and a Map_Object_Layer per object group,
// in the original order. Iridium > Import Levels makes them from the original files; Editor/LevelCheck.cs compares
// Build_TMX with a fresh parse of the originals.
//
// Level_Tiles is what the game plays with (the tile layers, refactor Phase 3d). Build_TMX gives the TMX_Map the
// game used to parse from the file, for the code that still reads the map objects from it at setup.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Iridium
{
	[RequireComponent( typeof( Grid ) )]
	public class Level_Map : MonoBehaviour
	{
		// TMX_Base
		public string             m_filename;          // "data/levels/<name>.tmx" as levels.txt gives it
		public string             m_version, m_orientation, m_render_order;
		public uint               m_width, m_height, m_tile_width, m_tile_height, m_pixel_width, m_pixel_height;
		public uint               m_max_tlayers, m_max_olayers;
		public Map_Tileset[]      m_tilesets;

		// Tile assets of the first tileset in tile order (the Tilemap tiles; index = TMX tile id - 1)
		public TileBase[]         m_tiles;

		public Map_Tile_Layer[]   m_tile_layers;
		public Map_Object_Layer[] m_object_layers;

		// ----------------------------------------------------------------------------------------------------------
		// Map pixels (y down) to the prefab's local space (y up), for the editor view
		public Vector3 Pixel_To_Local( float x, float y )
		{
			Vector3 cell = GetComponent<Grid>().cellSize;

			return( new Vector3( x / m_tile_width * cell.x, -y / m_tile_height * cell.y, 0.0f ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The map as the game's TMX classes
		public TMX_Map Build_TMX( JEng_Window jwin )
		{
			TMX_Map tmx = new TMX_Map();

			tmx.m_filename     = N( m_filename );
			tmx.m_version      = N( m_version );
			tmx.m_orientation  = N( m_orientation );
			tmx.m_render_order = N( m_render_order );
			tmx.m_width        = m_width;
			tmx.m_height       = m_height;
			tmx.m_tile_width   = m_tile_width;
			tmx.m_tile_height  = m_tile_height;
			tmx.m_pixel_width  = m_pixel_width;
			tmx.m_pixel_height = m_pixel_height;

			// Tilesets
			for( int i=0; i<m_tilesets.Length && i<TMX_Base.MAX_TILESET; i++ )
			{
				Map_Tileset s = m_tilesets[ i ];
				TMX_Tileset t = tmx.m_tileset[ i ];

				t.m_base_index   = s.m_base_index;
				t.m_name         = N( s.m_name );
				t.m_tile_width   = s.m_tile_width;
				t.m_tile_height  = s.m_tile_height;
				t.m_total        = s.m_total;
				t.m_columns      = s.m_columns;
				t.m_filename     = N( s.m_filename );
				t.m_image_width  = s.m_image_width;
				t.m_image_height = s.m_image_height;

				if( s.m_has_tiles )
					t.Allocate_Tiles( s.m_total );

				if( !string.IsNullOrEmpty( s.m_gfx ) )
				{
					t.m_gfx = new Sprite( jwin );

					if( !t.m_gfx.Load( s.m_gfx ) )
						App.Error( false, "Unable to load texture \"" + s.m_gfx + "\"\n" );
				}
			}

			// Tile layers
			Dictionary<TileBase, uint> ids = Tile_Ids();

			tmx.m_max_tlayers = m_max_tlayers;
			tmx.m_tlayers     = new TMX_TLayer[ m_max_tlayers ];

			foreach( Map_Tile_Layer m in m_tile_layers )
			{
				TMX_TLayer_Ex l = (TMX_TLayer_Ex)tmx.Alloc_TLayer();

				tmx.m_tlayers[ tmx.m_num_tlayers++ ] = l;

				l.m_parent  = tmx;
				l.m_name    = N( m.m_name );
				l.m_colour  = new RGBA( m.m_colour.x, m.m_colour.y, m.m_colour.z, m.m_colour.w );
				((TMX_Layer)l).m_offset = new v2d( m.m_offset.x, m.m_offset.y );
				l.m_type    = m.m_type;

				Map_Property.To( m.m_properties, m.m_has_properties, l );

				l.m_visible = m.m_visible;
				l.m_width   = m.m_width;
				l.m_height  = m.m_height;
				l.m_sz      = m.m_sz;
				l.m_data    = Layer_Data( m, ids );

				l.m_scale   = m.m_scale;
				l.m_add     = m.m_add;
				l.m_glow    = m.m_glow;
				l.m_freq1   = new v2d( m.m_freq1.x, m.m_freq1.y );
				l.m_freq2   = new v2d( m.m_freq2.x, m.m_freq2.y );
				l.m_offset  = m.m_offset_ex;
				l.m_distort = m.m_distort;
				l.m_amp1    = m.m_amp1;
				l.m_amp2    = m.m_amp2;
				l.m_speed1  = m.m_speed1;
				l.m_speed2  = m.m_speed2;
			}

			// Object layers, objects in child order
			tmx.m_max_olayers = m_max_olayers;
			tmx.m_olayers     = new TMX_OLayer[ m_max_olayers ];

			foreach( Map_Object_Layer m in m_object_layers )
			{
				TMX_OLayer l = new TMX_OLayer();

				tmx.m_olayers[ tmx.m_num_olayers++ ] = l;

				l.m_parent = tmx;
				l.m_name   = N( m.m_name );
				l.m_colour = new RGBA( m.m_colour.x, m.m_colour.y, m.m_colour.z, m.m_colour.w );
				l.m_offset = new v2d( m.m_offset.x, m.m_offset.y );
				l.m_type   = m.m_type;

				Map_Property.To( m.m_properties, m.m_has_properties, l );

				TMX_Object last = null;

				foreach( Transform child in m.transform )
				{
					Map_Object mo = child.GetComponent<Map_Object>();

					if( mo == null )
						continue;

					TMX_Object_Ex o = (TMX_Object_Ex)tmx.Alloc_Object();

					o.m_parent = l;
					o.m_id     = mo.m_id;
					o.m_name   = N( mo.m_name );
					o.m_type   = N( mo.m_type );
					o.m_pos    = new v2d( mo.m_pos.x,  mo.m_pos.y );
					o.m_size   = new v2d( mo.m_size.x, mo.m_size.y );
					o.m_rot    = mo.m_rot;

					if( (mo.m_points != null) && (mo.m_points.Length > 0) )
					{
						o.m_poly.Setup( (uint)mo.m_points.Length );

						for( int p=0; p<mo.m_points.Length; p++ )
							o.m_poly.Set_Point( (uint)p, new v3d( mo.m_points[ p ].x, mo.m_points[ p ].y, mo.m_points[ p ].z ) );
					}

					Map_Property.To( mo.m_properties, mo.m_has_properties, o );

					o.m_scale        = mo.m_scale;
					o.m_colour       = new RGBA( mo.m_colour_ex.x, mo.m_colour_ex.y, mo.m_colour_ex.z, mo.m_colour_ex.w );
					o.m_drop_credits = mo.m_drop_credits;

					if( last == null )
						l.m_objects = o;
					else
						last.m_next = o;

					last = o;
				}
			}

			tmx.m_source = this;
			tmx.Finish_Load();

			return( tmx );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The TMX tile id of each tile asset (Layer_Data)
		public Dictionary<TileBase, uint> Tile_Ids()
		{
			Dictionary<TileBase, uint> ids = new Dictionary<TileBase, uint>();

			for( int i=0; i<m_tiles.Length; i++ )
			{
				if( m_tiles[ i ] != null )
					ids[ m_tiles[ i ] ] = (uint)i + 1;
			}

			return( ids );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Unity keeps a null string as an empty one; the parse never makes an empty one (LevelCheck would show it)
		public static string N( string s )
		{
			return( string.IsNullOrEmpty( s ) ? null : s );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A layer's TMX values: the Tilemap's tiles (id from the tile asset, flip flags from the transform) plus the
		// cells kept outside it
		public static uint[] Layer_Data( Map_Tile_Layer m, Dictionary<TileBase, uint> ids )
		{
			uint[]  data = new uint[ m.m_sz ];
			Tilemap tm   = m.GetComponent<Tilemap>();

			BoundsInt  b     = new BoundsInt( 0, -(int)m.m_height, 0, (int)m.m_width, (int)m.m_height, 1 );
			TileBase[] tiles = tm.GetTilesBlock( b );

			for( int i=0; i<tiles.Length; i++ )
			{
				if( (tiles[ i ] == null) || !ids.TryGetValue( tiles[ i ], out uint id ) )
					continue;

				int        x    = i % (int)m.m_width;
				int        cy   = (i / (int)m.m_width) - (int)m.m_height;		// cell y, -height .. -1
				int        y    = -cy - 1;
				Vector3Int cell = new Vector3Int( x, cy, 0 );

				data[ (y * m.m_width) + x ] = id | Map_Tiles.Flags( tm.GetTransformMatrix( cell ) );
			}

			if( m.m_cells != null )
			{
				foreach( Map_Cell c in m.m_cells )
					data[ c.m_index ] = c.m_value;
			}

			return( data );
		}
	}
}
