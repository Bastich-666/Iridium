// --------------------------------------------------------------------------------------------------------------
// The game's cameras (rendering stage 7c), on the "Game Cameras" object in Main.unity (Iridium > Setup Scene):
//   world      perspective, over the level: it shows the game's picture in a level (Game_World places it)
//   screen     orthographic over SCREEN_W x SCREEN_H units at the origin, for the front end's pictures
//              (Screen_Pictures). In a level it is an overlay in the world camera's URP stack, for what goes on top
//              (two base cameras do not composite: each copies its whole viewport to the output)
//   letterbox  clears the bars round the picture
// The picture keeps 16:9 inside the viewport (Set_Viewport).
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iridium
{
	public class Game_Cameras : MonoBehaviour
	{
		public const float SCREEN_W = 16.0f;
		public const float SCREEN_H = 9.0f;

		[SerializeField] Camera m_world;
		[SerializeField] Camera m_screen;
		[SerializeField] Camera m_letterbox;

		static Game_Cameras s_instance;

		// Viewport (the letterbox, 0-1 of the output with a top left origin)
		static Vector2 s_viewport_pos  = new Vector2( 0, 0 );
		static Vector2 s_viewport_size = new Vector2( 1, 1 );

		static readonly int ID_OutputSize = Shader.PropertyToID( "_OutputSize" );

		public static Game_Cameras Instance
		{
			get
			{
				if( s_instance == null )
					s_instance = FindFirstObjectByType<Game_Cameras>();

				return( s_instance );
			}
		}

		public Camera World_View     => m_world;
		public Camera Screen_View    => m_screen;
		public Camera Letterbox_View => m_letterbox;

		// Scene setup
		public void Set_Up( Camera world, Camera screen, Camera letterbox )
		{
			m_world     = world;
			m_screen    = screen;
			m_letterbox = letterbox;
		}

		// Where the game's picture is on the screen (0..1, bottom left origin), for the UI
		public static Rect Viewport => (Instance != null) ? Instance.m_screen.rect : new Rect( 0, 0, 1, 1 );

		public static void Set_Viewport( v2d pos, v2d size )
		{
			s_viewport_pos  = new Vector2( pos.x,  pos.y );
			s_viewport_size = new Vector2( size.x, size.y );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Once a frame, after the game has drawn. output: the output's size in pixels; world: the world camera shows
		// the game's picture this frame
		public static void Show( v2d output, bool world )
		{
			Game_Cameras cameras = Instance;

			if( cameras == null )
			{
				App.Error( true, "No Game_Cameras in the scene (run Iridium > Setup Scene)" );
				return;
			}

			// The output size in pixels, for the shaders that light by screen pixel
			Shader.SetGlobalVector( ID_OutputSize, new Vector4( Mathf.Max( 1.0f, output.x ), Mathf.Max( 1.0f, output.y ), 0.0f, 0.0f ) );

			cameras.Pair( world );
		}

		void Pair( bool world )
		{
			// Viewport rectangle: a top left origin to Unity's bottom left
			m_screen.rect   = new Rect( s_viewport_pos.x, 1.0f - s_viewport_pos.y - s_viewport_size.y, s_viewport_size.x, s_viewport_size.y );
			m_screen.aspect = SCREEN_W / SCREEN_H;

			UniversalAdditionalCameraData wd = m_world.GetUniversalAdditionalCameraData();
			UniversalAdditionalCameraData sd = m_screen.GetUniversalAdditionalCameraData();

			if( world )
			{
				m_world.rect = m_screen.rect;

				Game_World.Update_Camera();

				// (An overlay camera clears depth by default)
				if( sd.renderType != CameraRenderType.Overlay )
					sd.renderType = CameraRenderType.Overlay;

				if( !wd.cameraStack.Contains( m_screen ) )
					wd.cameraStack.Add( m_screen );

				if( !m_world.enabled )
					m_world.enabled = true;
			}
			else
			{
				Screen_Only( wd, sd );
			}
		}

		// Out of a level the world camera is off and the screen camera draws everything by itself
		void Screen_Only( UniversalAdditionalCameraData wd, UniversalAdditionalCameraData sd )
		{
			if( m_world.enabled )
				m_world.enabled = false;

			if( wd.cameraStack.Contains( m_screen ) )
				wd.cameraStack.Remove( m_screen );

			if( sd.renderType != CameraRenderType.Base )
				sd.renderType = CameraRenderType.Base;

			m_screen.clearFlags = CameraClearFlags.SolidColor;
		}

		// The cameras as the scene has them (the game has ended)
		public static void Release()
		{
			Game_Cameras cameras = Instance;

			if( (cameras == null) || (cameras.m_world == null) || (cameras.m_screen == null) )
				return;

			cameras.Screen_Only( cameras.m_world.GetUniversalAdditionalCameraData(), cameras.m_screen.GetUniversalAdditionalCameraData() );
		}
	}
}
