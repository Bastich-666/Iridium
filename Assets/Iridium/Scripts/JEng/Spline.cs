// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 Math/Spline.h / Spline.cpp (Spline2 and CatmullRom2 only, the XSpline half is not used by Iridium)
//
// Original: JEng5 (c) J.S.Roberts
// Description: Spline operations
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;

namespace Iridium
{
	public static class SplineMath
	{
		// ----------------------------------------------------------------------------------------------------------
		public static v2d CatmullRom2( v2d[] v, float t )
		{
			float c1, c2, c3, c4, x, y;

			c1 =  1.0f*v[1].x;
			c2 = -0.5f*v[0].x + 0.5f*v[2].x;
			c3 =  1.0f*v[0].x - 2.5f*v[1].x + 2.0f*v[2].x - 0.5f*v[3].x;
			c4 = -0.5f*v[0].x + 1.5f*v[1].x - 1.5f*v[2].x + 0.5f*v[3].x;

			x = (((c4*t + c3)*t +c2)*t + c1);

			c1 =  1.0f*v[1].y;
			c2 = -0.5f*v[0].y + 0.5f*v[2].y;
			c3 =  1.0f*v[0].y - 2.5f*v[1].y + 2.0f*v[2].y - 0.5f*v[3].y;
			c4 = -0.5f*v[0].y + 1.5f*v[1].y - 1.5f*v[2].y + 0.5f*v[3].y;

			y = (((c4*t + c3)*t +c2)*t + c1);

			return( new v2d(x, y) );
		}
	}

	// ==============================================================================================================
	public class Spline2_Data
	{
		public v2d          m_pos;
		public float        m_distance;
		public float        m_percent;

		public Spline2_Data m_next;

		public Spline2_Data()
		{
			m_pos      = new v2d(0,0);
			m_distance = 0.0f;
			m_percent  = 0.0f;
			m_next     = null;
		}
	}

	// ==============================================================================================================
	public class Spline2
	{
		public Spline2_Data m_root;
		public float        m_length;

