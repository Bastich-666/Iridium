// --------------------------------------------------------------------------------------------------------------
// Shop upgrades, from data/upgrades/*.txt. Each entry's m_type is the UTypes slot it fills.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class UpgradeTable : ScriptableObject
	{
		public Upgrade[] m_upgrades;
	}
}
