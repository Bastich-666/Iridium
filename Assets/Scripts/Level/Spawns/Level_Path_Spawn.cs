// --------------------------------------------------------------------------------------------------------------
// An enemy that follows a path (refactor Phase 3e): Spawn_Path, Spawn_Formation, Spawn_Assembly. The path is the
// object's Unity Spline: linear knots at the TMX polyline's points, as offsets from the object in pixels (knot
// x, -y). The game builds its own path from the knots (Make_Poly, then NMEUtil.Make_Spline / the assembly's path
// as before), so ships fly exactly as they did; evaluating the Unity spline's curves instead would change that.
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

		Spline Path()
		{
			if( m_spline_cache == null )
				m_spline_cache = GetComponent<SplineContainer>().Spline;

			return( m_spline_cache );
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
		// The importer: the TMX polyline (offsets, pixels, y down) as linear knots; closed only for the view
		public void Set_Path( Vector2[] points, bool closed )
		{
			SplineContainer c = GetComponent<SplineContainer>();
			Spline          s = new Spline();

			foreach( Vector2 p in points )
				s.Add( new BezierKnot( new float3( p.x, -p.y, 0.0f ) ), TangentMode.Linear );

			s.Closed       = closed;
			c.Spline       = s;
			m_points       = null;
			m_spline_cache = null;
		}
	}
}
