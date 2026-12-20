// --------------------------------------------------------------------------------------------------------------
// Structure_Type (refactor Phase 5 step 4a): a structure type (one row of the C++ structure table,
// NME_Structure_Types: reactors, radars, domes and the rest) on its prefab variant of Structure.prefab,
// Assets/Prefabs/Enemies/Structure/<name>.prefab. Listed in GameData.m_structure_variants.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Structure_Type : Enemy_Type<NME_Structure_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}
	}
}
