// --------------------------------------------------------------------------------------------------------------
// Game_Clock (refactor Phase 5 step 5): the frame's time step, shared by the objects that update themselves
// (Object.Update). App starts a frame (New_Frame), starts the objects in the modes that move them (Run) and stops
// them again before the rest of the frame (Late_Update).
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public static class Game_Clock
	{
		public static int   s_frame;		// counts game frames: an object steps once in each
		public static bool  s_running;		// the objects move in this frame
		public static float s_tscale;		// frame time * 60

		public static void New_Frame()
		{
			s_frame++;
			s_running = false;
		}

		public static void Run( float tscale )
		{
			s_tscale  = tscale;
			s_running = true;
		}
	}
}
