// --------------------------------------------------------------------------------------------------------------
// Turret_Type (refactor Phase 5 step 4a): a turret type (one row of the C++ turret table, NME_Turret_Types) on its
// prefab variant of Turret.prefab, Assets/Prefabs/Enemies/Turret/<name>.prefab. Listed in
// GameData.m_turret_variants.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Turret_Type : Enemy_Type<NME_Turret_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}
	}
}
