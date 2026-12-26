// --------------------------------------------------------------------------------------------------------------
// Enhancement (James, 2026-12-23): while the main weapon charges, a light builds at the ship's nose, growing
// and flickering, with sparks drawn in to it. Look only: it reads the charge the HUD bar shows, and uses no
// game random numbers. App.Render_Game calls it once a frame.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;
using static Iridium.SpriteDefs;

namespace Iridium
{
	public static class Effect_Charge
	{
		const int   SPARKS     = 7;
		const float SPARK_RATE = 2.2f;		// times a second each spark falls in
		const uint  GLOW       = S_Addition|S_Filter|S_Clear;

		// Where the nose is across the ship: 1 at the right tip, -1 at the left. A flip turns the ship round in its
		// first half (the Y360 frames), so the nose swings through the middle to the other side. The second half
		// (the X360 frames) is a roll, which leaves the nose where it is. m_facing_left changes as the flip starts.
		static float Nose_Reach( Player player )
		{
			float facing = player.m_facing_left ? -1.0f : 1.0f;

			if( !player.m_flipping )
				return( facing );

			float turn = Mathf.Clamp01( player.m_flip.Percent_Elapsed() * 2.0f );

			return( -facing * Mathf.Cos( turn * Mathf.PI ) );
		}

		public static void Render()
		{
			App   app    = App.app;
			float charge = 0.0f;

			if( (app.m_mode == IMode.C_Active) && app.m_controls.m_overload_charging )
				charge = Mathf.Clamp01( app.m_controls.m_overload_value );

			if( charge <= 0.0f )
				return;

			Player player = app.m_player;
			Sprite glow   = app.m_gfx[ GFX_Types.GFX_Glow ];
			float  time   = Time.time;
			float  full   = (charge >= 1.0f) ? 1.0f : 0.0f;
			float  flick  = 0.85f + (0.3f * Mathf.PerlinNoise( time * 18.0f, 0.5f ));

			v2d nose = player.m_osp;
			nose.x  += player.m_size.x * 0.5f * Nose_Reach( player );

			float size = (0.012f + (0.045f * charge) + (0.008f * full)) * flick;

			// The light: a blue halo round a white heart
			Show( glow, nose, new v2d( size * 2.0f, -1 ), 0.0f, new RGBA( 0.25f, 0.6f, 1.0f, 0.35f + (0.45f * charge) ) );
			Show( glow, nose, new v2d( size * 0.8f, -1 ), 0.0f, new RGBA( 0.85f, 0.95f, 1.0f, 0.5f + (0.5f * charge) ) );

			// The sparks: short streaks falling in, each from its own direction
			for( int i=0; i<SPARKS; i++ )
			{
				float phase = (time * SPARK_RATE) + (i / (float)SPARKS);
				float t     = phase - Mathf.Floor( phase );
				float angle = ((i * 2.39996f) + (Mathf.Floor( phase ) * 1.7f)) % (Mathf.PI * 2.0f);
				float reach = (0.02f + (0.035f * charge)) * (1.0f - (t * t));

				v2d at = nose;
				at.x  += Mathf.Cos( angle ) * reach;
				at.y  += Mathf.Sin( angle ) * reach * (16.0f / 9.0f);

				Show( glow, at, new v2d( 0.012f, 0.004f ), angle, new RGBA( 0.6f, 0.85f, 1.0f, charge * t ) );
			}
		}

		static void Show( Sprite glow, v2d pos, v2d size, float angle, RGBA colour )
		{
			Effect_Looks.Frame( Effect_Set.Charge, glow, 0, pos, size, angle, colour, S_Centre, GLOW, App.app.m_player.m_scale );
		}
	}
}
