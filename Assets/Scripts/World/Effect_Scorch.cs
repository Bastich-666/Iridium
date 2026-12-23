// --------------------------------------------------------------------------------------------------------------
// Enhancement (James, 2026-12-23): scorch marks on the rock near a blast, after Thrusters 2's Scorch. A ragged
// dark patch that glows orange for a moment, holds, and fades away.
//
// The marks are not objects: they are a few points handed to Iridium/Sprite, which darkens the pixels of the tile
// layers within them. So a mark only ever shows on rock, scrolls with it, and never marks ships or open space.
// Each is fixed in the game world at the depth of what blew up, so only the layer at that depth takes it.
// Look only: nothing in the game reads them.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public static class Effect_Scorch
	{
		const int   MAX_MARKS = 32;			// as SCORCHES in the shader; full: the oldest is reused
		const float HOLD      = 20.0f;		// seconds at full darkness
		const float FADE      = 8.0f;		// then fading out over this
		const float EMBER     = 1.2f;		// the orange glow dies away over this
		const float RADIUS    = 0.75f;		// a mark's radius over the blast's size

		static readonly int ID_Marks = Shader.PropertyToID( "_Scorches" );
		static readonly int ID_State = Shader.PropertyToID( "_ScorchStates" );
		static readonly int ID_Count = Shader.PropertyToID( "_ScorchCount" );

		static Vector4[] s_marks = new Vector4[ MAX_MARKS ];	// world x, y, z, radius
		static Vector4[] s_state = new Vector4[ MAX_MARKS ];	// strength, ember
		static float[]   s_age   = new float[ MAX_MARKS ];
		static int       s_count;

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

			v2d     osp    = App.app.Get_OSP( pos, scale ) + new v2d(0.5f,0.5f);
			float   k      = Game_World.Depth_K( scale );
			Vector3 at     = Game_World.From_Screen( osp, k );
			float   radius = Mathf.Clamp( size, 0.02f, 0.14f ) * RADIUS * Game_World.Units() / k;
			int     slot   = -1;

			// Going off again on the same spot darkens the mark that is there
			for( int i=0; i<s_count; i++ )
			{
				Vector3 d = at - (Vector3)s_marks[ i ];

				if( d.sqrMagnitude < (0.25f * radius * radius) )
				{
					slot   = i;
					radius = Mathf.Max( radius, s_marks[ i ].w );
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
					slot = 0;

					for( int i=1; i<MAX_MARKS; i++ )
					{
						if( s_age[ i ] > s_age[ slot ] )
							slot = i;
					}
				}
			}

			s_marks[ slot ] = new Vector4( at.x, at.y, at.z, radius );
			s_age[ slot ]   = 0.0f;
		}

		// Once a frame: ages the marks (not while paused) and hands them to the shader
		public static void Tick( float seconds )
		{
			for( int i=0; i<s_count; i++ )
			{
				s_age[ i ] += seconds;

				float age = s_age[ i ];

				s_state[ i ] = new Vector4( Mathf.Clamp01( (HOLD + FADE - age) / FADE ), Mathf.Clamp01( 1.0f - (age / EMBER) ), 0.0f, 0.0f );
			}

			// Faded ones go
			for( int i=s_count-1; i>=0; i-- )
			{
				if( s_age[ i ] >= (HOLD + FADE) )
				{
					s_count--;
					s_marks[ i ] = s_marks[ s_count ];
					s_state[ i ] = s_state[ s_count ];
					s_age[ i ]   = s_age[ s_count ];
				}
			}

			if( s_count > 0 )
			{
				Shader.SetGlobalVectorArray( ID_Marks, s_marks );
				Shader.SetGlobalVectorArray( ID_State, s_state );
			}

			Shader.SetGlobalInt( ID_Count, s_count );
		}
	}
}
