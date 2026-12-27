// --------------------------------------------------------------------------------------------------------------
// The in game HUD on the UI: one element per sheet, kept in the order they are drawn in, whatever order the game
// fills them in (the upgrade panels are filled before the edge radar, and drawn over it).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine.UIElements;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class UI_Hud : UI_View
	{
		// Bottom first. The task info's text goes over the radar, and the font over everything
		static readonly GFX_Types[] s_order =
		{
			GFX_Overlay_Highlight, GFX_Overlay_Edge,
			GFX_Score, GFX_Lives,
			GFX_Ugd_Cash, GFX_Ugd_Bkg, GFX_Ugd_Progress, GFX_Ugd_Panel, GFX_Ugd_Level, GFX_Ugd_Icons,
			GFX_Ugd_Hilight, GFX_Ugd_Flash,
		};

		const int TASK_AFTER = 2;		// the sheets under the task info

		readonly UI_Quads[] m_sheets = new UI_Quads[ s_order.Length ];
		readonly UI_Quads   m_task   = new UI_Quads();
		readonly UI_Quads   m_text   = new UI_Quads();

		public UI_Hud()
		{
			for( int i=0; i<s_order.Length; i++ )
			{
				if( i == TASK_AFTER )
					Add( m_task );

				m_sheets[ i ] = new UI_Quads();

				Add( m_sheets[ i ] );
			}

			Add( m_text );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Empties the HUD for the frame's frames
		public void Clear_Frame()
		{
			foreach( UI_Quads q in m_sheets )
				q.Clear_Quads();

			m_task.Clear_Quads();
			m_text.Clear_Quads();
		}

		// Shows it this frame
		public void Show_Frame()
		{
			m_shown_frame = UI_Screen.Frame;
			style.opacity = 1.0f;

			BringToFront();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A frame of one of the HUD's sheets
		public void Image( GFX_Types type, int cell, v2d pos, v2d size, float angle, RGBA clr, uint flags )
		{
			int i = System.Array.IndexOf( s_order, type );

			m_sheets[ i ].Image( App.app.m_gfx[ type ], cell, pos, size, angle, clr, flags );
		}

		// The task info's text (top left)
		public UI_Quads Task => m_task;

		// The score, lives and cash text
		public UI_Quads Text => m_text;
	}
}
