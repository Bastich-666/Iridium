// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Math/Poly.h/.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Poly
	{
		public uint   m_count;
		public v3d[]  m_points;
		public v3d[]  m_normals;
		public v3d    m_up;
		public AABB   m_bounds;
		public float  m_damage;

		public Poly()
		{
			m_count   = 0;
			m_points  = null;
			m_normals = null;
			m_up      = new v3d(0,1,0);
			m_damage  = 1.0f;
			m_bounds  = AABB.Create();
		}

		public void Free()
		{
			m_points  = null;
			m_normals = null;
		}

		public void Setup( uint num_points )
		{
			if( num_points != m_count )
			{
				Free();

				m_count = num_points;

				// ORIGINAL BUG: the C++ memsets only sizeof(pointer) bytes of each array. The arrays are
				// default constructed to zero anyway so it has no effect (C# arrays are zeroed too).
				m_points  = new v3d[ m_count ];
				m_normals = new v3d[ m_count > 0 ? m_count-1 : 0 ];

				m_bounds.Reset();
			}
		}

		public void Set_Point( uint segment, v3d pos )
		{
			if( segment < m_count )
				m_points[ segment ] = pos;

			m_bounds.Expand( pos );
		}

		public v3d Get_Point( uint segment )
		{
			if( segment < m_count )
				return( m_points[ segment ] );

			return( new v3d(0,0,0) );
		}

		public v2d Get_Point_XZ( uint segment )
		{
			if( segment < m_count )
				return( new v2d( m_points[ segment ].x, m_points[ segment ].z ) );

			return( new v2d(0,0) );
		}

		public void Update( v3d up )
		{
			uint i;
			v3d  p1, p2, p3, va, vb, n;

			m_bounds.Reset();

			m_up = up;

			for( i=0; i<m_count-1; i++ )
			{
				p1 = m_points[ i ];
				p2 = m_points[ i+1 ];
				p3 = p2 + up;

				m_bounds.Expand( p1 );
				m_bounds.Expand( p2 );

				va = p3 - p2;
				vb = p1 - p2;

				n = va.CrossProduct( vb );
				n.Normalise();

				m_normals[ i ] = n;
			}

			m_bounds.Update();
		}

		public void Get_Line( uint segment, out v3d p1, out v3d p2, out v3d n )
		{
			uint i1, i2;

			i1 =  segment      % m_count;
			i2 = (segment + 1) % m_count;

			p1 = m_points[ i1 ];
			p2 = m_points[ i2 ];

			// ORIGINAL BUG: m_normals has m_count-1 entries but is indexed with i2 which can be m_count-1
			// (reads past the end in C++). Unused by Iridium; returns zero here instead of throwing.
			n  = (i2 < m_normals.Length) ? m_normals[ i2 ] : new v3d(0,0,0);
		}

		public bool Intersection( v3d pos, v3d vec, ref v3d hit, ref v3d normal, ref float range, bool backwards )
		{
			uint  i, ii;
			v3d   p1, p2, p3, p4, va, vb, n, vnormal, p, v, w;
			float alpha, dp, closest;

			vnormal = vec;
			vnormal.Normalise();

			closest = float.MaxValue;

			for( i=0; i<m_count-1; i++ )
			{
				ii = i+1;

				if( backwards )
				{
					p1 = m_points[ i  ] - m_up;
					p2 = m_points[ ii ] - m_up;
					p3 = m_points[ ii ] + m_up;
					p4 = m_points[ i  ] + m_up;
				}
				else
				{
					p1 = m_points[ i  ] + m_up;
					p2 = m_points[ ii ] + m_up;
					p3 = m_points[ ii ] - m_up;
					p4 = m_points[ i  ] - m_up;
				}

				va = p3 - p2;
				vb = p1 - p2;
				n  = va.CrossProduct( vb );

				// Check facing
				alpha = n.DotProduct( vnormal );

				if( alpha >= 0.0f )
					continue;

				// vector intersects plane
				dp = n.DotProduct( vec );

				if( dp == 0.0f )
					continue;

				// Intersection within line limits
				alpha = n.DotProduct( p1 - pos ) / dp;

				if( (alpha < 0.0f) || (alpha > 1.0f) )
					continue;

				// Determin point intersecting with plane
				p = pos + (vec * alpha);

				// Check whether this point is contained in the poly
				v = p2 - p1;
				w = p - p1;
				if( (v.CrossProduct( w ) * n).Sum() < 0.0f )
					continue;

				v = p3 - p2;
				w = p - p2;
				if( (v.CrossProduct( w ) * n).Sum() < 0.0f )
					continue;

				v = p4 - p3;
				w = p - p3;
				if( (v.CrossProduct( w ) * n).Sum() < 0.0f )
					continue;

				v = p1 - p4;
				w = p - p4;
				if( (v.CrossProduct( w ) * n).Sum() < 0.0f )
					continue;

				// Closest intersection
				if( alpha < closest )
				{
					hit     = p;
					normal  = n;
					closest = alpha;
				}
			}

			if( closest < float.MaxValue )
			{
				range = closest;

				return( true );
			}

			return( false );
		}

		// This only works on convex shapes!!!
		public bool Inside( v3d pos )
		{
			if( !m_bounds.Inside( pos ) )
				return( false );

			uint   i, ii, mi;
			v3d    p1, p2, p3;
			CPlane p = new CPlane();

			mi = m_count - 1;

			for( i=0; i<mi; i++ )
			{
				ii = i+1;

				p1 = m_points[ i ];
				p2 = m_points[ ii ];
				p3 = p2 + m_up;

				p.Construct( p1, p2, p3 );

				if( !p.In_Front( pos ) )
					return( false );
			}

			return( true );
		}

		public Poly Clone()
		{
			return( Clone( 0, m_count ) );
		}

		public Poly Clone( uint start, uint length )
		{
			uint i;
			Poly p;

			p = new Poly();
			p.Setup( length );

			if( length + start > m_count )
				length = m_count - start;

			for( i=0; i<length; i++ )
				p.Set_Point( i, m_points[ start + i ] );

			p.m_bounds.Update();

			return( p );
		}
	}
}
