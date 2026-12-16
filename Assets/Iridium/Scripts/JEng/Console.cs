// --------------------------------------------------------------------------------------------------------------
// STUB: Phase 4 - JEng5 Console (Console.cpp), the drop down debug console.
//
// Only the state query used by Controls::Update is provided. Get_State returns m_hidden in JEng5, so it is
// true while the console is closed. The console never opens here, so it is always true.
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Console
	{
		bool m_hidden = true;

		public bool Get_State()
		{
			return( m_hidden );
		}

		public void Print( string output )
		{
			App.Log( output );
		}
	}
}
