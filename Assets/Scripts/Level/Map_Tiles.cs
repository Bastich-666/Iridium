// --------------------------------------------------------------------------------------------------------------
// Tiled's tile flip flags as Tilemap transform matrices (refactor Phase 3).
//
// Tiled flips a tile diagonally first (swapping its x and y in the y down image), then horizontally, then
// vertically. In a Tilemap (y up) the diagonal flip is (x, y) -> (-y, -x). Each of the 8 combinations is a different
// matrix, so the flags come back exactly from the matrix.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public static class Map_Tiles
	{
		public const uint FLIP_H    = 0x80000000;
		public const uint FLIP_V    = 0x40000000;
		public const uint FLIP_D    = 0x20000000;
		public const uint FLIP_MASK = FLIP_H | FLIP_V | FLIP_D;

		// ----------------------------------------------------------------------------------------------------------
		public static Matrix4x4 Matrix( uint flags )
		{
			Matrix4x4 m = Matrix4x4.identity;

			if( (flags & FLIP_D) != 0 )
			{
				Matrix4x4 d = Matrix4x4.identity;

				d.m00 =  0.0f;  d.m01 = -1.0f;
				d.m10 = -1.0f;  d.m11 =  0.0f;

				m = d * m;
			}

			if( (flags & FLIP_H) != 0 )
				m = Matrix4x4.Scale( new Vector3( -1.0f, 1.0f, 1.0f ) ) * m;

			if( (flags & FLIP_V) != 0 )
				m = Matrix4x4.Scale( new Vector3( 1.0f, -1.0f, 1.0f ) ) * m;

			return( m );
		}

		// The flags whose matrix this is (0 for anything else)
		public static uint Flags( Matrix4x4 m )
		{
			for( uint i=0; i<8; i++ )
			{
				uint      flags = i << 29;
				Matrix4x4 c     = Matrix( flags );

				if( Same( c, m ) )
					return( flags );
			}

			return( 0 );
		}

		static bool Same( Matrix4x4 a, Matrix4x4 b )
		{
			for( int i=0; i<16; i++ )
			{
				if( Mathf.Abs( a[ i ] - b[ i ] ) > 0.001f )
					return( false );
			}

			return( true );
		}
	}
}
