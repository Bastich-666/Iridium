// --------------------------------------------------------------------------------------------------------------
// Rocket_Type (refactor Phase 5 step 4a): a rocket type (one row of the C++ rocket table, NME_Rocket_Types) on its
// prefab variant of Rocket.prefab, Assets/Prefabs/Enemies/Rocket/<name>.prefab. Listed in
// GameData.m_rocket_variants. The rocket it splits into is m_split_index, its index in that list (-1 = none).
// --------------------------------------------------------------------------------------------------------------

using static Iridium.GFX_Types;

namespace Iridium
{
	public class Rocket_Type : Enemy_Type<NME_Rocket_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}

		// NME_Rocket_Types.Apply: the sheet after NME Rocket by the sprite index, m_size wide
		public override bool Preview( Level_Spawn s, out Preview_Frame f )
		{
			return( Frame( Enemy_Preview.Cell( GFX_NME_Rocket + (int)m_type.m_spr_index, 0 ), m_type.m_size, out f ) );
		}
	}
}
