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

		// NME_Structure: the type's sheet (m_gfx_name), the first cell (the game picks one of the plain cells at
		// random), the size of the placed object (pixels; two tiles wide if the variant is on its own)
		public override bool Preview( Level_Spawn s, out Preview_Frame f )
		{
			f          = new Preview_Frame();
			f.m_sprite = Enemy_Preview.Cell( m_type.m_gfx_name, 0 );
			f.m_pixels = true;
			f.m_width  = (s != null) ? s.m_size.x : 128.0f;
			f.m_height = (s != null) ? s.m_size.y : 0.0f;

			return( f.m_sprite != null );
		}
	}
}
