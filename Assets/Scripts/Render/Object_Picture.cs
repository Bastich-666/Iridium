// --------------------------------------------------------------------------------------------------------------
// An object's own SpriteRenderers, on its prefab: a body and a shadow for each copy the object shows in a frame.
//
// The object's Render calls Show where it used to add a sprite batch frame. An object that both the ground and the
// air pass render shows two copies, as the original drew it twice. Objects.Sync_Transforms calls Apply after the
// frame's draws are ordered and the camera is in place; what was not shown that frame is switched off.
//
// The prefabs get their renderers from Iridium > Add Object Pictures. Which sheets draw before which is the
// order App renders them in (Render_Backend.Mark), until the sprite batches are gone.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public class Object_Picture : MonoBehaviour
	{
		// Shadows fall this far right and down, in screens, at this strength
		static readonly v2d SHADOW_OFFSET = new v2d( 0.05f, 0.06f );
		const float         SHADOW_ALPHA  = 0.1f;

		[SerializeField] SpriteRenderer[] m_bodies;
		[SerializeField] SpriteRenderer[] m_shadows;

		struct Shown
		{
			public Sprite gfx;
			public int    cell;
			public v2d    osp;
			public float  angle, width, scale;
			public RGBA   colour;
		}

		readonly List<Shown> m_shown = new List<Shown>( 2 );

		public void Set_Renderers( SpriteRenderer[] bodies, SpriteRenderer[] shadows )
		{
			m_bodies  = bodies;
			m_shadows = shadows;
		}

		public void Clear()
		{
			m_shown.Clear();
			Apply();
		}

		// A copy of the picture this frame: cell of gfx, width screens wide (the height from the cell), centred on
		// the screen position osp and turned by angle, at the depth of scale
		public void Show( Sprite gfx, int cell, v2d osp, float angle, float width, RGBA colour, float scale )
		{
			if( m_shown.Count < m_bodies.Length )
				m_shown.Add( new Shown { gfx = gfx, cell = cell, osp = osp, angle = angle, width = width, colour = colour, scale = scale } );
		}

		public void Apply()
		{
			for( int i=0; i<m_bodies.Length; i++ )
			{
				bool on = (i < m_shown.Count);

				if( on )
				{
					Shown s = m_shown[ i ];

					Color colour = new Color( s.colour.x, s.colour.y, s.colour.z, s.colour.w );

					Place( m_bodies[ i ], s, s.osp, colour, Render_Backend.Marked_Order( s.gfx, false ) );
					Place( m_shadows[ i ], s, s.osp + SHADOW_OFFSET, new Color( 0.0f, 0.0f, 0.0f, colour.a * SHADOW_ALPHA ),
					       Render_Backend.Marked_Order( s.gfx, true ) );
				}

				if( m_bodies[ i ].enabled != on )    m_bodies[ i ].enabled  = on;
				if( m_shadows[ i ].enabled != on )   m_shadows[ i ].enabled = on;
			}

			m_shown.Clear();
		}

		static void Place( SpriteRenderer r, Shown s, v2d osp, Color colour, int order )
		{
			UnityEngine.Sprite picture = s.gfx.Unity_Sprite( s.cell, out bool flip_x, out bool flip_y );

			r.sprite = picture;

			if( picture == null )
				return;

			Game_Window window = App.app.m_window;

			float k = Game_World.Depth_K( s.scale );
			float g = Game_World.Units() / k;

			// Width in screens, height from the cell's pixels, both into world units at this depth
			Rect  rect   = picture.rect;
			float ppu    = picture.pixelsPerUnit;
			float width  = s.width * g;
			float height = s.width / (rect.width / rect.height) * window.Get_Viewport_Aspect() * window.Get_Aspect() * g;

			Vector3 size = new Vector3( width / (rect.width / ppu), height / (rect.height / ppu), 1.0f );

			// The middle of the cell goes on the position, wherever the sprite's pivot is
			Quaternion turn   = Quaternion.Euler( 0.0f, 0.0f, s.angle * Mathf.Rad2Deg );
			Vector2    middle = ((rect.size * 0.5f) - picture.pivot) / ppu;

			if( flip_x )  middle.x = -middle.x;
			if( flip_y )  middle.y = -middle.y;

			Transform t = r.transform;

			t.SetPositionAndRotation( Game_World.From_Screen( osp, k ) - (turn * Vector3.Scale( middle, size )), turn );
			t.localScale = size;

			r.flipX        = flip_x;
			r.flipY        = flip_y;
			r.color        = colour;
			r.sortingOrder = order;
		}
	}
}
