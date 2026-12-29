// --------------------------------------------------------------------------------------------------------------
// Enhancement (James, 2026-12-23): scorch marks on the rock near a blast, after Thrusters 2's Scorch. A ragged
// dark patch that glows orange for a moment, holds, and fades away.
//
// The marks are not objects: they are a few points handed to Iridium/Tile, which darkens the pixels of the tile
// layers within them. So a mark only ever shows on rock, scrolls with it, and never marks ships or open space.
// Each is fixed in the game world on the rock drawn under the blast when it went off, at that layer's depth (many
// things stand a little in front of their rock). A blast with no rock under it makes none.
//
// Many are remembered, and those on the screen are handed to the shader. One on the screen is never dropped to
// make room. Look only: nothing in the game reads them.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public static class Effect_Scorch
	{
		const int   MAX_MARKS = 256;		// remembered
		const int   MAX_SHOWN = 64;			// as SCORCHES in the shader: the most on the screen at once
		const float HOLD      = 20.0f;		// seconds at full darkness
		const float FADE      = 8.0f;		// then fading out over this
		const float EMBER     = 1.2f;		// the orange glow dies away over this
		const float RADIUS    = 0.75f;		// a mark's radius over the blast's size
		const float REACH     = 1.4f;		// how far the ragged edge goes past the radius (as the shader)

		static readonly int ID_Marks = Shader.PropertyToID( "_Scorches" );
		static readonly int ID_State = Shader.PropertyToID( "_ScorchStates" );
		static readonly int ID_Count = Shader.PropertyToID( "_ScorchCount" );

		static Vector4[] s_marks = new Vector4[ MAX_MARKS ];	// world x, y, z, radius
		static float[]   s_age   = new float[ MAX_MARKS ];
		static int       s_count;

		static readonly Vector4[] s_shown = new Vector4[ MAX_SHOWN ];	// the shader's: those on the screen
		static readonly Vector4[] s_state = new Vector4[ MAX_SHOWN ];	// strength, ember

		public static void Clear()
		{
			s_count = 0;
			Shader.SetGlobalInt( ID_Count, 0 );
		}

		// pos: where it blew up (a game position), scale: its game depth, size: the blast's size in screen widths
		public static void Add( v2d pos, float scale, float size )
		{
			if( !Game_World.Active() )
				return;

			v2d osp = App.app.Get_OSP( pos, scale ) + new v2d(0.5f,0.5f);

			// The rock it marks
			float reach = Mathf.Clamp( size, 0.02f, 0.14f ) * RADIUS;	// the mark's radius on screen

			if( !App.app.m_level.m_tiles.Rock_Under( osp, Game_World.Depth_K( scale ), reach * 0.5f, out float k ) )
				return;

			Vector3 at     = Game_World.From_Screen( osp, k );
			float   radius = reach * Game_World.Units() / k;
			int     slot   = -1;

			// Going off again on the same spot, or well inside a mark there is, darkens that one
			for( int i=0; i<s_count; i++ )
			{
				Vector3 d     = at - (Vector3)s_marks[ i ];
				float   wide  = Mathf.Max( radius, s_marks[ i ].w );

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

		// Once a frame: ages the marks (not while paused) and hands those on the screen to the shader
		public static void Tick( float seconds )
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
					if( !On_Screen( s_marks[ i ] ) )
						continue;

					int slot = shown;

					if( shown < MAX_SHOWN )
						shown++;
					else
					{
						// More than the shader takes: the smallest are left out
						slot = 0;

						for( int j=1; j<MAX_SHOWN; j++ )
						{
							if( s_shown[ j ].w < s_shown[ slot ].w )
								slot = j;
						}

						if( s_marks[ i ].w <= s_shown[ slot ].w )
							continue;
					}

					float age = s_age[ i ];

					s_shown[ slot ] = s_marks[ i ];
					s_state[ slot ] = new Vector4( Mathf.Clamp01( (HOLD + FADE - age) / FADE ), Mathf.Clamp01( 1.0f - (age / EMBER) ), 0.0f, 0.0f );
				}
			}

			if( shown > 0 )
			{
				Shader.SetGlobalVectorArray( ID_Marks, s_shown );
				Shader.SetGlobalVectorArray( ID_State, s_state );
			}

			Shader.SetGlobalInt( ID_Count, shown );
		}
	}
}
