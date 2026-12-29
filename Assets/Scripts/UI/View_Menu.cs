// --------------------------------------------------------------------------------------------------------------
// A menu on the UI (docs/ui-plan.md): Assets/UI/Screens/Menu.uxml built once. It shows whichever group of the menu
// (Menu.cs) it is given, placed where the group has put its items; the elements stay, and only what differs is redrawn.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Menu : UI_View
	{
		// One of the items: its button, the value bar on it and its text
		class Slot
		{
			public VisualElement m_button, m_value;
			public Label         m_text;
			public string        m_shown;		// the item's text shown (before its codes are converted)
		}

		readonly VisualElement m_background;
		readonly Label         m_title, m_sub_title;
		readonly Slot[]        m_slots = new Slot[ MenuDefs.MAX_MENU_ITEMS ];

		string m_shown_title, m_shown_sub_title;

		public View_Menu( VisualTreeAsset layout )
		{
			layout.CloneTree( this );

			m_background = this.Q( "background" );
			m_title      = this.Q<Label>( "title" );
			m_sub_title  = this.Q<Label>( "sub-title" );

			VisualElement buttons = this.Q( "buttons" ),
			              values  = this.Q( "values" ),
			              texts   = this.Q( "texts" );

			for( int i = 0; i < m_slots.Length; i++ )
			{
				Slot slot = new Slot();

				slot.m_button = Added( buttons, new VisualElement(), "centred" );
				slot.m_value  = Added( values,  new VisualElement(), "centred" );

				slot.m_text = Added( texts, new Label(), "iridium-text" );
				slot.m_text.AddToClassList( "menu-text" );

				m_slots[ i ] = slot;
			}
		}

		static T Added<T>( VisualElement parent, T element, string style_class ) where T : VisualElement
		{
			element.pickingMode = PickingMode.Ignore;
			element.AddToClassList( style_class );

			parent.Add( element );

			return( element );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// This frame's group, as Menu_Group.Place left it. off: how far it has slid
		public void Set( Menu_Group group, v2d off )
		{
			v2d centre = group.Centre( off );

			// Background
			m_background.Show( group.m_gfx != null );

			if( group.m_gfx != null )
			{
				m_background.Cell( group.m_gfx, (int)group.m_cell );
				m_background.Place( centre.x, centre.y );
				m_background.Size( group.m_size.x, group.m_size.y );
			}

			// Title and the line under it
			Text( m_title,     ref m_shown_title,     (group.m_font != null) && (group.m_scale     > 0.0f) ? group.m_title    : null,
			      centre.x, centre.y, group.m_scale );

			Text( m_sub_title, ref m_shown_sub_title, (group.m_font != null) && (group.m_sub_scale > 0.0f) ? group.m_sub_text : null,
			      centre.x, centre.y + (group.m_scale * 0.7f), group.m_sub_scale );

			// Items
			for( int i = 0; i < m_slots.Length; i++ )
				Item( m_slots[ i ], group.m_items[ i ], i == group.m_index );
		}

		static void Item( Slot slot, Menu_Item item, bool selected )
		{
			bool button = (item != null) && (item.m_gfx != null),
			     value  = (item != null) && (item.m_value_gfx != null);

			slot.m_button.Show( button );
			slot.m_value .Show( value );

			if( item == null )
			{
				slot.m_text.Show( false );
				return;
			}

			// The item's middle on the screen
			v2d p = item.m_osp;

			if( button )
			{
				slot.m_button.Cell( item.m_gfx, (int)item.m_cell );
				slot.m_button.Place( p.x, p.y );
				slot.m_button.Size( item.m_size.x, item.m_size.y * 2.0f );
			}

			if( value )
			{
				slot.m_value.Cell( item.m_value_gfx, unchecked( (int)item.m_value_cell ) );
				slot.m_value.Place( p.x, p.y + (item.m_size.y * 0.25f) );
				slot.m_value.Size( item.m_size.x, item.m_size.y * 0.25f );
				slot.m_value.style.opacity = selected ? 1.0f : 0.25f;
			}

			// The text stands half the button's offset to the right of it
			Text( slot.m_text, ref slot.m_shown, (item.m_font != null) ? item.m_text : null,
			      p.x + (item.m_offset * 0.5f), p.y, item.m_scale );

			slot.m_text.style.opacity = selected ? 1.0f : 0.5f;
		}

		// x, y: the middle of the line. No text: hidden
		static void Text( Label label, ref string shown, string text, float x, float y, float scale )
		{
			label.Show( text != null );

			if( text == null )
				return;

			if( text != shown )
			{
				shown      = text;
				label.text = UI_Text.Rich( text );
			}

			label.Place_Text( x, y, scale, UI_Text.Line.Cap_Centre );
		}
	}
}
