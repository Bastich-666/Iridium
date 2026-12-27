// --------------------------------------------------------------------------------------------------------------
// The frames of one sprite sheet on the UI: images and bitmap font text, placed as the game places sprite frames
// (screen coordinates 0..1, top left origin; the position is the point of the image the S_ flags name; a negative
// height takes it from the cell's shape; angles turn about that point, in pixels). One element draws them all as
// one mesh, in the order added.
//
// The Sprite is only read, for its cells, texture and font metrics.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class UI_Quads : VisualElement
	{
		readonly List<Vector2> m_points  = new List<Vector2>();		// 0..1 across and down the screen
		readonly List<Vector2> m_uvs     = new List<Vector2>();
		readonly List<Color32> m_colours = new List<Color32>();

		UnityEngine.Texture m_texture;
		float               m_offset;								// all moved down the screen by this

		public UI_Quads()
		{
			pickingMode    = PickingMode.Ignore;
			style.position = Position.Absolute;
			style.left     = 0;
			style.top      = 0;
			style.right    = 0;
			style.bottom   = 0;

			generateVisualContent += Generate;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear_Quads()
		{
			m_points.Clear();
			m_uvs.Clear();
			m_colours.Clear();
			m_offset = 0.0f;

			MarkDirtyRepaint();
		}

		// What has been added, moved down the screen by y (0..1; scrolling text is laid out once)
		public void Set_Offset( float y )
		{
			if( y == m_offset )
				return;

			m_offset = y;

			MarkDirtyRepaint();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A cell of the sheet (clamped to those it has). index: which of the sheet's textures
		public void Image( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA clr, uint flags = S_Centre, int index = 0 )
		{
			if( gfx == null )
				return;

			Sprite_Cell c = gfx.Clamped_Cell( cell );

			if( c == null )
				return;

			Game_Window window = App.app.m_window;

			// Height from the cell's shape
			if( size.y < 0.0f )
			{
				size.y  = size.x / c.paspect;
				size.y *= window.Get_Viewport_Aspect();
			}

			Add( gfx, c, pos, size, angle, clr, flags, window.Get_Size(), index );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Text in the sheet's font. scale: 1.0 is a letter the height of the screen. S_Base, S_Top, S_Bottom and
		// S_Centre place the font's lines on pos.y; S_Left, S_Right or neither place the text across pos.x
		public void Text( Sprite font, v2d pos, float scale, RGBA clr, uint flags, string str )
		{
			if( (font == null) || (str == null) )
				return;

			bool  fixed_width = (flags & S_Fixed_Width) != 0;
			float len         = font.Length( str, scale, true, fixed_width );
			v2d   screen      = App.app.m_window.Get_Size();

			scale *= screen.y / ((font.Bottom_Line - font.Top_Line) * 1.25f);

			// % to pixels
			if( (flags & S_Pixels) == 0 )
				pos *= screen;

			if( (flags & S_Base) != 0 )
				pos.y -= font.Base_Line * scale;

			if( (flags & S_Top) != 0 )
				pos.y -= font.Top_Line * scale;
			else if( (flags & S_Bottom) != 0 )
				pos.y -= font.Bottom_Line * scale;
			else if( (flags & S_Centre) != 0 )
				pos.y -= font.Centre_Line * scale;

			if( (flags & S_Right) != 0 )
				pos.x -= len;
			else if( (flags & S_Left) == 0 )
				pos.x -= len * 0.5f;

			float tab   = S_Tab * screen.x;
			float start = pos.x;
			uint  l     = (uint)str.Length;

			for( uint i=0; i<l; i++ )
			{
				byte c = Ch( str, i );

				if( (flags & S_Format) != 0 )
				{
					// |Crrrgggbbb colour, |Aaaa alpha, |T tab
					if( c == (byte)'|' )
					{
						i++;
						c = Ch( str, i++ );

						switch( c )
						{
							case (byte)'C':
							case (byte)'c':
								clr.x = Number( str, ref i ) / 255.0f;
								clr.y = Number( str, ref i ) / 255.0f;
								clr.z = Number( str, ref i ) / 255.0f;
								break;

							case (byte)'A':
							case (byte)'a':
								clr.w = Number( str, ref i ) / 255.0f;
								break;

							case (byte)'T':
							case (byte)'t':
								pos.x = start + ((float)((uint)((pos.x - start) / tab) + 1) * tab);
								break;
						}

						i--;
						continue;
					}

					if( c == (byte)'\r' )
					{
						pos.x = start;
						continue;
					}

					if( c == (byte)'\n' )
					{
						pos.y += scale;
						continue;
					}
				}

				if( c < 32 )
					continue;

				int glyph = c - 32;

				if( glyph >= font.Get_Num_Cells() )
					continue;

				Sprite_Cell cell = font.Clamped_Cell( glyph );
				v2d         size = cell.psize * scale;

				if( fixed_width )
				{
					Add( font, cell, pos, size, 0.0f, clr, S_Centre|S_Top|S_Pixels, screen );
					pos.x += ((font.Fixed_Width > 0) ? font.Fixed_Width : font.Widest) * scale;
				}
				else
				{
					Add( font, cell, pos, size, 0.0f, clr, S_Top_Left|S_Pixels, screen );
					pos.x += size.x;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Text placed in a box: pos and size, the flags choosing the point of the box
		public void Text( Sprite font, v2d pos, v2d size, float scale, RGBA clr, uint flags, string str )
		{
			v2d p = pos;

			if( (flags & S_Centre) != 0 )    p   += size * 0.5f;
			if( (flags & S_Left  ) != 0 )    p.x  = pos.x;
			if( (flags & S_Right ) != 0 )    p.x  = pos.x + size.x;
			if( (flags & S_Top   ) != 0 )    p.y  = pos.y;
			if( (flags & S_Bottom) != 0 )    p.y  = pos.y + size.y;

			Text( font, p, scale, clr, flags, str );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Nothing added so far is drawn above height top (0..1 down the screen): a corner above it slides down its
		// side of the quad to it, taking its place in the texture with it. For upright quads (text), and one wholly
		// above ends up with no height.
		public void Clip_Top( float top )
		{
			for( int q=0; q<m_points.Count; q+=4 )
			{
				for( int i=q; i<q+4; i++ )
				{
					if( m_points[ i ].y >= top )
						continue;

					// The other end of this corner's side: the corner furthest down among those with its x
					int low = i;

					for( int j=q; j<q+4; j++ )
					{
						if( (Mathf.Abs( m_points[ j ].x - m_points[ i ].x ) < 0.00001f) && (m_points[ j ].y > m_points[ low ].y) )
							low = j;
					}

					float span = m_points[ low ].y - m_points[ i ].y;
					float t    = (span > 0.0f) ? Mathf.Clamp01( (top - m_points[ i ].y) / span ) : 0.0f;

					m_uvs   [ i ] = Vector2.Lerp( m_uvs[ i ], m_uvs[ low ], t );
					m_points[ i ] = new Vector2( m_points[ i ].x, top );
				}
			}
		}

		static byte Ch( string s, uint i )
		{
			return( (i < (uint)s.Length) ? (byte)s[ (int)i ] : (byte)0 );
		}

		// Three digits, as the format codes give them
		static uint Number( string s, ref uint i )
		{
			unchecked
			{
				uint v = 0;

				for( int d=0; d<3; d++ )
					v = (v * 10) + (uint)((sbyte)Ch( s, i++ ) - '0');

				return( v );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// One quad. size is in screen units (pixels with S_Pixels, as pos then is)
		void Add( Sprite gfx, Sprite_Cell cell, v2d pos, v2d size, float angle, RGBA clr, uint flags, v2d screen, int index = 0 )
		{
			// The sheet's frame capacity: the most it shows at once
			if( (m_points.Count / 4) >= gfx.Get_Num_Frames() )
				return;

			Iridium.Texture texture = gfx.Get_Texture( index );

			m_texture = (texture != null) ? texture.Get_Texture() : null;

			float w = Mathf.Max( 1.0f, screen.x );
			float h = Mathf.Max( 1.0f, screen.y );

			if( (flags & S_Pixels) == 0 )
			{
				pos  *= screen;
				size *= screen;
			}

			// The corners round the handle, y up: top left, top right, bottom right, bottom left
			float hw = size.x * 0.5f;
			float hh = size.y * 0.5f;

			float cx = 0.0f, cy = 0.0f;

			if( (flags & S_Top)    != 0 )   cy -= hh;
			if( (flags & S_Bottom) != 0 )   cy += hh;
			if( (flags & S_Left)   != 0 )   cx += hw;
			if( (flags & S_Right)  != 0 )   cx -= hw;

			float s = 0.0f, c = 1.0f;

			if( angle != 0.0f )
			{
				s = MathF.Sin( angle );
				c = MathF.Cos( angle );
			}

			bool mirror_x = cell.mirror_u || ((flags & S_Mirror_X) != 0);
			bool mirror_y = cell.mirror_v || ((flags & S_Mirror_Y) != 0);

			float u1 = cell.pos.x, u2 = cell.pos.x + cell.size.x;
			float v1 = cell.pos.y, v2 = cell.pos.y + cell.size.y;

			if( mirror_x )   { float t = u1; u1 = u2; u2 = t; }
			if( mirror_y )   { float t = v1; v1 = v2; v2 = t; }

			Color32 colour = new Color( clr.x, clr.y, clr.z, clr.w );

			for( int i=0; i<4; i++ )
			{
				bool right = (i == 1) || (i == 2);
				bool low   = i >= 2;

				float x = cx + (right ? hw : -hw);
				float y = cy + (low ? -hh : hh);

				float rx = (x * c) - (y * s);
				float ry = (x * s) + (y * c);

				m_points .Add( new Vector2( (rx + pos.x) / w, (pos.y - ry) / h ) );
				m_uvs    .Add( new Vector2( right ? u2 : u1, 1.0f - (low ? v2 : v1) ) );		// Unity's v is up
				m_colours.Add( colour );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Generate( MeshGenerationContext context )
		{
			float width = contentRect.width, height = contentRect.height;
			int   n     = m_points.Count;

			if( (n == 0) || (m_texture == null) || !(width > 0.0f) )
				return;

			MeshWriteData mesh  = context.Allocate( n, (n / 4) * 6, m_texture );
			Rect          atlas = mesh.uvRegion;

			for( int i=0; i<n; i++ )
			{
				mesh.SetNextVertex( new Vertex()
				{
					position = new Vector3( m_points[ i ].x * width, (m_points[ i ].y + m_offset) * height, Vertex.nearZ ),
					uv       = atlas.position + Vector2.Scale( m_uvs[ i ], atlas.size ),
					tint     = m_colours[ i ],
				} );
			}

			for( int q=0; q<n; q+=4 )
			{
				mesh.SetNextIndex( (ushort)(q+0) );
				mesh.SetNextIndex( (ushort)(q+1) );
				mesh.SetNextIndex( (ushort)(q+2) );
				mesh.SetNextIndex( (ushort)(q+0) );
				mesh.SetNextIndex( (ushort)(q+2) );
				mesh.SetNextIndex( (ushort)(q+3) );
			}
		}
	}
}
