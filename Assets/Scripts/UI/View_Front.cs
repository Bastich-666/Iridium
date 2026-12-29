// --------------------------------------------------------------------------------------------------------------
// What the front end's screens share, on the UI (docs/ui-plan.md): the page arrows, the version and the loading
// picture fading out. Each is its own view of one part of Assets/UI/Screens/Front.uxml, built once.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.UIElements;

namespace Iridium
{
	// ==============================================================================================================
	public class View_Front : UI_View
	{
		protected readonly VisualElement m_part;

		protected View_Front( VisualTreeAsset layout, string part )
		{
			layout.CloneTree( this );

			// Keep the one part
			for( int i = childCount - 1; i >= 0; i-- )
			{
				if( this[ i ].name != part )
					RemoveAt( i );
			}

			m_part = this.Q( part );
		}
	}

	// ==============================================================================================================
	public class View_Arrows : View_Front
	{
		const float WIDTH = 0.05f;

		readonly VisualElement m_up, m_right, m_down, m_left;

		public View_Arrows( VisualTreeAsset layout ) : base( layout, "arrows" )
		{
			Sprite gfx = App.app.m_gfx[ GFX_Types.GFX_Directions ];

			m_up    = Arrow( "arrow-up",    gfx, 0 );
			m_right = Arrow( "arrow-right", gfx, 1 );
			m_down  = Arrow( "arrow-down",  gfx, 2 );
			m_left  = Arrow( "arrow-left",  gfx, 3 );
		}

		VisualElement Arrow( string name, Sprite gfx, int cell )
		{
			VisualElement arrow = m_part.Q( name );

			arrow.Cell( gfx, cell );
			arrow.style.height = Length.Percent( UI_Pictures.Shape_Height( gfx, cell, WIDTH ) * 100.0f );

			return( arrow );
		}

		public void Set( bool up, bool down, bool left, bool right )
		{
			m_up   .Show( up );
			m_right.Show( right );
			m_down .Show( down );
			m_left .Show( left );
		}
	}

	// ==============================================================================================================
	public class View_Version : View_Front
	{
		public View_Version( VisualTreeAsset layout ) : base( layout, "version" )
		{
			((Label)m_part).text = App.version;
		}

		public void Set( RGBA clr )
		{
			m_part.style.color   = new Color( Mathf.Clamp01( clr.x ), Mathf.Clamp01( clr.y ), Mathf.Clamp01( clr.z ), 1.0f );
			m_part.style.opacity = Mathf.Clamp01( clr.w ) * 0.75f;
		}
	}

	// ==============================================================================================================
	public class View_Splash : View_Front
	{
		public View_Splash( VisualTreeAsset layout ) : base( layout, "splash" )
		{
			// The loading picture is the splash sheet's second texture, the whole of the screen
			m_part.style.backgroundImage = new StyleBackground( App.app.m_splash.Get_Texture( 1 ) );
		}

		public void Set( float alpha )
		{
			m_part.style.opacity = Mathf.Clamp01( alpha );
		}
	}
}
