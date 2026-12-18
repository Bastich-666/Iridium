// --------------------------------------------------------------------------------------------------------------
// An assembly (multi part enemy ship) as a prefab (refactor Phase 4a): the root of Assets/Prefabs/Assemblies/<file>.
// Imported from the original data/assemblies/<file>.ass by Iridium > Import Assemblies; the prefab is the master
// copy. C++: NME Assembly.cpp (NME_Asm::Load).
//
// The prefab holds the values as the file wrote them (degrees, unscaled sizes and offsets); NME_Asm.Load( def )
// applies the spawn's zoom, the screen aspect and the unit length of the path exactly as the file loader did.
// An empty string stands for a name the file did not give (the loader left it null).
//
// Hierarchy: Asm_Def > Asm_Part_Def (root part) > Asm_Object_Def / Asm_Part_Def children > Asm_Attach.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	// A "damage" / "break" line: an object's name and optional system index (-1 when not given)
	[Serializable]
	public class Asm_Link
	{
		public string m_name;
		public int    m_index = -1;
	}

	public class Asm_Def : MonoBehaviour
	{
		public string       m_file;					// file name without .ass, as the levels name it (any case)
		public string       m_name;					// "name"
		public uint         m_num_levels;			// "num_levels" (damage levels)
		public float        m_clip_range = 0.5f;	// "clip_range"
		public Asm_Part_Def m_root;					// "Part" (null: none)

		// The name the file gave, or null
		public static string Name_Or_Null( string s )
		{
			return( string.IsNullOrEmpty( s ) ? null : s );
		}
	}
}
