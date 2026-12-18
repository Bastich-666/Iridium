// --------------------------------------------------------------------------------------------------------------
// The TMX enums the level prefabs store (refactor Phase 3f): a property's type (Map_Property) and a layer's type
// (Map_Tile_Layer, Map_Object_Layer). Moved from the TMX parser (JEng5 TMX.h), which is editor only now; the
// values are unchanged, so the prefabs read the same.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public enum PType
	{
		PT_String,
		PT_File,
		PT_Float,
		PT_Int,
		PT_Colour,
		PT_Bool
	}

	public enum TMX_Types
	{
		TMX_Tile_Layer,
		TMX_Object_Layer,
		TMX_Unknown
	}
}
