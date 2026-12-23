// --------------------------------------------------------------------------------------------------------------
// Refactor Phase 6: a sprite cell on the UI, placed as the game's sprite frames were: a position and size in
// screen coordinates (0..1, top left origin), the position being the point of the image the flags name. A
// negative height takes it from the cell's shape.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.UIElements;
using static Iridium.SpriteDefs;

namespace Iridium
{
	// ==============================================================================================================
	public class UI_Image : VisualElement
	{
		const float ASPECT = Render_Backend.SCREEN_W / Render_Backend.SCREEN_H;

		public UI_Image()
		{
			pickingMode    = PickingMode.Ignore;
			style.position = Position.Absolute;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Place( UnityEngine.Sprite sprite, v2d pos, v2d size, RGBA clr, uint flags )
		{
			if( size.y < 0.0f )
				size.y = size.x * (sprite.rect.height / sprite.rect.width) * ASPECT;

			float x = pos.x;
			float y = pos.y;

			if( (flags & S_Right) != 0 )       x -= size.x;
			else if( (flags & S_Left) == 0 )   x -= size.x * 0.5f;

			if( (flags & S_Bottom) != 0 )      y -= size.y;
			else if( (flags & S_Top) == 0 )    y -= size.y * 0.5f;

			style.left   = Length.Percent( x * 100.0f );
			style.top    = Length.Percent( y * 100.0f );
			style.width  = Length.Percent( size.x * 100.0f );
			style.height = Length.Percent( size.y * 100.0f );

			style.backgroundImage                = new StyleBackground( sprite );
			style.unityBackgroundImageTintColor  = new Color( clr.x, clr.y, clr.z, clr.w );
		}
	}
}
