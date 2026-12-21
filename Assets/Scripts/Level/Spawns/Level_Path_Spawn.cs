// --------------------------------------------------------------------------------------------------------------
// An enemy that follows a path (refactor Phase 3e): Spawn_Path, Spawn_Formation, Spawn_Assembly. The path's points
// are at the TMX polyline's points, as offsets from the object in pixels (point x, -y).
//
// Refactor Phase 5 (James, 2026-12-21): the ships fly the path itself (Path_Curve), so the curve the Scene view
// shows and edits is the flown one. A looping path that repeats its first point at its end is a circuit (a loop,
// without the repeat); any other loop is an open run the ships start again from the beginning, as the original
// flew them.
//
// Refactor Phase 5 (James, 2026-12-21): the path is a Bezier Solution spline (Plugins/BezierSolution, as in
// Thrusters 2), edited in the Scene view: each point is a child object with a BezierPoint, moved with the Move tool,
// its two control points dragged, its handle mode (Free, Aligned, Mirrored) set in the inspector. The ships fly the
// points and control points as they stand. The spline makes nothing in the game: no renderer, no collider, and its
// Draw Gizmos option (a line in the Game view) is turned off when the game starts.
// --------------------------------------------------------------------------------------------------------------

using BezierSolution;
using UnityEngine;

namespace Iridium
{
	[RequireComponent( typeof( BezierSpline ) )]
	public abstract class Level_Path_Spawn : Level_Spawn
	{
		// Nothing of the path shows in the game: the spline's Draw Gizmos option would draw it in the Game view
		void Awake()
		{
			BezierSpline s = GetComponent<BezierSpline>();

			if( (s != null) && Application.isPlaying )
				s.drawGizmos = false;
		}

		// Read once in the game; in the editor every time, so an edited path shows at once
		[System.NonSerialized]
		BezierPoint[] m_path_cache;

		// The spline's points, in the spline's order (its children)
		public BezierPoint[] Path()
		{
			if( (m_path_cache != null) && Application.isPlaying )
				return( m_path_cache );

			m_path_cache = GetComponentsInChildren<BezierPoint>();

			return( m_path_cache );
		}

		// A loop (the ships fly from the last point back to the first)
		public bool Path_Loops()
		{
			BezierSpline s = GetComponent<BezierSpline>();

			return( (s != null) && s.loop );
		}

		// The settings' l (loop)
		public bool Is_Loop()
		{
			return( ((this is Spawn_Path sp) && sp.m_loop) || ((this is Spawn_Formation sf) && sf.m_loop) || ((this is Spawn_Assembly sa) && sa.m_loop) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The points and control points in the object's pixels (y up): pos[i], pre[i] (preceding control point) and
		// fol[i] (following control point), each control point the point plus its offset as the point's transform
		// turns it
		public void Path_Points( out Vector3[] pos, out Vector3[] pre, out Vector3[] fol )
		{
			BezierPoint[] p = Path();
			int           n = p.Length;

			pos = new Vector3[ n ];
			pre = new Vector3[ n ];
			fol = new Vector3[ n ];

			for( int i=0; i<n; i++ )
			{
				Transform t = p[ i ].transform;

				pos[ i ] = t.localPosition;
				pre[ i ] = pos[ i ] + (t.localRotation * Vector3.Scale( t.localScale, p[ i ].precedingControlPointLocalPosition ));
				fol[ i ] = pos[ i ] + (t.localRotation * Vector3.Scale( t.localScale, p[ i ].followingControlPointLocalPosition ));
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		public override int Point_Count()
		{
			return( Path().Length );
		}

		public override Vector2 Point( int i )
		{
			Vector3 k = Path()[ i ].transform.localPosition;

			return( new Vector2( k.x, -k.y ) );
		}
	}
}
