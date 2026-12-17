// --------------------------------------------------------------------------------------------------------------
// Stand-ins for systems ported in later phases.
//
// Each class keeps the original name and only the members that Phase 1 code calls. Each will be replaced by a
// full port in its own file (and removed from here) when its phase is done. The enums are the real ones,
// copied exactly from the original headers.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.AppDefs;

namespace Iridium
{
	// ==============================================================================================================
	// Phase 4
	// ==============================================================================================================

	// STUB: Phase 4 (Menu.cpp)
	public class Menu_Group
	{
		public uint m_id;
	}

	// STUB: Phase 4 (Menu.cpp)
	public class Menu_Controller
	{
		public bool m_moving;

		public void Select( uint id, bool instant ) { }
		public uint Update( JEng_Window jwin, uint simple ) { return( 0xffffffff ); }
		public void Render() { }
		public void Menu_On() { }
	}

	// STUB: Phase 4 (Hiscore.cpp)
	public class Hiscore
	{
	}

	// STUB: Phase 4 (Scroller.cpp)
	public class Scroller
	{
		public void Init( string font, string filename, float scale, float spacing ) { }
		public void Start( float pos ) { }
	}

	// STUB: Phase 4 (State.cpp)
	public class Save_Manager
	{
		public bool Restore( uint slot ) { return( false ); }
		public void Save( uint slot )    { }
	}

	// STUB: Phase 4 (App.cpp Stat_Bars)
	public class Stat_Bars
	{
		public void Init( Sprite gfx ) { }
	}

	// ==============================================================================================================
	// Phase 5
	// ==============================================================================================================

	// STUB: Phase 5 (App.cpp Video_Playback)
	public class Video_Playback
	{
		public void Init()             { }
		public void Free()             { }
		public void Stop()             { }
		public void Play_Attract()     { }
		public void Play_Completion()  { }
		public void Update()           { }
		public void Render()           { }
	}
}
