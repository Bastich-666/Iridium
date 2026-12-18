// --------------------------------------------------------------------------------------------------------------
// A system attached to an assembly object (refactor Phase 4a): one GameObject per line of an "attach" block.
// C++: NME Assembly.cpp (NME_Asm_Object::Load_System).
//
// Line: x y w h angle kind [parameters] [credits]
//   turret / launcher / structure <type>     silo_turret / silo_launcher / silo_rocket <type> [max regen]
//   greeble <index>                           silo_mine <max child> <radius> <speed> <shells> <gap> <type> [max regen]
//   reactor, engine, radar                    (no parameters)
// Values as the file wrote them: the position is in units of the object's width, the angle in degrees.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public enum Asm_Attach_Kind
	{
		Reactor,
		Turret,
		Launcher,
		Silo_Turret,
		Silo_Launcher,
		Silo_Mine,
		Silo_Rocket,
		Engine,
		Radar,
		Greeble,
		Structure,
	}

	public class Asm_Attach : MonoBehaviour
	{
		public Asm_Attach_Kind m_kind;
		public Vector2         m_pos;
		public Vector2         m_size;
		public float           m_angle;				// degrees (only engines use it)
		public string          m_sub_type;			// turret, launcher, structure and silo type name
		public uint            m_greeble;			// greeble index
		public bool            m_has_max_regen;		// silos: max regen given
		public uint            m_max_regen;
		public uint            m_max_child;			// silo_mine
		public float           m_radius;
		public float           m_speed;
		public uint            m_shells;
		public float           m_gap;
		public bool            m_has_credits;		// credits to drop given (else the system's own)
		public uint            m_credits;
	}
}
