// --------------------------------------------------------------------------------------------------------------
// Port of Scroller.h / Scroller.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Frontend Scroller controller
//
// Note: Make into a starwars scroller
//
// On the UI (View_Scroll): the dim behind the text, then the text, laid out once and moved as it scrolls.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;

namespace Iridium
{
	public class Scroller
	{
		public struct Line
		{
			public string text;
			public float  scale, y;			// size, and height below the page's top (screens)
		}

		public float  m_pos, m_spd, m_ispd, m_y, m_l;

		readonly List<Line> m_lines = new List<Line>();

		View_Scroll m_view;

		public Scroller()
		{
			m_y   =
			m_l   = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Init( string Scroller, float scale, float line_h )
		{
			CFile f = new CFile();

			if( !f.Load( Scroller ) )
			{
				App.Error( false, "Faital Error!!!\nUnable to load Scroller \"" + Scroller + "\"\n" );
			}

			string txt, t, tmp;
			float  s, l, v, y;

			m_lines.Clear();
			m_view?.RemoveFromHierarchy();
			m_view = null;
			y      = 0.0f;

			while( f.Get_Line( out txt, 256 ) != 0 )
			{
				if( (txt.Length > 0) && (txt[0] == '|') )
				{
					// memcpy( tmp, &txt[1], 3 )
					tmp = (txt.Length >= 4) ? txt.Substring( 1, 3 ) : txt.Substring( 1 );
					v   = (float)CRT.atof( tmp );

					t = (txt.Length > 4) ? txt.Substring( 4 ) : "";
					s = scale * v;
					l = line_h * v;
				}
				else
				{
					t = txt;
					s = scale;
					l = line_h;
				}

				m_lines.Add( new Line { text = t, scale = s, y = y } );
				y += l;
			}

			m_l = y;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Start( float speed_or_seconds )
		{
			m_pos = 1.1f;
			m_spd = speed_or_seconds;

			// If less than 0 cal speed from duration and length
			if( m_spd < 0.0f )
			{
				m_spd = ((m_l + 1.1f) / -m_spd) / 60.0f;
			}

			m_ispd = m_spd;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Render( bool logo, bool background )
		{
			App app = App.app;

			if( logo )
			{
				float y = m_pos - 0.22f;

				if( y > 0.5f )
					y = 0.5f;

				app.Render_Logo( new v2d(0.5f, y), RGBA.WHITE );
			}

			if( (m_view == null) || (m_view.panel == null) )
			{
				m_view = new View_Scroll( GameData.Get().m_scroll_layout, m_lines );

				UI_Screen.Add( m_view );
			}

			m_view.Show_Frame();

			// The dim reaches from just over the text to just under it
			if( background )
			{
				float h, y;

				y = m_y - 0.05f;
				if( y > 1.0f ) y = 1.0f;
				if( y < 0.0f ) y = 0.0f;

				h = m_y + m_l + 0.025f;
				if( h > 1.0f ) h = 1.0f;
				if( h < 0.0f ) h = 0.0f;

				m_view.Set_Dim( y, h );
			}
			else
				m_view.Set_Dim( 0.0f, 0.0f );

			m_y = m_pos;

			m_view.Set_Position( m_y );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// returns TRUE when finished
		public virtual bool Update()
		{
			App   app    = App.app;
			float tscale = app.m_window.Get_Time_Scale();

			m_spd += app.m_controls.m_vertical * 0.0002f * tscale;

			// NOTE: the scroll step is per frame, not scaled by tscale (the speed is worked out for 60 fps in Start)
			m_pos -= m_spd;

			if( m_pos < -(m_l + 0.1f) )
				return( true );

			if( m_pos > 1.1f )
			{
				m_pos = 1.1f;
				m_spd = m_ispd;
			}

			return( false );
		}
	}
}
