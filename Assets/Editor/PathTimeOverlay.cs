// --------------------------------------------------------------------------------------------------------------
// The path time slider in the Scene view (refactor Phase 5, James 2026-12-20): the previews of the ships on every
// path, formation and assembly stand where they are at this time (Path_Preview), in seconds since the path set off.
//
// With a path (or one of its points) selected the slider spans one lap of it; otherwise 0 to 100 seconds, the
// longest path lap. Show or hide it from the Scene view's overlay menu ("Path Time").
//
// It holds a time and repaints: it creates no objects and changes no asset.
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace Iridium.EditorTools
{
	[Overlay( typeof( SceneView ), "iridium-path-time", "Path Time", true )]
	public class PathTimeOverlay : Overlay
	{
		const float MAX_SECONDS = 100.0f;

		Slider m_slider;

		public override void OnCreated()
		{
			Selection.selectionChanged += Set_Range;
		}

		public override void OnWillBeDestroyed()
		{
			Selection.selectionChanged -= Set_Range;
		}

		public override VisualElement CreatePanelContent()
		{
			m_slider = new Slider( "Seconds", 0.0f, MAX_SECONDS ) { showInputField = true };

			m_slider.style.width             = 320.0f;
			m_slider.labelElement.style.minWidth = 60.0f;

			m_slider.RegisterValueChangedCallback( e =>
			{
				Enemy_Preview.s_seconds = e.newValue;
				SceneView.RepaintAll();
			} );

			Set_Range();

			return( m_slider );
		}

		// One lap of the selected path, or the longest path lap; the time is kept (within the range)
		void Set_Range()
		{
			if( m_slider == null )
				return;

			GameObject       go  = Selection.activeGameObject;
			Level_Path_Spawn s   = (go != null) ? go.GetComponentInParent<Level_Path_Spawn>( true ) : null;
			float            lap = (s != null) ? Path_Preview.Lap( s ) : 0.0f;

			m_slider.highValue = (lap > 0.0f) ? lap : MAX_SECONDS;
			m_slider.SetValueWithoutNotify( Mathf.Min( Enemy_Preview.s_seconds, m_slider.highValue ) );

			if( m_slider.value != Enemy_Preview.s_seconds )
			{
				Enemy_Preview.s_seconds = m_slider.value;
				SceneView.RepaintAll();
			}
		}
	}
}
