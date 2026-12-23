// --------------------------------------------------------------------------------------------------------------
// Path splines as Bezier Solution splines (refactor Phase 5, James 2026-12-21: edited as in Thrusters 2).
//
// Each path, formation and assembly spawn has a BezierSpline and one child object per point with a BezierPoint.
// A point's control points are offsets from it in the object's pixels; its handle mode is Mirrored or Aligned
// when the two control points lie on one line (Aligned if their lengths differ), Free otherwise.
//
// Set_Path (Import Level Spawns): the TMX polyline with Unity's AutoSmooth tangents, the curve the ships have flown
// since they took the splines (a loop for a looping path that repeats its first point, the repeat left out).
//
// The levels' Unity splines were converted once, every curve checked (73efd7a2, which has the converter).
// --------------------------------------------------------------------------------------------------------------

using BezierSolution;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace Iridium.EditorTools
{
	public static class PathSplines
	{
		static readonly string[] SPAWN_PREFABS = { "Path", "Formation", "Assembly" };

		// ----------------------------------------------------------------------------------------------------------
		// The importer: the TMX polyline (offsets, pixels, y down) as smooth points
		public static void Set_Path( Level_Path_Spawn s, Vector2[] points, bool loop )
		{
			UnityEngine.Splines.Spline sp      = new UnityEngine.Splines.Spline();
			int                        n       = points.Length;
			bool                       circuit = loop && (n > 2) && (points[ 0 ] == points[ n - 1 ]);

			if( circuit )
				n--;

			for( int i=0; i<n; i++ )
				sp.Add( new BezierKnot( new float3( points[ i ].x, -points[ i ].y, 0.0f ) ), TangentMode.AutoSmooth );

			sp.Closed = circuit;

			BezierKnot[] knots = new BezierKnot[ n ];

			for( int i=0; i<n; i++ )
				knots[ i ] = sp[ i ];

			Write( s, knots, circuit );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The knots as the object's Bezier Solution spline (its old points replaced)
		static void Write( Level_Path_Spawn s, BezierKnot[] knots, bool loop )
		{
			BezierSpline bs = s.GetComponent<BezierSpline>();

			if( bs == null )
				bs = s.gameObject.AddComponent<BezierSpline>();

			foreach( BezierPoint old in s.GetComponentsInChildren<BezierPoint>( true ) )
				UnityEngine.Object.DestroyImmediate( old.gameObject );

			for( int i=0; i<knots.Length; i++ )
			{
				BezierKnot k  = knots[ i ];
				float3     ti = math.rotate( k.Rotation, k.TangentIn );
				float3     to = math.rotate( k.Rotation, k.TangentOut );
				GameObject g  = new GameObject( "Point " + i );

				g.layer = s.gameObject.layer;

				BezierPoint bp = g.AddComponent<BezierPoint>();

				g.transform.localPosition = (Vector3)k.Position;
				g.transform.localRotation = Quaternion.identity;
				g.transform.localScale    = Vector3.one;

				SerializedObject so = new SerializedObject( bp );

				so.FindProperty( "m_handleMode" ).enumValueIndex                     = (int)Mode_Of( k );
				so.FindProperty( "m_precedingControlPointLocalPosition" ).vector3Value = (Vector3)ti;
				so.FindProperty( "m_followingControlPointLocalPosition" ).vector3Value = (Vector3)to;
				so.ApplyModifiedPropertiesWithoutUndo();

				g.transform.SetParent( s.transform, false );
				bp.Refresh();
			}

			bs.loop       = loop;
			bs.drawGizmos = false;
			bs.Refresh();
		}

		// The knot's tangents (in its own frame): on one line through the point, Mirrored if as long as each other,
		// Aligned if not; anything else (and no tangents at all) Free
		static BezierPoint.HandleMode Mode_Of( BezierKnot k )
		{
			float3 ti = k.TangentIn, to = k.TangentOut;

			if( (ti.x == 0.0f) && (ti.y == 0.0f) && (to.x == 0.0f) && (to.y == 0.0f) && (ti.z < 0.0f) && (to.z > 0.0f) )
			{
				return( (-ti.z == to.z) ? BezierPoint.HandleMode.Mirrored : BezierPoint.HandleMode.Aligned );
			}

			return( BezierPoint.HandleMode.Free );
		}

		// ----------------------------------------------------------------------------------------------------------
		// A BezierSpline added in the editor makes two points of its own (its Reset): a spawn prefab must have none
		public static void Strip_Points( GameObject go )
		{
			foreach( BezierPoint bp in go.GetComponentsInChildren<BezierPoint>( true ) )
				UnityEngine.Object.DestroyImmediate( bp.gameObject );

			BezierSpline bs = go.GetComponent<BezierSpline>();

			if( bs != null )
				bs.Refresh();
		}

		// ----------------------------------------------------------------------------------------------------------
		// Every path has one BezierSpline, two or more points, and no Unity spline left
		// Batch mode: -executeMethod Iridium.EditorTools.PathSplines.Check
		public static void Check()
		{
			int paths = 0, points = 0, bad = 0;

			foreach( string name in SPAWN_PREFABS )
			{
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>( ImportSpawns.PREFAB_FOLDER + "/" + name + ".prefab" );
				int        n      = prefab.GetComponentsInChildren<BezierPoint>( true ).Length;

				if( (n != 0) || (prefab.GetComponents<BezierSpline>().Length != 1) )
				{
					bad++;
					Debug.LogError( "PATHS: spawn prefab " + name + ": " + n + " points" );
				}
			}

			foreach( LevelTable.Entry e in GameData.Get().m_levels.m_levels )
			{
				if( e.m_map == null )
					continue;

				foreach( Level_Path_Spawn s in e.m_map.GetComponentsInChildren<Level_Path_Spawn>( true ) )
				{
					int splines = s.GetComponents<BezierSpline>().Length;
					int n       = s.Path().Length;

					paths++;
					points += n;

					if( (splines != 1) || (n < 2) || (s.GetComponent<SplineContainer>() != null) )
					{
						bad++;
						Debug.LogError( "PATHS: " + e.m_name + ": " + Path_Of( s.transform ) + ": " + splines + " BezierSplines, " + n + " points" );
					}
				}
			}

			Debug.Log( "PATHS CHECK: " + paths + " paths, " + points + " points, " + bad + " wrong" );
		}

		// ----------------------------------------------------------------------------------------------------------
		static string Path_Of( Transform t )
		{
			string s = t.name;

			for( t = t.parent; t != null; t = t.parent )
				s = t.name + "/" + s;

			return( s );
		}
	}
}
