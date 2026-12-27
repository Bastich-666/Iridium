// --------------------------------------------------------------------------------------------------------------
// Port of Scroller.h / Scroller.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Frontend Scroller controller
//
// Note: Make into a starwars scroller
//
// On the UI: the dim behind the text, then the text, laid out once and moved as it scrolls.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using static Iridium.SpriteDefs;
using static Iridium.GFX_Types;

namespace Iridium
{
	public class Scroller
	{
		struct Line
		{
			public string text;
			public float  scale, y;
		}

		public Sprite m_gfx;								// the font
		public float  m_pos, m_spd, m_ispd, m_y, m_l, m_scale;

		readonly List<Line> m_lines = new List<Line>();

		UI_View  m_view;
		UI_Quads m_laid_out;								// the element the lines are laid out in
		v2d      m_laid_size;								// and the output size they were laid out for

		public Scroller()
		{
			m_gfx = null;
			m_y   =
			m_l   = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Init( string font, string Scroller, float scale, float line_h )
		{
			App app = App.app;

			m_gfx = new Sprite( app.m_window );

			if( (m_gfx == null) || !m_gfx.Load( font ) )
			{
				App.Error( false, "Faital Error!!!\nUnable to load Scroller font \"" + font + "\"\n" );
			}

			CFile f = new CFile();

			if( !f.Load( Scroller ) )
			{
				App.Error( false, "Faital Error!!!\nUnable to load Scroller \"" + Scroller + "\"\n" );
			}

			string txt, t, tmp;
			float  s, l, v, y;

			m_lines.Clear();
			m_laid_out = null;
			y          = 0.0f;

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

			App.Show_View( ref m_view );

			UI_Quads dim  = m_view.Next_Quads();
			UI_Quads text = m_view.Next_Quads();

			dim.Clear_Quads();

			if( background )
			{
				RGBA  clr = new RGBA(1,1,1,0.75f);
				float h, y;

				y = m_y - 0.05f;
				if( y > 1.0f ) y = 1.0f;
				if( y < 0.0f ) y = 0.0f;

				h = m_y + m_l + 0.025f;
				if( h > 1.0f ) h = 1.0f;
				if( h < 0.0f ) h = 0.0f;

				dim.Image( app.m_gfx[ GFX_Black ], 0, new v2d(0.0f,y), new v2d( 1.0f, h), 0.0f, clr, S_Left|S_Top );
			}

			m_y = m_pos;

			Lay_Out( text );
			text.Set_Offset( m_y );
		}

		// The lines, laid out from the top of the screen (again if the output changed size)
		void Lay_Out( UI_Quads text )
		{
			v2d size = App.app.m_window.Get_Size();

			if( (text == m_laid_out) && (size.x == m_laid_size.x) && (size.y == m_laid_size.y) )
				return;

			m_laid_out  = text;
			m_laid_size = size;

			text.Clear_Quads();

			foreach( Line line in m_lines )
				text.Text( m_gfx, new v2d(0.5f, line.y), line.scale, RGBA.WHITE, S_Top|S_Centre|S_Format, line.text );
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
