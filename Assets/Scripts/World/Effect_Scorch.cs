// --------------------------------------------------------------------------------------------------------------
// Enhancement (James, 2026-12-23): scorch marks near a blast, after Thrusters 2's Scorch. A ragged dark patch that
// glows orange for a moment, holds, and fades away.
//
// The marks are not objects: they are a few points handed to the shaders, which darken the pixels within them.
// A blast marks what is drawn under it, and nothing if that is open space:
//   - a section of an assembly (James, 2026-12-29: ships and platforms). The mark is pinned to that section, moves
//     and turns with it, and shows on the whole of that assembly (Iridium/Object). It goes when the section does.
//   - else the tile layer under it (Iridium/Tile), fixed in the game world at that layer's depth (many things stand
//     a little in front of their rock).
//
// Many are remembered, and those on the screen are handed to the shaders. One on the screen is never dropped to
// make room. Look only: nothing in the game reads them.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public static class Effect_Scorch
	{
		const int   MAX_MARKS      = 256;	// remembered on the tile layers
		const int   MAX_SHOWN      = 64;	// as SCORCHES in Tile.shader: the most on the screen at once
		const int   MAX_HULL       = 128;	// remembered on assemblies
		const int   MAX_HULL_SHOWN = 32;	// as HULL_SCORCHES in Object.shader
		const float HOLD           = 20.0f;	// seconds at full darkness
		const float FADE           = 8.0f;	// then fading out over this
		const float EMBER          = 1.2f;	// the orange glow dies away over this
		const float RADIUS         = 0.75f;	// a mark's radius over the blast's size
		const float REACH          = 1.4f;	// how far the ragged edge goes past the radius (as the shader)
		const float HULL_GAP       = 0.26f;	// how far in front of an assembly's depth a blast still marks it
		const float HULL_INSET     = 0.85f;	// the part of a section's picture that counts as hit (its edges are clear)

		static readonly int ID_Marks      = Shader.PropertyToID( "_Scorches" );
		static readonly int ID_State      = Shader.PropertyToID( "_ScorchStates" );
		static readonly int ID_Count      = Shader.PropertyToID( "_ScorchCount" );
		static readonly int ID_Hull_Marks = Shader.PropertyToID( "_HullScorches" );
		static readonly int ID_Hull_State = Shader.PropertyToID( "_HullStates" );
		static readonly int ID_Hull_Count = Shader.PropertyToID( "_HullScorchCount" );
		static readonly int ID_Hull       = Shader.PropertyToID( "_Hull" );

		// On the tile layers
		static Vector4[] s_marks = new Vector4[ MAX_MARKS ];	// world x, y, z, radius
		static float[]   s_age   = new float[ MAX_MARKS ];
		static int       s_count;

		static readonly Vector4[] s_shown = new Vector4[ MAX_SHOWN ];	// the shader's: those on the screen
		static readonly Vector4[] s_state = new Vector4[ MAX_SHOWN ];	// strength, ember

		// On assemblies, each in its section's picture's own space
		struct Hull_Mark
		{
			public NME_Asm_Object part;
			public Vector2        at;			// in the section renderer's units
			public float          radius;		// likewise
			public float          turn;			// the renderer's angle when it was made, degrees
			public float          seed, age;
		}

		static readonly Hull_Mark[] s_hull = new Hull_Mark[ MAX_HULL ];
		static int                  s_hull_count;

		static readonly Vector4[] s_hull_shown = new Vector4[ MAX_HULL_SHOWN ];
		static readonly Vector4[] s_hull_state = new Vector4[ MAX_HULL_SHOWN ];

		// The sections shown in the last frame that showed any, in draw order, and the assemblies that have marks
		static readonly Dictionary<NME_Asm_Object, SpriteRenderer> s_parts  = new Dictionary<NME_Asm_Object, SpriteRenderer>();
		static readonly List<NME_Asm_Object>                       s_order  = new List<NME_Asm_Object>();
		static readonly Dictionary<NME_Asm, int>                   s_ids    = new Dictionary<NME_Asm, int>();
		static readonly HashSet<NME_Asm>                           s_marked = new HashSet<NME_Asm>();
		static int                                                 s_parts_frame = -1;
		static MaterialPropertyBlock                               s_block;

		public static void Clear()
		{
			s_count      = 0;
			s_hull_count = 0;

			s_parts.Clear();
			s_order.Clear();
			s_ids.Clear();
			s_marked.Clear();
			s_parts_frame = -1;

			Shader.SetGlobalInt( ID_Count, 0 );
			Shader.SetGlobalInt( ID_Hull_Count, 0 );
		}

		// pos: where it blew up (a game position), scale: its game depth, size: the blast's size in screen widths
		public static void Add( v2d pos, float scale, float size )
		{
			if( !Game_World.Active() )
				return;

			v2d   osp   = App.app.Get_OSP( pos, scale ) + new v2d(0.5f,0.5f);
			float reach = Mathf.Clamp( size, 0.02f, 0.14f ) * RADIUS;	// the mark's radius on screen
			float k_hit = Game_World.Depth_K( scale );

			// An assembly under the blast takes the mark, else the rock
			if( Add_Hull( osp, k_hit, reach ) )
				return;

			if( !App.app.m_level.m_tiles.Rock_Under( osp, k_hit, reach * 0.5f, out float k ) )
				return;

			Vector3 at     = Game_World.From_Screen( osp, k );
			float   radius = reach * Game_World.Units() / k;
			int     slot   = -1;

			// Going off again on the same spot, or well inside a mark there is, darkens that one
			for( int i=0; i<s_count; i++ )
			{
				Vector3 d    = at - (Vector3)s_marks[ i ];
				float   wide = Mathf.Max( radius, s_marks[ i ].w );

				if( d.sqrMagnitude < (0.25f * wide * wide) )
				{
					slot   = i;
					radius = wide;
					at     = s_marks[ i ];
					break;
				}
			}

			if( slot < 0 )
			{
				if( s_count < MAX_MARKS )
					slot = s_count++;
				else
				{
					// Full: the oldest of those off the screen makes way
					for( int i=0; i<s_count; i++ )
					{
						if( ((slot < 0) || (s_age[ i ] > s_age[ slot ])) && !On_Screen( s_marks[ i ] ) )
							slot = i;
					}

					if( slot < 0 )
						return;
				}
			}

			s_marks[ slot ] = new Vector4( at.x, at.y, at.z, radius );
			s_age[ slot ]   = 0.0f;
		}

		// A mark on the assembly section drawn under screen point osp, if there is one (the nearest, then the topmost)
		static bool Add_Hull( v2d osp, float k_hit, float reach )
		{
			NME_Asm_Object part = null;
			SpriteRenderer hull = null;
			Vector3        at   = default;
			float          near = 0.0f;

			foreach( NME_Asm_Object p in s_order )
			{
				if( !s_parts.TryGetValue( p, out SpriteRenderer r ) || (r == null) || !r.enabled )
					continue;

				float k = Game_World.Depth_K( p.m_assembly.m_scale );

				if( (k > (k_hit + 0.005f)) || (k < (k_hit - HULL_GAP)) || (k < near) )
					continue;

				Vector3 point = Game_World.From_Screen( osp, k );

				point.z = r.transform.position.z;

				if( !Hits( r, point ) )
					continue;

				part = p;
				hull = r;
				at   = point;
				near = k;
			}

			if( part == null )
				return( false );

			Transform t      = hull.transform;
			Vector2   local  = t.InverseTransformPoint( at );
			float     radius = reach * Game_World.Units() / near / Mathf.Max( Mathf.Abs( t.lossyScale.x ), 0.0001f );
			int       slot   = -1;

			for( int i=0; i<s_hull_count; i++ )
			{
				float wide = Mathf.Max( radius, s_hull[ i ].radius );

				if( ReferenceEquals( s_hull[ i ].part, part ) && ((local - s_hull[ i ].at).sqrMagnitude < (0.25f * wide * wide)) )
				{
					slot   = i;
					radius = wide;
					local  = s_hull[ i ].at;
					break;
				}
			}

			if( slot < 0 )
			{
				if( s_hull_count < MAX_HULL )
					slot = s_hull_count++;
				else
				{
					// Full: the oldest of those on sections out of view makes way
					for( int i=0; i<s_hull_count; i++ )
					{
						if( ((slot < 0) || (s_hull[ i ].age > s_hull[ slot ].age)) && !s_parts.ContainsKey( s_hull[ i ].part ) )
							slot = i;
					}

					if( slot < 0 )
						return( true );
				}
			}

			s_hull[ slot ] = new Hull_Mark
			{
				part = part, at = local, radius = radius, turn = t.eulerAngles.z,
				seed = (local.x * 7.3f) + (local.y * 3.1f), age = 0.0f
			};

			s_marked.Add( part.m_assembly );

			return( true );
		}

		// Whether a world point is on a section's picture
		static bool Hits( SpriteRenderer r, Vector3 point )
		{
			Vector3 p = r.transform.InverseTransformPoint( point );
			Bounds  b = r.sprite.bounds;

			if( r.flipX ) p.x = -p.x;
			if( r.flipY ) p.y = -p.y;

			return( (Mathf.Abs( p.x - b.center.x ) <= (b.extents.x * HULL_INSET)) &&
			        (Mathf.Abs( p.y - b.center.y ) <= (b.extents.y * HULL_INSET)) );
		}

		// A section of an assembly has been shown on renderer r this frame
		public static void Hull_Shown( NME_Asm_Object part, SpriteRenderer r )
		{
			if( s_parts_frame != Game_World.s_frame )
			{
				s_parts_frame = Game_World.s_frame;
				s_parts.Clear();
				s_order.Clear();
			}

			s_parts[ part ] = r;
			s_order.Add( part );

			// Which marks its renderer shows (only those of an assembly with marks are set apart to draw)
			float owner = s_marked.Contains( part.m_assembly ) ? Owner( part.m_assembly ) : 0;

			if( s_block == null )
				s_block = new MaterialPropertyBlock();

			r.GetPropertyBlock( s_block );

			if( s_block.GetFloat( ID_Hull ) != owner )
			{
				s_block.SetFloat( ID_Hull, owner );
				r.SetPropertyBlock( s_block );
			}
		}

		static int Owner( NME_Asm assembly )
		{
			if( !s_ids.TryGetValue( assembly, out int id ) )
			{
				id = s_ids.Count + 1;
				s_ids.Add( assembly, id );
			}

			return( id );
		}

		// The object is to be another section: the marks of the one it was go
		public static void Forget( NME_Asm_Object part )
		{
			for( int i=s_hull_count-1; i>=0; i-- )
			{
				if( ReferenceEquals( s_hull[ i ].part, part ) )
					s_hull[ i ] = s_hull[ --s_hull_count ];
			}

			s_parts.Remove( part );
		}

		// Whether any of a mark is in the picture
		static bool On_Screen( Vector4 mark )
		{
			Vector3 c = Game_World.Camera_Position();
			float   g = Game_World.Units();
			float   a = App.app.m_window.Get_Aspect();
			float   k = g / (mark.z + g);					// the depth factor, from the depth
			float   x = 0.5f + ((mark.x - c.x) * k / g);
			float   y = 0.5f + ((c.y - mark.y) * k / (g * a));
			float   r = mark.w * REACH * k / g;

			return( ((x + r) > 0.0f) && ((x - r) < 1.0f) && ((y + (r / a)) > 0.0f) && ((y - (r / a)) < 1.0f) );
		}

		// Once a frame, after the pictures are placed: ages the marks (not while paused) and hands those on the screen
		// to the shaders
		public static void Tick( float seconds )
		{
			Tick_Tiles( seconds );
			Tick_Hulls( seconds );
		}

		static void Tick_Tiles( float seconds )
		{
			for( int i=0; i<s_count; i++ )
				s_age[ i ] += seconds;

			// Faded ones go
			for( int i=s_count-1; i>=0; i-- )
			{
				if( s_age[ i ] >= (HOLD + FADE) )
				{
					s_count--;
					s_marks[ i ] = s_marks[ s_count ];
					s_age[ i ]   = s_age[ s_count ];
				}
			}

			int shown = 0;

			if( (s_count > 0) && Game_World.Active() )
			{
				for( int i=0; i<s_count; i++ )
				{
					if( On_Screen( s_marks[ i ] ) )
						Show( s_shown, s_state, ref shown, s_marks[ i ], State( s_age[ i ], 0.0f, 0.0f ) );
				}
			}

			if( shown > 0 )
			{
				Shader.SetGlobalVectorArray( ID_Marks, s_shown );
				Shader.SetGlobalVectorArray( ID_State, s_state );
			}

			Shader.SetGlobalInt( ID_Count, shown );
		}

		static void Tick_Hulls( float seconds )
		{
			int shown = 0;

			s_marked.Clear();

			for( int i=s_hull_count-1; i>=0; i-- )
			{
				s_hull[ i ].age += seconds;

				if( s_hull[ i ].age >= (HOLD + FADE) )
				{
					s_hull[ i ] = s_hull[ --s_hull_count ];
					continue;
				}

				NME_Asm_Object part = s_hull[ i ].part;

				s_marked.Add( part.m_assembly );

				if( (s_parts_frame != Game_World.s_frame) || !s_parts.TryGetValue( part, out SpriteRenderer r ) || (r == null) )
					continue;

				Transform t    = r.transform;
				Vector3   at   = t.TransformPoint( s_hull[ i ].at );
				float     turn = Mathf.DeltaAngle( s_hull[ i ].turn, t.eulerAngles.z ) * Mathf.Deg2Rad;

				Show( s_hull_shown, s_hull_state, ref shown,
				      new Vector4( at.x, at.y, s_hull[ i ].seed, s_hull[ i ].radius * Mathf.Abs( t.lossyScale.x ) ),
				      State( s_hull[ i ].age, turn, Owner( part.m_assembly ) ) );
			}

			if( shown > 0 )
			{
				Shader.SetGlobalVectorArray( ID_Hull_Marks, s_hull_shown );
				Shader.SetGlobalVectorArray( ID_Hull_State, s_hull_state );
			}

			Shader.SetGlobalInt( ID_Hull_Count, shown );
		}

		static Vector4 State( float age, float turn, float owner )
		{
			return( new Vector4( Mathf.Clamp01( (HOLD + FADE - age) / FADE ), Mathf.Clamp01( 1.0f - (age / EMBER) ), turn, owner ) );
		}

		// Adds a mark to a shader's list. When it is full the smallest are left out (mark.w is the radius)
		static void Show( Vector4[] marks, Vector4[] states, ref int shown, Vector4 mark, Vector4 state )
		{
			int slot = shown;

			if( shown < marks.Length )
				shown++;
			else
			{
				slot = 0;

				for( int i=1; i<marks.Length; i++ )
				{
					if( marks[ i ].w < marks[ slot ].w )
						slot = i;
				}

				if( mark.w <= marks[ slot ].w )
					return;
			}

			marks[ slot ]  = mark;
			states[ slot ] = state;
		}
	}
}
