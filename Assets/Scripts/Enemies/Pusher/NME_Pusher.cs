// --------------------------------------------------------------------------------------------------------------
// Port of NME Pusher.h / NME Pusher.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Blue NME engine control (pusher)
//
// Refactor Phase 4c: the component on the Pusher prefab (Assets/Prefabs/Enemies/Pusher.prefab, made by
// Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on a pooled instance of the prefab; App drives it.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class NME_Pusher : NME
	{
		public override void On_Make()
		{
			base.On_Make();

			m_picture = GetComponent<Object_Picture>();
			m_picture.Clear( this );

			m_type       = O_NME_Pusher;
			m_max_health =
			m_health     = 1.0f;
			m_size.x     = 1.0f / (float)(App.app.m_level.m_tos_h >> 1);
			m_size.y     = -1.0f;
			m_col_rad    = m_size.x * 0.75f;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init( Object parent, v2d pos, float rot, v2d size, uint id, float scale, uint drop_credits )
		{
			m_parent       = parent;
			m_gfx          = App.app.m_gfx[ (m_parent != null) ? GFX_NME_Pusher2 : GFX_NME_Pusher ];
			m_ipos         =
			m_pos          = pos;
			m_irot         =
			m_rot          = rot;
			m_isize        =
			m_size         = size;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab
		public bool Setup( v2d p, v2d sz, Spawn_Pusher s )
		{
			Init( null, p, s.m_rot, sz, s.m_id, s.m_scale, s.m_drop_credits );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Tick( float tscale )
		{
			App app = App.app;

			m_vec  = m_pos - m_lpos;
			m_lpos = m_pos;

			v2d p = m_size * 0.5f;
			p.Rotate( m_rot );
			p += m_pos;
			m_osp = app.Get_OSP( p, m_scale ) + new v2d(0.5f, 0.5f);


			m_clipped = App.Clip_Screen( m_osp, new v2d(0.5f, 0.5f) );

			// Player position, position offset and box size
			v2d v, sz;

			p = app.m_player.m_pos;
			v = p - m_pos;

			// Get true size incase y is set to -1 / automatic
			sz = m_size;
			if( sz.y <= 0.0f )
			{
				Sprite_Cell sc = m_gfx.Get_Cell(0);
				sz.y = sz.x / sc.paspect;
			}

			// Rotate player offset to match the axis aligned box of the pusher
			v.Rotate( m_rot );

			if( Point_In_Box( v.x, v.y, 0.0f, 0.0f, sz.x, sz.y ) )
			{
				// Vector to apply
				v.x = sz.x * 0.003f;
				v.y = 0.0f;

				// Roate to match engine
				v.Rotate( -m_rot );

				// Apply
				v  *= app.m_window.Get_Time_Scale();

				app.m_player.m_vec -= v;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Settle()
		{
			if( !m_clipped && Clipped() )
				m_clipped = true;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		protected override void Show( Draw_Order.View view )
		{
			App app = App.app;

			// Clipped
			if( m_clipped )
				return;

			if( m_gfx != null )
			{
				float s = app.m_level.m_bottom_offset + m_scale;
				uint  c = (uint)(app.m_game_timer.Elapsed_Seconds() * 20.0f);

				m_picture.Keep( m_gfx, (int)(c & 7), m_osp, m_size * s, m_rot, m_colour, Anchor.Centre, Blend.Add_Clamp );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Pusher\" \"" + m_name + "\"" );
		}
	}
}
