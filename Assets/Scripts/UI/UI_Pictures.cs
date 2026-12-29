// --------------------------------------------------------------------------------------------------------------
// Pictures on the UI (docs/ui-plan.md): a sheet's cell shown by an element of a screen's layout, and a layer of
// them for things there are a varying number of. Places and sizes are parts of the game's picture (0..1, top left
// origin). The elements stay; UI Toolkit redraws one only when what is set on it differs.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public static class UI_Pictures
	{
		const float SHAPE = Game_Cameras.SCREEN_W / Game_Cameras.SCREEN_H;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A cell of a sheet, as the sheet has it (mirrored cells are mirrored)
		public static void Cell( this VisualElement element, Sprite gfx, int cell )
		{
			UnityEngine.Sprite sprite = gfx.Unity_Sprite( cell, out bool flip_x, out bool flip_y );

			element.style.backgroundImage = new StyleBackground( sprite );
			element.style.scale           = new Scale( new Vector2( flip_x ? -1.0f : 1.0f, flip_y ? -1.0f : 1.0f ) );
		}

		// The height of a picture of a cell that keeps its shape, for a width (both as parts of the game's picture)
		public static float Shape_Height( Sprite gfx, int cell, float width )
		{
			return( width * SHAPE / gfx.Clamped_Cell( cell ).paspect );
		}

		public static void Place( this VisualElement element, float x, float y )
		{
			element.style.left = Length.Percent( x * 100.0f );
			element.style.top  = Length.Percent( y * 100.0f );
		}

		// A label's line of text: x across and y down the picture (where on the line y is), scale as the game gives it.
		// How it sits across x is the label's style
		public static void Place_Text( this Label label, float x, float y, float scale, UI_Text.Line line )
		{
			label.style.left     = Length.Percent( x * 100.0f );
			label.style.top      = UI_Text.Top( y * 1080.0f, scale, line );
			label.style.fontSize = UI_Text.Font_Size( scale );
		}

		public static void Size( this VisualElement element, float width, float height )
		{
			element.style.width  = Length.Percent( width  * 100.0f );
			element.style.height = Length.Percent( height * 100.0f );
		}

		public static void Tint( this VisualElement element, RGBA clr )
		{
			element.style.unityBackgroundImageTintColor = new Color( Mathf.Clamp01( clr.x ), Mathf.Clamp01( clr.y ),
			                                                         Mathf.Clamp01( clr.z ), Mathf.Clamp01( clr.w ) );
		}

		// About the centre, radians, anticlockwise on the screen (as the game's angles turn a picture)
		public static void Turn( this VisualElement element, float radians )
		{
			element.style.rotate = new Rotate( new Angle( -radians, AngleUnit.Radian ) );
		}

		public static void Show( this VisualElement element, bool shown )
		{
			element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
		}
	}

	// ==============================================================================================================
	// The pictures of one layer, each placed by its centre. Begin, then Next for each thing there is now, then End
	public class UI_Layer
	{
		readonly VisualElement       m_root;
		readonly List<VisualElement> m_pictures = new List<VisualElement>();

		int m_used;

		public UI_Layer( VisualElement root )
		{
			m_root = root;
		}

		public void Begin()
		{
			m_used = 0;
		}

		// The next picture, showing a cell of a sheet. Null once there are as many as the sheet ever showed
		public VisualElement Next( Sprite gfx, int cell )
		{
			if( m_used >= gfx.Get_Num_Frames() )
				return( null );

			if( m_used == m_pictures.Count )
			{
				VisualElement added = new VisualElement() { pickingMode = PickingMode.Ignore };

				added.AddToClassList( "centred" );

				m_root.Add( added );
				m_pictures.Add( added );
			}

			VisualElement picture = m_pictures[ m_used++ ];

			picture.Cell( gfx, cell );
			picture.Show( true );

			return( picture );
		}

		public void End()
		{
			for( int i = m_used; i < m_pictures.Count; i++ )
				m_pictures[ i ].Show( false );
		}
	}
}
