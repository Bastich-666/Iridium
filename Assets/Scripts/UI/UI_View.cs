// --------------------------------------------------------------------------------------------------------------
// One part of the front end or HUD on UI_Screen, covering the whole screen and shown on the frames it asks to be.
// Each is built once from a layout (View_HUD, View_Menu and so on).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public class UI_View : VisualElement
	{
		public int m_shown_frame = -1;

		public UI_View()
		{
			pickingMode    = PickingMode.Ignore;
			style.position = Position.Absolute;
			style.left     = 0;
			style.top      = 0;
			style.right    = 0;
			style.bottom   = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Shown this frame as it is, over the screens shown before it
		public void Show_Frame()
		{
			m_shown_frame = UI_Screen.Frame;
			style.opacity = 1.0f;

			BringToFront();
		}
	}
}
