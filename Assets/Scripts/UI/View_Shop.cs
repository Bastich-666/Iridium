// --------------------------------------------------------------------------------------------------------------
// The shop's details on the UI (docs/ui-plan.md): Assets/UI/Screens/Shop.uxml built once. It shows the upgrade or
// the save slot the menu has chosen (App.Shop.cs); the menu itself is View_Menu, over this.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.UIElements;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Shop : UI_View
	{
		// What stands beside the upgrade's picture
		public enum Offer
		{
			Not_Fitted,		// a weapon the one in use replaces
			Buy,			// its next level and what that costs
			Full,			// nothing left to buy
			Later,			// its next level comes at a later level of the game
		}

		const float ICON_WIDTH  = 0.35f;
		const float LEVEL_WIDTH = 0.15f;
		const int   MAX_LINES   = 8;		// as Shop.uss
		const int   MAX_ROWS    = 6;

		static readonly string[] SAVE_TEXT = { "Save your game progress", "This including score, lives, money,",
		                                       "credits and weapon configuration settings" };

		readonly VisualElement m_shop, m_upgrade, m_save, m_icon, m_level;
		readonly Label         m_title, m_cost_head, m_cost, m_full, m_not_available, m_empty;
		readonly Label[]       m_lines  = new Label[ MAX_LINES ];
		readonly Label[]       m_names  = new Label[ MAX_ROWS ];
		readonly Label[]       m_values = new Label[ MAX_ROWS ];

		int m_icon_cell = -1, m_level_cell = -1;
		int m_rows, m_speed = -1;

		public View_Shop( VisualTreeAsset layout )
		{
			layout.CloneTree( this );

			m_shop          = this.Q( "shop" );
			m_upgrade       = this.Q( "upgrade" );
			m_save          = this.Q( "save" );
			m_icon          = this.Q( "icon" );
			m_level         = this.Q( "level" );
			m_title         = this.Q<Label>( "title" );
			m_cost_head     = this.Q<Label>( "cost-head" );
			m_cost          = this.Q<Label>( "cost" );
			m_full          = this.Q<Label>( "full" );
			m_not_available = this.Q<Label>( "not-available" );
			m_empty         = this.Q<Label>( "empty" );

			for( int i=0; i<MAX_LINES; i++ )
				m_lines[ i ] = this.Q<Label>( "desc-line-" + i );

			for( int i=0; i<MAX_ROWS; i++ )
			{
				m_names [ i ] = this.Q<Label>( "row-name-"  + i );
				m_values[ i ] = this.Q<Label>( "row-value-" + i );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// opacity: everything fades as the menu slides
		public void Fade( float opacity )
		{
			m_shop.style.opacity = Mathf.Clamp01( opacity );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// An upgrade. level: the lamps' cell (Buy, Full, Later). cost, affordable: with Buy
		public void Set_Upgrade( int icon, string name, string[] description, uint lines, Offer offer, int level,
		                         uint cost = 0, bool affordable = false )
		{
			m_upgrade.Show( true );
			m_save.Show( false );

			if( icon != m_icon_cell )
			{
				m_icon_cell = icon;
				Picture( m_icon, App.app.m_gfx[ GFX_Ugd_Icons ], icon, ICON_WIDTH );
			}

			Text( m_title, name );

			m_not_available.Show( offer == Offer.Not_Fitted );
			m_full         .Show( offer == Offer.Full );
			m_cost_head    .Show( (offer == Offer.Buy) || (offer == Offer.Later) );
			m_cost         .Show( (offer == Offer.Buy) || (offer == Offer.Later) );
			m_level        .Show( offer != Offer.Not_Fitted );

			if( offer == Offer.Buy )
			{
				Text( m_cost_head, "Upgrade Cost" );
				Text( m_cost, ((int)cost).ToString() );
				m_cost.style.color = affordable ? (Color)new Color32( 50, 255, 50, 255 ) : (Color)new Color32( 255, 50, 50, 255 );
			}
			else if( offer == Offer.Later )
			{
				Text( m_cost_head, "Unavailable" );
				Text( m_cost, "Current Level" );
				m_cost.style.color = (Color)new Color32( 255, 50, 0, 255 );
			}

			if( offer != Offer.Not_Fitted )
			{
				// (the lamps of a full upgrade stand a little higher)
				m_level.style.top = Length.Percent( (offer == Offer.Full) ? 60.0f : 65.0f );

				if( level != m_level_cell )
				{
					m_level_cell = level;
					Picture( m_level, App.app.m_gfx[ GFX_Shop_Levels ], level, LEVEL_WIDTH );
				}
			}

			Lines( description, (int)lines );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The save slots' side: then Row for each figure of the chosen slot (none for Set_Empty), then End_Save
		public void Begin_Save( bool speed_run )
		{
			m_upgrade.Show( false );
			m_save.Show( true );
			m_empty.Show( false );

			int speed = speed_run ? 1 : 0;

			if( speed != m_speed )
			{
				m_speed = speed;

				for( int i=0; i<MAX_ROWS; i++ )
				{
					Row_Class( m_names [ i ], i, speed_run );
					Row_Class( m_values[ i ], i, speed_run );
				}
			}

			m_rows = 0;

			Lines( SAVE_TEXT, SAVE_TEXT.Length );
		}

		static void Row_Class( Label label, int row, bool speed_run )
		{
			label.EnableInClassList( "speed-row",        speed_run );
			label.EnableInClassList( "speed-row-" + row, speed_run );
			label.EnableInClassList( "score-row",        !speed_run );
			label.EnableInClassList( "score-row-" + row, !speed_run );
		}

		public void Row( string name, string value )
		{
			if( m_rows >= MAX_ROWS )
				return;

			Text( m_names [ m_rows ], name );
			Text( m_values[ m_rows ], value );

			m_rows++;
		}

		// The chosen slot holds nothing
		public void Set_Empty()
		{
			m_empty.Show( true );
		}

		public void End_Save()
		{
			for( int i=0; i<MAX_ROWS; i++ )
			{
				m_names [ i ].Show( i < m_rows );
				m_values[ i ].Show( i < m_rows );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Lines( string[] text, int count )
		{
			for( int i=0; i<MAX_LINES; i++ )
			{
				bool shown = (i < count) && (text != null) && (i < text.Length);

				m_lines[ i ].Show( shown );

				if( shown )
					Text( m_lines[ i ], text[ i ] );
			}
		}

		// A label's text, its codes converted only when it differs
		static void Text( Label label, string text )
		{
			if( !ReferenceEquals( label.userData, null ) && string.Equals( (string)label.userData, text ) )
				return;

			label.userData = text;
			label.text     = UI_Text.Rich( text );
		}

		static void Picture( VisualElement element, Sprite gfx, int cell, float width )
		{
			element.Cell( gfx, cell );
			element.style.height = Length.Percent( UI_Pictures.Shape_Height( gfx, cell, width ) * 100.0f );
		}
	}
}
