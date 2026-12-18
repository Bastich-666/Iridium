// --------------------------------------------------------------------------------------------------------------
// The level list (refactor Phase 3): what data/levels.txt held for each level, plus the level's prefab and its
// baked tile grids (Level_Grids, refactor Phase 3f).
//
// Game levels come first, then the tutorials (m_count + m_tutorials entries), as levels.txt ordered them. Made by
// Iridium > Import Levels; the asset is the master copy after that.
//
// levels.txt also had a custom layer count per level; every level had 0 and the C++ never allocated the array (a
// level with one would have crashed), so it is not kept.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	public class LevelTable : ScriptableObject
	{
		[Serializable]
		public struct Background_Object
		{
			public uint    m_index;          // sprite frame
			public Vector3 m_pos;
			public Vector2 m_size;
		}

		[Serializable]
		public struct Task
		{
			public string  m_message;
			public bool    m_display;        // shown on the edge radar
			public int[]   m_ids;            // map object ids to destroy
		}

		[Serializable]
		public class Entry
		{
			public string              m_name;             // the map file's name
			public string[]            m_desc;             // intro screen lines
			public string              m_preview;          // preview sprite sheet
			public Level_Map           m_map;              // the level prefab
			public Level_Grids         m_grids;            // the prefab's baked tile grids (Iridium > Bake Level Grids)
			public uint                m_seed;             // nebula seed, 0 for none
			public bool                m_stars;
			public float               m_stars_spd;
			public uint                m_blobs;
			public Background_Object[] m_objects;          // planets (16 at most)

			// Enemy stat multipliers (Level_Overrides; values the line left out keep the defaults)
			public float               m_health, m_shield, m_detection_range, m_fire_rate, m_shot_speed, m_damage, m_regeneration, m_score;

			public Task[]              m_tasks;
		}

		public uint    m_count;              // game levels
		public uint    m_tutorials;          // tutorial levels after them
		public Entry[] m_levels;
	}
}
