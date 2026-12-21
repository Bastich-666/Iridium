// --------------------------------------------------------------------------------------------------------------
// Path_Curve (refactor Phase 5, ships fly the splines, James 2026-12-21): the path a ship or assembly flies, from
// the object's spline, in place of NMEUtil.Make_Spline's Spline2. What the Scene view shows and edits is what the
// game flies. The spline is the object's Bezier Solution points (James, 2026-12-21, as in Thrusters 2); the curves
// are evaluated with Unity's CurveUtility.
//
// Built once at setup: the spline (points in the object's pixels, y up) is sampled curve by curve every few pixels
// into a table of positions in game units (as Make_Spline worked them out: the object's position plus the offset,
// over Level.m_pos_h) and the distances along it, so a time 0..1 is a fraction of the length and ships keep a
// constant speed. Reversed paths run the table backwards.
//
// The calls are the ones the game made on Spline2: Get_Position_Linear wraps the time into 0..1 (an open looping
// path jumps back to its start, as before), Get_Position clamps it. m_unit is Make_Spline's (1 / length) / 20 on
// the true length: 1/20 of a screen width as a time.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace Iridium
{
	public class Path_Curve
	{
		const float SAMPLE_PIXELS = 4.0f;		// a sample every 4 level pixels along each curve
		const int   MIN_SAMPLES   = 8;		// at least this many per curve

		v2d[]   m_pos;							// game units (screen widths)
		float[] m_dist;							// distance from the start (screen widths)

		public float m_length;					// screen widths
		public float m_unit;					// 1/20 of a screen width as a time

		// ----------------------------------------------------------------------------------------------------------
		// No path (as an empty Spline2: positions are refused), e.g. an assembly split from another
		public Path_Curve()
		{
			m_pos  = new v2d[ 0 ];
			m_dist = new float[ 0 ];
		}

		// A level object's path (refactor Phase 5: its Bezier Solution points)
		public static Path_Curve From_Spawn( Level_Path_Spawn s, bool reverse )
		{
			s.Path_Points( out Vector3[] pos, out Vector3[] pre, out Vector3[] fol );

			return( new Path_Curve( pos, pre, fol, s.Path_Loops(), s.Pixel_Pos(), (float)App.app.m_level.m_pos_h, reverse ) );
		}

		// A straight path from a to b (pixels, y up, offsets from origin), e.g. the assembly checks' test path
		public static Path_Curve Line( Vector3 a, Vector3 b, v2d origin, float pos_h )
		{
			return( new Path_Curve( new Vector3[] { a, b }, new Vector3[] { a, b }, new Vector3[] { a, b }, false, origin, pos_h, false ) );
		}

		// pos: the points, pre / fol: each point's preceding and following control points (all in pixels, y up, as
		// offsets from origin, pixels, y down); loop: a curve from the last point back to the first; pos_h: pixels
		// per game unit. Curve c runs from point c (pos, fol) to the next (pre, pos).
		public Path_Curve( Vector3[] pos, Vector3[] pre, Vector3[] fol, bool loop, v2d origin, float pos_h, bool reverse )
		{
			List<v2d> pts = new List<v2d>();
			int       n   = (pos != null) ? pos.Length : 0;

			if( n > 0 )
			{
				int curves = (loop && (n > 1)) ? n : (n - 1);

				if( curves == 0 )
					pts.Add( To_Game( pos[ 0 ], origin, pos_h ) );

				for( int c=0; c<curves; c++ )
				{
					int         b     = (c + 1) % n;
					BezierCurve bc    = new BezierCurve( pos[ c ], fol[ c ], pre[ b ], pos[ b ] );
					float       len   = CurveUtility.ApproximateLength( bc );
					int         steps = math.max( MIN_SAMPLES, (int)math.ceil( len / SAMPLE_PIXELS ) );

					for( int i=0; i<steps; i++ )
						pts.Add( To_Game( CurveUtility.EvaluatePosition( bc, (float)i / steps ), origin, pos_h ) );

					if( c == curves - 1 )
						pts.Add( To_Game( bc.P3, origin, pos_h ) );
				}
			}

			if( reverse )
				pts.Reverse();

			m_pos  = pts.ToArray();
			m_dist = new float[ m_pos.Length ];

			float d = 0.0f;

			for( int i=1; i<m_pos.Length; i++ )
			{
				d          += (m_pos[ i ] - m_pos[ i - 1 ]).Magnitude();
				m_dist[ i ] = d;
			}

			m_length = d;
			m_unit   = (d > 0.0f) ? ((1.0f / d) / 20.0f) : 0.0f;
		}

		public int Samples()
		{
			return( m_pos.Length );
		}

		static v2d To_Game( float3 k, v2d origin, float pos_h )
		{
			return( new v2d( (origin.x + k.x) / pos_h, (origin.y - k.y) / pos_h ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Spline2.Get_Position_Linear: the time wrapped into 0..1; false (ret untouched) with no curve
		public bool Get_Position_Linear( float time, ref v2d ret )
		{
			if( m_pos.Length < 2 )
				return( false );

			while( time < 0.0f )   time += 1.0f;
			while( time > 1.0f )   time -= 1.0f;

			ret = At( time );

			return( true );
		}

		// Spline2.Get_Position: the time clamped to 0..1
		public bool Get_Position( float time, out v2d ret )
		{
			ret = new v2d( 0, 0 );

			if( m_pos.Length == 0 )
				return( false );

			if( m_pos.Length == 1 )
			{
				ret = m_pos[ 0 ];
				return( true );
			}

			ret = At( math.clamp( time, 0.0f, 1.0f ) );

			return( true );
		}

		// The position a fraction t of the length along
		v2d At( float t )
		{
			float d  = t * m_length;
			int   lo = 0, hi = m_dist.Length - 1;

			while( hi - lo > 1 )
			{
				int mid = (lo + hi) >> 1;

				if( m_dist[ mid ] <= d )
					lo = mid;
				else
					hi = mid;
			}

			float span = m_dist[ hi ] - m_dist[ lo ];
			float f    = (span > 0.0f) ? ((d - m_dist[ lo ]) / span) : 0.0f;

			return( m_pos[ lo ] + ((m_pos[ hi ] - m_pos[ lo ]) * f) );
		}
	}
}
