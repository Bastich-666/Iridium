// --------------------------------------------------------------------------------------------------------------
// Port of Menu.h / Menu.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Generic menu system
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.SFX_Types;

namespace Iridium
{
	public static class MenuDefs
	{
		public const uint GI_None         = 0xffffffff;
		public const uint GI_Back         = 0xfffffffe;

		public const int  MAX_MENU_ITEMS  = 16;
		public const int  MAX_MENU_STACK  = 8;
		public const int  MAX_MENU_GROUPS = 16;
	}

	// ==============================================================================================================
	public class Menu_Item
	{
		protected uint   m_value;

		public uint       m_id;
		public v2d        m_size;
		public float      m_offset;
		public Sprite     m_font;
		public string     m_text;
		public float      m_scale;
		public Sprite     m_gfx;
		public uint       m_cell;

		public uint       m_group;
		public uint       m_range;
		public uint       m_min;

		public uint       m_dik;

		public Sprite     m_value_gfx;
		public uint       m_value_cell;

		public Menu_Group m_parent;

		public v2d        m_osp;

		public Menu_Item()
		{
			m_id         = 0xffffffff;
			m_size       = new v2d(0,0);
			m_offset     = 0.0f;
			m_font       = null;
			m_text       = null;
			m_scale      = 0.0f;
			m_gfx        = null;
			m_cell       = 0;

			m_group      = 0xffffffff;
			m_value      =
			m_range      = 0;

			// NOTE: m_min is not initialised in the original (Setup always sets it)
			m_min        = 0;

			m_dik        = 0;

			m_value_gfx  = null;
			m_value_cell = 0;

			m_parent     = null;

			m_osp        = new v2d(0,0);
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Value( int value, int range )
		{
			m_value = (uint)value;
			m_range = (uint)range;

			if( m_value_gfx != null )
			{
				// ORIGINAL BUG: a range of 0 (the music track items until Setup_Music_Track sets the track count)
				// divides by zero. The cell is reset before it is ever rendered.
				float pcnt = (float)(m_value + m_min) / (float)(m_range);
				float max  = (float)m_value_gfx.Get_Num_Cells();

				m_value_cell = unchecked( (uint)(long)(pcnt * (max - m_min)) );
			}
			else
			{
				m_value_cell = 0;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Get_Value()
		{
			return( m_value );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( uint id, v2d size, Sprite font, string txt, float scale, Sprite sprite, uint cell, uint group, uint value, uint range, uint min, Sprite value_gfx, uint dik, float offset = 0.0f )
		{
			m_id         = id;
			m_offset     = offset;
			m_size       = size;
			m_font       = font;
			m_text       = txt;
			m_scale      = scale;
			m_gfx        = sprite;
			m_cell       = cell;

			m_group      = group;
			m_value_gfx  = value_gfx;
			m_min        = min;
			Set_Value( (int)value, (int)range );

			m_dik        = dik;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Render( bool selected, v2d pos )
		{
			int  f;
			RGBA clr;
			v2d  p, sz;

			m_cell = selected ? 0u : 1u;

			if( m_gfx != null )
			{
				f = m_gfx.Add_Frame();
				p = pos - new v2d(m_offset,0.0f);
				m_gfx.Set_Frame(f, (int)m_cell, p, new v2d(m_size.x, m_size.y*2.0f), 0.0f, RGBA.WHITE, S_Centre );

				m_osp = p;
			}

			if( m_value_gfx != null )
			{
				clr = selected ? RGBA.WHITE : new RGBA( 1.0f, 1.0f, 1.0f, 0.25f );
				f = m_value_gfx.Add_Frame();
				p = pos + new v2d( -m_offset, m_size.y * 0.25f );
				sz = new v2d( m_size.x, m_size.y*0.25f );
				m_value_gfx.Set_Frame(f, (int)m_value_cell, p, sz, 0.0f, clr, S_Centre );
			}

			if( (m_font != null) && (m_text != null) )
			{
				clr = selected ? RGBA.WHITE : new RGBA( 1.0f, 1.0f, 1.0f, 0.5f );
				p = pos - (m_size*0.5f);
				p -= new v2d(m_offset*0.5f,0.0f);
				m_font.String(p, m_size, m_scale, clr, S_Centre|S_Format, m_text);
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual bool Update( Menu_Controller menu, bool selected, Game_Window window, uint controls )
		{
			App   app     = App.app;
			bool  changed = false;
			float tscale  = window.Get_Time_Scale();

			// Keyboard activated
			if( m_dik > 1 )
			{
				Key_States kb = window.Get_Input().Get_Keyboard();

				if( (kb != null) && kb.m_key[ m_dik ].Pressed() )
				{
					selected  = true;
					controls |= Controls.MC_Select;

					app.Play( SFX_Menu_Select, 1.0f );
				}
			}

			// Mouse activated
			Mouse_State dxm = window.Get_Input().Get_Mouse();

			if( dxm != null )
			{
				v2d pos = new v2d( dxm.m_pos.x, dxm.m_pos.y );

				if( Over( pos ) )
				{
					if( m_range == 0 )
					{
						if( dxm.m_button[0].Pressed() )
						{
							selected  = true;
							controls |= Controls.MC_Select;

							app.Play( SFX_Menu_Select, 1.0f );
						}
					}
					else
					{
						if( Math.Abs( dxm.m_vec.z ) >= 50.0f )
						{
							selected  = true;

							if( dxm.m_vec.z < 0.0f )
								controls |= Controls.MC_Left;
							else
								controls |= Controls.MC_Right;
						}

						if( dxm.m_button[0].Pressed() )
						{
							if( dxm.m_pos.x > m_osp.x )
								controls |= Controls.MC_Right;
							else
								controls |= Controls.MC_Left;

							selected  = true;
							app.Play( SFX_Menu_Select, 1.0f );
						}
					}
				}
			}

			if( selected )
			{
				m_cell = 0;

				// Change item value
				if( m_range > 0 )
				{
					if( (controls & Controls.MC_Left) != 0 )
					{
						if( m_value > 0 )
						{
							m_value -= 1;
							changed  = true;

							menu.m_value_change = true;
						}
					}

					if( (controls & Controls.MC_Right) != 0 )
					{
						if( m_value < (m_range-1) )
						{
							m_value += 1;
							changed  = true;

							menu.m_value_change = true;
						}
					}

					if( m_value_gfx != null )
					{
						Set_Value( (int)m_value, (int)m_range );
					}
				}

				// Selected
				if( (controls & Controls.MC_Select) != 0 )
				{
					if( m_group != 0xffffffff )
					{
						// Menu chnge or simple itrem selection
						if( m_group != 0xffffffff )
							menu.Change_Menu( m_group );
					}

					app.Play( SFX_Menu_Select, 1.0f );

					menu.m_selected = true;

					changed = true;
				}
			}
			else
			{
				m_cell = 1;
			}

			return( changed );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Text( string txt )
		{
			m_text = txt;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Over( v2d pos )
		{
			v2d p = m_osp - (m_size * 0.5f);

			if( Point_In_Box( pos, p, m_size ) )
				return( true );

			return( false );
		}
	}

	// ==============================================================================================================
	public class Menu_Group
	{
		public uint        m_id, m_last;

		public v2d         m_pos, m_size, m_toffset;
		public Sprite      m_font;
		public string      m_title;
		public float       m_scale;
		public string      m_sub_text;
		public float       m_sub_scale;

		public Sprite      m_gfx;
		public uint        m_cell;

		public uint        m_index;
		public Menu_Item[] m_items = new Menu_Item[ MenuDefs.MAX_MENU_ITEMS ];
		public bool[]      m_free  = new bool     [ MenuDefs.MAX_MENU_ITEMS ];

		public bool        m_slide_down;

		public Menu_Group()
		{
			m_id        = 0xffffffff;
			m_last      = 0;

			m_pos       = new v2d(0,0);
			m_size      = new v2d(0,0);
			m_font      = null;
			m_scale     = 0.0f;
			m_sub_scale = 0.0f;

			// char arrays in the original (never NULL)
			m_title     = "";
			m_sub_text  = "";

			m_gfx   = null;
			m_cell  = 0;

			m_index = 0;

			for( uint i=0; i<MenuDefs.MAX_MENU_ITEMS; i++ )
			{
				m_items[ i ] = null;
				m_free [ i ] = true;
			}

			m_slide_down = true;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( v2d pos, v2d size, Sprite font, string txt, float scale, string sub_txt, float sub_scale, Sprite gfx, uint cell, v2d toffset, bool vbounce )
		{
			m_pos        = pos;
			m_size       = size;
			m_toffset    = toffset;
			m_font       = font;
			m_title      = txt;
			m_scale      = scale;
			m_sub_text   = sub_txt;
			m_sub_scale  = sub_scale;
			m_gfx        = gfx;
			m_cell       = cell;
			m_slide_down = vbounce;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render( v2d pos )
		{
			int  f;
			uint i;
			v2d  p = pos + m_pos + (m_size*0.5f) - m_toffset;

			if( m_gfx != null )
			{
				f = m_gfx.Add_Frame();
				m_gfx.Set_Frame(f, (int)m_cell, p, m_size, 0.0f, RGBA.WHITE, S_Centre );
//				p.y += m_size.y;
			}

			if( m_font != null )
			{
				if( (m_title != null) && (m_scale > 0.0f) )
					m_font.String(pos + m_pos - m_toffset, m_size, m_scale, RGBA.WHITE, S_Centre|S_Format, m_title);

				if( (m_sub_text != null) && (m_sub_scale > 0.0f) )
					m_font.String(pos + m_pos - m_toffset + new v2d(0,m_scale*0.7f), m_size, m_sub_scale, RGBA.WHITE, S_Centre|S_Format, m_sub_text);
			}

			p = pos + m_pos + (m_size*0.5f) + new v2d(0, m_size.y);

			for( i=0; i<MenuDefs.MAX_MENU_ITEMS; i++ )
			{
				if( m_items[ i ] != null )
				{
					m_items[ i ].Render( (i == m_index) ? true : false, p );

					p.y += m_items[ i ].m_size.y;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Update( Menu_Controller menu, Game_Window window, uint controls )
		{
			App   app = App.app;
			uint  i, id  = 0xffffffff;
			float tscale = window.Get_Time_Scale();

			for( i=0, id=0xffffffff; i<MenuDefs.MAX_MENU_ITEMS; i++ )
			{
				if( m_items[ i ] != null )
				{
					if( i == m_index )
					{
						if( m_items[i].Update( menu, true, window, controls ) )
						{
							id = m_items[i].m_id;
						}
					}
					else
					{
						m_items[ i ].Update( menu, false, window, controls );
					}
				}
			}

			if( (controls & Controls.MC_Up) != 0 )
			{
				if( m_index > 0 )
				{
					m_index--;
				}
				else
				{
					m_index = MenuDefs.MAX_MENU_ITEMS;

					while( (m_index > 0) && (m_items[ --m_index ] == null) );
				}

				m_last = m_index;

				app.Play( SFX_Menu_Move, 1.0f );
			}

			if( (controls & Controls.MC_Down) != 0 )
			{
				m_index++;

				// ORIGINAL BUG: reads m_items[ MAX_MENU_ITEMS ] (past the array) on a full group. No group is full.
				if( (m_index >= MenuDefs.MAX_MENU_ITEMS) || (m_items[ m_index ] == null) )
					m_index = 0;

				m_last = m_index;

				app.Play( SFX_Menu_Move, 1.0f );
			}

			// back button
			if( (controls & Controls.MC_Back) != 0 )
				if( menu.Pop() )
				{
					app.Play( SFX_Menu_Select, 1.0f );

					menu.m_menu_change = true;
					menu.m_pop_menu    = true;
				}

			// Mouse support
			Mouse_State dxm = app.m_window.Get_Input().Get_Mouse();

			if( dxm != null )
			{
				v2d pos = new v2d( dxm.m_pos.x, dxm.m_pos.y );

				for( i=0; i<MenuDefs.MAX_MENU_ITEMS; i++ )
					if( m_items[ i ] != null )
						if( m_items[i].Over( pos ) )
							m_index = i;
			}

			return(id);
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Menu_Item Add( uint id, v2d size, Sprite font, string txt, float scale, Sprite gfx, uint cell, uint group, uint value, uint range, uint min, Sprite value_gfx, uint dik, float offset = 0.0f )
		{
			Menu_Item item = new Menu_Item();

			item.Setup( id, size, font, txt, scale, gfx, cell, group, value, range, min, value_gfx, dik, offset );

			if( Add( item, true ) )
				return( item );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Add( Menu_Item item, bool free_item )
		{
			for( uint i = 0; i<MenuDefs.MAX_MENU_ITEMS; i++ )
			{
				if( m_items[i] == null )
				{
					m_index = 0;

					m_items[i] = item;
					m_free [i] = free_item;

					m_items[i].m_parent = this;

					return( true );
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Menu_Item Get( uint id )
		{
			for( uint i=0; i<MenuDefs.MAX_MENU_ITEMS; i++ )
				if( m_items[i] != null )
					if( m_items[i].m_id == id )
						return( m_items[i] );

			return( null );
		}
	}

	// ==============================================================================================================
	public class Menu_Controller
	{
		public uint         m_index, m_last;
		public Menu_Group[] m_groups = new Menu_Group[ MenuDefs.MAX_MENU_GROUPS ];

		public uint         m_insert;
		public uint[]       m_stack = new uint[ MenuDefs.MAX_MENU_STACK ];

		public bool         m_moving;
		public float        m_sin;
		public Timer        m_timer = new Timer();
		public uint         m_next;
		public bool         m_flush;
		public v2d          m_off;

		public bool         m_selected,
		                    m_value_change,
		                    m_menu_change,
		                    m_pop_menu;

		public Menu_Controller()
		{
			uint i;

			m_index        =
			m_last         = 0;
			m_insert       = 0;

			for( i=0; i<MenuDefs.MAX_MENU_GROUPS; i++ )
				m_groups[ i ] = null;

			for( i=0; i<MenuDefs.MAX_MENU_STACK; i++ )
				m_stack[ i ] = 0;

			m_moving       = false;
			m_sin          = 0.0f;

			m_timer.Reset();

			m_next         = 0xffffffff;
			m_flush        = false;
			m_off          = new v2d(0,0);

			m_selected     =
			m_value_change =
			m_menu_change  =
			m_pop_menu     = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			App         app   = App.app;
			Input_Devices       input = app.m_window.Get_Input();
			Key_States kb    = (input != null) ? input.Get_Keyboard() : null;
			Menu_Group  mg    = (m_index < MenuDefs.MAX_MENU_GROUPS) ? m_groups[ m_index ] : null;

			if( (kb != null) && (kb.m_key[ DIK.DIK_LSHIFT ].Held() > 0) )
			{
				return;
			}

			m_off = new v2d(0,0);
			float s;

			if( m_moving )
			{
				if( m_timer.Expired() )
				{
					// If menu was moving off
					if( m_sin == 0.0f )
					{
						Select( m_next, m_flush );
						Menu_On();

						// NOTE: mg is the group from before the Select
						if( mg.m_slide_down )
							m_off = new v2d(0,10);
						else
							m_off = new v2d(-10,0);
					}

					// Moved into view
					else
					{
						m_moving = false;
					}
				}
				else
				{
					// On
					if( m_sin < 0.0f )
					{
						s = (float)Math.Sin( -D90 * m_timer.Percent_Elapsed() ) + 1.0f;

						if( mg.m_slide_down )
							m_off = new v2d(0, s*0.65f );
						else
							m_off = new v2d(s*-0.9f, 0 );
					}

					// Off
					else
					{
						if( mg.m_slide_down )
						{
							s     = (float)Math.Sin( -D90 * m_timer.Percent_Remaining() ) + 1.0f;
							m_off = new v2d( 0, s*0.65f );
						}
						else
						{
							s = (float)Math.Sin( -D90 * m_timer.Percent_Elapsed() ) + 1.0f;
							m_off    = new v2d( s*-0.9f, 0 );
							m_off.x += 0.9f;

						}
					}

					if( !mg.m_slide_down && m_pop_menu )
						m_off.x = -m_off.x;
				}
			}

			if( m_index < MenuDefs.MAX_MENU_GROUPS )
				mg.Render( m_off );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Update( Game_Window window, uint controls )
		{
			if( m_moving )
				return( 0xffffffff );

			uint id = 0xffffffff;

			m_selected     = false;
			m_value_change = false;
			m_menu_change  = false;
			m_pop_menu     = false;

			if( m_index < MenuDefs.MAX_MENU_GROUPS )
				id = m_groups[ m_index ].Update( this, window, controls );

			return( id );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Menu_Group Add( v2d pos, v2d size, Sprite font, string txt, float scale, string sub_txt, float sub_scale, Sprite gfx, uint cell )
		{
			return( Add( pos, size, font, txt, scale, sub_txt, sub_scale, gfx, cell, new v2d(0,0), true ) );
		}

		public Menu_Group Add( v2d pos, v2d size, Sprite font, string txt, float scale, string sub_txt, float sub_scale, Sprite gfx, uint cell, v2d toffset, bool vbounce = true )
		{
			Menu_Group group = new Menu_Group();

			group.Setup( pos, size, font, txt, scale, sub_txt, sub_scale, gfx, cell, toffset, vbounce );

			if( Add( group ) )
				return( group );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Add( Menu_Group group )
		{
			for( uint i=0; i<MenuDefs.MAX_MENU_GROUPS; i++ )
			{
				if( m_groups[i] == null )
				{
					m_groups[i]      = group;
					m_groups[i].m_id = i;

					return( true );
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Select( uint group, bool flush )
		{
			Menu_Group mg;

			if( group < MenuDefs.MAX_MENU_GROUPS )
			{
				m_last      = m_index;
				m_index     = group;
				mg          = m_groups[ m_index ];

				if( flush )
				{
					mg.m_index = 0;
					mg.m_last  = 0;
				}
				else
				{
					if( mg.m_items[mg.m_last].m_group != MenuDefs.GI_Back )
						mg.m_index = mg.m_last;
					else
						mg.m_index = 0;
				}
			}

			if( flush )
				m_insert = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Menu_Item Get( uint id )
		{
			// Find active gadget
			if( id == 0xffffffff )
			{
				Menu_Group g = m_groups[ m_index ];
				uint       i = g.m_index;

				return( g.m_items[ i ] );
			}

			// Find requested gadget
			Menu_Item find = null;

			// Try current menu
			if( m_index < MenuDefs.MAX_MENU_GROUPS )
				find = m_groups[ m_index ].Get( id );

			if( find != null )
				return( find );

			// Try all groups
			if( find == null )
			{
				for( uint i=0; i<MenuDefs.MAX_MENU_GROUPS; i++ )
				{
					if( m_groups[i] != null )
					{
						find = m_groups[i].Get( id );

						if( find != null )
						{
							return( find );
						}
					}
				}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Push( uint new_index )
		{
			if( m_insert < MenuDefs.MAX_MENU_STACK )
			{
				m_stack[ m_insert++ ] = m_index;

				Next_Menu( new_index, false );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Pop()
		{
			if( m_insert > 0 )
			{
				Next_Menu( m_stack[ --m_insert ], false );
				return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Menu_On()
		{
			m_moving = true;
			m_sin    = -D90;
			m_timer.Set_Seconds( 0.25f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Menu_Off()
		{
			m_moving = true;
			m_sin    = 0.0f;
			m_timer.Set_Seconds( 0.25f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Next_Menu( uint group, bool flush )
		{
			m_next  = group;
			m_flush = flush;

			Menu_Off();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Menu_Group Current()
		{
			if( m_index >= MenuDefs.MAX_MENU_GROUPS )
				return( null );

			return( m_groups[ m_index ] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Change_Menu( uint group )
		{
			// Back a menu or change menu?
			if( group == MenuDefs.GI_Back )
			{
				Pop();
				m_pop_menu = true;
			}
			else
			{
				Push( group );
				m_pop_menu = false;
			}

			m_menu_change = true;
		}
	}
}
