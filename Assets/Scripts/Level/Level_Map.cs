// --------------------------------------------------------------------------------------------------------------
// The root of a level prefab (refactor Phase 3): what was a TMX map in data/levels.
//
// The prefab is a Grid with a Map_Tile_Layer (Tilemap) per TMX tile layer and a Map_Object_Layer per object group,
// in the original order; each object layer's "Spawns" child holds what was placed from its objects (refactor Phase
// 3e). Iridium > Import Levels and Import Level Spawns make them from the original files; Editor/LevelCheck.cs
// compares the prefab with a fresh parse of the originals.
//
// Level_Tiles is what the game plays with (the tile layers, refactor Phase 3d), with the grids baked from the
// layers (Level_Grids, refactor Phase 3f: Tile_Ids and Layer_Data, editor only).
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
		// Unity keeps a null string as an empty one; the parse never makes an empty one (LevelCheck would show it)
		public static string N( string s )
		{
			return( string.IsNullOrEmpty( s ) ? null : s );
		}

#if UNITY_EDITOR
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
#endif
	}
}
