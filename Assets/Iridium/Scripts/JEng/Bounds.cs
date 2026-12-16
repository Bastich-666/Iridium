// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Math/Bounds.h/.cpp (AABB part) and Math/Plane.h/.cpp
//
// AABB is a value member in the C++ (copied on assignment), so it is a struct here.
// AABB::Intersects, Intersect_Triangle, Get_Plane, Create and the non axis aligned Bounds class
// are not used by Iridium and are not ported.
//
// Original: J-Eng-5 (c) J.S.Roberts 2002 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;

namespace Iridium
{
	// ==============================================================================================================
	// Axis Aligned Bounding box class
	// ==============================================================================================================
	public struct AABB
	{
		public bool  m_valid;
		public v3d   m_xyz, m_xyz1, m_xyz2;
		public float m_sphere;

		// C++ default constructor calls Reset(), C# structs can't do that so use this
		public static AABB Create()
		{
			AABB a = new AABB();
			a.Reset();
			return( a );
		}

		public AABB( v3d a, v3d b )
		{
			m_valid  = false;
			m_xyz    = new v3d(0,0,0);
			m_sphere = 0.0f;
			m_xyz1   = a;
			m_xyz2   = b;
			Update();
		}

		public void Set( v3d a, v3d b )
		{
			m_xyz1.x = Math.Min( a.x, b.x );
			m_xyz1.y = Math.Min( a.y, b.y );
			m_xyz1.z = Math.Min( a.z, b.z );

			m_xyz2.x = Math.Max( a.x, b.x );
			m_xyz2.y = Math.Max( a.y, b.y );
			m_xyz2.z = Math.Max( a.z, b.z );

			Update();
		}

		public void Update()
		{
			m_valid  = true;
			m_xyz    = (m_xyz1 + m_xyz2) * 0.5f;
			m_sphere = ( ( m_xyz2 - m_xyz1 ).Magnitude() ) * 0.5f;
		}

		public void Expand( AABB comp )
		{
			Expand( comp.m_xyz1 );
			Expand( comp.m_xyz2 );
		}

		public void Expand( v3d comp )
		{
			if( comp.x < m_xyz1.x )     m_xyz1.x = comp.x;
			if( comp.y < m_xyz1.y )     m_xyz1.y = comp.y;
			if( comp.z < m_xyz1.z )     m_xyz1.z = comp.z;

			if( comp.x > m_xyz2.x )     m_xyz2.x = comp.x;
			if( comp.y > m_xyz2.y )     m_xyz2.y = comp.y;
			if( comp.z > m_xyz2.z )     m_xyz2.z = comp.z;

			Update();
		}

		public v3d Get_Corner( uint m_corner )
		{
			switch( m_corner )
			{
				case 0:   return( new v3d( m_xyz1.x, m_xyz2.y, m_xyz1.z ) );
				case 1:   return( new v3d( m_xyz2.x, m_xyz2.y, m_xyz1.z ) );
				case 2:   return( new v3d( m_xyz2.x, m_xyz2.y, m_xyz2.z ) );
				case 3:   return( new v3d( m_xyz1.x, m_xyz2.y, m_xyz2.z ) );
				case 4:   return( new v3d( m_xyz1.x, m_xyz1.y, m_xyz1.z ) );
				case 5:   return( new v3d( m_xyz2.x, m_xyz1.y, m_xyz1.z ) );
				case 6:   return( new v3d( m_xyz2.x, m_xyz1.y, m_xyz2.z ) );
				case 7:   return( new v3d( m_xyz1.x, m_xyz1.y, m_xyz2.z ) );
			}

			return( new v3d(0,0,0) );
		}

		public bool Inside( v3d p )
		{
			if( p.x < m_xyz1.x ) return( false );
			if( p.y < m_xyz1.y ) return( false );
			if( p.z < m_xyz1.z ) return( false );

			if( p.x > m_xyz2.x ) return( false );
			if( p.y > m_xyz2.y ) return( false );
			if( p.z > m_xyz2.z ) return( false );

			return( true );
		}

		public void Reset()
		{
			m_valid  = false;
			m_xyz    = new v3d(0,0,0);
			m_xyz1   = new v3d(  float.MaxValue,  float.MaxValue,  float.MaxValue );
			m_xyz2   = new v3d( -float.MaxValue, -float.MaxValue, -float.MaxValue );
			m_sphere = 0.0f;
		}

		public v3d Abs()
		{
			return( m_xyz2 - m_xyz1 );
		}
	}

	// ==============================================================================================================
	// Plane equation class
	// ==============================================================================================================
	public struct CPlane
	{
		public v3d   m_normal;
		public float m_dist;

		public CPlane( v3d p1, v3d p2, v3d p3 )
		{
			m_normal = new v3d(0,0,0);
			m_dist   = 0.0f;
			Construct( p1, p2, p3 );
		}

		public CPlane( v3d norm, float distance )
		{
			m_normal = norm;
			m_dist   = distance;
		}

		public void Construct( v3d p1, v3d p2, v3d p3 )
		{
			v3d p32, p12;

			p32 = p3 - p2;
			p12 = p1 - p2;

			m_normal = p32.CrossProduct( p12 );
			m_normal.Normalise();

			m_dist = -m_normal.DotProduct( p1 );
		}

		public void Construct( v3d norm, float distance )
		{
			m_normal = norm;
			m_dist   = distance;
		}

		public bool In_Front( v3d pnt )
		{
			float v = (m_normal.x * pnt.x) +
			          (m_normal.y * pnt.y) +
			          (m_normal.z * pnt.z) +
			          m_dist;

			if( v <= 0 )
				return( false );

			return( true );
		}

		public void Normalize()
		{
			float m = m_normal.Magnitude();

			if( m != 0.0f )
			{
				m = 1.0f / m;
				m_normal = m_normal * m;
				m_dist  *= m;
			}
		}

		public bool Intersection( v3d p1, v3d p2, out v3d ret, out float pcent )
		{
			float p1v, p2v;

			ret   = new v3d(0,0,0);
			pcent = 0.0f;

			p1v = (m_normal.x * p1.x) + (m_normal.y * p1.y) + (m_normal.z * p1.z) + m_dist;
			p2v = (m_normal.x * p2.x) + (m_normal.y * p2.y) + (m_normal.z * p2.z) + m_dist;

			// both points behind plane
			if( (p1v < 0) && (p2v < 0) )
				return( false );

			// both points infront of plane
			else if( (p1v > 0) && (p2v > 0) )
				return( false );

			// points lie either side of plane
			else
			{
				// p1 lies on plane
				if( p1v == 0 )
				{
					pcent = 0.0f;
					ret   = p1;
				}

				// p2 lies on plane
				else if( p2v == 0 )
				{
					pcent = 1.0f;
					ret   = p2;
				}

				else
				{
					// Calculate intersection point
					float p2v2 = (m_normal.x * (p1.x - p2.x)) + (m_normal.y * (p1.y - p2.y)) + (m_normal.z * (p1.z - p2.z));
					float m    = p1v / p2v2;

					// check 0 <= m <= 1
					if( m < 0.0f )  return( false );
					if( m > 1.0f )  return( false );

					pcent = m;
					ret   = p1 + ((p2 - p1) * m);
				}
			}

			return( true );
		}

		public float Distance( v3d point )
		{
			float v = (m_normal.x * point.x) +
			          (m_normal.y * point.y) +
			          (m_normal.z * point.z) + m_dist;

			return( v );
		}
	}
}
