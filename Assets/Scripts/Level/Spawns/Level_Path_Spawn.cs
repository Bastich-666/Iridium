// --------------------------------------------------------------------------------------------------------------
// An enemy that follows a path (refactor Phase 3e): Spawn_Path, Spawn_Formation, Spawn_Assembly. The path is the
// object's Unity Spline, its knots at the TMX polyline's points, as offsets from the object in pixels (knot x, -y).
//
// Refactor Phase 5 (James, 2026-12-21): the ships fly the Unity spline itself (Path_Curve), so the curve the Scene
// view shows and edits is the flown one. The knots are AutoSmooth. A looping path that repeats its first point at
// its end is a circuit (a closed spline, without the repeat); any other loop is an open run the ships start again
// from the beginning, as the original flew them (Editor/SmoothPaths.cs).
// --------------------------------------------------------------------------------------------------------------

using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace Iridium
{
	[RequireComponent( typeof( SplineContainer ) )]
	public abstract class Level_Path_Spawn : Level_Spawn
	{
		// Not serialized: a domain reload in the editor would otherwise bring a null cache back as an empty Spline
		// (Unity cannot store null for a serializable class) on the prefab asset, and every path would have no points
		[System.NonSerialized]
		Spline m_spline_cache;

		// The spline (knots in the object's pixels, y up)
		public Spline Path()
		{
			if( m_spline_cache == null )
				m_spline_cache = GetComponent<SplineContainer>().Spline;

			return( m_spline_cache );
		}

		// The settings' l (loop)
		public bool Is_Loop()
		{
			return( ((this is Spawn_Path sp) && sp.m_loop) || ((this is Spawn_Formation sf) && sf.m_loop) || ((this is Spawn_Assembly sa) && sa.m_loop) );
		}

		// ----------------------------------------------------------------------------------------------------------
		public override int Point_Count()
		{
			Spline s = Path();

			return( (s != null) ? s.Count : 0 );
		}

		public override Vector2 Point( int i )
		{
			float3 k = Path()[ i ].Position;

			return( new Vector2( k.x, -k.y ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The importer: the TMX polyline (offsets, pixels, y down) as AutoSmooth knots; closed for a looping path that
		// repeats its first point (the repeat left out)
		public void Set_Path( Vector2[] points, bool loop )
		{
			SplineContainer c       = GetComponent<SplineContainer>();
			Spline          s       = new Spline();
			int             n       = points.Length;
			bool            circuit = loop && (n > 2) && (points[ 0 ] == points[ n - 1 ]);

			if( circuit )
				n--;

			for( int i=0; i<n; i++ )
				s.Add( new BezierKnot( new float3( points[ i ].x, -points[ i ].y, 0.0f ) ), TangentMode.AutoSmooth );

			s.Closed       = circuit;
			c.Spline       = s;
			m_points       = null;
			m_spline_cache = null;
		}
	}
}
