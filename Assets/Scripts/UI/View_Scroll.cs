// --------------------------------------------------------------------------------------------------------------
// A scrolling page of text on the UI (docs/ui-plan.md): Assets/UI/Screens/ScrollPage.uxml, one for each Scroller.
// The lines are labels laid out once; scrolling moves the page they are on.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Scroll : UI_View
	{
		struct Page_Line
		{
			public Label label;
			public float top, foot;		// 0..1 of the screen, below the page's top
			public bool  shown;
		}

		readonly VisualElement m_dim, m_page;
		readonly Page_Line[]   m_lines;

		public View_Scroll( VisualTreeAsset layout, List<Scroller.Line> lines )
		{
			layout.CloneTree( this );

			m_dim  = this.Q( "dim" );
			m_page = this.Q( "page" );

			m_dim.Cell( App.app.m_gfx[ GFX_Black ], 0 );

			List<Page_Line> page = new List<Page_Line>();

			foreach( Scroller.Line line in lines )
			{
				string text = UI_Text.Rich( line.text );

				if( text.Length == 0 )
					continue;

				Label label = new Label( text );

				label.pickingMode = PickingMode.Ignore;
				label.AddToClassList( "iridium-text" );
				label.AddToClassList( "line" );

				float size = UI_Text.Font_Size( line.scale );
				float top  = UI_Text.Top( line.y * 1080.0f, line.scale, UI_Text.Line.Top );

				label.style.top      = top;
				label.style.fontSize = size;

				m_page.Add( label );

				// (twice the font size covers a line, however its letters reach)
				page.Add( new Page_Line { label = label, top = top / 1080.0f, foot = (top + (size * 2.0f)) / 1080.0f, shown = true } );
			}

			m_lines = page.ToArray();
		}

		// The dim's top and height, 0..1 of the screen (no height: none)
		public void Set_Dim( float y, float height )
		{
			m_dim.Show( height > 0.0f );
			m_dim.style.top    = Length.Percent( y * 100.0f );
			m_dim.style.height = Length.Percent( height * 100.0f );
		}

		// Where the page's top is, 0..1 down the screen. Only the lines on the screen are drawn
		public void Set_Position( float y )
		{
			m_page.style.translate = new Translate( 0.0f, y * 1080.0f );

			for( int i=0; i<m_lines.Length; i++ )
			{
				bool shown = ((y + m_lines[ i ].foot) > 0.0f) && ((y + m_lines[ i ].top) < 1.0f);

				if( shown == m_lines[ i ].shown )
					continue;

				m_lines[ i ].shown = shown;
				m_lines[ i ].label.Show( shown );
			}
		}
	}
}
