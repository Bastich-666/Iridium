// --------------------------------------------------------------------------------------------------------------
// Mine_Type (refactor Phase 5 step 4a): a mine type (one row of the C++ mine table, NME_Mine_Types) on its prefab
// variant of Mine.prefab, Assets/Prefabs/Enemies/Mine/<name>.prefab. Listed in GameData.m_mine_variants.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.GFX_Types;

namespace Iridium
{
	public class Mine_Type : Enemy_Type<NME_Mine_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}

		// NME_Mine_Types.Apply: the sheet after Enemy_Mines by the sprite index, m_size wide
		public override bool Preview( Level_Spawn s, out Preview_Frame f )
		{
			return( Frame( Enemy_Preview.Cell( GFX_NME_Mines + (int)m_type.m_spr_index, 0 ), m_type.m_size, out f ) );
		}
	}
}
