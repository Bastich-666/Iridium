// --------------------------------------------------------------------------------------------------------------
// Launcher_Type (refactor Phase 5 step 4a): a launcher type (one row of the C++ launcher table, NME_Launcher_Types)
// on its prefab variant of Launcher.prefab, Assets/Prefabs/Enemies/Launcher/<name>.prefab. Listed in
// GameData.m_launcher_variants.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.GFX_Types;

namespace Iridium
{
	public class Launcher_Type : Enemy_Type<NME_Launcher_Types>
	{
		public override string Row_Name()
		{
			return( m_type.m_name );
		}

		// NME_Launcher.Init: NME Pilon for every type (its base, cell 0), m_size wide
		public override bool Preview( Level_Spawn s, out Preview_Frame f )
		{
			return( Frame( Enemy_Preview.Cell( GFX_NME_Pilon, 0 ), m_type.m_size, out f ) );
		}
	}
}
