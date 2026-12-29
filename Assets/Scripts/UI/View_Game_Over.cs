// --------------------------------------------------------------------------------------------------------------
// Game over on the UI: the title as sixteen pictures, each a little behind the one over it, spinning in.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Game_Over : UI_View
	{
		public const int COUNT = 16;

		readonly VisualElement[] m_pictures = new VisualElement[ COUNT ];

		public View_Game_Over()
		{
			Sprite gfx = App.app.m_gfx[ GFX_Types.GFX_Game_Over ];

			for( int i = 0; i < COUNT; i++ )
			{
				VisualElement picture = new VisualElement() { pickingMode = PickingMode.Ignore };

				picture.style.position  = Position.Absolute;
				picture.style.translate = new Translate( Length.Percent( -50.0f ), Length.Percent( -50.0f ) );
				picture.Cell( gfx, 0 );
				picture.Place( 0.5f, 0.5f );

				m_pictures[ i ] = picture;

				Add( picture );
			}
		}

		// Shown this frame, over the screens shown before it
		public void Show_Frame()
		{
			m_shown_frame = UI_Screen.Frame;

			BringToFront();
		}

		// One of the pictures (0 is the furthest back): its width, turn and opacity
		public void Set( int i, float width, float angle, float alpha )
		{
			VisualElement picture = m_pictures[ i ];

			picture.Size( width, UI_Pictures.Shape_Height( App.app.m_gfx[ GFX_Types.GFX_Game_Over ], 0, width ) );
			picture.Turn( angle );
			picture.style.opacity = alpha;
		}
	}
}
