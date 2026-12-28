// --------------------------------------------------------------------------------------------------------------
// One of the front end's pictures: a quad in front of the screen camera, an object in the scene under "Iridium
// Screen" (Screen_Pictures). The screen that wants it shows it each frame it is wanted; it writes only what has
// changed, and is switched off at the end of a frame that did not show it.
//
// Placement is as for a sprite frame: screen coordinates 0..1 from the top left, pos the point of the picture the
// Anchor names, a negative height taking it from the cell's shape, angles turning about that point in pixels.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	using static SpriteDefs;

	public class Screen_Picture : MonoBehaviour
	{
		// What the renderer was last set to
		struct State
		{
			public bool                       set;		// false: the renderer holds nothing to go by
			public UnityEngine.Texture        texture;
			public Material                   material;
			public Vector4                    uv, colour;
			public bool                       clamped, wobbles;
			public Screen_Pictures.Distortion wobble;
			public Vector3                    at, size;	// in output pixels about the screen's middle, y up
			public float                      turn;		// degrees
		}

		State                 m_was;
		MeshRenderer          m_renderer;
		MaterialPropertyBlock m_block;
		int                   m_frame = -1;

		static readonly int ID_MainTex     = Shader.PropertyToID( "_MainTex" );
		static readonly int ID_UVRect      = Shader.PropertyToID( "_UVRect" );
		static readonly int ID_Colour      = Shader.PropertyToID( "_Colour" );
		static readonly int ID_Clamp       = Shader.PropertyToID( "_Clamp" );
		static readonly int ID_Distort     = Shader.PropertyToID( "_Distort" );
		static readonly int ID_DistortSize = Shader.PropertyToID( "_DistortSize" );
		static readonly int ID_V12         = Shader.PropertyToID( "_V12" );
		static readonly int ID_V3          = Shader.PropertyToID( "_V3" );
		static readonly int ID_LogoTime    = Shader.PropertyToID( "_LogoTime" );

		MeshRenderer Renderer
		{
			get
			{
				if( m_renderer == null )
					m_renderer = GetComponent<MeshRenderer>();

				return( m_renderer );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A cell of a sheet (clamped to those it has)
		public void Show( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, Anchor anchor, Blend blend = Blend.Alpha )
		{
			Show_Cell( gfx, cell, pos, size, angle, colour, anchor, blend, false, default );
		}

		// The first cell of a sheet, wobbling
		public void Show( Sprite gfx, v2d pos, v2d size, RGBA colour, Anchor anchor, Blend blend, Screen_Pictures.Distortion wobble )
		{
			Show_Cell( gfx, 0, pos, size, 0.0f, colour, anchor, blend, true, wobble );
		}

		// All of a texture (a video frame)
		public void Show( UnityEngine.Texture texture, v2d pos, v2d size, Anchor anchor, Blend blend )
		{
			if( texture != null )
				Put( texture, new Vector4( 0, 0, 1, 1 ), pos, size, 0.0f, RGBA.WHITE, anchor, blend, false, default );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Switches it off if frame did not show it
		public void Hide_Unless_Shown( int frame )
		{
			if( (m_frame != frame) && Renderer.enabled )
				Renderer.enabled = false;
		}

		// Off, and set up from nothing when next shown
		public void Hide()
		{
			m_frame = -1;
			m_was   = default;

			Renderer.enabled = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		void Show_Cell( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, Anchor anchor, Blend blend, bool wobbles,
		                Screen_Pictures.Distortion wobble )
		{
			if( gfx == null )
				return;

			Sprite_Cell         c       = gfx.Clamped_Cell( cell );
			UnityEngine.Texture texture = gfx.Get_Texture( 0 );

			if( (c == null) || (texture == null) )
				return;

			// Height from the cell's shape
			if( size.y < 0.0f )
			{
				size.y  = size.x / c.paspect;
				size.y *= App.app.m_window.Get_Viewport_Aspect();
			}

			Vector4 uv = new Vector4( c.pos.x, c.pos.y, c.size.x, c.size.y );

			if( c.mirror_u || ((anchor & Anchor.Mirror_X) != 0) )   { uv.x += uv.z; uv.z = -uv.z; }
			if( c.mirror_v || ((anchor & Anchor.Mirror_Y) != 0) )   { uv.y += uv.w; uv.w = -uv.w; }

			Put( texture, uv, pos, size, angle, colour, anchor, blend, wobbles, wobble );
		}

		void Put( UnityEngine.Texture texture, Vector4 uv, v2d pos, v2d size, float angle, RGBA colour, Anchor anchor, Blend blend, bool wobbles,
		          Screen_Pictures.Distortion wobble )
		{
			GameData data = GameData.Get();

			// In pixels, about the screen's middle with y up, as the root has them
			v2d   screen = App.app.m_window.Get_Size();
			float width  = size.x * screen.x;
			float height = size.y * screen.y;

			// The picture's middle from the point the anchor puts at pos, turned with it
			float cx = 0.0f, cy = 0.0f;

			if( (anchor & Anchor.Top)    != 0 )   cy -= height * 0.5f;
			if( (anchor & Anchor.Bottom) != 0 )   cy += height * 0.5f;
			if( (anchor & Anchor.Left)   != 0 )   cx += width * 0.5f;
			if( (anchor & Anchor.Right)  != 0 )   cx -= width * 0.5f;

			float s = MathF.Sin( angle );
			float c = MathF.Cos( angle );

			float x = (pos.x * screen.x) + (cx * c) - (cy * s);
			float y = (pos.y * screen.y) - ((cx * s) + (cy * c));

			State now = new State
			{
				set      = true,
				texture  = texture,
				material = ((blend == Blend.Add) || (blend == Blend.Add_Clamp)) ? data.m_screen_add : data.m_screen,
				uv       = uv,
				colour   = new Vector4( colour.x, colour.y, colour.z, colour.w ),
				clamped  = ((blend == Blend.Alpha_Clamp) || (blend == Blend.Add_Clamp)),
				wobbles  = wobbles,
				wobble   = wobble,
				at       = new Vector3( x - (screen.x * 0.5f), (screen.y * 0.5f) - y, 0.0f ),
				size     = new Vector3( width, height, 1.0f ),
				turn     = angle * Mathf.Rad2Deg
			};

			Write( now );

			m_was   = now;
			m_frame = Screen_Pictures.Frame;

			if( !Renderer.enabled )
				Renderer.enabled = true;
		}

		// Writes what differs between what the renderer holds and now
		void Write( in State now )
		{
			bool all = !m_was.set;

			if( all || !now.at.Equals( m_was.at ) || (now.turn != m_was.turn) )
				transform.SetLocalPositionAndRotation( now.at, Quaternion.Euler( 0.0f, 0.0f, now.turn ) );

			if( all || !now.size.Equals( m_was.size ) )
				transform.localScale = now.size;

			if( all || !ReferenceEquals( now.material, m_was.material ) )
				Renderer.sharedMaterial = now.material;

			if( !all && ReferenceEquals( now.texture, m_was.texture ) && now.uv.Equals( m_was.uv ) && now.colour.Equals( m_was.colour ) &&
			    (now.clamped == m_was.clamped) && (now.wobbles == m_was.wobbles) && (!now.wobbles || Same( now.wobble, m_was.wobble )) )
				return;

			if( m_block == null )
				m_block = new MaterialPropertyBlock();

			m_block.Clear();
			m_block.SetTexture( ID_MainTex, now.texture );
			m_block.SetVector ( ID_UVRect,  now.uv );
			m_block.SetVector ( ID_Colour,  now.colour );
			m_block.SetFloat  ( ID_Clamp,   now.clamped ? 1.0f : 0.0f );
			m_block.SetFloat  ( ID_Distort, now.wobbles ? 1.0f : 0.0f );

			if( now.wobbles )
			{
				Screen_Pictures.Distortion d = now.wobble;

				m_block.SetVector( ID_DistortSize, new Vector4( d.size.x, d.size.y, 0, 0 ) );
				m_block.SetVector( ID_V12,         new Vector4( d.v1.x, d.v1.y, d.v2.x, d.v2.y ) );
				m_block.SetVector( ID_V3,          new Vector4( d.v3.x, d.v3.y, 0, 0 ) );
				m_block.SetFloat ( ID_LogoTime,    d.time );
			}

			Renderer.SetPropertyBlock( m_block );
		}

		static bool Same( in Screen_Pictures.Distortion a, in Screen_Pictures.Distortion b )
		{
			return( (a.time == b.time) && (a.size.x == b.size.x) && (a.size.y == b.size.y) && (a.v1.x == b.v1.x) &&
			        (a.v1.y == b.v1.y) && (a.v2.x == b.v2.x) && (a.v2.y == b.v2.y) && (a.v3.x == b.v3.x) && (a.v3.y == b.v3.y) );
		}
	}
}
