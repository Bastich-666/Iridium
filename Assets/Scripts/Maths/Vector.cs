// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Math/Vector.h/.cpp
//
// v2d / v3d are kept as their own structs (instead of using Vector2 / Vector3 directly) because
// Unity's Vector2/3 use approximate equality and thresholded normalisation, which would change
// the game maths. They convert implicitly to and from Vector2 / Vector3 for rendering.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	// ==============================================================================================================
	// 2d Vector class
	// ==============================================================================================================
	[Serializable]
	public struct v2d : IEquatable<v2d>
	{
		public float x, y;

		// Constructors
		public v2d( float vx, float vy )
		{
			x = vx;
			y = vy;
		}

		public v2d( float[] xy )
		{
			x = xy[0];
			y = xy[1];
		}

		// Unity conversion
		public static implicit operator Vector2( v2d v )  { return new Vector2( v.x, v.y ); }
		public static implicit operator v2d( Vector2 v )  { return new v2d( v.x, v.y ); }

		// Operators
		public static bool operator ==( v2d a, v2d b )   { return( (a.x == b.x) && (a.y == b.y) ); }
		public static bool operator !=( v2d a, v2d b )   { return( (a.x != b.x) || (a.y != b.y) ); }
		public bool Equals( v2d o )                       { return( this == o ); }
		public override bool Equals( object o )           { return( (o is v2d v) && (this == v) ); }
		public override int GetHashCode()                 { return( x.GetHashCode() ^ (y.GetHashCode() << 2) ); }

		public static v2d operator -( v2d a )             { return new v2d( -a.x, -a.y ); }
		public static v2d operator +( v2d a, v2d b )      { return new v2d( a.x + b.x, a.y + b.y ); }
		public static v2d operator -( v2d a, v2d b )      { return new v2d( a.x - b.x, a.y - b.y ); }
		public static v2d operator *( v2d a, v2d b )      { return new v2d( a.x * b.x, a.y * b.y ); }
		public static v2d operator /( v2d a, v2d b )      { return new v2d( a.x / b.x, a.y / b.y ); }

		// scalar
		public static v2d operator *( v2d a, float v )    { return new v2d( a.x * v, a.y * v ); }
		public static v2d operator *( float v, v2d a )    { return new v2d( a.x * v, a.y * v ); }
		public static v2d operator /( v2d a, float v )    { return new v2d( a.x / v, a.y / v ); }

		// array
		public float this[ int index ]
		{
			get
			{
				switch( index )
				{
					case 0:  return( x );
					case 1:  return( y );
				}
				return( 0.0f );
			}
			set
			{
				switch( index )
				{
					case 1:  y = value; break;
					default: x = value; break;
				}
			}
		}

		// Member functions
		public void Set( float nx, float ny )
		{
			x = nx;
			y = ny;
		}

		public float Magnitude()
		{
			float x2, y2, m;

			x2 = x*x;
			y2 = y*y;
			m  = MathF.Sqrt( x2 + y2 );

			return( m );
		}

		public float Magnitude2()
		{
			float x2, y2, m;

			x2 = x*x;
			y2 = y*y;
			m  = x2 + y2;

			return( m );
		}

		public float DotProduct( v2d vec )
		{
			float xp, yp;

			xp = x * vec.x;
			yp = y * vec.y;

			return( xp + yp );
		}

		public void Normalise()
		{
			float m = Magnitude();

			if( m == 0 )
				return;

			float r = 1.0f / m;

			x *= r;
			y *= r;
		}

		public void Rotate( float zr )
		{
			float sinv, cosv, tx, ty;

			sinv = -MathF.Sin( zr );
			cosv =  MathF.Cos( zr );

			tx = ( x *  cosv ) + ( y * sinv );
			ty = ( x * -sinv ) + ( y * cosv );

			x = tx;
			y = ty;
		}

		public bool Is_Zero()
		{
			if( x != 0.0f )  return( false );
			if( y != 0.0f )  return( false );

			return( true );
		}

		public float Sum()
		{
			return( x + y );
		}

		public void Abs()
		{
			x = MathF.Abs( x );
			y = MathF.Abs( y );
		}

		public void Set_Length( float l )
		{
			Normalise();

			x *= l;
			y *= l;
		}

		// Calculates the point of interception for one object starting at point
		// a with speed vector v and another object starting at point b with a speed of s
		public static bool Interception_Point( v2d a, v2d v, v2d b, float s, out v2d result )
		{
			result = new v2d( 0, 0 );

			v2d   o  = a - b;
			float h1 = v.x * v.x + v.y * v.y - s * s;
			float h2 = o.x * v.x + o.y * v.y;
			float t;

			// problem collapses into a simple linear equation
			if( h1 == 0 )
			{
				t = -(o.x * o.x + o.y * o.y) / (2*h2);
			}

			// solve the quadratic equation
			else
			{
				float minusPHalf = -h2 / h1;

				// term in brackets is h3
				float discriminant = minusPHalf * minusPHalf - (o.x * o.x + o.y * o.y) / h1;

				// no (real) solution then...
				if( discriminant < 0 )
					return( false );

				float root = MathF.Sqrt( discriminant );
				float t1   = minusPHalf + root;
				float t2   = minusPHalf - root;
				float tMin = Math.Min( t1, t2 );
				float tMax = Math.Max( t1, t2 );

				// get the smaller of the two times, unless it's negative
				t = tMin > 0 ? tMin : tMax;

				// we don't want a solution in the past
				if( t < 0 )
					return( false );
			}

			// calculate the point of interception using the found intercept time and return it
			result = new v2d( a.x + t * v.x, a.y + t * v.y );

			return( true );
		}

		public override string ToString() { return( "(" + x + ", " + y + ")" ); }
	}

	// ==============================================================================================================
	// 3d Vector class
	// ==============================================================================================================
	[Serializable]
	public struct v3d : IEquatable<v3d>
	{
		public float x, y, z;

		// Constructors
		public v3d( float vx, float vy, float vz )
		{
			x = vx;
			y = vy;
			z = vz;
		}

		public v3d( float[] vec )
		{
			x = vec[0];
			y = vec[1];
			z = vec[2];
		}

		// Unity conversion
		public static implicit operator Vector3( v3d v )  { return new Vector3( v.x, v.y, v.z ); }
		public static implicit operator v3d( Vector3 v )  { return new v3d( v.x, v.y, v.z ); }

		// v3d = v2d (z = 0)
		public static v3d From( v2d v )                   { return new v3d( v.x, v.y, 0.0f ); }

		// Operators
		public static bool operator ==( v3d a, v3d b )   { return( (a.x == b.x) && (a.y == b.y) && (a.z == b.z) ); }
		public static bool operator !=( v3d a, v3d b )   { return( (a.x != b.x) || (a.y != b.y) || (a.z != b.z) ); }
		public bool Equals( v3d o )                       { return( this == o ); }
		public override bool Equals( object o )           { return( (o is v3d v) && (this == v) ); }
		public override int GetHashCode()                 { return( x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2) ); }

		public static v3d operator -( v3d a )             { return new v3d( -a.x, -a.y, -a.z ); }
		public static v3d operator +( v3d a, v3d b )      { return new v3d( a.x + b.x, a.y + b.y, a.z + b.z ); }
		public static v3d operator -( v3d a, v3d b )      { return new v3d( a.x - b.x, a.y - b.y, a.z - b.z ); }
		public static v3d operator *( v3d a, v3d b )      { return new v3d( a.x * b.x, a.y * b.y, a.z * b.z ); }
		public static v3d operator /( v3d a, v3d b )      { return new v3d( a.x / b.x, a.y / b.y, a.z / b.z ); }

		// v2d
		// ORIGINAL BUG: the C++ v3d (op) v2d operators build the result from a default (zero) v3d and
		// only set x and y, so the result's z is always 0. The compound versions (+=, -= ...) keep z.
		public static v3d operator +( v3d a, v2d b )      { return new v3d( a.x + b.x, a.y + b.y, 0.0f ); }
		public static v3d operator -( v3d a, v2d b )      { return new v3d( a.x - b.x, a.y - b.y, 0.0f ); }
		public static v3d operator *( v3d a, v2d b )      { return new v3d( a.x * b.x, a.y * b.y, 0.0f ); }
		public static v3d operator /( v3d a, v2d b )      { return new v3d( a.x / b.x, a.y / b.y, 0.0f ); }

		public void Add( v2d v )                          { x += v.x; y += v.y; }
		public void Sub( v2d v )                          { x -= v.x; y -= v.y; }
		public void Mul( v2d v )                          { x *= v.x; y *= v.y; }
		public void Div( v2d v )                          { x /= v.x; y /= v.y; }

		// scalar
		public static v3d operator *( v3d a, float v )    { return new v3d( a.x * v, a.y * v, a.z * v ); }
		public static v3d operator *( float v, v3d a )    { return new v3d( a.x * v, a.y * v, a.z * v ); }
		public static v3d operator /( v3d a, float v )    { return new v3d( a.x / v, a.y / v, a.z / v ); }

		// array
		public float this[ int index ]
		{
			get
			{
				switch( index )
				{
					case 0:  return( x );
					case 1:  return( y );
					case 2:  return( z );
				}
				return( 0.0f );
			}
			set
			{
				switch( index )
				{
					case 1:  y = value; break;
					case 2:  z = value; break;
					default: x = value; break;
				}
			}
		}

		// Member functions
		public void Set( float nx, float ny, float nz )
		{
			x = nx;
			y = ny;
			z = nz;
		}

		public float Magnitude()
		{
			float x2, y2, z2, m;

			x2 = x*x;
			y2 = y*y;
			z2 = z*z;
			m  = MathF.Sqrt( x2 + y2 + z2 );

			return( m );
		}

		public float Magnitude2()
		{
			float x2, y2, z2, m;

			x2 = x*x;
			y2 = y*y;
			z2 = z*z;
			m  = x2 + y2 + z2;

			return( m );
		}

		public v3d CrossProduct( v3d vec )
		{
			v3d res;

			res.x = (y * vec.z) - (z * vec.y);
			res.y = (z * vec.x) - (x * vec.z);
			res.z = (x * vec.y) - (y * vec.x);

			return( res );
		}

		public float DotProduct( v3d vec )
		{
			float xp, yp, zp;

			xp = x * vec.x;
			yp = y * vec.y;
			zp = z * vec.z;

			return( xp + yp + zp );
		}

		public void Normalise()
		{
			float m = Magnitude();

			if( m == 0 )
				return;

			float r = 1.0f / m;

			x *= r;
			y *= r;
			z *= r;
		}

		public void Rotate( float xr, float yr )
		{
			float sinv, cosv;
			v3d   tmp;

			sinv  = -MathF.Sin( xr );
			cosv  =  MathF.Cos( xr );

			tmp.x = x;
			tmp.y = (y *  cosv) + (z * sinv);
			tmp.z = (y * -sinv) + (z * cosv);

			sinv  = -MathF.Sin( yr );
			cosv  =  MathF.Cos( yr );

			x = (tmp.x *  cosv) + (tmp.z * sinv);
			y = tmp.y;
			z = (tmp.x * -sinv) + (tmp.z * cosv);
		}

		public void Rotate( float zr )
		{
			float sinv, cosv, tx, ty;

			sinv = -MathF.Sin( zr );
			cosv =  MathF.Cos( zr );

			tx = ( x *  cosv ) + ( y * sinv );
			ty = ( x * -sinv ) + ( y * cosv );

			x = tx;
			y = ty;
		}

		public bool IsZero()
		{
			if( x != 0.0f )  return( false );
			if( y != 0.0f )  return( false );
			if( z != 0.0f )  return( false );

			return( true );
		}

		public float Sum()
		{
			return( x + y + z );
		}

		public void Abs()
		{
			x = MathF.Abs( x );
			y = MathF.Abs( y );
			z = MathF.Abs( z );
		}

		public void SetLength( float l )
		{
			Normalise();

			x *= l;
			y *= l;
			z *= l;
		}

		// Use a rough estimation algorithm to determine the approximate range to the vector from another point in space
		public float GetRange( v3d vb )
		{
			float dx, dy, dz, temp, range;

			dx = MathF.Abs( vb.x - x );
			dy = MathF.Abs( vb.y - y );
			dz = MathF.Abs( vb.z - z );

			if( dx > dy ) { temp = dx; dx = dy; dy = temp; }
			if( dy > dz ) { temp = dy; dy = dz; dz = temp; }
			if( dx > dy ) { temp = dx; dx = dy; dy = temp; }

			range = (float)((dx + (dy * 2.0) + (dz * 4.0)) / 4.0);

			return( range );
		}

		public v3d Reflect( v3d n )
		{
			float dp, res, len;
			v3d   vec, reflect, n1, n2;

			vec = this;
			len = vec.Magnitude();

			n1 = vec;
			n1.Normalise();

			n2 = n;
			n2.Normalise();

			dp  = n1.DotProduct( n2 );
			res = 2.0f * dp;

			reflect = n2 * res;
			reflect.Normalise();
			reflect = reflect * (len * 2.0f);

			vec = vec - reflect;

			return( vec );
		}

		public override string ToString() { return( "(" + x + ", " + y + ", " + z + ")" ); }
	}
}
