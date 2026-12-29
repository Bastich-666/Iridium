// --------------------------------------------------------------------------------------------------------------
// A thing's own SpriteRenderers: a body and a shadow for each picture it shows in a frame. Every game object has one
// on its prefab, and each kind of effect has one (Effect_Looks, a pooled copy of the Effect Picture prefab).
//
// The object calls Keep with what it shows: a cell of a sheet, where, how big and how it blends. An object seen
// both on the ground and in the air keeps two copies, as the original drew it twice. That is done once the camera is
// in place (App.Show_Game and Update_Look, from Objects.Sync_Transforms), and each call writes its renderer there and
// then; End_Frame, called after them, switches off what was not kept that frame.
//
// The renderer is set up as a picture appears and after that only what changes is written. An object's picture sits
// beside the object's transform (Object.Sync_Transform), so Unity moves and turns it with the object; an effect's (no
// object) is placed in the world.
//
// What is mounted on an assembly draws as part of it: each assembly shown marks what is on it (Drawn_On_Assembly),
// and what such a thing then shows of its own takes its places on that assembly. What was not marked (its assembly is
// out of view) takes the lowest assembly's places, so it never covers another one.
//
// The prefabs get their renderers from Iridium > Add Object Pictures (more are made if something shows more).
// Which sheets draw before which is Draw_Order's lists.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{

	// Which point of a picture stands at its position (Centre: its middle), and whether it is mirrored
	[System.Flags]
	public enum Anchor
	{
		Centre   = 0,
		Left     = 1,
		Right    = 2,
		Top      = 4,
		Bottom   = 8,
		Mirror_X = 16,
		Mirror_Y = 32,
	}

	// How a picture blends, and whether its texture clamps at the edges (the order of a picture's materials)
	public enum Blend { Alpha, Alpha_Clamp, Add, Add_Clamp }

	public class Object_Picture : MonoBehaviour
	{
		// Shadows fall this far right and down, in screens, at this strength
		static readonly v2d SHADOW_OFFSET = new v2d( 0.05f, 0.06f );
		const float         SHADOW_ALPHA  = 0.1f;

		// Of things at the same place in the draw order, an object's picture is nearer than what appeared before it, and
		// an effect's than what was shown before it that frame (each round a range too small to be seen as size)
		const float DEPTH_STEP    = 0.00001f;
		const int   APPEARED_WRAP = 2000;
		const int   SEQUENCE_WRAP = 50000;

		// The body materials: alpha, alpha clamped, additive, additive clamped
		[SerializeField] Material[]           m_materials;
		[SerializeField] List<SpriteRenderer> m_bodies  = new List<SpriteRenderer>();
		[SerializeField] List<SpriteRenderer> m_shadows = new List<SpriteRenderer>();

		// An object made of many parts of one sheet drawn one over another (an assembly): each body sorts over the one
		// shown before it, however many there are (the assembly's places keep room for them all)
		[SerializeField] bool m_layered;

		// Many separate things (an effect picture): what is shown does not stack over what was shown before it
		[SerializeField] bool m_flat;

		// How far the shadows fall, as a part of the usual (a crashing assembly nears the ground)
		[System.NonSerialized] public float m_shadow_reach = 1.0f;

		// One picture to put on a renderer
		struct Look
		{
			public Sprite gfx;
			public int    cell;
			public v2d    pos, size;
			public float  angle, scale;
			public RGBA   colour;
			public Anchor anchor;
			public Blend  blend;
			public bool   scrolled;		// the part of the texture shown is uv_pos, uv_size (the cell's, when shown)
			public v2d    uv_pos, uv_size;
			public int    raise;		// places over the sheet's own in the draw order

			// A picture of its own in place of the cell's (Keep_Picture)
			public UnityEngine.Sprite own;
			public Material           material;
			public Sprite             over;		// draws no earlier than this sheet
			public float              near;		// placed this many times nearer, and as much smaller
		}

		// A picture already put out this frame, for what draws over it
		struct Placed
		{
			public Sprite           gfx;
			public bool             flames;
			public Draw_Order.Place place;
		}

		// What a picture's renderer was last set to
		struct Kept
		{
			public bool               set;			// false: the renderer holds nothing to go by
			public UnityEngine.Sprite picture;
			public Material           material;
			public Color              colour;
			public int                layer, order;
			public bool               flip_x, flip_y;
			public bool               scrolled;
			public v2d                uv_pos, uv_size;
			public Vector3            at, scale;	// beside the object's transform
			public float              turn;			// degrees, from the object's own
			public float              depth;
		}

		// What a picture's place beside its object is worked out from
		struct From
		{
			public UnityEngine.Sprite picture;
			public v2d                offset;		// from the object, in screens
			public v2d                size, screen;
			public float              angle, rot, k, units, aspect, tall, paspect;
			public Anchor             anchor;
			public bool               flip_x, flip_y;

			public bool Same( in From o ) =>
				ReferenceEquals( picture, o.picture ) && (offset.x == o.offset.x) && (offset.y == o.offset.y) &&
				(size.x == o.size.x) && (size.y == o.size.y) && (screen.x == o.screen.x) && (screen.y == o.screen.y) &&
				(angle == o.angle) && (rot == o.rot) && (k == o.k) && (units == o.units) && (aspect == o.aspect) &&
				(tall == o.tall) && (paspect == o.paspect) && (anchor == o.anchor) && (flip_x == o.flip_x) && (flip_y == o.flip_y);
		}

		// This frame's pictures
		readonly List<Placed> m_placed = new List<Placed>( 2 );
		int                   m_frame  = -1;
		int                   m_bodies_used, m_shadows_used;

		Object m_owner;		// whose picture this is (null: an effect's)

		// What the next pictures kept are seen as (App.Show_Game, Objects.Sync_Transforms)
		[System.NonSerialized] public Draw_Order.View m_view;

		// What each body and shadow renderer holds
		readonly List<Kept> m_kept        = new List<Kept>( 2 );
		readonly List<Kept> m_kept_shadow = new List<Kept>( 1 );
		readonly List<From> m_from        = new List<From>( 2 );

		[System.NonSerialized] public int m_count;		// pictures the last End_Frame found

		// The assembly this was last drawn as part of, and in which frame
		int m_assembly;
		int m_assembly_frame = -1;

		static int s_appeared;
		static int s_sequence;
		static int s_sequence_frame;

		static readonly int      UV_TRANSFORM = Shader.PropertyToID( "_UVTransform" );
		static MaterialPropertyBlock s_block;

		static readonly Dictionary<Texture2D, UnityEngine.Sprite> s_whole = new Dictionary<Texture2D, UnityEngine.Sprite>();

		public void Set_Up( Material[] materials, List<SpriteRenderer> bodies, List<SpriteRenderer> shadows,
		                    bool layered = false, bool flat = false )
		{
			m_layered   = layered;
			m_flat      = flat;
			m_materials = materials;
			m_bodies    = bodies;
			m_shadows   = shadows;
		}

		// Nothing shown (a new or reused object; owner null for an effect's)
		public void Clear( Object owner = null )
		{
			m_owner = owner;
			m_frame = -1;

			m_placed.Clear();
			m_kept.Clear();
			m_kept_shadow.Clear();
			m_from.Clear();

			m_bodies_used    = 0;
			m_shadows_used   = 0;
			m_count          = 0;
			m_assembly_frame = -1;
			m_view           = Draw_Order.View.Ground;

			m_shadow_reach = 1.0f;

			foreach( SpriteRenderer r in m_bodies )
				r.enabled = false;

			foreach( SpriteRenderer r in m_shadows )
				r.enabled = false;
		}

		// The frame's assembly 'block' is being shown, and this picture is the assembly's or of something mounted on it
		public void Drawn_On_Assembly( int block )
		{
			m_assembly       = block;
			m_assembly_frame = Game_World.s_frame;
		}

		// A picture, blended as blend says. An object's stands at the depth of its m_scale; scale is for a picture
		// with no object. raise: places over the sheet's own in the draw order
		public void Keep( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, Anchor anchor, Blend blend,
		                  float scale = 1.0f, int raise = 0 )
		{
			if( gfx != null )
				Put( new Look { gfx = gfx, cell = cell, pos = pos, size = size, angle = angle, scale = scale, colour = colour,
				                anchor = anchor, blend = blend, raise = raise, near = 1.0f } );
		}

		// Keep with another picture and material in the cell's place: gfx's cell 0 gives the shape and the place in the
		// draw order, over (not null) a sheet it also draws no earlier than. Placed near times nearer (and as much
		// smaller), so that it looks the same but wins depth tests
		public void Keep_Picture( UnityEngine.Sprite picture, Material material, Sprite gfx, Sprite over, v2d pos, v2d size,
		                          float angle, RGBA colour, Anchor anchor, float near, float scale )
		{
			if( gfx != null )
				Put( new Look { gfx = gfx, cell = 0, pos = pos, size = size, angle = angle, scale = scale, colour = colour,
				                anchor = anchor, blend = Blend.Alpha, own = picture, material = material, over = over,
				                near = near } );
		}

		// Keep for a cell the object has moved over its texture (Sprite.Set_Cell, v down, repeating): what the cell
		// covers now goes with the picture
		public void Keep_Scrolled( Sprite gfx, int cell, v2d pos, v2d size, float angle, RGBA colour, Anchor anchor, Blend blend,
		                           float scale = 1.0f )
		{
			Sprite_Cell c = (gfx != null) ? gfx.Clamped_Cell( cell ) : null;

			if( c != null )
				Put( new Look { gfx = gfx, cell = cell, pos = pos, size = size, angle = angle, scale = scale, colour = colour,
				                anchor = anchor, blend = blend, scrolled = true, uv_pos = c.pos, uv_size = c.size,
				                near = 1.0f } );
		}

		// How many pictures have been kept this frame, and the renderer each went to (Effect_Scorch)
		public int Bodies_Used => (m_frame == Game_World.s_frame) ? m_bodies_used : 0;

		public SpriteRenderer Body( int slot ) => m_bodies[ slot ];

		// Every picture of the frame is in: what was not kept is switched off
		public void End_Frame()
		{
			Begin();

			Hide_From( m_bodies,  m_bodies_used );
			Hide_From( m_shadows, m_shadows_used );

			m_count = m_bodies_used;
		}

		// The first picture of a frame starts the renderers again from the first
		void Begin()
		{
			if( m_frame == Game_World.s_frame )
				return;

			m_frame        = Game_World.s_frame;
			m_bodies_used  = 0;
			m_shadows_used = 0;

			m_placed.Clear();
		}

		// s on the next body renderer, and its shadow if it casts one
		void Put( in Look s )
		{
			Begin();

			Object            owner = m_owner;
			Draw_Order.Moment when  = new Draw_Order.Moment { view = m_view, assembly = m_assembly };

			// What is on an assembly draws with it (as the original drew it with the assembly), not on the top one
			if( (when.view == Draw_Order.View.Own) && Mounted( owner ) )
				when.mounted_on = (m_assembly_frame == Game_World.s_frame) ? m_assembly + 1 : 1;

			UnityEngine.Sprite picture  = s.own;
			Sprite_Cell        cell     = s.gfx.Clamped_Cell( s.cell );
			bool               flip_x   = false, flip_y = false;
			bool               scrolled = s.scrolled;
			v2d                uv_pos   = s.uv_pos, uv_size = s.uv_size;

			if( picture == null )
				picture = s.gfx.Unity_Sprite( s.cell, out flip_x, out flip_y );

			if( cell == null )
				return;

			// A cell with no sprite of its own (it runs off the texture): that part of the whole texture
			if( picture == null )
			{
				picture = Whole( s.gfx );

				if( picture == null )
					return;

				if( !scrolled )
				{
					scrolled = true;
					uv_pos   = cell.pos;
					uv_size  = cell.size;
				}
			}

			if( !Draw_Order.Of( s.gfx, when, out Draw_Order.Place place, out Draw_Order.Place cast, out bool shadowed ) )
				return;

			// How many of this object's pictures of the same sheet draw go under this one. The ground engine flames'
			// first showing is its own: the second does not stack on it
			bool flames = (when.view == Draw_Order.View.Flames);
			int  under  = 0;

			if( m_layered )
			{
				under = m_bodies_used;
			}
			else if( !m_flat )
			{
				foreach( Placed p in m_placed )
				{
					if( (p.gfx == s.gfx) && (p.flames == flames) && p.place.Same( place ) )
						under++;
				}

				under = Mathf.Min( under, Draw_Order.SPAN - 1 );

				m_placed.Add( new Placed { gfx = s.gfx, flames = flames, place = place } );
			}

			under += s.raise;

			if( s.over != null )
			{
				Draw_Order.Place top = Draw_Order.Top( s.over );

				if( top.Over( place ) )
					place = top;
			}

			Material material = (s.material != null) ? s.material : m_materials[ (int)s.blend ];
			Color    colour   = new Color( s.colour.x, s.colour.y, s.colour.z, s.colour.w );
			int      order    = Mathf.Min( place.order + under, short.MaxValue );

			flip_x ^= ((s.anchor & Anchor.Mirror_X) != 0);
			flip_y ^= ((s.anchor & Anchor.Mirror_Y) != 0);

			// What sits on an assembly has no dropped shadow (the original drew and cleared an assembly's frames
			// before it drew the shadows)
			shadowed &= ReferenceEquals( owner, null ) || !(owner.m_parent is NME_Asm_Object);

			Kept state = new Kept
			{
				picture  = picture, material = material, colour = colour, layer = place.Layer_ID, order = order,
				flip_x   = flip_x, flip_y = flip_y, scrolled = scrolled,
				uv_pos   = scrolled ? uv_pos  : default,
				uv_size  = scrolled ? uv_size : default
			};

			int shadow_slot = shadowed ? m_shadows_used++ : -1;

			Put_Kept( owner, s, cell, ref state, m_bodies_used++, shadow_slot, cast );
		}

		// On an assembly, directly or by way of what it hangs from (a silo's launcher)
		static bool Mounted( Object owner )
		{
			if( ReferenceEquals( owner, null ) )
				return( false );

			for( Object p = owner.m_parent; p != null; p = p.m_parent )
			{
				if( p is NME_Asm_Object )
					return( true );
			}

			return( false );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A picture on body renderer 'slot' (and shadow renderer 'shadow_slot', -1: no shadow). state has what the
		// renderer should look like; its place (beside the object, or in the world with no object) is added here
		void Put_Kept( Object owner, in Look s, Sprite_Cell cell, ref Kept state, int slot, int shadow_slot, Draw_Order.Place cast )
		{
			while( m_kept.Count <= slot )
				m_kept.Add( default );

			while( m_from.Count <= slot )
				m_from.Add( default );

			bool           appears = (slot >= m_bodies.Count) || !m_bodies[ slot ].enabled;
			SpriteRenderer body    = Renderer_At( m_bodies, slot );
			Kept           was     = m_kept[ slot ];

			bool free = ReferenceEquals( owner, null );

			if( free )
			{
				if( s_sequence_frame != Game_World.s_frame )
				{
					s_sequence       = 0;
					s_sequence_frame = Game_World.s_frame;
				}

				state.depth = -DEPTH_STEP * (s_sequence++ % SEQUENCE_WRAP);
			}
			else
				state.depth = (appears || !was.set) ? -DEPTH_STEP * (s_appeared++ % APPEARED_WRAP) : was.depth;

			// Where it sits: beside the object, worked out again only when something it comes from has changed; with no
			// object, in the world, which moves under it as the camera does
			Game_Window window = App.app.m_window;

			From from = new From
			{
				picture = state.picture, offset = free ? s.pos : s.pos - owner.m_osp, size = s.size, screen = window.Get_Size(),
				angle = s.angle, rot = free ? 0.0f : owner.m_rot,
				k = free ? Game_World.Depth_K( s.scale ) * s.near : Game_World.Depth_K( owner.m_scale ),
				units = Game_World.Units(), aspect = window.Get_Aspect(), tall = window.Get_Viewport_Aspect(),
				paspect = cell.paspect, anchor = s.anchor, flip_x = state.flip_x, flip_y = state.flip_y
			};

			if( free )
			{
				Stand( state.picture, cell, s, state.flip_x, state.flip_y, out state.at, out state.turn, out state.scale );
			}
			else if( was.set && from.Same( m_from[ slot ] ) )
			{
				state.at    = was.at;
				state.turn  = was.turn;
				state.scale = was.scale;
			}
			else
			{
				Beside( from, out state.at, out state.turn, out state.scale );
				m_from[ slot ] = from;
			}

			Write( body, was, state );

			state.set      = true;
			m_kept[ slot ] = state;

			if( shadow_slot < 0 )
				return;

			// Its shadow: the same picture, a fixed way across and down the screen whichever way the object is turned
			while( m_kept_shadow.Count <= shadow_slot )
				m_kept_shadow.Add( default );

			SpriteRenderer shadow = Renderer_At( m_shadows, shadow_slot );
			Kept           old    = m_kept_shadow[ shadow_slot ];
			Kept           next   = state;

			float   g      = from.units / from.k;
			v2d     reach  = SHADOW_OFFSET * m_shadow_reach;
			Vector3 across = new Vector3( reach.x * g, -reach.y * from.aspect * g, 0.0f );

			next.material = old.set ? old.material : shadow.sharedMaterial;		// the prefab's own
			next.colour   = new Color( 0.0f, 0.0f, 0.0f, state.colour.a * SHADOW_ALPHA );
			next.layer    = cast.Layer_ID;
			next.order    = cast.order;
			next.at       = state.at + (Quaternion.Euler( 0.0f, 0.0f, -from.rot * Mathf.Rad2Deg ) * across);

			Write( shadow, old, next );

			m_kept_shadow[ shadow_slot ] = next;
		}

		// Writes to r what differs between was (what it holds) and now
		static void Write( SpriteRenderer r, in Kept was, in Kept now )
		{
			bool all = !was.set;

			if( all || !ReferenceEquals( now.material, was.material ) )   r.sharedMaterial = now.material;
			if( all || (now.layer != was.layer) )                         r.sortingLayerID = now.layer;
			if( all || (now.order != was.order) )                         r.sortingOrder   = now.order;
			if( all || !ReferenceEquals( now.picture, was.picture ) )     r.sprite         = now.picture;
			if( all || (now.flip_x != was.flip_x) )                       r.flipX          = now.flip_x;
			if( all || (now.flip_y != was.flip_y) )                       r.flipY          = now.flip_y;
			if( all || (now.colour != was.colour) )                       r.color          = now.colour;

			if( all || (now.depth != was.depth) || !now.at.Equals( was.at ) || (now.turn != was.turn) )
				r.transform.SetLocalPositionAndRotation( now.at + new Vector3( 0.0f, 0.0f, now.depth ),
				                                         Quaternion.Euler( 0.0f, 0.0f, now.turn ) );

			if( all || !now.scale.Equals( was.scale ) )
				r.transform.localScale = now.scale;

			if( all || (now.scrolled != was.scrolled) || !ReferenceEquals( now.picture, was.picture ) ||
			    (now.uv_pos.x != was.uv_pos.x) || (now.uv_pos.y != was.uv_pos.y) ||
			    (now.uv_size.x != was.uv_size.x) || (now.uv_size.y != was.uv_size.y) )
				Scroll( r, now.picture, now.scrolled, now.uv_pos, now.uv_size );
		}

		// Where a kept picture goes beside its object's transform, which stands at the object's m_osp turned by m_rot
		static void Beside( in From f, out Vector3 at, out float turn, out Vector3 scale )
		{
			v2d size = f.size;

			// Height from the cell
			if( size.y < 0.0f )
				size.y = size.x / f.paspect * f.tall;

			v2d handle = Handle( f.anchor, size, f.screen, f.angle );

			// World units: a screen's width is units / k of them at this depth
			float g = f.units / f.k;

			scale = Scale_Of( f.picture, size.x * g, size.y * f.aspect * g );
			turn  = (f.angle - f.rot) * Mathf.Rad2Deg;

			Vector3 from_object = new Vector3( (f.offset.x + (handle.x / f.screen.x)) * g,
			                                   -(f.offset.y - (handle.y / f.screen.y)) * f.aspect * g, 0.0f );

			at = (Quaternion.Euler( 0.0f, 0.0f, -f.rot * Mathf.Rad2Deg ) * from_object) -
			     (Quaternion.Euler( 0.0f, 0.0f, turn ) * Vector3.Scale( Middle( f.picture, f.flip_x, f.flip_y ), scale ));
		}

		// The handle the anchor puts at the position, turned with the picture (in pixels, y up)
		static v2d Handle( Anchor anchor, v2d size, v2d screen, float angle )
		{
			v2d handle = new v2d( 0.0f, 0.0f );

			if( (anchor & Anchor.Left)   != 0 )  handle.x += size.x * screen.x * 0.5f;
			if( (anchor & Anchor.Right)  != 0 )  handle.x -= size.x * screen.x * 0.5f;
			if( (anchor & Anchor.Top)    != 0 )  handle.y -= size.y * screen.y * 0.5f;
			if( (anchor & Anchor.Bottom) != 0 )  handle.y += size.y * screen.y * 0.5f;

			handle.Rotate( angle );

			return( handle );
		}

		// The transform scale that makes picture width by height world units
		static Vector3 Scale_Of( UnityEngine.Sprite picture, float width, float height )
		{
			Rect  rect = picture.rect;
			float ppu  = picture.pixelsPerUnit;

			return( new Vector3( width / (rect.width / ppu), height / (rect.height / ppu), 1.0f ) );
		}

		// From the sprite's pivot to the middle of its cell, which goes on the position wherever the pivot is
		static Vector3 Middle( UnityEngine.Sprite picture, bool flip_x, bool flip_y )
		{
			Vector2 middle = ((picture.rect.size * 0.5f) - picture.pivot) / picture.pixelsPerUnit;

			if( flip_x )  middle.x = -middle.x;
			if( flip_y )  middle.y = -middle.y;

			return( middle );
		}

		// ----------------------------------------------------------------------------------------------------------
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
			Texture2D texture = gfx.Get_Texture( 0 );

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
		static void Scroll( SpriteRenderer r, UnityEngine.Sprite picture, bool scrolled, v2d pos, v2d size )
		{
			if( !scrolled )
			{
				if( r.HasPropertyBlock() )
					r.SetPropertyBlock( null );

				return;
			}

			Vector4 own    = UnityEngine.Sprites.DataUtility.GetOuterUV( picture );		// min x, y, max x, y
			Vector2 scale  = new Vector2( size.x / (own.z - own.x), size.y / (own.w - own.y) );
			Vector2 offset = new Vector2( pos.x - (own.x * scale.x), (1.0f - pos.y - size.y) - (own.y * scale.y) );

			if( s_block == null )
				s_block = new MaterialPropertyBlock();

			r.GetPropertyBlock( s_block );
			s_block.SetVector( UV_TRANSFORM, new Vector4( scale.x, scale.y, offset.x, offset.y ) );
			r.SetPropertyBlock( s_block );
		}

		// Where the batch quad would be (Sprite.Quad), as a sprite's place in the game world; turn in degrees
		static void Stand( UnityEngine.Sprite picture, Sprite_Cell cell, in Look s, bool flip_x, bool flip_y,
		                   out Vector3 at, out float turn, out Vector3 scale )
		{
			Game_Window window = App.app.m_window;
			v2d         screen = window.Get_Size();
			v2d         size   = s.size;

			// Height from the cell
			if( size.y < 0.0f )
				size.y = size.x / cell.paspect * window.Get_Viewport_Aspect();

			v2d handle = Handle( s.anchor, size, screen, s.angle );

			v2d osp = new v2d( s.pos.x + (handle.x / screen.x), s.pos.y - (handle.y / screen.y) );

			// World units: a screen's width is Units() / k of them at this depth
			float k      = Game_World.Depth_K( s.scale ) * s.near;
			float g      = Game_World.Units() / k;
			float width  = size.x * g;
			float height = size.y * window.Get_Aspect() * g;

			scale = Scale_Of( picture, width, height );
			turn  = s.angle * Mathf.Rad2Deg;
			at    = Game_World.From_Screen( osp, k ) -
			        (Quaternion.Euler( 0.0f, 0.0f, turn ) * Vector3.Scale( Middle( picture, flip_x, flip_y ), scale ));
		}
	}
}
