// --------------------------------------------------------------------------------------------------------------
// Drop this on a GameObject for a working console with the built in commands. Register more on Console.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace DevTools
{
	// ==============================================================================================================
	public class DevConsoleRunner : MonoBehaviour
	{
		public DevConsole Console { get; private set; }

		void Awake()      { Console = new DevConsole(); }
		void Update()     { Console.Tick(); }
		void OnDestroy()  { Console.Dispose(); }
	}
}
