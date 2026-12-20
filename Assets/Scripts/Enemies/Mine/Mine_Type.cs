// --------------------------------------------------------------------------------------------------------------
// Mine_Type (refactor Phase 5 step 4a): a mine type (one row of the C++ mine table, NME_Mine_Types) on its prefab
// variant of Mine.prefab, Assets/Prefabs/Enemies/Mine/<name>.prefab. Listed in GameData.m_mine_variants.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Mine_Type : Enemy_Type<NME_Mine_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}
	}
}
