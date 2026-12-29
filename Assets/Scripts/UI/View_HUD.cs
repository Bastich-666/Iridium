// --------------------------------------------------------------------------------------------------------------
// The in game HUD on the UI (docs/ui-plan.md): Assets/UI/Screens/HUD.uxml built once. The game says what each part
// shows; the elements stay, and only what differs is redrawn.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine.UIElements;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class View_HUD : UI_View
	{
		// The bars' sizes (parts of the picture; HUD.uss places them)
		const float BAR     = ((1.0f - ((180.0f / 1920.0f) + ((84.0f / 1920.0f) * 2.0f))) / 4.0f) * 0.9f;
		const float BAR_END = BAR * 0.1f;
		const float EDGE    = 84.0f / 1920.0f;
		const float MIDDLE  = (180.0f / 1920.0f) / 2.0f;
		const float ICON    = 48.0f / 1920.0f;

		// The upgrade panels: the first one's middle, the step between them and their size
		public const float UPGRADE_X    = 0.315f;
		public const float UPGRADE_W    = 0.085f;
		public const float UPGRADE_H    = 0.11f;
		public const float UPGRADE_STEP = UPGRADE_W * 0.85f;

		// The radar and the highlights over assembly systems and task targets
		public readonly UI_Layer m_edges, m_highlights;

		readonly VisualElement m_bars;
		readonly VisualElement m_health, m_health_end, m_shields, m_shields_end, m_overload, m_overload_end, m_ammo, m_ammo_end;
		readonly VisualElement m_bar_middle, m_bar_left, m_bar_right, m_shield_icon, m_overload_icon, m_health_icon, m_ammo_icon;

		readonly Label         m_task_text, m_task_cursor;
		readonly VisualElement m_task;

		readonly VisualElement m_score_panel, m_lives_panel, m_cash_panel;
		readonly Label         m_multiplier, m_score, m_lives, m_cash;

		// The upgrade panels' pictures, by layer (all panels' backgrounds are under all their progress, and so on)
		readonly UI_Layer      m_backgrounds, m_progress, m_panels, m_levels, m_icons, m_hilight, m_flash;

		string m_score_text;		// the score shown (without its fixed width mark up)

		public View_HUD( VisualTreeAsset layout )
		{
			layout.CloneTree( this );

			// CloneTree puts the layout's elements straight into this view
			m_highlights = new UI_Layer( this.Q( "highlights" ) );
			m_edges      = new UI_Layer( this.Q( "edges" ) );

			m_task        = this.Q( "task" );
			m_task_text   = this.Q<Label>( "task-text" );
			m_task_cursor = this.Q<Label>( "task-cursor" );

			m_score_panel = this.Q( "score-panel" );
			m_lives_panel = this.Q( "lives-panel" );
			m_cash_panel  = this.Q( "cash-panel" );

			m_backgrounds = new UI_Layer( this.Q( "upgrade-backgrounds" ) );
			m_progress    = new UI_Layer( this.Q( "upgrade-progress" ) );
			m_panels      = new UI_Layer( this.Q( "upgrade-panels" ) );
			m_levels      = new UI_Layer( this.Q( "upgrade-levels" ) );
			m_icons       = new UI_Layer( this.Q( "upgrade-icons" ) );
			m_hilight     = new UI_Layer( this.Q( "upgrade-highlight" ) );
			m_flash       = new UI_Layer( this.Q( "upgrade-flash" ) );

			m_multiplier = this.Q<Label>( "multiplier" );
			m_score      = this.Q<Label>( "score" );
			m_lives      = this.Q<Label>( "lives" );
			m_cash       = this.Q<Label>( "cash" );

			m_bars          = this.Q( "bars" );
			m_health        = this.Q( "health" );
			m_health_end    = this.Q( "health-end" );
			m_shields       = this.Q( "shields" );
			m_shields_end   = this.Q( "shields-end" );
			m_overload      = this.Q( "overload" );
			m_overload_end  = this.Q( "overload-end" );
			m_ammo          = this.Q( "ammo" );
			m_ammo_end      = this.Q( "ammo-end" );
			m_bar_middle    = this.Q( "bar-middle" );
			m_bar_left      = this.Q( "bar-left" );
			m_bar_right     = this.Q( "bar-right" );
			m_shield_icon   = this.Q( "shield-icon" );
			m_overload_icon = this.Q( "overload-icon" );
			m_health_icon   = this.Q( "health-icon" );
			m_ammo_icon     = this.Q( "ammo-icon" );

			Set_Pictures();
		}

		// The pictures that never change
		void Set_Pictures()
		{
			App app = App.app;

			m_score_panel.Cell( app.m_gfx[ GFX_Score ], 0 );
			m_cash_panel .Cell( app.m_gfx[ GFX_Ugd_Cash ], 0 );

			Sprite bars = app.m_gfx[ GFX_Stats ];

			m_health      .Cell( bars, 7 );
			m_health_end  .Cell( bars, 8 );
			m_shields     .Cell( bars, 9 );
			m_shields_end .Cell( bars, 10 );
			m_overload    .Cell( bars, 11 );
			m_overload_end.Cell( bars, 12 );
			m_ammo        .Cell( bars, 13 );
			m_ammo_end    .Cell( bars, 14 );
			m_bar_middle  .Cell( bars, 0 );
			m_bar_right   .Cell( bars, 1 );
			m_bar_left    .Cell( bars, 2 );

			Icon( m_shield_icon,   bars, 6 );
			Icon( m_overload_icon, bars, 3 );
			Icon( m_health_icon,   bars, 4 );
			Icon( m_ammo_icon,     bars, 5 );
		}

		static void Icon( VisualElement element, Sprite gfx, int cell )
		{
			element.Cell( gfx, cell );
			element.style.height = Length.Percent( UI_Pictures.Shape_Height( gfx, cell, ICON ) * 100.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Shown this frame, over the screens shown before it (under those fading in over it: opacity)
		public void Show_Frame()
		{
			m_shown_frame = UI_Screen.Frame;
			style.opacity = 1.0f;

			BringToFront();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The bars' lengths (0..1) and fade. The ammunition icon does not fade with the rest (as the original)
		public void Set_Bars( float health, float shields, float overload, bool show_overload, float ammo, float alpha )
		{
			float w;

			w = BAR * health;
			Bar( m_health,     w );
			m_health_end.style.left = Length.Percent( (EDGE + w - BAR_END) * 100.0f );

			w = BAR * shields;
			Bar( m_shields,    w );
			m_shields_end.style.left = Length.Percent( (0.5f - MIDDLE - w) * 100.0f );

			w = BAR * overload;
			Bar( m_overload,   w );
			m_overload_end.style.left = Length.Percent( (0.5f + MIDDLE + w - BAR_END) * 100.0f );

			m_overload    .Show( show_overload );
			m_overload_end.Show( show_overload );

			w = BAR * ammo;
			Bar( m_ammo,       w );
			m_ammo_end.style.left = Length.Percent( (1.0f - EDGE - w - BAR_END) * 100.0f );

			foreach( VisualElement element in m_bars.Children() )
				element.style.opacity = (element == m_ammo_icon) ? 1.0f : alpha;
		}

		static void Bar( VisualElement element, float width )
		{
			element.style.width = Length.Percent( width * 100.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Task( string text, float alpha, bool cursor )
		{
			m_task_text.text                = text;
			m_task.style.opacity            = alpha;
			m_task_cursor.style.visibility  = cursor ? Visibility.Visible : Visibility.Hidden;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The bottom line: the multiplier, score (or time), lives and their panels
		public void Set_Score( string multiplier, string score, string lives, int lives_cell, float alpha )
		{
			m_multiplier.text = multiplier;
			m_lives.text      = lives;

			if( score != m_score_text )
			{
				m_score_text = score;
				m_score.text = UI_Text.Fixed( score );
			}

			m_lives_panel.Cell( App.app.m_gfx[ GFX_Lives ], lives_cell );

			m_score_panel.style.opacity = alpha;
			m_lives_panel.style.opacity = alpha;
			m_multiplier .style.opacity = alpha;
			m_score      .style.opacity = alpha;
			m_lives      .style.opacity = alpha;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The upgrade panels: Begin_Upgrades, the parts of each, then End_Upgrades
		public void Begin_Upgrades( string cash, float alpha )
		{
			m_cash.text                = cash;
			m_cash.style.opacity       = alpha;
			m_cash_panel.style.opacity = 0.5f * alpha;

			m_backgrounds.Begin();
			m_progress.Begin();
			m_panels.Begin();
			m_levels.Begin();
			m_icons.Begin();
			m_hilight.Begin();
			m_flash.Begin();
		}

		// x, y: the panel's middle
		public void Upgrade_Background( float x, float y, float alpha )
		{
			Panel_Part( m_backgrounds, GFX_Ugd_Bkg, 0, x, y, UPGRADE_W, UPGRADE_H, alpha );
		}

		public void Upgrade_Progress( int cell, float x, float y, float alpha )
		{
			Panel_Part( m_progress, GFX_Ugd_Progress, cell, x, y, UPGRADE_W, UPGRADE_H, alpha );
		}

		public void Upgrade_Panel( float x, float y, float alpha )
		{
			Panel_Part( m_panels, GFX_Ugd_Panel, 0, x, y, UPGRADE_W, UPGRADE_H, alpha );
		}

		// Stands on the panel's middle line
		public void Upgrade_Level( int cell, float x, float y, float alpha )
		{
			Panel_Part( m_levels, GFX_Ugd_Level, cell, x, y - (UPGRADE_H * 0.25f), UPGRADE_W, UPGRADE_H * 0.5f, alpha );
		}

		public void Upgrade_Icon( int cell, float x, float y, float alpha )
		{
			const float WIDTH = UPGRADE_W * 0.7f;

			Panel_Part( m_icons, GFX_Ugd_Icons, cell, x, y, WIDTH,
			            UI_Pictures.Shape_Height( App.app.m_gfx[ GFX_Ugd_Icons ], cell, WIDTH ), alpha );
		}

		public void Upgrade_Highlight( float x, float y, float alpha )
		{
			Panel_Part( m_hilight, GFX_Ugd_Hilight, 0, x, y, UPGRADE_W, UPGRADE_H, alpha );
		}

		public void Upgrade_Flash( int cell, float x, float y, float alpha )
		{
			Panel_Part( m_flash, GFX_Ugd_Flash, cell, x, y, UPGRADE_W * 1.8f, UPGRADE_H * 1.8f, alpha );
		}

		public void End_Upgrades()
		{
			m_backgrounds.End();
			m_progress.End();
			m_panels.End();
			m_levels.End();
			m_icons.End();
			m_hilight.End();
			m_flash.End();
		}

		static void Panel_Part( UI_Layer layer, GFX_Types type, int cell, float x, float y, float width, float height, float alpha )
		{
			VisualElement picture = layer.Next( App.app.m_gfx[ type ], cell );

			if( picture == null )
				return;

			picture.Place( x, y );
			picture.Size( width, height );
			picture.style.opacity = alpha;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// A radar icon or a highlight: its middle, its width (its height keeps the picture's shape), turn and colour
		public static void Marker( UI_Layer layer, GFX_Types type, int cell, v2d pos, float width, float angle, RGBA clr )
		{
			Sprite        gfx     = App.app.m_gfx[ type ];
			VisualElement picture = layer.Next( gfx, cell );

			if( picture == null )
				return;

			picture.Place( pos.x, pos.y );
			picture.Size( width, UI_Pictures.Shape_Height( gfx, cell, width ) );
			picture.Turn( angle );
			picture.Tint( clr );
		}
	}
}
