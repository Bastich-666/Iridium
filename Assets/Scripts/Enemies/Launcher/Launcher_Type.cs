// --------------------------------------------------------------------------------------------------------------
// Launcher_Type (refactor Phase 5 step 4a): a launcher type (one row of the C++ launcher table, NME_Launcher_Types)
// on its prefab variant of Launcher.prefab, Assets/Prefabs/Enemies/Launcher/<name>.prefab. Listed in
// GameData.m_launcher_variants.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Launcher_Type : Enemy_Type<NME_Launcher_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}
	}
}
