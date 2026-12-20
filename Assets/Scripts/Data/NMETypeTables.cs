// --------------------------------------------------------------------------------------------------------------
// Enemy type tables, from Craft.csv, Turrets.csv, Launchers.csv, Mines.csv, Rockets.csv and greeble.txt.
// Rows keep their file order: the game indexes them by position (silo presets, sprite cells).
// Refactor Phase 5 step 4a: the type rows are prefab variants now (Enemy_Type, GameData.m_*_variants); only the
// greeble health is left here.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class NMETypeTables : ScriptableObject
	{
		public float[]              m_greeble_health;
	}
}
