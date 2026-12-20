// --------------------------------------------------------------------------------------------------------------
// Turret_Type (refactor Phase 5 step 4a): a turret type (one row of the C++ turret table, NME_Turret_Types) on its
// prefab variant of Turret.prefab, Assets/Prefabs/Enemies/Turret/<name>.prefab. Listed in
// GameData.m_turret_variants.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.GFX_Types;

namespace Iridium
{
	public class Turret_Type : Enemy_Type<NME_Turret_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}

		// NME_Turret_Types.Apply: the sheet after NME Turret Single by the sprite index, m_size wide
		public override bool Preview( Level_Spawn s, out Preview_Frame f )
		{
			return( Frame( Enemy_Preview.Cell( GFX_NME_Turret_Single + (int)m_type.m_spr_index, 0 ), m_type.m_size, out f ) );
		}
	}
}
