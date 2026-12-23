// --------------------------------------------------------------------------------------------------------------
// Refactor Phase 6: one part of the front end or HUD on UI_Screen. It covers the whole screen, and shows its
// images in the order they are added.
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
		// This frame's next image
		public UI_Image Next_Image()
		{
			if( m_count == childCount )
				Add( new UI_Image() );

			UI_Image image = (UI_Image)this[ m_count++ ];

			image.style.display = DisplayStyle.Flex;

			return( image );
		}
	}
}
