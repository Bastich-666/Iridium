// --------------------------------------------------------------------------------------------------------------
// Smooth path splines (refactor Phase 5, ships fly the Unity splines, James 2026-12-21): the path, formation and
// assembly splines in the level prefabs (the master copy) get Unity's AutoSmooth knots in place of the linear
// ones the import made, the knot positions unchanged, so the curve the Scene view shows is the one the ships fly
// (Path_Curve).
//
// Looping paths, as the original flew them (NMEUtil.Make_Spline): the ships run from the first point to the last
// and start again. A path that repeats its first point at its end is a circuit: a closed spline, the repeat (a
// zero-length section on a closed spline) removed. Any other looping path is an open run, the ship jumping back
// to the start; the import had closed them for the view, drawing a section no ship flies.
//
// Only splines still linear are changed (the import's), so a second run changes nothing. Import Level Spawns makes
// them as this does (Level_Path_Spawn.Set_Path).
// Batch mode: -executeMethod Iridium.EditorTools.SmoothPaths.Run (add -smoothDry to report only)
// --------------------------------------------------------------------------------------------------------------

using System;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace Iridium.EditorTools
{
	public static class SmoothPaths
	{
		[MenuItem( "Iridium/Smooth Path Splines" )]
		public static void Run()
		{
			bool dry = Array.IndexOf( Environment.GetCommandLineArgs(), "-smoothDry" ) >= 0;

			int levels = 0, paths = 0, smoothed = 0, loops = 0, circuits = 0, opened = 0, saved = 0;

			foreach( LevelTable.Entry e in GameData.Get().m_levels.m_levels )
			{
				if( e.m_map == null )
					continue;

				string     path = AssetDatabase.GetAssetPath( e.m_map );
				GameObject root = PrefabUtility.LoadPrefabContents( path );

				try
				{
					bool changed = false;

					foreach( Level_Path_Spawn s in root.GetComponentsInChildren<Level_Path_Spawn>( true ) )
					{
						SplineContainer c  = s.GetComponent<SplineContainer>();
						Spline          sp = (c != null) ? c.Spline : null;

						if( (sp == null) || (sp.Count == 0) )
							continue;

						paths++;

						bool loop = s.Is_Loop();

						if( loop )
							loops++;

						if( !Is_Linear( sp ) )
							continue;

						smoothed++;

						bool circuit = loop && (sp.Count > 2) && math.all( sp[ 0 ].Position == sp[ sp.Count - 1 ].Position );

						if( circuit )
							circuits++;
						else if( sp.Closed )
							opened++;

						if( dry )
							continue;

						if( circuit )
							sp.RemoveAt( sp.Count - 1 );

						sp.Closed = circuit;
						sp.SetTangentMode( TangentMode.AutoSmooth );
						changed   = true;
					}

					if( changed )
					{
						PrefabUtility.SaveAsPrefabAsset( root, path );
						saved++;
					}
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents( root );
				}

				levels++;
			}

			if( !dry )
				AssetDatabase.SaveAssets();

			Debug.Log( "SMOOTH: " + (dry ? "(report only) " : "") + levels + " levels, " + paths + " paths, " + smoothed +
			           " made smooth, " + loops + " looping (" + circuits + " circuits closed, " + opened + " open runs no longer closed), " +
			           saved + " level prefabs saved" );
		}

		static bool Is_Linear( Spline sp )
		{
			for( int i=0; i<sp.Count; i++ )
				if( sp.GetTangentMode( i ) == TangentMode.Linear )
					return( true );

			return( false );
		}
	}
}
