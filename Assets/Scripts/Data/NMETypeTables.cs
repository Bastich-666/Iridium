// --------------------------------------------------------------------------------------------------------------
// Enemy type tables, from Craft.csv, Turrets.csv, Launchers.csv, Mines.csv, Rockets.csv and greeble.txt.
// Rows keep their file order: the game indexes them by position (silo presets, sprite cells).
// Refactor Phase 5 step 4a: the families move to prefab variants one at a time (Enemy_Type, GameData): the mines
// are GameData.m_mine_variants.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class NMETypeTables : ScriptableObject
	{
		public NME_Craft_Types[]    m_craft;
		public NME_Turret_Types[]   m_turrets;
		public NME_Launcher_Types[] m_launchers;
		public NME_Rocket_Types[]   m_rockets;
		public float[]              m_greeble_health;
	}
}
