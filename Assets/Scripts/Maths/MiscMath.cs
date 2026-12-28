// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Math/Misc Math.h/.cpp plus the MSVC C runtime rand()/srand().
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;

namespace Iridium
{
	public static class MiscMath
	{
		// Angle definitions (exact literals from Misc Math.h)
		public const float Deg2Rad = 0.017453292f;
		public const float Rad2Deg = 57.29577951f;
		public const float PI      = 3.14159265f;
		public const float D0      = 0.0f;
		public const float D1      = 0.01745329f;
		public const float D2      = 0.03490658f;
		public const float D4      = 0.06981317f;
		public const float D8      = 0.13962634f;
		public const float D16     = 0.27925268f;
		public const float D24     = 0.41887896f;
		public const float D32     = 0.55850536f;
		public const float D40     = 0.6981316f;
		public const float D48     = 0.83775792f;
		public const float D56     = 0.97738424f;
		public const float D64     = 1.11701072f;
		public const float D45     = 0.78539816f;
		public const float D90     = 1.57079632f;
		public const float D135    = 2.35619449f;
		public const float D180    = 3.14159265f;
		public const float D225    = 3.92699081f;
		public const float D270    = 4.71238898f;
		public const float D315    = 5.49778714f;
		public const float D360    = 6.28318530f;

		// ----------------------------------------------------------------------------------------------------------
		// Calculate the angle from the x and y distance
		public static float Calc_Angle( float xd, float yd )
		{
			float ang = 0.0f;

			if( (yd == 0) || (xd == 0) )
			{
				if( (yd == 0.0f) && (xd >  0.0f) )    return( D90  );
				if( (yd == 0.0f) && (xd <  0.0f) )    return( D270 );
				if( (yd >  0.0f) && (xd == 0.0f) )    return( 0.0f );
				if( (yd <  0.0f) && (xd == 0.0f) )    return( D180 );
			}
			else
			{
				ang = MathF.Atan( xd / yd );

				if( ( yd < 0.0f ) && ( xd > 0.0f ) ) ang += D180;
				if( ( yd < 0.0f ) && ( xd < 0.0f ) ) ang += D180;
			}

			ang = Wrap_Angle( ang );

			return( ang );
		}

		// Difference between two angles
		public static float Angle_Diff( float a1, float a2 )
		{
			float d;

			d = a1 - a2;

			if( MathF.Abs( d ) > D180 )
			{
				if( d > 0.0f )
					d -= D360;
				else
					d += D360;
			}

			return( d );
		}

		public static v3d Angle_Diff( v3d a1, v3d a2 )
		{
			v3d d;

			d.x = Angle_Diff( a1.x, a2.x );
			d.y = Angle_Diff( a1.y, a2.y );
			d.z = Angle_Diff( a1.z, a2.z );

			return( d );
		}

		// Wrap angle
		public static float Wrap_Angle( float ang )
		{
			while( ang > D360 )
				ang -= D360;

			while( ang < 0.0f )
				ang += D360;

			return( ang );
		}

		public static v3d Wrap_Angle( v3d ang )
		{
			ang.x = Wrap_Angle( ang.x );
			ang.y = Wrap_Angle( ang.y );
			ang.z = Wrap_Angle( ang.z );

			return( ang );
		}

		public static float Clamp_Value( float val, float min, float max )
		{
			if( val < min )
				val = min;

			if( val > max )
				val = max;

			return( val );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Handy floating point random functions
		public static float frand()
		{
			uint  v      = (uint)(rand() % 16284);
			float result = (float)v / 16284.0f;

			return( result );
		}

		public static float frand( float min, float max )
		{
			float range  = max - min;
			float result = (frand() * range) + min;

			return( result );
		}

		// ----------------------------------------------------------------------------------------------------------
		// MSVC C runtime rand() / srand(). The game seeds levels with srand() so the exact
		// generator is needed for identical layouts (stars, blobs, etc).
		static uint s_holdrand = 1;

		public static void srand( uint seed )
		{
			s_holdrand = seed;
		}

		public static int rand()
		{
			s_holdrand = (s_holdrand * 214013u) + 2531011u;

			return( (int)((s_holdrand >> 16) & 0x7fff) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The same generator with a state of its own, for what only the picture uses (flicker, sparkle, smoke), so
		// that the drawing can be rearranged without moving what the game's rand() gives next
		static uint s_lookrand = 1;

		public static void look_srand( uint seed )
		{
			s_lookrand = seed;
		}

#if UNITY_EDITOR
		// The checks can hold it still (-steadyLooks), so that their records compare whatever order things are drawn in
		static readonly bool s_steady_looks = System.Array.IndexOf( System.Environment.GetCommandLineArgs(), "-steadyLooks" ) >= 0;
#endif

		public static int look_rand()
		{
#if UNITY_EDITOR
			if( s_steady_looks )
				return( 8142 );		// look_frand's middle
#endif
			s_lookrand = (s_lookrand * 214013u) + 2531011u;

			return( (int)((s_lookrand >> 16) & 0x7fff) );
		}

		public static float look_frand()
		{
			return( (float)(look_rand() % 16284) / 16284.0f );
		}

		public static float look_frand( float min, float max )
		{
			return( (look_frand() * (max - min)) + min );
		}

		public const int RAND_MAX = 0x7fff;

		// ----------------------------------------------------------------------------------------------------------
		// JEng5 Misc/Misc.cpp
		public static bool Point_In_Box( float xp, float yp, float x, float y, float w, float h )
		{
			if(( xp < x ) || ( yp < y ))
			{
				return( false );
			}

			if(( xp >= x+w ) || ( yp >= y+h ))
			{
				return( false );
			}

			return( true );
		}

		public static bool Point_In_Box( v2d pos, v2d location, v2d size )
		{
			if(( pos.x < location.x ) || ( pos.y < location.y ))
			{
				return( false );
			}

			if(( pos.x >= (location.x + size.x) ) || ( pos.y >= (location.y + size.y) ))
			{
				return( false );
			}

			return( true );
		}
	}
}
