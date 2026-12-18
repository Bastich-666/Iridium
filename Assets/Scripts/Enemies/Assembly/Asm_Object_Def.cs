// --------------------------------------------------------------------------------------------------------------
// An object (one sprite with its attached systems) of an assembly prefab (refactor Phase 4a): one GameObject per
// "object" block. C++: NME Assembly.cpp (NME_Asm_Object::Load).
//
// The attached systems are made with the object's final size and scale: the importer only accepts files where
// "attach" comes after them (all of the original files).
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public class Asm_Object_Def : MonoBehaviour
	{
		public string          m_name;					// "name" (empty: the loader names it NoName<n>)
		public List<Asm_Link>  m_damage = new List<Asm_Link>();	// "damage" lines
		public int             m_spridx = -1;			// "spridx": cell of the assembly's sprite sheet
		public float           m_scale  = 1.0f;			// "scale"
		public Vector2         m_offset;				// "offset"
		public float           m_angle;					// "angle" (degrees)
		public Vector2         m_size;					// "size"
		public float           m_spin;					// "spin"
		public bool            m_relative = true;		// "relative"
		public string          m_hidden_by;				// "hidden_by" (empty: none)
		public List<Asm_Attach> m_attach = new List<Asm_Attach>();	// "attach" block
	}
}
