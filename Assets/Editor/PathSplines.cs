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
// Convert (Iridium > Convert Paths To Bezier, run once): every level's path SplineContainer becomes the Bezier
// Solution spline with the same curves. The control points are the knots' tangents, turned as
// BezierCurve(BezierKnot, BezierKnot) turns them, so every curve's four points are the same floats; the converter
// checks that for every curve. The three spawn prefabs (Path, Formation, Assembly) lose their SplineContainer and get
// a BezierSpline; paths on type variant instances had the SplineContainer as an added component, which goes too.
// Batch mode: -executeMethod Iridium.EditorTools.PathSplines.Convert (add -pathsDry to report only)
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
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

		// A Unity spline as read before the change
		class Old_Path
		{
			public BezierKnot[] m_knots;
			public bool         m_closed;
		}

		static int s_free, s_aligned, s_mirrored, s_points;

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
				s_points++;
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
				if( -ti.z == to.z )
				{
					s_mirrored++;
					return( BezierPoint.HandleMode.Mirrored );
				}

				s_aligned++;
				return( BezierPoint.HandleMode.Aligned );
			}

			s_free++;
			return( BezierPoint.HandleMode.Free );
		}

		// ----------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Convert Paths To Bezier" )]
		public static void Convert()
		{
			bool dry = Array.IndexOf( Environment.GetCommandLineArgs(), "-pathsDry" ) >= 0;

			s_free = s_aligned = s_mirrored = s_points = 0;

			// 1. Read every level's path splines
			Dictionary<string, Old_Path> old = new Dictionary<string, Old_Path>();
			int                          paths = 0, loops = 0, knots = 0, missing = 0;

			foreach( LevelTable.Entry e in GameData.Get().m_levels.m_levels )
			{
				if( e.m_map == null )
					continue;

				string     path = AssetDatabase.GetAssetPath( e.m_map );
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				try
				{
					foreach( Level_Path_Spawn s in root.GetComponentsInChildren<Level_Path_Spawn>( true ) )
					{
						SplineContainer c = s.GetComponent<SplineContainer>();

						if( (c == null) || (c.Spline == null) )
						{
							missing++;
							Debug.LogError( "PATHS: " + path + ": " + Path_Of( s.transform ) + ": no Unity spline" );
							continue;
						}

						UnityEngine.Splines.Spline sp = c.Spline;
						Old_Path                   o  = new Old_Path { m_knots = new BezierKnot[ sp.Count ], m_closed = sp.Closed };

						for( int i=0; i<sp.Count; i++ )
							o.m_knots[ i ] = sp[ i ];

						old[ path + "|" + Key_Of( s.transform ) ] = o;
						paths++;
						knots += sp.Count;

						if( sp.Closed )
							loops++;
					}
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents( root );
				}
			}

			Debug.Log( "PATHS: read " + paths + " paths, " + knots + " points, " + loops + " loops, " + missing + " without a Unity spline" );

			if( dry || (missing > 0) )
				return;

			// 2. The spawn prefabs: a BezierSpline in place of the SplineContainer
			foreach( string name in SPAWN_PREFABS )
			{
				string     path = ImportSpawns.PREFAB_FOLDER + "/" + name + ".prefab";
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				try
				{
					SplineContainer c = root.GetComponent<SplineContainer>();

					if( c != null )
						UnityEngine.Object.DestroyImmediate( c );

					BezierSpline bs = root.GetComponent<BezierSpline>();

					if( bs == null )
						bs = root.AddComponent<BezierSpline>();

					bs.drawGizmos = false;
					Strip_Points( root );

					PrefabUtility.SaveAsPrefabAsset( root, path );
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents( root );
				}
			}

			// 3. Every level's paths as Bezier Solution splines, each curve checked
			int written = 0, curves = 0, differ = 0, saved = 0;

			foreach( LevelTable.Entry e in GameData.Get().m_levels.m_levels )
			{
				if( e.m_map == null )
					continue;

				string     path = AssetDatabase.GetAssetPath( e.m_map );
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				try
				{
					List<GameObject> instances = new List<GameObject>();

					foreach( Level_Path_Spawn s in root.GetComponentsInChildren<Level_Path_Spawn>( true ) )
					{
						if( !old.TryGetValue( path + "|" + Key_Of( s.transform ), out Old_Path o ) )
						{
							Debug.LogError( "PATHS: " + path + ": " + Path_Of( s.transform ) + ": not read in the first pass" );
							continue;
						}

						SplineContainer c = s.GetComponent<SplineContainer>();

						if( c != null )
							UnityEngine.Object.DestroyImmediate( c );

						Write( s, o.m_knots, o.m_closed );
						written++;

						// The curves, old and new
						UnityEngine.Splines.Spline sp = new UnityEngine.Splines.Spline( o.m_knots, o.m_closed );

						s.Path_Points( out Vector3[] pos, out Vector3[] pre, out Vector3[] fol );

						int n = pos.Length;

						for( int i=0; i<sp.GetCurveCount(); i++ )
						{
							BezierCurve a = sp.GetCurve( i );
							int         b = (i + 1) % n;
							BezierCurve z = new BezierCurve( pos[ i ], fol[ i ], pre[ b ], pos[ b ] );

							curves++;

							if( !math.all( a.P0 == z.P0 ) || !math.all( a.P1 == z.P1 ) || !math.all( a.P2 == z.P2 ) || !math.all( a.P3 == z.P3 ) )
							{
								if( differ < 20 )
									Debug.LogError( "PATHS: " + path + ": " + Path_Of( s.transform ) + ": curve " + i + " differs: " + a.P0 + " " + a.P1 + " " + a.P2 + " " + a.P3 +
									                " / " + z.P0 + " " + z.P1 + " " + z.P2 + " " + z.P3 );

								differ++;
							}
						}

						GameObject inst = PrefabUtility.GetOutermostPrefabInstanceRoot( s.gameObject );

						if( (inst != null) && !instances.Contains( inst ) )
							instances.Add( inst );
					}

					if( instances.Count > 0 )
						PrefabUtility.RemoveUnusedOverrides( instances.ToArray(), InteractionMode.AutomatedAction );

					PrefabUtility.SaveAsPrefabAsset( root, path );
					saved++;
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents( root );
				}
			}

			AssetDatabase.SaveAssets();

			Debug.Log( "PATHS: wrote " + written + " paths (" + s_points + " points: " + s_mirrored + " mirrored, " + s_aligned + " aligned, " + s_free + " free), " +
			           curves + " curves checked, " + differ + " differ, " + saved + " level prefabs saved" );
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

		// The first conversion left the spawn prefabs with those two points (the level paths removed them as
		// overrides): take them out, and the levels' overrides on them
		// Batch mode: -executeMethod Iridium.EditorTools.PathSplines.Tidy
		public static void Tidy()
		{
			foreach( string name in SPAWN_PREFABS )
			{
				string     path = ImportSpawns.PREFAB_FOLDER + "/" + name + ".prefab";
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				try
				{
					Strip_Points( root );
					PrefabUtility.SaveAsPrefabAsset( root, path );
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents( root );
				}
			}

			int saved = 0;

			foreach( LevelTable.Entry e in GameData.Get().m_levels.m_levels )
			{
				if( e.m_map == null )
					continue;

				string     path = AssetDatabase.GetAssetPath( e.m_map );
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				try
				{
					List<GameObject> instances = new List<GameObject>();

					foreach( Level_Path_Spawn s in root.GetComponentsInChildren<Level_Path_Spawn>( true ) )
					{
						GameObject inst = PrefabUtility.GetOutermostPrefabInstanceRoot( s.gameObject );

						if( (inst != null) && !instances.Contains( inst ) )
							instances.Add( inst );
					}

					if( instances.Count > 0 )
					{
						PrefabUtility.RemoveUnusedOverrides( instances.ToArray(), InteractionMode.AutomatedAction );
						PrefabUtility.SaveAsPrefabAsset( root, path );
						saved++;
					}
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents( root );
				}
			}

			AssetDatabase.SaveAssets();
			Debug.Log( "PATHS TIDY: spawn prefabs stripped, " + saved + " level prefabs saved" );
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
		// The object's place in the prefab (sibling indices from the root), the same before and after the change
		static string Key_Of( Transform t )
		{
			string s = t.GetSiblingIndex().ToString();

			for( t = t.parent; (t != null) && (t.parent != null); t = t.parent )
				s = t.GetSiblingIndex() + "/" + s;

			return( s );
		}

		static string Path_Of( Transform t )
		{
			string s = t.name;

			for( t = t.parent; t != null; t = t.parent )
				s = t.name + "/" + s;

			return( s );
		}
	}
}
