// --------------------------------------------------------------------------------------------------------------
// Game world view (refactor Phase 5): editor menu items for looking at the game world (Game_World) while playing.
//
//   Iridium > Game World > Align Scene View   hides the Screen layer (the backend's drawing) and puts the Scene view
//                                             where the world camera is, with its field of view, so the Scene view
//                                             shows the world as the game frame shows it
//   Iridium > Game World > Report             logs the world camera, the world copy of the level, the object pool,
//                                             the player and a few markers (positions and scales)
// --------------------------------------------------------------------------------------------------------------

using UnityEditor;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class GameWorldView
	{
		[MenuItem( "Iridium/Game World/Align Scene View" )]
		public static void Align()
		{
			if( !Game_World.Active() )
			{
				Debug.LogWarning( "GAMEWORLD: no level in the world (start a level first)" );
				return;
			}

			SceneView sv = SceneView.lastActiveSceneView;

			if( sv == null )
			{
				Debug.LogWarning( "GAMEWORLD: no Scene view open" );
				return;
			}

			Camera cam = Game_World.World_Camera();

			if( Game_World.Screen_Layer() >= 0 )
				Tools.visibleLayers &= ~(1 << Game_World.Screen_Layer());

			sv.in2DMode                     = false;
			sv.orthographic                 = false;
			sv.cameraSettings.fieldOfView   = cam.fieldOfView;
			sv.cameraSettings.dynamicClip   = false;
			sv.cameraSettings.nearClip      = cam.nearClipPlane;
			sv.cameraSettings.farClip       = cam.farClipPlane;
			sv.AlignViewToObject( cam.transform );
			sv.Repaint();

			Report();
		}

		[MenuItem( "Iridium/Game World/Report" )]
		public static void Report()
		{
			if( !Game_World.Active() )
			{
				Debug.LogWarning( "GAMEWORLD: no level in the world (start a level first)" );
				return;
			}

			App    app = App.app;
			Camera cam = Game_World.World_Camera();

			string s = "GAMEWORLD: units per game unit " + Game_World.Units() + ", tiles across " + app.m_level.m_tos_h +
			           ", output " + app.m_jwin.Get_Swap_Chain().Get_Size().x + "x" + app.m_jwin.Get_Swap_Chain().Get_Size().y +
			           ", game camera " + app.m_pos.x + "," + app.m_pos.y + "\n";

			s += "world camera at " + cam.transform.position + " fov " + cam.fieldOfView + " aspect " + cam.aspect + "\n";

			foreach( Level_Map m in UnityEngine.Object.FindObjectsByType<Level_Map>( FindObjectsInactive.Include, FindObjectsSortMode.None ) )
				s += "level instance \"" + m.name + "\" at " + m.transform.position + " scale " + m.transform.lossyScale +
				     " layer " + LayerMask.LayerToName( m.gameObject.layer ) + " cell " + m.GetComponent<Grid>().cellSize.x + "\n";

			GameObject pool = GameObject.Find( "Iridium Objects" );

			if( pool != null )
				s += "object pool at " + pool.transform.position + " scale " + pool.transform.lossyScale + "\n";

			Player p = app.m_player;

			if( p != null )
			{
				Vector3 vp = cam.WorldToViewportPoint( p.transform.position );

				s += "player \"" + p.name + "\" at " + p.transform.position + " scale " + p.transform.lossyScale + ", seen at " + vp.x + "," + (1.0f - vp.y) +
				     ", drawn at " + p.m_osp.x + "," + p.m_osp.y + "\n";
			}

			int n = 0;

			foreach( Level_Placed lp in UnityEngine.Object.FindObjectsByType<Level_Placed>( FindObjectsInactive.Include, FindObjectsSortMode.None ) )
			{
				if( n++ >= 5 )
					break;

				s += "marker \"" + lp.name + "\" at " + lp.transform.position + " scale " + lp.transform.lossyScale +
				     " layer " + LayerMask.LayerToName( lp.gameObject.layer ) + "\n";
			}

			Debug.Log( s );
		}
	}
}
