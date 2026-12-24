// --------------------------------------------------------------------------------------------------------------
// The console's window: its own UI Toolkit panel above everything else, in the Audiowide font. Dragged by its
// title bar. Holding the right mouse button turns the title bar into a menu bar in the Amiga style: move to a
// menu's name for its items and let go over one to pick it.
//
// The panel is laid out 1080 high and scales with the screen's height. Positions are worked out here, so hit
// testing needs no UI events.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DevTools
{
	// ==============================================================================================================
	public sealed class DevConsoleView : IDisposable
	{
		const float HEIGHT  = 1080.0f;
		const float WIDTH   = 1350.0f;
		const float TITLE_H = 44.0f;
		const float ROW_H   = 26.0f;
		const float INPUT_H = 44.0f;
		const float MENU_W  = 180.0f;
		const float ITEM_W  = 280.0f;
		const float ITEM_H  = 36.0f;
		const float COLUMN  = 130.0f;		// what a tab moves to
		const float PAD     = 14.0f;

		static readonly Color TITLE  = new Color( 0.0f, 0.3f, 0.75f );
		static readonly Color CLIENT = new Color( 0.0f, 0.0f, 0.0f, 0.82f );
		static readonly Color PAPER  = new Color( 0.92f, 0.92f, 0.92f );
		static readonly Color INK    = Color.black;

		readonly DevConsole m_console;

		UIDocument    m_document;
		PanelSettings m_settings;
		Font          m_font;

		VisualElement m_window, m_menu_bar, m_menu_list, m_fps_box;
		Label         m_title_fps, m_input, m_fps;
		readonly Label[] m_rows = new Label[ DevConsole.Rows ];

		Vector2 m_pos;
		Vector2 m_grab;
		bool    m_dragging, m_menu, m_left_was, m_right_was;
		int     m_open = -1;		// the menu showing its items
		int     m_item = -1;		// the item under the pointer

		public Vector2       Position  => m_pos;
		public bool          Menu_Held => m_menu;
		public PanelSettings Settings  => m_settings;

		public DevConsoleView( DevConsole console )
		{
			m_console = console;
		}

		public void Reset_Position()  { m_pos = Vector2.zero; }
		public void Release_Mouse()   { m_dragging = m_menu = false; }

		// Panel units per pixel of the screen
		public static float Scale => HEIGHT / Mathf.Max( 1, Screen.height );

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Tick( bool focus, bool fps )
		{
			if( (m_document == null) || (m_window == null) || (m_window.panel == null) )
				Create();

			if( m_console.IsOpen )
				Update_Mouse( focus );

			m_window.style.display  = m_console.IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
			m_fps_box.style.display = fps ? DisplayStyle.Flex : DisplayStyle.None;

			if( fps )
				m_fps.text = "FPS: " + m_console.Fps.ToString( "0" );

			if( m_console.IsOpen )
				Show();
		}

		void Update_Mouse( bool focus )
		{
			Mouse mouse = Mouse.current;
			bool  left  = focus && (mouse != null) && mouse.leftButton.isPressed;
			bool  right = focus && (mouse != null) && mouse.rightButton.isPressed;
			Vector2 p   = new Vector2( -1.0f, -1.0f );

			if( mouse != null )
			{
				Vector2 m = mouse.position.ReadValue();

				p = new Vector2( m.x, Screen.height - m.y ) * Scale;
			}

			if( right && !m_right_was )
			{
				m_menu     = true;
				m_dragging = false;
				m_open     = -1;
			}

			if( m_menu )
			{
				Point_Menu( p );

				if( !right )
				{
					m_menu = false;

					if( (m_open >= 0) && (m_item >= 0) )
						m_console.Pick( m_console.Menus[ m_open ].items[ m_item ] );
				}
			}
			else
			{
				if( left && !m_left_was && new Rect( m_pos.x, m_pos.y, WIDTH, TITLE_H ).Contains( p ) )
				{
					m_dragging = true;
					m_grab     = p - m_pos;
				}

				if( !left )
					m_dragging = false;

				// Some of the title bar always stays on screen
				if( m_dragging )
				{
					float wide = Screen.width * Scale;

					m_pos = new Vector2( Mathf.Clamp( p.x - m_grab.x, 120.0f - WIDTH, wide - 120.0f ),
					                     Mathf.Clamp( p.y - m_grab.y, 0.0f, HEIGHT - TITLE_H ) );
				}
			}

			m_left_was  = left;
			m_right_was = right;
		}

		void Point_Menu( Vector2 p )
		{
			m_item = -1;

			// A menu stays open until another name is reached
			for( int i=0; i<m_console.Menus.Count; i++ )
				if( new Rect( m_pos.x + (i * MENU_W), m_pos.y, MENU_W, TITLE_H ).Contains( p ) )
					m_open = i;

			if( m_open < 0 )
				return;

			for( int i=0; i<m_console.Menus[ m_open ].items.Count; i++ )
				if( new Rect( m_pos.x + (m_open * MENU_W), m_pos.y + TITLE_H + (i * ITEM_H), ITEM_W, ITEM_H ).Contains( p ) )
					m_item = i;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Show()
		{
			m_window.style.left = m_pos.x;
			m_window.style.top  = m_pos.y;

			m_title_fps.text = "FPS: " + m_console.Fps.ToString( "0" );

			for( int i=0; i<DevConsole.Rows; i++ )
			{
				int n = m_console.Scroll + DevConsole.Rows - 1 - i;

				m_rows[ i ].text = (n < m_console.Lines.Count) ? Columns( m_console.Lines[ n ] ) : "";
			}

			// The cursor is a yellow mark under the character it is on, flashing
			string text   = m_console.Input;
			int    cursor = m_console.Cursor;
			bool   on     = (Time.realtimeSinceStartup % 1.0f) < 0.5f;
			string before = DevConsole.Plain( text.Substring( 0, cursor ) );

			if( cursor >= text.Length )
				m_input.text = before + (on ? "<color=#FFFF00>_" : "");
			else
			{
				string at    = DevConsole.Plain( text.Substring( cursor, 1 ) );
				string after = DevConsole.Plain( text.Substring( cursor + 1 ) );

				m_input.text = before + (on ? "<color=#FFFF00><u>" + at + "</u></color>" : at) + after;
			}

			Show_Menu();
		}

		static string Columns( string line )
		{
			if( line.IndexOf( '\t' ) < 0 )
				return( line );

			string[] part = line.Split( '\t' );
			string   text = part[ 0 ];

			for( int i=1; i<part.Length; i++ )
				text += "<pos=" + (int)(i * COLUMN) + "px>" + part[ i ];

			return( text );
		}

		void Show_Menu()
		{
			m_menu_bar.style.display  = m_menu ? DisplayStyle.Flex : DisplayStyle.None;
			m_menu_list.style.display = (m_menu && (m_open >= 0)) ? DisplayStyle.Flex : DisplayStyle.None;

			if( !m_menu )
				return;

			m_menu_bar.Clear();

			for( int i=0; i<m_console.Menus.Count; i++ )
				m_menu_bar.Add( Entry( m_console.Menus[ i ].name, i * MENU_W, 0.0f, MENU_W, TITLE_H, i == m_open ) );

			m_menu_list.Clear();

			if( m_open < 0 )
				return;

			List<DevConsole.Item> items = m_console.Menus[ m_open ].items;

			Place( m_menu_list, m_open * MENU_W, TITLE_H, ITEM_W, (items.Count * ITEM_H) + 4.0f );

			for( int i=0; i<items.Count; i++ )
				m_menu_list.Add( Entry( items[ i ].name, 0.0f, i * ITEM_H, ITEM_W - 4.0f, ITEM_H, i == m_item ) );
		}

		Label Entry( string text, float x, float y, float w, float h, bool picked )
		{
			Label l = Text( 20, picked ? PAPER : INK );

			Place( l, x, y, w, h );
			l.text                  = text;
			l.style.backgroundColor = picked ? INK : Color.clear;
			l.style.paddingLeft     = PAD;

			return( l );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Create()
		{
			Dispose();

			m_font = Resources.Load<Font>( "DevConsole/Audiowide-Regular" );

			m_settings                     = ScriptableObject.CreateInstance<PanelSettings>();
			m_settings.hideFlags           = HideFlags.DontSave;
			m_settings.themeStyleSheet     = Resources.Load<ThemeStyleSheet>( "DevConsole/DevConsoleTheme" );
			m_settings.scaleMode           = PanelScaleMode.ScaleWithScreenSize;
			m_settings.referenceResolution = new Vector2Int( 1920, 1080 );
			m_settings.screenMatchMode     = PanelScreenMatchMode.MatchWidthOrHeight;
			m_settings.match               = 1.0f;
			m_settings.sortingOrder        = 30000;

			GameObject go = new GameObject( "Developer Console" );

			go.hideFlags = HideFlags.DontSave;

			m_document               = go.AddComponent<UIDocument>();
			m_document.panelSettings = m_settings;

			VisualElement root = m_document.rootVisualElement;

			root.pickingMode = PickingMode.Ignore;

			float body = DevConsole.Rows * ROW_H;

			m_window = Box( root, 0.0f, 0.0f, WIDTH, TITLE_H + body + INPUT_H, CLIENT );

			// Title bar, bevelled
			VisualElement title = Box( m_window, 0.0f, 0.0f, WIDTH, TITLE_H, TITLE );

			Bevel( title );

			Label name = Text( 22, Color.white );

			Place( name, PAD, 0.0f, 600.0f, TITLE_H );
			name.text = m_console.Title;
			title.Add( name );

			m_title_fps = Text( 18, Color.white );
			Place( m_title_fps, WIDTH - 160.0f, 0.0f, 150.0f, TITLE_H );
			title.Add( m_title_fps );

			for( int i=0; i<DevConsole.Rows; i++ )
			{
				m_rows[ i ] = Text( 18, Color.white );
				Place( m_rows[ i ], PAD, TITLE_H + (i * ROW_H), WIDTH - (2.0f * PAD), ROW_H );
				m_window.Add( m_rows[ i ] );
			}

			m_input = Text( 20, Color.white );
			Place( m_input, PAD, TITLE_H + body, WIDTH - (2.0f * PAD), INPUT_H );
			m_window.Add( m_input );

			// The menu bar covers the title bar while the right button is held
			m_menu_bar = Box( m_window, 0.0f, 0.0f, WIDTH, TITLE_H, PAPER );
			m_menu_list = Box( m_window, 0.0f, TITLE_H, ITEM_W, ITEM_H, PAPER );
			Bevel( m_menu_list );

			m_fps_box = Box( root, 0.0f, 0.0f, 180.0f, 40.0f, CLIENT );
			m_fps     = Text( 20, Color.white );
			Place( m_fps, PAD, 0.0f, 160.0f, 40.0f );
			m_fps_box.Add( m_fps );
		}

		static void Place( VisualElement e, float x, float y, float w, float h )
		{
			e.style.position = UnityEngine.UIElements.Position.Absolute;
			e.style.left     = x;
			e.style.top      = y;
			e.style.width    = w;
			e.style.height   = h;
		}

		static VisualElement Box( VisualElement parent, float x, float y, float w, float h, Color colour )
		{
			VisualElement e = new VisualElement { pickingMode = PickingMode.Ignore };

			Place( e, x, y, w, h );
			e.style.backgroundColor = colour;
			parent.Add( e );

			return( e );
		}

		static void Bevel( VisualElement e )
		{
			Color light = new Color( 1.0f, 1.0f, 1.0f, 0.7f );
			Color dark  = new Color( 0.0f, 0.0f, 0.0f, 0.7f );

			e.style.borderTopWidth    = e.style.borderLeftWidth   = e.style.borderRightWidth = e.style.borderBottomWidth = 2.0f;
			e.style.borderTopColor    = e.style.borderLeftColor   = light;
			e.style.borderRightColor  = e.style.borderBottomColor = dark;
		}

		Label Text( int size, Color colour )
		{
			Label l = new Label { pickingMode = PickingMode.Ignore, enableRichText = true };

			l.style.unityFontDefinition = FontDefinition.FromFont( m_font );
			l.style.fontSize            = size;
			l.style.color               = colour;
			l.style.whiteSpace          = WhiteSpace.NoWrap;
			l.style.overflow            = Overflow.Hidden;
			l.style.unityTextAlign      = TextAnchor.MiddleLeft;
			l.style.marginLeft          = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0.0f;
			l.style.paddingTop          = l.style.paddingBottom = l.style.paddingLeft = l.style.paddingRight = 0.0f;

			return( l );
		}

		public void Dispose()
		{
			if( m_document != null )
				Destroy( m_document.gameObject );

			if( m_settings != null )
				Destroy( m_settings );

			m_document = null;
			m_settings = null;
			m_window   = null;
		}

		static void Destroy( UnityEngine.Object o )
		{
			if( Application.isPlaying )
				UnityEngine.Object.Destroy( o );
			else
				UnityEngine.Object.DestroyImmediate( o );
		}
	}
}
