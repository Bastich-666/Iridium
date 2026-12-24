// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: Video_Playback (the menu background / attract video and the completion video)
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.SpriteDefs;

namespace Iridium
{
	public class Video_Playback
	{
		public Video_Stream m_attract,
		                  m_completion,
		                  m_current;

		public Video_Playback()
		{
			m_attract    =
			m_completion =
			m_current    = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Stop()
		{
			if( m_current != null )
			{
				m_current.Stop();

				m_current = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			App app = App.app;

			m_attract = new Video_Stream();
			m_attract.Initialize( app.m_window, GameData.Get().m_attract_video, "data\\demo.mp4", true );
			m_attract.Setup_Sprite( new v2d(0.5f, 0.5f), new v2d(1.0f, 1.0f), 0.0f, RGBA.WHITE, S_Centre );

			// Demo_Version is not defined
			m_completion = new Video_Stream();
			m_completion.Initialize( app.m_window, GameData.Get().m_completion_video, "data\\end.mp4", true );
			m_completion.Setup_Sprite( new v2d(0.5f, 0.5f), new v2d(1.0f, 1.0f), 0.0f, RGBA.WHITE, S_Centre );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Layout()
		{
			m_attract?.Layout();
			m_completion?.Layout();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Free()
		{
			Stop();

			m_current = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play_Attract()
		{
			if( m_current == m_attract )
				return;

			Stop();

			m_current = m_attract;

			if( m_current != null )
			{
				m_current.Play();
				m_current.Position( frand() );

				// The original Sleep(100)s and pumps the window messages here so VLC can start decoding
				m_current.Update();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play_Completion()
		{
			if( m_current == m_completion )
				return;

			Stop();

			m_current = m_completion;

			if( m_current != null )
			{
				m_current.Play();
				m_current.Position( 0.0f );

				// The original Sleep(100)s and pumps the window messages here so VLC can start decoding
				m_current.Update();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update()
		{
			if( m_current != null )
				m_current.Update();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			if( m_current != null )
				m_current.Render( false );
		}
	}
}
