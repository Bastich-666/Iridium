// --------------------------------------------------------------------------------------------------------------
// Iridium > Bake Level Grids (refactor Phase 3f)
//
// Works out each level's Level_Grids from its prefab (the Tilemaps and the cells kept outside them, as TMX values
// through Level_Map.Layer_Data) and links it from the level's LevelTable entry. Import Levels runs it too. Run it
// again after editing a level's tiles in Unity.
//
// The grids are the lookups the game made on the tile layers during play: the two collision layers' values, the
// layer Find_Scale picks per cell, and which columns of each layer hold a value (the section limits). The assets
// are in Assets/Levels/Grids, one per level prefab, named after it.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Iridium.EditorTools
{
	public static class BakeLevelGrids
	{
		public const string GRID_FOLDER = ImportLevels.LEVEL_FOLDER + "/Grids";

		// ----------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Bake Level Grids" )]
		public static void Bake_Menu()
		{
			Bake_All();
		}

		// ----------------------------------------------------------------------------------------------------------
		// Every level in the table
		public static void Bake_All()
		{
			LevelTable table = AssetDatabase.LoadAssetAtPath<LevelTable>( ImportLevels.TABLE_PATH );

			if( (table == null) || (table.m_levels == null) )
			{
				Debug.LogError( "BAKE: " + ImportLevels.TABLE_PATH + " not found (run Iridium > Import Levels first)" );
				return;
			}

			int baked = 0;

			try
			{
				for( int i=0; i<table.m_levels.Length; i++ )
				{
					LevelTable.Entry e = table.m_levels[ i ];

					EditorUtility.DisplayProgressBar( "Baking level grids", e.m_name, (float)i / table.m_levels.Length );

					if( e.m_map == null )
					{
						Debug.LogError( "BAKE: " + e.m_name + " has no level prefab" );
						continue;
					}

					e.m_grids = Bake( e.m_map );

					if( e.m_grids != null )
						baked++;
				}
			}
			finally
			{
				EditorUtility.ClearProgressBar();
			}

			EditorUtility.SetDirty( table );
			AssetDatabase.SaveAssets();

			Debug.Log( "BAKE: " + baked + " of " + table.m_levels.Length + " level grids written to " + GRID_FOLDER );
		}

		// ----------------------------------------------------------------------------------------------------------
		// One level prefab's grids, written to its asset (an existing asset is updated in place, so references stay)
		public static Level_Grids Bake( Level_Map map )
		{
			uint w = map.m_width;
			uint h = map.m_height;
			int  n = map.m_tile_layers.Length;

			if( n > 256 )
			{
				Debug.LogError( "BAKE: " + map.name + " has " + n + " tile layers, more than a byte can index" );
				return( null );
			}

			// The layers' TMX values
			Dictionary<TileBase, uint> ids   = map.Tile_Ids();
			uint[][]                   data  = new uint[ n ][];
			string[]                   names = new string[ n ];

			for( int l=0; l<n; l++ )
			{
				Map_Tile_Layer m = map.m_tile_layers[ l ];

				if( m.m_width > w )
				{
					Debug.LogError( "BAKE: " + map.name + " layer " + l + " is " + m.m_width + " tiles wide, wider than the map's " + w );
					return( null );
				}

				data[ l ]  = Level_Map.Layer_Data( m, ids );
				names[ l ] = Level_Map.N( m.m_name );
			}

			Level_Tiles.Find_Coll_Layers( names, out int coll_player, out int coll_nme );

			// The game indexed every layer it read with the map's width and height (Check_Coll, Find_Scale). The
			// collision layers must have that size
			uint sz = w * h;

			foreach( int l in new int[] { coll_player, coll_nme } )
			{
				if( (l >= 0) && (data[ l ].Length < sz) )
				{
					Debug.LogError( "BAKE: " + map.name + " collision layer " + l + " has " + data[ l ].Length + " cells, fewer than the map's " + sz );
					return( null );
				}
			}

			// Find_Scale: layer 0, or the last layer above it with a value. ORIGINAL BUG: a layer narrower than the map
			// (Level 05 Stage 01: 700 of 720 tiles) is read at the map's offsets, so its rows are shifted, and the last
			// cells read past its end (undefined in the C++): those count as no value here
			byte[] scale = new byte[ sz ];

			for( uint o=0; o<sz; o++ )
			{
				int layer = 0;

				for( int l=1; l<n; l++ )
				{
					if( (o < data[ l ].Length) && (data[ l ][ o ] > 0) )
						layer = l;
				}

				scale[ o ] = (byte)layer;
			}

			// Columns with a value, per layer at the layer's own width (Count_Quads used it), in slots of the map's width
			byte[] columns = new byte[ n * w ];

			for( int l=0; l<n; l++ )
			{
				Map_Tile_Layer m = map.m_tile_layers[ l ];

				for( uint o=0; o<m.m_sz; o++ )
				{
					if( data[ l ][ o ] > 0 )
						columns[ (l * w) + (o % m.m_width) ] = 1;
				}
			}

			// The asset
			ImportLevels.Make_Folder( GRID_FOLDER );

			string      path  = GRID_FOLDER + "/" + map.name + ".asset";
			Level_Grids grids = AssetDatabase.LoadAssetAtPath<Level_Grids>( path );
			bool        made  = (grids == null);

			if( made )
				grids = ScriptableObject.CreateInstance<Level_Grids>();

			grids.m_width       = w;
			grids.m_height      = h;
			grids.m_num_layers  = (uint)n;
			grids.m_coll_player = (coll_player >= 0) ? data[ coll_player ] : new uint[ 0 ];
			grids.m_coll_nme    = (coll_nme    >= 0) ? data[ coll_nme    ] : new uint[ 0 ];
			grids.m_scale_layer = scale;
			grids.m_columns     = columns;

			if( made )
				AssetDatabase.CreateAsset( grids, path );
			else
				EditorUtility.SetDirty( grids );

			return( grids );
		}
	}
}
