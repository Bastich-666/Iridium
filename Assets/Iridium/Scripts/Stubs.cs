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

	// STUB: Phase 4c (Hiscore.cpp)
	public class Hiscore
	{
	}

	// STUB: Phase 4c (State.cpp)
	public class Save_Manager
	{
		public bool Restore( uint slot ) { return( false ); }
		public void Save( uint slot )    { }
		public bool Info( uint slot, out string buf, uint size ) { buf = ""; return( false ); }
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
