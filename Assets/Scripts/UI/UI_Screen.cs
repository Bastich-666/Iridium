// --------------------------------------------------------------------------------------------------------------
// Refactor Phase 6: the UI Toolkit panel the front end and HUD are drawn on.
//
// One UIDocument with one "screen" element held over the game's letterboxed viewport, so everything on it is
// placed in the game's screen coordinates (0..1 across and down) and scales with the window.
//
// The game still draws by frames: App calls Begin_Frame before it renders and End_Frame after, and a view that
// was not shown in between is hidden.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public static class UI_Screen
	{
		static UIDocument          s_document;
		static PanelSettings       s_settings;
		static VisualElement       s_screen;
		static int                 s_frame;
		static readonly List<UI_View> s_views = new List<UI_View>();

		// This run's copy of the panel settings (the render captures draw the panel into their picture)
		public static PanelSettings Settings => s_settings;

		public static int Frame => s_frame;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Adds a view over those already there
		public static void Add( UI_View view )
		{
			Create();

			s_screen.Add( view );
			s_views.Add( view );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Begin_Frame()
		{
			s_frame++;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// viewport: the game camera's rect (0..1, bottom left origin)
		public static void End_Frame( Rect viewport )
		{
			if( s_screen == null )
				return;

			s_screen.style.left   = Length.Percent( viewport.x * 100.0f );
			s_screen.style.top    = Length.Percent( (1.0f - viewport.y - viewport.height) * 100.0f );
			s_screen.style.width  = Length.Percent( viewport.width  * 100.0f );
			s_screen.style.height = Length.Percent( viewport.height * 100.0f );

			foreach( UI_View view in s_views )
				view.style.display = (view.m_shown_frame == s_frame) ? DisplayStyle.Flex : DisplayStyle.None;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Shutdown()
		{
			if( s_document != null )
				Destroy( s_document.gameObject );

			if( s_settings != null )
				Destroy( s_settings );

			s_document = null;
			s_settings = null;
			s_screen   = null;

			s_views.Clear();
		}

		static void Destroy( UnityEngine.Object o )
		{
			if( Application.isPlaying )
				UnityEngine.Object.Destroy( o );
			else
				UnityEngine.Object.DestroyImmediate( o );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		static void Create()
		{
			if( (s_document != null) && (s_screen != null) && (s_screen.panel != null) )
				return;

			Shutdown();

			s_settings = UnityEngine.Object.Instantiate( GameData.Get().m_ui_panel );
			s_settings.hideFlags = HideFlags.DontSave;

			// The game's picture is always the output's full width, so scaling by width makes it 1920 x 1080 units,
			// and font sizes are right in any window
			s_settings.match = 0.0f;

			GameObject go = new GameObject( "Iridium UI" );

			go.hideFlags = HideFlags.DontSave;

			s_document               = go.AddComponent<UIDocument>();
			s_document.panelSettings = s_settings;

			s_screen = new VisualElement() { pickingMode = PickingMode.Ignore };
			s_screen.style.position = Position.Absolute;
			s_screen.style.overflow = Overflow.Hidden;		// nothing into the bars round the game picture

			s_document.rootVisualElement.Add( s_screen );
		}
	}
}
