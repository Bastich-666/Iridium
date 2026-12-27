// --------------------------------------------------------------------------------------------------------------
// Render backend (refactor Phase 2; what is left of it until rendering stage 7 ends): the frame's draw order, the
// two cameras and where the screen stands.
//
// Called once per frame at the end of the game update (Game_Window.End_Frame), after everything has taken its
// place in the order, and before Unity's cameras render.
//
// Screen space
//   The whole screen is SCREEN_W x SCREEN_H (16 x 9) units centred on the origin, whatever the output size.
//   Screen_Root is scaled so that what is under it is placed in pixels of the output, origin at the centre, y up
//   (Screen_Pictures). The camera is orthographic over that area and its rect is the viewport (the letterbox). A
//   second camera clears the bars around it.
//   In a level the root and the camera follow the world camera, so the screen stands in the game world over what
//   it shows, at the depth of the player (Place_Screen); what the camera sees is unchanged. The world camera shows
//   the game's picture (what App.Render_Game shows), and the screen camera is an overlay in its stack for the
//   rest (the HUD, game over, the quit menu).
//
// Draw order (Render_Backend.Commands.cs)
//   The sheet marks and the tile layers, in the order App renders them, each give their sorting orders.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iridium
{
	public static partial class Render_Backend
	{
		public const float SCREEN_W = 16.0f;
		public const float SCREEN_H = 9.0f;

		// Stats for the last frame (smoke test)
		public static int s_tile_draws;			// tile layers shown

		static Transform    s_root;
		static Camera       s_camera;
		static Camera       s_letterbox;

		// Refactor Phase 5: where the screen stands (its centre) and its size over SCREEN_W x SCREEN_H, set each frame by
		// Place_Screen
		static Vector3      s_screen_origin;
		static float        s_screen_scale = 1.0f;

		static HashSet<Level_Tile_Layer> s_tiles_shown = new HashSet<Level_Tile_Layer>();	// last frame
		static HashSet<Level_Tile_Layer> s_tiles_drawn = new HashSet<Level_Tile_Layer>();	// this one

		static readonly int ID_JSpace = Shader.PropertyToID( "_JSpace" );

		// ----------------------------------------------------------------------------------------------------------
		// What screen space is drawn under, in pixels about the screen's middle (Screen_Pictures)
		public static Transform Screen_Root()
		{
			Setup();

			return( s_root );
		}

		// ----------------------------------------------------------------------------------------------------------
		// swap - output size in pixels (JEng swap chain)
		public static void Render_Frame( v2d swap )
		{
			Setup();

			s_tile_draws      = 0;
			Tile_Glow.s_shown = 0;

			s_tiles_drawn.Clear();

			float w = Mathf.Max( 1.0f, swap.x );
			float h = Mathf.Max( 1.0f, swap.y );

			// Refactor Phase 5 step 2: in a level the world camera shows the game's picture (App.Render_Game)
			bool world = Game_World.Active() && s_game_picture;

			Place_Screen();
			Setup_Cameras( s_viewport_pos, s_viewport_size, world );

			float sx = s_screen_scale * SCREEN_W / w;
			float sy = s_screen_scale * SCREEN_H / h;

			s_root.SetPositionAndRotation( s_screen_origin, Quaternion.identity );
			s_root.localScale = new Vector3( sx, sy, 1.0f );

			// The output size in pixels (z, w), for the shaders that light by screen pixel
			Shader.SetGlobalVector( ID_JSpace, new Vector4( sx, sy, w, h ) );

			var commands = s_commands;

			s_flush++;

			int order = 0;

			for( int i=0; i<commands.Count; i++ )
			{
				Command c = commands[ i ];

				switch( c.type )
				{
					case Cmd_Type.Mark:
						Place_Mark( c.sprite, c.shadow, order );
						// Room after a sheet's mark for the pictures to draw one over another
						order += c.span;
						break;

					case Cmd_Type.Tiles:
						order = c.layer.Show( order, c.halo );
						s_tiles_drawn.Add( c.layer );
						break;
				}
			}

			End_Tiles();
		}

		// ----------------------------------------------------------------------------------------------------------
		// The tile layers shown last frame and not in this one
		static void End_Tiles()
		{
			foreach( Level_Tile_Layer l in s_tiles_shown )
			{
				if( !s_tiles_drawn.Contains( l ) )
					l.Hide();
			}

			s_tile_draws = s_tiles_drawn.Count;

			HashSet<Level_Tile_Layer> t = s_tiles_shown;

			s_tiles_shown = s_tiles_drawn;
			s_tiles_drawn = t;
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Setup()
		{
			if( s_root == null )
			{
				GameObject go = new GameObject( "Iridium Render" );

				go.hideFlags = HideFlags.DontSave;
				s_root       = go.transform;
			}
		}

		// Where the game's picture is on the screen (0..1, bottom left origin), for the UI
		public static Rect Viewport => (s_camera != null) ? s_camera.rect : new Rect( 0, 0, 1, 1 );

		// world: the world camera shows the game's picture this frame (Phase 5 step 2)
		static void Setup_Cameras( Vector2 vp_pos, Vector2 vp_size, bool world )
		{
			if( s_camera == null )
			{
				s_camera = Camera.main;

				if( s_camera == null )
				{
					GameObject go = new GameObject( "Iridium Camera" );

					go.hideFlags = HideFlags.DontSave;
					go.tag       = "MainCamera";
					s_camera     = go.AddComponent<Camera>();
				}

				s_camera.orthographic     = true;
				s_camera.nearClipPlane    = 0.1f;
				s_camera.farClipPlane     = 100.0f;
				s_camera.clearFlags       = CameraClearFlags.SolidColor;
				s_camera.backgroundColor  = new Color( 0, 0, 0, 0 );		// m_buffer->Clear( RGBA(0,0,0,0), 1.0f )
			}

			// Over the screen where it stands (Place_Screen)
			s_camera.orthographicSize = SCREEN_H * 0.5f * s_screen_scale;
			s_camera.transform.SetPositionAndRotation( s_screen_origin + new Vector3( 0.0f, 0.0f, -10.0f ), Quaternion.identity );

			if( s_letterbox == null )
			{
				GameObject go = new GameObject( "Iridium Letterbox" );

				go.hideFlags = HideFlags.DontSave;

				s_letterbox                 = go.AddComponent<Camera>();
				s_letterbox.cullingMask     = 0;
				s_letterbox.orthographic    = true;
				s_letterbox.clearFlags      = CameraClearFlags.SolidColor;
				s_letterbox.backgroundColor = Color.black;
				s_letterbox.depth           = s_camera.depth - 1.0f;
			}

			// Refactor Phase 5: the game world is the world camera's, never the screen camera's
			if( Game_World.World_Layer() >= 0 )
				s_camera.cullingMask = ~(1 << Game_World.World_Layer());

			// Viewport rectangle: JEng's top left origin to Unity's bottom left
			s_camera.rect   = new Rect( vp_pos.x, 1.0f - vp_pos.y - vp_size.y, vp_size.x, vp_size.y );
			s_camera.aspect = SCREEN_W / SCREEN_H;

			// Refactor Phase 5 step 2: in a level the world camera draws the game's picture over the same viewport,
			// cleared as the screen was (m_buffer->Clear( RGBA(0,0,0,0), 1.0f )), and the screen camera is an overlay in
			// its URP camera stack: it clears only depth and draws what is left on the screen (the HUD) over the world.
			// (Two base cameras do not composite: each copies its whole viewport to the output.) Out of a level the
			// world camera is off and the screen camera is a base camera drawing everything, as before.
			Camera                         wc = Game_World.World_Camera();
			UniversalAdditionalCameraData  wd = wc.GetUniversalAdditionalCameraData();
			UniversalAdditionalCameraData  sd = s_camera.GetUniversalAdditionalCameraData();

			if( world )
			{
				wc.rect            = s_camera.rect;
				wc.depth           = s_camera.depth - 0.5f;
				wc.clearFlags      = CameraClearFlags.SolidColor;
				wc.backgroundColor = new Color( 0, 0, 0, 0 );
				wc.cullingMask     = (Game_World.World_Layer() >= 0) ? (1 << Game_World.World_Layer()) : 0;

				Game_World.Update_Camera();

				// (An overlay camera clears depth by default)
				if( sd.renderType != CameraRenderType.Overlay )
					sd.renderType = CameraRenderType.Overlay;

				if( !wd.cameraStack.Contains( s_camera ) )
					wd.cameraStack.Add( s_camera );

				if( !wc.enabled )
					wc.enabled = true;
			}
			else
			{
				if( wc.enabled )
					wc.enabled = false;

				if( wd.cameraStack.Contains( s_camera ) )
					wd.cameraStack.Remove( s_camera );

				if( sd.renderType != CameraRenderType.Base )
					sd.renderType = CameraRenderType.Base;

				s_camera.clearFlags = CameraClearFlags.SolidColor;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// Refactor Phase 5: in a level the screen stands in the game world where the world camera sees it: centred on
		// the world camera, at the depth of the objects with m_scale 1 (the player and most enemies, k = Depth_K(1)),
		// one world screen across at that depth (Game_World.Units() / k). The Scene view then shows the frame over
		// those objects, in 2D (orthographic) as well; things at other depths (parallax layers, other scales) line
		// up with it only seen from the world camera. Out of a level it is SCREEN_W x SCREEN_H units at the origin.
		// Only where the screen stands changes, never what it shows: its camera moves and scales with it.
		static void Place_Screen()
		{
			if( Game_World.Active() )
			{
				Vector3 c = Game_World.Camera_Position();
				float   k = Game_World.Depth_K( 1.0f );

				s_screen_origin = new Vector3( c.x, c.y, Game_World.Depth( k ) );
				s_screen_scale  = Game_World.Units() / (k * SCREEN_W);
			}
			else
			{
				s_screen_origin = Vector3.zero;
				s_screen_scale  = 1.0f;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Destroy( UnityEngine.Object o )
		{
			if( o == null )
				return;

			if( Application.isPlaying )
				UnityEngine.Object.Destroy( o );
			else
				UnityEngine.Object.DestroyImmediate( o );
		}

		public static void Shutdown()
		{
			UI_Screen.Shutdown();

			Level_Tiles.Shutdown();
			s_tiles_shown.Clear();
			s_tiles_drawn.Clear();

			if( s_root != null )
				Destroy( s_root.gameObject );

			if( s_letterbox != null )
				Destroy( s_letterbox.gameObject );

			// Refactor Phase 5: and the world camera
			Game_World.Release();

			s_root      = null;
			s_letterbox = null;
			s_camera    = null;
		}
	}
}
