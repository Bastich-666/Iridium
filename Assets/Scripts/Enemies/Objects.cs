// --------------------------------------------------------------------------------------------------------------
// Objects (refactor Phase 4c): the one place game objects (the player and the enemies) are made. Every
// "new NME_x()" of the port goes through Make, which runs the object's constructor body (On_Make).
//
// Step 2: a plain new. Step 3 turns Object into a Unity component, and Make takes it from a pool instead.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public static class Objects
	{
		public static T Make<T>() where T : Object, new()
		{
			T o = new T();

			o.On_Make();

			return( o );
		}
	}
}
