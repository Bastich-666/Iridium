// --------------------------------------------------------------------------------------------------------------
// A part of an assembly prefab (refactor Phase 4a): one GameObject per "Part" block. C++: NME Assembly.cpp
// (NME_Asm_Part::Load).
//
// m_children holds the part's objects (Asm_Object_Def) and sub-parts (Asm_Part_Def) in the order of the file:
// building them makes the attached systems (silos add their children to the game's enemy list as they are made),
// so the order is kept. m_num_objects / m_num_parts are the sizes the file declared for the part's arrays.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public class Asm_Part_Def : MonoBehaviour
	{
		public string          m_name;					// "name"
		public List<Asm_Link>  m_break = new List<Asm_Link>();	// "break" lines
		public bool            m_explode;				// "explode"
		public bool            m_has_spline;			// "spline" given (else the part follows its parent)
		public float           m_spline;				// "spline" offset along the path
		public bool            m_facing = true;			// "facing"
		public Vector2         m_offset;				// "offset"
		public float           m_angle;					// "angle" (degrees)
		public float           m_spin;					// "spin"
		public uint            m_num_objects;			// "num_objects"
		public uint            m_num_parts;				// "num_parts"
		public List<Component> m_children = new List<Component>();	// "object" / "part" blocks, in file order
	}
}
