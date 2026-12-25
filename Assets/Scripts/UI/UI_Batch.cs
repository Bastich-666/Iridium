// --------------------------------------------------------------------------------------------------------------
// Refactor Phase 6: the frames a sprite batch holds, drawn on the UI in place of the screen. The batch is laid
// out as before (text, rotation and mirroring included); this element takes a copy of its quads, in screen
// coordinates, when it would have been rendered.
//
// The quads still come from the JEng Sprite, so its layout code goes with the rest of JEng (Phase 8).
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class UI_Batch : VisualElement
	{
		readonly List<Vector2> m_points  = new List<Vector2>();		// 0..1 across and down the screen
		readonly List<Vector2> m_uvs     = new List<Vector2>();
		readonly List<Color32> m_colours = new List<Color32>();

		UnityEngine.Texture m_texture;

		public UI_Batch()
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
		// As gfx.Render( (0,0), (1,1), 0, 0, flags ) would draw it now
		public void Set( Sprite gfx, uint flags )
		{
			Set( gfx, flags, 0, RGBA.WHITE );
		}

		// As gfx.Render( (0,0), (1,1), 0, index, flags, tint ) would draw it now
		// top: nothing is drawn above this height (0..1 down the screen)
		public void Set( Sprite gfx, uint flags, uint index, RGBA tint, float top = 0.0f )
		{
			m_points.Clear();
			m_uvs.Clear();
			m_colours.Clear();

			Texture texture = gfx.Get_Texture( (int)index );
			int     count   = (gfx.m_vbuffer != null) ? System.Math.Min( gfx.Get_Count(), gfx.m_vbuffer.Length / 4 ) : 0;

			m_texture = (texture != null) ? texture.Get_Texture() : null;

			Matrix4x4 world = Render_Backend.World_Matrix( App.app.m_window, new v2d(0,0), new v2d(1,1), 0.0f, flags, 1.0f );
			v2d       sw    = App.app.m_window.Get_Size();
			float     w     = Mathf.Max( 1.0f, sw.x );
			float     h     = Mathf.Max( 1.0f, sw.y );

			for( int i=0; i<count*4; i++ )
			{
				Sprite_VType v = gfx.m_vbuffer[ i ];
				Vector3      j = world.MultiplyPoint3x4( new Vector3( v.px, v.py, v.pz ) );

				m_points .Add( new Vector2( (j.x / w) + 0.5f, 0.5f - (j.y / h) ) );
				m_uvs    .Add( new Vector2( v.u, 1.0f - v.v ) );		// flipped, as Iridium/Sprite does
				m_colours.Add( new Color( v.r * tint.x, v.g * tint.y, v.b * tint.z, v.a * tint.w ) );
			}

			if( top > 0.0f )
				Clip_Top( top );

			if( (flags & S_Clear) != 0 )
				gfx.Clear_Frames();

			MarkDirtyRepaint();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Cut the quads off at height top: a corner above it slides down its side of the quad to it, taking its
		// place in the texture with it. The quads are upright (text), and one wholly above ends up with no height.
		void Clip_Top( float top )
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

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Generate( MeshGenerationContext context )
		{
			float width = contentRect.width, height = contentRect.height;
			int   n     = m_points.Count;

			if( (n == 0) || (m_texture == null) || !(width > 0.0f) )
				return;

			MeshWriteData mesh = context.Allocate( n, (n / 4) * 6, m_texture );
			Rect          atlas = mesh.uvRegion;

			for( int i=0; i<n; i++ )
			{
				mesh.SetNextVertex( new Vertex()
				{
					position = new Vector3( m_points[ i ].x * width, m_points[ i ].y * height, Vertex.nearZ ),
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
