// --------------------------------------------------------------------------------------------------------------
// The score and time tables on the UI (docs/ui-plan.md): Assets/UI/Screens/Hiscores.uxml built once, with only the
// rows that fit the screen, refilled as the list scrolls (App.Hiscores.cs says what each shows).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.UIElements;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Hiscores : UI_View
	{
		// The most rows on the screen at once, part rows too
		public const int ROWS = 13;

		const float FOOT       = 180.0f / 1080.0f;		// the header art's foot, where the rows are cut off (Hiscores.uss)
		const float HEAD_SCALE = 0.04f;					// only for the columns' character widths
		const float ROW_SCALE  = 0.07f;

		struct Row
		{
			public VisualElement element;
			public Label         rank, level, score, time, name;
		}

		readonly VisualElement m_rows;
		readonly Label         m_mode, m_kind, m_head_level, m_head_score, m_head_time;
		readonly Row[]         m_row = new Row[ ROWS ];

		public View_Hiscores( VisualTreeAsset layout )
		{
			layout.CloneTree( this );

			this.Q( "dim" ).Cell( App.app.m_gfx[ GFX_Black ], 0 );

			Sprite        top    = App.app.m_gfx[ GFX_High_Score_Top ];
			VisualElement header = this.Q( "header" );

			header.Cell( top, 0 );
			header.style.height = Length.Percent( UI_Pictures.Shape_Height( top, 0, 1.0f ) * 100.0f );

			m_mode       = this.Q<Label>( "mode" );
			m_kind       = this.Q<Label>( "kind" );
			m_head_level = this.Q<Label>( "head-level" );
			m_head_score = this.Q<Label>( "head-score" );
			m_head_time  = this.Q<Label>( "head-time" );
			m_rows       = this.Q( "rows" );

			// The column titles stand in the columns' fixed width
			Fixed( this.Q<Label>( "head-rank" ), "Rank" );
			Fixed( m_head_level, "Level" );
			Fixed( m_head_score, "Score" );
			Fixed( m_head_time,  "Time" );
			this.Q<Label>( "head-name" ).text = "Name";

			for( int i=0; i<ROWS; i++ )
			{
				Row row;

				row.element = new VisualElement();
				row.element.pickingMode = PickingMode.Ignore;
				row.element.AddToClassList( "row" );
				m_rows.Add( row.element );

				row.rank  = Cell_Label( row.element, "rank" );
				row.level = Cell_Label( row.element, "level" );
				row.score = Cell_Label( row.element, "score" );
				row.time  = Cell_Label( row.element, "time" );
				row.name  = Cell_Label( row.element, "name" );

				// (a name is shown as it is, whatever it holds)
				row.name.enableRichText = false;

				m_row[ i ] = row;
			}
		}

		static Label Cell_Label( VisualElement parent, string column )
		{
			Label label = new Label();

			label.pickingMode = PickingMode.Ignore;
			label.AddToClassList( "iridium-text" );
			label.AddToClassList( "cell" );
			label.AddToClassList( column );
			parent.Add( label );

			return( label );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The table's name, on the header art
		public void Set_Table( string mode, string kind )
		{
			m_mode.text = mode;
			m_kind.text = kind;
		}

		// times: a speed run's two columns, not a score table's three
		public void Set_Columns( bool times )
		{
			m_head_level.Show( !times );
			m_head_score.Show( !times );
			m_head_time .Show( times );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The first row to fill: top is the first of all's height (0..1 down the screen), step the rows' spacing
		public int First_Row( float top, float step )
		{
			return( Mathf.Max( 0, Mathf.FloorToInt( (FOOT - top) / step ) - 1 ) );
		}

		public void Hide_Row( int slot )
		{
			m_row[ slot ].element.Show( false );
		}

		// y: the row's height on the screen, 0..1
		public void Score_Row( int slot, float y, string rank, string level, string score, string name )
		{
			Row row = Place_Row( slot, y, rank, name );

			row.level.Show( true );
			row.score.Show( true );
			row.time .Show( false );

			Fixed( row.level, level );
			Fixed( row.score, score );
		}

		public void Time_Row( int slot, float y, string rank, string time, string name )
		{
			Row row = Place_Row( slot, y, rank, name );

			row.level.Show( false );
			row.score.Show( false );
			row.time .Show( true );

			Fixed( row.time, time );
		}

		Row Place_Row( int slot, float y, string rank, string name )
		{
			Row row = m_row[ slot ];

			row.element.Show( true );
			row.element.style.top = (y - FOOT) * 1080.0f;

			row.rank.text = rank;
			row.name.text = name;

			return( row );
		}

		// A column of figures' text, marked up only when it differs
		static void Fixed( Label label, string text )
		{
			if( string.Equals( label.userData as string, text ) )
				return;

			label.userData = text;
			label.text     = UI_Text.Fixed( UI_Text.Rich( text ) );
		}
	}
}
