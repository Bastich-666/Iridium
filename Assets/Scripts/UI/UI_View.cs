// --------------------------------------------------------------------------------------------------------------
// One part of the front end or HUD on UI_Screen, covering the whole screen and shown on the frames it asks to be.
// Most are built once from a layout (View_HUD, View_Menu and so on); the screens still to be converted add their
// sheet frames to one again each frame.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public class UI_View : VisualElement
	{
		public int m_shown_frame = -1;

		int m_count;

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
		// Starts this frame's images again. opacity: of the whole view (under a screen that is fading in over it)
		public void Show( float opacity = 1.0f )
		{
			m_shown_frame = UI_Screen.Frame;
			m_count       = 0;
			style.opacity = opacity;

			for( int i = 0; i < childCount; i++ )
				this[ i ].style.display = DisplayStyle.None;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Shown this frame as it is, over the screens shown before it
		public void Show_Frame()
		{
			m_shown_frame = UI_Screen.Frame;
			style.opacity = 1.0f;

			BringToFront();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// This frame's next set of sheet frames
		public UI_Quads Next_Quads()
		{
			return( Next<UI_Quads>() );
		}

		// A view keeps to one kind of child, so those of earlier frames are used again
		T Next<T>() where T : VisualElement, new()
		{
			if( m_count == childCount )
				Add( new T() );

			T child = (T)this[ m_count++ ];

			child.style.display = DisplayStyle.Flex;

			return( child );
		}
	}
}
