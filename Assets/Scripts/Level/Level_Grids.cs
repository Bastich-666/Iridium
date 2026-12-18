// --------------------------------------------------------------------------------------------------------------
// A level's baked tile grids (refactor Phase 3f): what the game looks up in the tile layers during play, worked out
// once from the level prefab (the Tilemaps and the cells kept outside them) by Iridium > Bake Level Grids, which
// Import Levels also runs. The LevelTable entry holds the reference.
//
// Only what does not depend on the screen: the tiles on screen (Level.m_tos_h) follow the aspect, so the section
// flags, the trim past the last section and the glow mesh are still worked out when a level is set up, from the
// column flags here.
//
// Editor/LevelCheck.cs compares the game's Level_Tiles (built from these) with the values worked out from a fresh
// parse of the original .tmx file.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Level_Grids : ScriptableObject
	{
		public uint   m_width, m_height;		// tiles
		public uint   m_num_layers;

		public uint[] m_coll_player;			// the Coll_Player layer's TMX values (width * height), empty if there is no such layer
		public uint[] m_coll_nme;				// the Coll_NME layer's TMX values, empty if there is no such layer

		public byte[] m_scale_layer;			// Find_Scale: per cell, the layer whose scale applies (the last layer above 0 with a value, else 0)
		public byte[] m_columns;				// per layer and column (layer * map width + x, x below the layer's own width): 1 if the column holds any value
	}
}
