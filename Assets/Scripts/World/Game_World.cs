// --------------------------------------------------------------------------------------------------------------
// Game world (refactor Phase 5): the one place game space and the Unity world meet.
//
// The world is the level prefab's own space (Level_Map: a Grid of cells, 64 TMX pixels each), so the prefab that
// is edited and the world seen in play are the same. A copy of the current level sits in it, still, at the origin
// (Level_Tiles), with its tiles and everything placed in it (spawns, paths, collision polygons, checkpoints, the
// exit). The game's objects stand in it too (Object.Sync_Transform).
//
// The game draws with one projection: a thing at game position p with depth factor k is at screen position
// (p - camera) * k + 1/2 (y over the aspect), the screen's centre being the camera: the enemies and the player
// (NME::OSP adds the half screen to App.Get_OSP, where k is m_scale + the level's bottom offset) and the tile layers
// (k is the layer's scale; "the map is shifted instead of the objects", 15/5/20). That is a perspective projection,
// so a perspective camera reproduces it exactly, with each thing at the depth that gives its k:
//   G       world units per game unit (one screen width at k = 1): the cell size times the tiles across a screen
//   camera  at ( G cx, -G cy, -G ), looking along +z, vertical field of view 2 atan( a/2 ), where (cx, cy) is the
//           game camera (App.m_pos) and a the output's height over its width
//   depth   z = G/k - G, so k = 1 is the prefab's plane (z = 0), nearer things (k > 1) in front of it
// So a thing at game position p is at ( G p.x, -G p.y ) at any depth: its place in the prefab. The world stays
// still while the camera moves, and the markers placed in the prefab stand where their enemies are (From_Game).
// The tile layers land on their prefab places too, but for a sliver per depth (the C++ half tile offset, Place_Layer).
// Anything drawn some other way (a laser wall draws at App.Get_OSP without the half screen; silos, paths and
// assemblies are placed by their owners) stands where the camera sees it at the screen position it was drawn at
// (From_Screen).
//
// In a level the world camera draws the game's picture in the Game view (Phase 5 step 2): Render_Backend turns it
// on, with the backend's screen camera as an overlay in its URP camera stack for what stays on the screen (the
// HUD). The play check also projects every object and tile layer through it and compares with what the game drew.
// The game world is on the "World" layer, which only the world camera draws; the backend's own drawing (its slots
// and its copy of the level, hidden in a level) is on "Screen", so the Scene view can hide it.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iridium
{
	public static class Game_World
	{
		public const string WORLD_LAYER  = "World";
		public const string SCREEN_LAYER = "Screen";

		const float MIN_K = 0.01f;			// the depth factor never reaches 0 (that would be infinitely far)

		// The background's depth factor: behind every tile layer and object. The background is drawn at the screen
		// positions Background.Render gives it, so it moves with the camera, as the flat screen showed it
		public const float BACKGROUND_K = MIN_K;

		static float  s_cell;				// the current level's cell size (world units per tile), 0 with no level
		static Camera s_camera;
		static int    s_world_layer  = -2;
		static int    s_screen_layer = -2;

		public static int   s_frame;			// counts Objects.Sync_Transforms, for the play check
		public static float s_layer_drift;		// largest move of a tile layer's world copy since it was first placed

		// ----------------------------------------------------------------------------------------------------------
		// The level whose copy is in the world (Level_Tiles.Instantiate), or none
		public static void Set_Level( float cell )
		{
			s_cell = cell;
		}

		public static bool Active()
		{
			App app = App.app;

			return( (s_cell > 0.0f) && (app != null) && (app.m_level != null) && (app.m_level.m_current != null) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// World units per game unit
		public static float Units()
		{
			return( s_cell * App.app.m_level.m_tos_h );
		}

		// The output's height over its width (as App.Get_OSP divides by it)
		static float Aspect()
		{
			return( App.app.m_jwin.Get_Swap_Chain().Get_Aspect() );
		}

		// An object's depth factor from its m_scale (as App.Get_OSP)
		public static float Depth_K( float scale )
		{
			return( Mathf.Max( scale + App.app.m_level.m_bottom_offset, MIN_K ) );
		}

		// The effects upgrade's particles, puffs and ripple test depth, and the assemblies write it, so one at its
		// own depth can lose to them. They are placed this much nearer (and sized to match, so they look the same):
		// what covers what is then the draw order alone, as with the original's flat sprites
		public const float OVER = 2.0f;

		public static float Depth( float k )
		{
			float g = Units();

			return( (g / Mathf.Max( k, MIN_K )) - g );
		}

		// ----------------------------------------------------------------------------------------------------------
		public static Vector3 Camera_Position()
		{
			v2d   c = App.app.m_pos;
			float g = Units();
			float a = Aspect();

			return( new Vector3( g * c.x, -g * c.y, -g ) );
		}

		// Where a thing drawn at screen position osp (0-1, top left origin) with depth factor k is in the world
		public static Vector3 From_Screen( v2d osp, float k )
		{
			Vector3 c = Camera_Position();
			float   g = Units();
			float   a = Aspect();

			return( new Vector3( c.x + ((osp.x - 0.5f) * g / k), c.y - ((osp.y - 0.5f) * g * a / k), Depth( k ) ) );
		}

		// Where a thing at game position pos with depth factor k is in the world (still as the camera moves), drawn
		// the enemies' way (NME::OSP)
		public static Vector3 From_Game( v2d pos, float k )
		{
			float g = Units();

			return( new Vector3( g * pos.x, -g * pos.y, Depth( k ) ) );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Place a tile layer's world copy where the backend draws the layer: local is the backend's Tilemap matrix
		// (Render_Backend.Tilemap_Local: JEng pixels, centre origin, y up), s the layer's scale, swap the output size
		public static void Place_Layer( Transform t, Matrix4x4 local, float s, v2d swap )
		{
			Vector3 c = Camera_Position();
			float   g = Units();
			float   a = Aspect();

			s = Mathf.Max( s, MIN_K );

			Vector3 pos   = new Vector3( c.x + (g * local.m03 / (swap.x * s)), c.y + (g * a * local.m13 / (swap.y * s)), Depth( s ) );
			Vector3 scale = new Vector3( g * local.m00 / (swap.x * s), g * a * local.m11 / (swap.y * s), 1.0f );

			t.SetLocalPositionAndRotation( pos, Quaternion.identity );
			t.localScale = scale;
		}

		// ----------------------------------------------------------------------------------------------------------
		// The perspective camera over the world (Render_Backend.Setup_Cameras turns it on in a level)
		public static Camera World_Camera()
		{
			if( s_camera == null )
			{
				GameObject go = new GameObject( "Iridium World Camera" );

				go.hideFlags = HideFlags.DontSave;

				s_camera               = go.AddComponent<Camera>();
				s_camera.enabled       = false;
				s_camera.orthographic  = false;
				s_camera.nearClipPlane = 0.01f;
				s_camera.farClipPlane  = 100000.0f;

				// Enhancement (James, 2026-12-23): bloom over the game's picture. Only this camera post processes, so
				// the HUD and the menus stay sharp
				if( (GameData.Get() != null) && (GameData.Get().m_bloom != null) )
				{
					s_camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

					UnityEngine.Rendering.Volume volume = go.AddComponent<UnityEngine.Rendering.Volume>();

					volume.isGlobal      = true;
					volume.sharedProfile = GameData.Get().m_bloom;
				}
			}

			return( s_camera );
		}

		// Follow the game camera (once a frame, before the transforms are synced)
		public static void Update_Camera()
		{
			Camera cam = World_Camera();
			float  a   = Aspect();

			cam.transform.SetPositionAndRotation( Camera_Position(), Quaternion.identity );
			cam.fieldOfView = 2.0f * Mathf.Atan( 0.5f * a ) * Mathf.Rad2Deg;
			cam.aspect      = 1.0f / a;
		}

		public static void Release()
		{
			if( s_camera != null )
			{
				if( Application.isPlaying )
					UnityEngine.Object.Destroy( s_camera.gameObject );
				else
					UnityEngine.Object.DestroyImmediate( s_camera.gameObject );
			}

			s_camera = null;
			s_cell   = 0.0f;
		}

		// ----------------------------------------------------------------------------------------------------------
		public static int World_Layer()
		{
			if( s_world_layer == -2 )
				s_world_layer = Find_Layer( WORLD_LAYER );

			return( s_world_layer );
		}

		public static int Screen_Layer()
		{
			if( s_screen_layer == -2 )
				s_screen_layer = Find_Layer( SCREEN_LAYER );

			return( s_screen_layer );
		}

		static int Find_Layer( string name )
		{
			int l = LayerMask.NameToLayer( name );

			if( l < 0 )
				Debug.LogError( "Game_World: no \"" + name + "\" layer (ProjectSettings/TagManager.asset)" );

			return( l );
		}

		// A GameObject and everything under it onto a layer (none if the layer is missing)
		public static void Set_Layer( GameObject go, int layer )
		{
			if( layer < 0 )
				return;

			foreach( Transform t in go.GetComponentsInChildren<Transform>( true ) )
				t.gameObject.layer = layer;
		}
	}
}
