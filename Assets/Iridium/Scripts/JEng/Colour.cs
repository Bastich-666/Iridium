// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Misc/Colour.h/.cpp
//
// RGBA keeps x,y,z,w component names (the game code uses .w for alpha). Converts implicitly to
// UnityEngine.Color for rendering.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;

namespace Iridium
{
	[Serializable]
	public struct RGBA : IEquatable<RGBA>
	{
		public float x, y, z, w;

		// Note: the C++ default constructor sets all components (alpha included) to 0, same as default(RGBA)
		public RGBA( float red, float green, float blue )
		{
			x = red;
			y = green;
			z = blue;
			w = 1.0f;
		}

		public RGBA( float red, float green, float blue, float alpha )
		{
			x = red;
			y = green;
			z = blue;
			w = alpha;
		}

		public static RGBA RGBAi( float a, float b, float c, float d )
		{
			return new RGBA( a/255.0f, b/255.0f, c/255.0f, d/255.0f );
		}

		public static implicit operator Color( RGBA c )   { return new Color( c.x, c.y, c.z, c.w ); }
		public static implicit operator RGBA( Color c )   { return new RGBA( c.r, c.g, c.b, c.a ); }

		public static bool operator ==( RGBA a, RGBA b )
		{
			if( a.x != b.x )    return( false );
			if( a.y != b.y )    return( false );
			if( a.z != b.z )    return( false );
			if( a.w != b.w )    return( false );
			return( true );
		}

		public static bool operator !=( RGBA a, RGBA b )  { return( !(a == b) ); }
		public bool Equals( RGBA o )                       { return( this == o ); }
		public override bool Equals( object o )            { return( (o is RGBA c) && (this == c) ); }
		public override int GetHashCode()                  { return( x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2) ^ (w.GetHashCode() >> 1) ); }

		public static RGBA operator -( RGBA a, RGBA b )    { return new RGBA( a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w ); }
		public static RGBA operator +( RGBA a, RGBA b )    { return new RGBA( a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w ); }
		public static RGBA operator *( RGBA a, RGBA b )    { return new RGBA( a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w ); }
		public static RGBA operator *( RGBA a, float s )   { return new RGBA( a.x * s, a.y * s, a.z * s, a.w * s ); }

		public void Set( float red, float green, float blue, float alpha )
		{
			x = red;
			y = green;
			z = blue;
			w = alpha;
		}

		public uint Get_DWORD()
		{
			uint r, g, b, a, c;

			r = (uint)(255.0f * x) & 255;
			g = (uint)(255.0f * y) & 255;
			b = (uint)(255.0f * z) & 255;
			a = (uint)(255.0f * w) & 255;

			c = (a << 24) | (r << 16) | (g << 8) | b;

			return( c );
		}

		public void Fix_Byte()
		{
			if( x > 1.0f )  x /= 255.0f;
			if( y > 1.0f )  y /= 255.0f;
			if( z > 1.0f )  z /= 255.0f;
			if( w > 1.0f )  w /= 255.0f;
		}

		// Default colour defines
		public static readonly RGBA BLACK        = new RGBA(0.0f, 0.0f,  0.0f, 1.0f);
		public static readonly RGBA GREY         = new RGBA(0.5f, 0.5f,  0.5f, 1.0f);
		public static readonly RGBA WHITE        = new RGBA(1.0f, 1.0f,  1.0f, 1.0f);
		public static readonly RGBA RED          = new RGBA(1.0f, 0.0f,  0.0f, 1.0f);
		public static readonly RGBA ORANGE       = new RGBA(1.0f, 0.5f,  0.0f, 1.0f);
		public static readonly RGBA YELLOW       = new RGBA(1.0f, 1.0f,  0.0f, 1.0f);
		public static readonly RGBA GREEN        = new RGBA(0.0f, 1.0f,  0.0f, 1.0f);
		public static readonly RGBA CYAN         = new RGBA(0.0f, 1.0f,  1.0f, 1.0f);
		public static readonly RGBA BLUE         = new RGBA(0.0f, 0.0f,  1.0f, 1.0f);
		public static readonly RGBA MAGENTA      = new RGBA(1.0f, 0.0f,  1.0f, 1.0f);

		public static readonly RGBA DARK_RED     = new RGBA(0.5f, 0.0f,  0.0f, 1.0f);
		public static readonly RGBA DARK_ORANGE  = new RGBA(0.5f, 0.25f, 0.0f, 1.0f);
		public static readonly RGBA DARK_YELLOW  = new RGBA(0.5f, 0.5f,  0.0f, 1.0f);
		public static readonly RGBA DARK_GREEN   = new RGBA(0.0f, 0.5f,  0.0f, 1.0f);
		public static readonly RGBA DARK_CYAN    = new RGBA(0.0f, 0.5f,  0.5f, 1.0f);
		public static readonly RGBA DARK_BLUE    = new RGBA(0.0f, 0.0f,  0.5f, 1.0f);
		public static readonly RGBA DARK_MAGENTA = new RGBA(0.5f, 0.0f,  0.5f, 1.0f);

		public override string ToString() { return( "(" + x + ", " + y + ", " + z + ", " + w + ")" ); }
	}
}
