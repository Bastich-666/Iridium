// --------------------------------------------------------------------------------------------------------------
// The level intro's text on the UI (docs/ui-plan.md): Assets/UI/Screens/LevelIntro.uxml built once. The preview map
// and the art round it are behind it (Screen_Pictures).
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Level_Intro : UI_View
	{
		const float LINE_SCALE = 0.034f;		// as LevelIntro.uss
		const int   HEADINGS   = 4;				// the description's level, system, mission and stage

		readonly VisualElement m_intro, m_lines;
		readonly Label         m_level, m_mission, m_system, m_stage;
		readonly List<Label>   m_line = new List<Label>();

		string[] m_desc;		// the description shown

		public View_Level_Intro( VisualTreeAsset layout )
		{
			layout.CloneTree( this );

			m_intro   = this.Q( "level-intro" );
			m_lines   = this.Q( "lines" );
			m_level   = this.Q<Label>( "level" );
			m_mission = this.Q<Label>( "mission" );
			m_system  = this.Q<Label>( "system" );
			m_stage   = this.Q<Label>( "stage" );
		}

		// desc: the level's description, count lines of it. The lines under the headings start at height top (0..1
		// down the screen), step apart. alpha: the whole of the text fades with the screen
		public void Set( string[] desc, int count, float top, float step, float alpha )
		{
			m_intro.style.opacity = Mathf.Clamp01( alpha );

			if( desc == m_desc )
				return;

			m_desc = desc;

			m_level  .text = UI_Text.Rich( desc[ 0 ] );
			m_system .text = UI_Text.Rich( desc[ 1 ] );
			m_mission.text = UI_Text.Rich( desc[ 2 ] );
			m_stage  .text = UI_Text.Rich( desc[ 3 ] );

			int lines = Mathf.Max( 0, count - HEADINGS );

			while( m_line.Count < lines )
			{
				Label label = new Label();

				label.pickingMode = PickingMode.Ignore;
				label.AddToClassList( "iridium-text" );
				label.AddToClassList( "line" );

				m_lines.Add( label );
				m_line.Add( label );
			}

			for( int i=0; i<m_line.Count; i++ )
			{
				Label label = m_line[ i ];
				bool  shown = i < lines;

				label.Show( shown );

				if( !shown )
					continue;

				label.text      = UI_Text.Rich( desc[ HEADINGS + i ] );
				label.style.top = UI_Text.Top( (top + (step * i)) * 1080.0f, LINE_SCALE, UI_Text.Line.Base );
			}
		}
	}
}
