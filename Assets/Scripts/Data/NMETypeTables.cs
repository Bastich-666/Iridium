// --------------------------------------------------------------------------------------------------------------
// Enemy type tables, from Craft.csv, Turrets.csv, Launchers.csv, Mines.csv, Rockets.csv and greeble.txt.
// Rows keep their file order: the game indexes them by position (silo presets, sprite cells).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class NMETypeTables : ScriptableObject
	{
		public NME_Craft_Types[]    m_craft;
		public NME_Turret_Types[]   m_turrets;
		public NME_Launcher_Types[] m_launchers;
		public NME_Mine_Types[]     m_mines;
		public NME_Rocket_Types[]   m_rockets;
		public float[]              m_greeble_health;
	}
}
