// --------------------------------------------------------------------------------------------------------------
// An object's own SpriteRenderers, on its prefab: a body and a shadow for each thing the object shows in a frame.
//
// The object calls Show where it used to add a sprite batch frame, with the same arguments. An object that both
// the ground and the air pass render shows two copies, as the original drew it twice. Objects.Sync_Transforms
// calls Apply after the frame's draws are ordered and the camera is in place; what was not shown that frame is
// switched off.
//
// The prefabs get their renderers from Iridium > Add Object Pictures (more are made if an object shows more).
// Which sheets draw before which is the order App renders them in (Render_Backend.Mark), until the sprite
// batches are gone.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	using static SpriteDefs;

	public class Object_Picture : MonoBehaviour
	{
		// Shadows fall this far right and down, in screens, at this strength
		static readonly v2d SHADOW_OFFSET = new v2d( 0.05f, 0.06f );
		const float         SHADOW_ALPHA  = 0.1f;

		// Things at the same place in the sheet order draw in the order they were shown, later ones nearer
		const float DEPTH_STEP = 0.00001f;
		const int   DEPTH_WRAP = 50000;

		// The body materials: alpha, alpha clamped, additive, additive clamped
		[SerializeField] Material[]           m_materials;
		[SerializeField] List<SpriteRenderer> m_bodies  = new List<SpriteRenderer>();
		[SerializeField] List<SpriteRenderer> m_shadows = new List<SpriteRenderer>();

		// An object made of many parts of one sheet drawn one over another (an assembly): each body sorts over the one
		// shown before it, however many there are (the sheet's mark keeps room for them all)
		[SerializeField] bool m_layered;

		// How far the shadows fall, as a part of the usual (a crashing assembly nears the ground)
		[System.NonSerialized] public float m_shadow_reach = 1.0f;

		struct Shown
		{
			public Sprite gfx;
			public int    cell;
			public v2d    pos, size;
			public float  angle, scale;
			public RGBA   colour;
			public uint   flags, batch_flags;
			public int    marks;		// the marks the sheet had had when this was shown
			public bool   scrolled;		// the part of the texture shown is uv_pos, uv_size (the cell's, when shown)
			public v2d    uv_pos, uv_size;
		}

		readonly List<Shown> m_shown = new List<Shown>( 2 );
		int                  m_frame;

		static int s_sequence;
		static int s_sequence_frame;

		static readonly int      UV_TRANSFORM = Shader.PropertyToID( "_UVTransform" );
		static MaterialPropertyBlock s_block;

		static readonly Dictionary<Texture2D, UnityEngine.Sprite> s_whole = new Dictionary<Texture2D, UnityEngine.Sprite>();

		public void Set_Up( Material[] materials, List<SpriteRenderer> bodies, List<SpriteRenderer> shadows,
		                    bool layered = false )
		{
			m_layered   = layered;
			m_materials = materials;
			m_bodies    = bodies;
			m_shadows   = shadows;
		}

		// Nothing shown (a new or reused object)
		public void Clear()
		{
			m_shown.Clear();

			m_shadow_reach = 1.0f;

			foreach( SpriteRenderer r in m_bodies )
				r.enabled = false;

			foreach( SpriteRenderer r in m_shadows )
				r.enabled = false;
		}

		// One frame of gfx as gfx.Set_Frame( f, cell, pos, size, angle, colour, flags ) would add it, to a batch
		// rendered with batch_flags, at the depth of game scale scale
		public void Show( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, uint batch_flags, float scale )
		{
			// What an earlier frame showed and nothing applied
			if( m_frame != Game_World.s_frame )
			{
				m_shown.Clear();
				m_frame = Game_World.s_frame;
			}

			if( gfx != null )
				m_shown.Add( new Shown { gfx = gfx, cell = cell, pos = pos, size = size, angle = angle, scale = scale,
				                         colour = colour, flags = flags, batch_flags = batch_flags, marks = Render_Backend.Mark_Count( gfx ) } );
		}

		// Show for a cell the object has moved over its texture (Sprite.Set_Cell, v down, repeating): what the cell
		// covers now is kept with the frame. Not to be mixed with Show on the same object
		public void Show_Scrolled( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, uint flags, uint batch_flags, float scale )
		{
			Show( gfx, cell, pos, size, angle, colour, flags, batch_flags, scale );

			Sprite_Cell c = (gfx != null) ? gfx.Clamped_Cell( cell ) : null;

			if( c == null )
				return;

			Shown s = m_shown[ m_shown.Count - 1 ];

			s.scrolled = true;
			s.uv_pos   = c.pos;
			s.uv_size  = c.size;

			m_shown[ m_shown.Count - 1 ] = s;
		}

		// owner: the object the picture is of
		public void Apply( Object owner )
		{
			if( s_sequence_frame != Game_World.s_frame )
			{
				s_sequence       = 0;
				s_sequence_frame = Game_World.s_frame;
			}

			// What sits on an assembly has no dropped shadow (the original's assembly pass drew and cleared their
			// frames before the shadow pass)
			bool on_assembly = (owner.m_parent is NME_Asm_Object);
			int  bodies      = 0;
			int  shadows     = 0;

			for( int i=0; i<m_shown.Count; i++ )
			{
				Shown              s       = m_shown[ i ];
				UnityEngine.Sprite picture = s.gfx.Unity_Sprite( s.cell, out bool flip_x, out bool flip_y );
				Sprite_Cell        cell    = s.gfx.Clamped_Cell( s.cell );

				if( cell == null )
					continue;

				// A cell with no sprite of its own (it runs off the texture): that part of the whole texture
				if( picture == null )
				{
					picture = Whole( s.gfx );

					if( picture == null )
						continue;

					if( !s.scrolled )
					{
						s.scrolled = true;
						s.uv_pos   = cell.pos;
						s.uv_size  = cell.size;
					}
				}

				if( !Render_Backend.Marked_Order( s.gfx, s.marks, out int body_order, out int shadow_order ) )
					continue;

				// How many of this object's pictures of the same sheet draw go under this one
				int under = 0;

				if( m_layered )
				{
					under = bodies;
				}
				else
				{
					for( int k=0; k<i; k++ )
					{
						if( (m_shown[ k ].gfx == s.gfx) && (m_shown[ k ].marks == s.marks) )
							under++;
					}

					under = Mathf.Min( under, Render_Backend.SHEET_SPAN - 1 );
				}

				bool  additive = ((s.batch_flags & S_Alpha) == 0) && ((s.batch_flags & S_Addition) != 0);
				bool  clamped  = ((s.batch_flags & S_Clamp) != 0);
				float depth    = -DEPTH_STEP * (s_sequence++ % DEPTH_WRAP);
				Color colour   = new Color( s.colour.x, s.colour.y, s.colour.z, s.colour.w );

				flip_x ^= ((s.flags & S_Mirror_X) != 0);
				flip_y ^= ((s.flags & S_Mirror_Y) != 0);

				SpriteRenderer body = Renderer_At( m_bodies, bodies++ );

				body.sharedMaterial = m_materials[ (additive ? 2 : 0) + (clamped ? 1 : 0) ];
				body.sortingOrder   = body_order + under;

				Place( body, picture, cell, s, new v2d( 0, 0 ), flip_x, flip_y, colour, depth );

				Scroll( body, picture, s );

				if( (shadow_order >= 0) && !on_assembly )
				{
					SpriteRenderer shadow = Renderer_At( m_shadows, shadows++ );

					shadow.sortingOrder = shadow_order;

					Place( shadow, picture, cell, s, SHADOW_OFFSET * m_shadow_reach, flip_x, flip_y,
					       new Color( 0.0f, 0.0f, 0.0f, colour.a * SHADOW_ALPHA ), depth );
					Scroll( shadow, picture, s );
				}
			}

			Hide_From( m_bodies,  bodies );
			Hide_From( m_shadows, shadows );

			m_shown.Clear();
		}

		static void Hide_From( List<SpriteRenderer> list, int used )
		{
			for( int i=used; i<list.Count; i++ )
			{
				if( list[ i ].enabled )
					list[ i ].enabled = false;
			}
		}

		// The i'th renderer of list, made from the first if the object shows more than its prefab holds
		static SpriteRenderer Renderer_At( List<SpriteRenderer> list, int i )
		{
			while( list.Count <= i )
			{
				SpriteRenderer copy = Instantiate( list[ 0 ], list[ 0 ].transform.parent );

				copy.name      = list[ 0 ].name.TrimEnd( ' ', '0' ) + " " + list.Count;
				copy.hideFlags = HideFlags.DontSave;

				list.Add( copy );
			}

			SpriteRenderer r = list[ i ];

			if( !r.enabled )
				r.enabled = true;

			return( r );
		}

		// A sprite of all of gfx's texture
		static UnityEngine.Sprite Whole( Sprite gfx )
		{
			Texture2D texture = (gfx.Get_Texture( 0 )?.Get_Texture()) as Texture2D;

			if( texture == null )
				return( null );

			if( !s_whole.TryGetValue( texture, out UnityEngine.Sprite whole ) || (whole == null) )
			{
				whole = UnityEngine.Sprite.Create( texture, new Rect( 0, 0, texture.width, texture.height ),
				                                   new Vector2( 0.5f, 0.5f ), 100.0f, 0, SpriteMeshType.FullRect );
				whole.name      = texture.name;
				whole.hideFlags = HideFlags.DontSave;

				s_whole[ texture ] = whole;
			}

			return( whole );
		}

		// For a scrolled picture, moves the renderer's texture coordinates from the sprite's own rectangle to the
		// picture's (v down); otherwise leaves them as the sprite has them
		static void Scroll( SpriteRenderer r, UnityEngine.Sprite picture, in Shown s )
		{
			if( !s.scrolled )
			{
				if( r.HasPropertyBlock() )
					r.SetPropertyBlock( null );

				return;
			}

			v2d     pos    = s.uv_pos;
			v2d     size   = s.uv_size;
			Vector4 own    = UnityEngine.Sprites.DataUtility.GetOuterUV( picture );		// min x, y, max x, y
			Vector2 scale  = new Vector2( size.x / (own.z - own.x), size.y / (own.w - own.y) );
			Vector2 offset = new Vector2( pos.x - (own.x * scale.x), (1.0f - pos.y - size.y) - (own.y * scale.y) );

			if( s_block == null )
				s_block = new MaterialPropertyBlock();

			r.GetPropertyBlock( s_block );
			s_block.SetVector( UV_TRANSFORM, new Vector4( scale.x, scale.y, offset.x, offset.y ) );
			r.SetPropertyBlock( s_block );
		}

		// Where the batch quad would be (Sprite.Quad), as a sprite's transform in the game world
		static void Place( SpriteRenderer r, UnityEngine.Sprite picture, Sprite_Cell cell, in Shown s, v2d offset,
		                   bool flip_x, bool flip_y, Color colour, float depth )
		{
			Game_Window window = App.app.m_window;
			v2d         screen = window.Get_Size();
			v2d         size   = s.size;

			// Height from the cell
			if( size.y < 0.0f )
				size.y = size.x / cell.paspect * window.Get_Viewport_Aspect();

			// The handle the flags put at the position, turned with the picture (in pixels, y up)
			v2d handle = new v2d( 0.0f, 0.0f );

			if( (s.flags & S_Left)   != 0 )  handle.x += size.x * screen.x * 0.5f;
			if( (s.flags & S_Right)  != 0 )  handle.x -= size.x * screen.x * 0.5f;
			if( (s.flags & S_Top)    != 0 )  handle.y -= size.y * screen.y * 0.5f;
			if( (s.flags & S_Bottom) != 0 )  handle.y += size.y * screen.y * 0.5f;

			handle.Rotate( s.angle );

			v2d osp = new v2d( s.pos.x + offset.x + (handle.x / screen.x), s.pos.y + offset.y - (handle.y / screen.y) );

			// World units: a screen's width is Units() / k of them at this depth
			float k      = Game_World.Depth_K( s.scale );
			float g      = Game_World.Units() / k;
			float width  = size.x * g;
			float height = size.y * window.Get_Aspect() * g;

			Rect    rect  = picture.rect;
			float   ppu   = picture.pixelsPerUnit;
			Vector3 scale = new Vector3( width / (rect.width / ppu), height / (rect.height / ppu), 1.0f );

			// The middle of the cell goes on the position, wherever the sprite's pivot is
			Quaternion turn   = Quaternion.Euler( 0.0f, 0.0f, s.angle * Mathf.Rad2Deg );
			Vector2    middle = ((rect.size * 0.5f) - picture.pivot) / ppu;

			if( flip_x )  middle.x = -middle.x;
			if( flip_y )  middle.y = -middle.y;

			Vector3 at = Game_World.From_Screen( osp, k ) - (turn * Vector3.Scale( middle, scale ));

			at.z += depth;

			Transform t = r.transform;

			t.SetPositionAndRotation( at, turn );
			t.localScale = scale;

			r.sprite = picture;
			r.flipX  = flip_x;
			r.flipY  = flip_y;
			r.color  = colour;
		}
	}
}
