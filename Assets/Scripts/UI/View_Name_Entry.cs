// --------------------------------------------------------------------------------------------------------------
// The name entry's letters and text on the UI (docs/ui-plan.md): Assets/UI/Screens/NameEntry.uxml built once. The
// background art and the fireworks are behind it (Screen_Pictures), and App.Hiscores.cs has the letter grid.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Name_Entry : UI_View
	{
		readonly VisualElement m_keys, m_highlight;
		readonly Label         m_ranking, m_name;

		Sprite m_shown;		// the highlight's picture

		public View_Name_Entry( VisualTreeAsset layout )
		{
			layout.CloneTree( this );

			m_keys      = this.Q( "keys" );
			m_highlight = this.Q( "highlight" );
			m_ranking   = this.Q<Label>( "ranking" );
			m_name      = this.Q<Label>( "entered" );
		}

		// A key of the grid, its letter (or word) centred at (x, y), 0..1 of the screen; scale as the game gives it
		public void Add_Key( float x, float y, string letter, float scale )
		{
			Label label = new Label( UI_Text.Rich( letter ) );

			label.pickingMode = PickingMode.Ignore;
			label.AddToClassList( "iridium-text" );
			label.AddToClassList( "entry-text" );

			label.Place_Text( x, y, scale, UI_Text.Line.Cap_Centre );

			m_keys.Add( label );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Ranking( string text )
		{
			m_ranking.text = text;
		}

		public void Set_Highlight( Sprite gfx, v2d centre, v2d size )
		{
			if( gfx != m_shown )
			{
				m_shown = gfx;
				m_highlight.Cell( gfx, 0 );
			}

			m_highlight.Place( centre.x, centre.y );
			m_highlight.Size( size.x, size.y );
		}

		public void Set_Name( string name )
		{
			m_name.text = name;
		}
	}
}
