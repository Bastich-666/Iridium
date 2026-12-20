// --------------------------------------------------------------------------------------------------------------
// Craft_Type (refactor Phase 5 step 4a): a craft type (one row of the C++ craft table, NME_Craft_Types: the ships
// that fly the paths and formations) on its prefab variant of PathWalker.prefab,
// Assets/Prefabs/Enemies/Craft/<name>.prefab. Listed in GameData.m_craft_variants. Formations name their craft
// by its index in that list (NME_Form.m_type_index).
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Craft_Type : Enemy_Type<NME_Craft_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}
	}
}
