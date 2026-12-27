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
			return( Next<UI_Image>() );
		}

		// This frame's next sprite batch
		public UI_Batch Next_Batch()
		{
			return( Next<UI_Batch>() );
		}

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