		public Spline2()
		{
			m_root   = null;
			m_length = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Free()
		{
			m_root = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Free( uint element )
		{
			Spline2_Data here, prev;

			here = m_root;
			prev = null;

			while( here != null )
			{
				if( element == 0 )
				{
					if( prev != null )
						prev.m_next = here.m_next;
					else
						m_root = here.m_next;

					here.m_next = null;

					return( true );
				}

				element--;

				prev = here;
				here = here.m_next;
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Get_Size()
		{
			Spline2_Data here;
			uint         sz;

			here = m_root;
			sz   = 0;

			while( here != null )
			{
				sz++;
				here = here.m_next;
			}

			return( sz );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Get( uint element, out v2d ret )
		{
			Spline2_Data here;

			here = m_root;

			while( here != null )
			{
				if( element == 0 )
				{
					ret = here.m_pos;

					return( true );
				}

				element--;

				here = here.m_next;
			}

			ret = new v2d(0,0);

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Set( uint element, v2d vec )
		{
			Spline2_Data here;

			here = m_root;

			while( here != null )
			{
				if( element == 0 )
				{
					here.m_pos = vec;

					return( true );
				}

				element--;

				here = here.m_next;
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Get_Position( float time, out v2d ret )
		{
			ret = new v2d(0,0);

			if( Get_Size() == 0 )
			{
				return( false );
			}

			time = Clamp_Value( time, 0.0f, 1.0f);

			uint  actuall     = Get_Size() - 2;
			float per_section = 1.0f / (float)( actuall-1 );
			uint  section     = (uint)( time / per_section );
			float position    = (time - ((float)section * per_section)) / per_section;
			v2d[] temp        = new v2d[4];

			if(( section+4 > Get_Size() ) || ( position > 1.0f ))
			{
				return( false );
			}

			Spline2_Data here = m_root;

			while( here != null )
			{
				if ( section == 0 )
				{
					break;
				}

				section--;
				here = here.m_next;
			}

			temp[0] = here.m_pos;    here = here.m_next;
			temp[1] = here.m_pos;    here = here.m_next;
			temp[2] = here.m_pos;    here = here.m_next;
			temp[3] = here.m_pos;

			ret = SplineMath.CatmullRom2( temp, position );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Get_Node_Position_Linear( uint node )
		{
			Spline2_Data here = m_root;

			while( here != null )
			{
				if( node == 0 )
				{
					return( here.m_percent );
				}

				node--;

				here = here.m_next;
			}

			return( 0.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Note: the C++ writes through a pointer and leaves the target untouched on failure, so ref is used here
		public bool Get_Position_Linear( float time, ref v2d ret )
		{
			if( Get_Size() < 4 )
			{
				return( false );
			}

			while( time < 0.0f )   time += 1.0f;
			while( time > 1.0f )   time -= 1.0f;

			Spline2_Data l, h;

			l = m_root;
			h = l.m_next;

			while( h.m_next.m_percent < time )
			{
				l = h;
				h = h.m_next;
			}

			v2d[] temp = new v2d[4];

			temp[0] = l.m_pos;
			temp[1] = h.m_pos;
			temp[2] = h.m_next.m_pos;
			temp[3] = h.m_next.m_next.m_pos;

			float r = h.m_next.m_percent - h.m_percent;
			float v = (time - h.m_percent) / r;

			ret = SplineMath.CatmullRom2( temp, v );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Start( v2d v )
		{
			Spline2_Data dat = new Spline2_Data();

			dat.m_pos  = v;
			dat.m_next = m_root;

			m_root = dat;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_End( v2d v )
		{
			if( m_root != null )
			{
				Spline2_Data here = m_root;

				while( here.m_next != null )
				{
					here = here.m_next;
				}

				here.m_next = new Spline2_Data();
				here.m_next.m_pos = v;
			}
			else
			{
				m_root = new Spline2_Data();
				m_root.m_pos = v;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Before( uint element, v2d v )
		{
			Spline2_Data last = null;
			Spline2_Data here = m_root;

			while( here != null )
			{
				if( element == 0 )
				{
					break;
				}

				element--;

				last = here;
				here = here.m_next;
			}

			Spline2_Data dat = new Spline2_Data();

			dat.m_pos = v;

			if( last != null )
			{
				if( last.m_next != null )
				{
					dat.m_next = last.m_next;
				}

				last.m_next = dat;
			}
			else
			{
				if( m_root != null )
				{
					dat.m_next = m_root;
				}

				m_root = dat;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_After( uint element, v2d v )
		{
			Spline2_Data here = m_root;

			while( here != null )
			{
				if( element == 0 )
				{
					break;
				}

				element--;

				here = here.m_next;
			}

			if( here != null )
			{
				Spline2_Data dat = new Spline2_Data();

				dat.m_pos = v;

				if( here.m_next != null )
				{
					dat.m_next = here.m_next;
				}

				here.m_next = dat;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clone( Spline2 copy )
		{
			Spline2_Data s, d;

			s = copy.m_root;
			d = null;

			while( s != null )
			{
				if( d != null )
				{
					d.m_next       = new Spline2_Data();
					d.m_next.m_pos = s.m_pos;

					d = d.m_next;
				}
				else
				{
					d = m_root = new Spline2_Data();
					d.m_pos    = s.m_pos;
				}

				s = s.m_next;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update()
		{
			Spline2_Data l;
			v2d[]        temp = new v2d[ 4 ];
			v2d          p1, p2;
			float        d, v;

			// Root node is a control point so set its distance and percent to Invalid or -1
			l = m_root;
			l.m_percent  = -1;
			l.m_distance = -1;

			// First point is always set to 0
			l.m_next.m_percent  = 0;
			l.m_next.m_distance = 0;

			// While next 4 points are valid
			// 1st = control point
			// 2nd = start point
			// 3rd = end point (the one to get the distance)
			// 4th = control point
			m_length = 0.0f;

			while( (l != null) && (l.m_next != null) && (l.m_next.m_next != null) && (l.m_next.m_next.m_next != null) )
			{
				// Temp spline section
				temp[0] = l.m_pos;
				temp[1] = l.m_next.m_pos;
				temp[2] = l.m_next.m_next.m_pos;
				temp[3] = l.m_next.m_next.m_next.m_pos;

				// Chop section into a 100 element spline to get a more accurate spline distance
				d  = 0.0f;
				p1 = SplineMath.CatmullRom2( temp, 0.0f );

				for( v=0.01f; v<1.0f; v+=0.01f )
				{
					p2 = SplineMath.CatmullRom2( temp, v );
					d += (p2 - p1).Magnitude();

					p1 = p2;
				}

				// Store result
				m_length += d;
				l.m_next.m_next.m_distance = m_length;

				// Next
				l = l.m_next;
			}

			// Last node is a control point so set its distance and percent to Invalid or -1
			l = l.m_next.m_next;
			l.m_percent  = -1;
			l.m_distance = -1;

			// Loop again to setup percentages
			l = m_root;

			while( l != null )
			{
				if( l.m_distance > 0.0f )
				{
					l.m_percent = l.m_distance / m_length;
				}

				l = l.m_next;
			}
		}
	}
}
