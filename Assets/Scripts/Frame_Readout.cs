// --------------------------------------------------------------------------------------------------------------
// Frame_Readout: frame rate and CPU / GPU times over the top left of the picture, for measuring on a device.
// Development builds only (not the editor, never a release build).
//
// Figures are averages over half a second, with the longest frame in that time. Main and render are what the two
// CPU threads worked; gpu shows "n/a" where the driver does not report it. Walkers is the path walkers on screen.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public class Frame_Readout : MonoBehaviour
	{
		const float PERIOD = 0.5f;

		readonly FrameTiming[] m_timing = new FrameTiming[ 1 ];

		float  m_time, m_worst;
		int    m_frames, m_timed, m_gpu_timed;
		double m_main, m_render, m_gpu;
		string m_text = "";

		GUIStyle m_style;

		[RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
		static void Make()
		{
			if( !Debug.isDebugBuild || Application.isEditor )
				return;

			GameObject go = new GameObject( "Frame Readout" );

			DontDestroyOnLoad( go );
			go.AddComponent<Frame_Readout>();
		}

		void Update()
		{
			FrameTimingManager.CaptureFrameTimings();

			if( FrameTimingManager.GetLatestTimings( 1, m_timing ) > 0 )
			{
				m_main   += m_timing[ 0 ].cpuMainThreadFrameTime;
				m_render += m_timing[ 0 ].cpuRenderThreadFrameTime;
				m_timed++;

				if( m_timing[ 0 ].gpuFrameTime > 0.0 )
				{
					m_gpu += m_timing[ 0 ].gpuFrameTime;
					m_gpu_timed++;
				}
			}

			float dt = Time.unscaledDeltaTime;

			m_time  += dt;
			m_worst  = Mathf.Max( m_worst, dt );
			m_frames++;

			if( m_time < PERIOD )
				return;

			m_text = string.Format( "{0:0} fps   frame {1:0.0} ms   worst {2:0.0}\nmain {3}   render {4}   gpu {5}\nwalkers {6}   {7}x{8}",
			                        m_frames / m_time, 1000.0f * m_time / m_frames, 1000.0f * m_worst,
			                        Average( m_main, m_timed ), Average( m_render, m_timed ), Average( m_gpu, m_gpu_timed ),
			                        Walkers(), Screen.width, Screen.height );

			m_time   = m_worst = 0.0f;
			m_frames = m_timed = m_gpu_timed = 0;
			m_main   = m_render = m_gpu = 0.0;
		}

		static string Average( double total, int count )
		{
			return( (count > 0) ? (total / count).ToString( "0.0" ) : "n/a" );
		}

		static int Walkers()
		{
			int n = 0;

			foreach( Object o in Objects.Live() )
			{
				if( (o is NME_Path_Walker w) && !w.m_clipped && (w.m_health > 0.0f) && (w.m_osp.x >= 0.0f) && (w.m_osp.x <= 1.0f) &&
				    (w.m_osp.y >= 0.0f) && (w.m_osp.y <= 1.0f) )
					n++;
			}

			return( n );
		}

		void OnGUI()
		{
			if( m_style == null )
			{
				m_style = new GUIStyle( GUI.skin.box );
				m_style.alignment        = TextAnchor.UpperLeft;
				m_style.normal.textColor = Color.white;
			}

			m_style.fontSize = Mathf.Max( 12, Screen.height / 36 );

			// Below the health and shield bars
			GUI.Box( new Rect( 8.0f, Screen.height * 0.1f, m_style.fontSize * 20.0f, m_style.fontSize * 4.2f ), m_text, m_style );
		}
	}
}
