// --------------------------------------------------------------------------------------------------------------
// Port of NME Pusher.h / NME Pusher.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Blue NME engine control (pusher)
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
		public NME_Pusher()
		{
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
		public bool Setup( v2d p, v2d sz, TMX_Object_Ex obj )
		{
			Init( null, p, obj.m_rot, sz, obj.m_id, obj.m_scale, obj.m_drop_credits );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab
		public bool Setup( v2d p, v2d sz, Spawn_Pusher s )
		{
			Init( null, p, s.m_rot, sz, s.m_id, s.m_scale, s.m_drop_credits );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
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
				v  *= app.m_jwin.Get_Time_Scale();

				app.m_player.m_vec -= v;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			App app = App.app;

			// Clipped
			if( m_clipped )
				return;

			// Clipped by any parent?
			if( Clipped() )
			{
				m_clipped = true;
				return;
			}

			if( m_gfx != null )
			{
				int   f = m_gfx.Add_Frame();
				float s = app.m_level.m_bottom_offset + m_scale;

				m_gfx.Set_Frame( f, m_cell, m_osp, m_size * s, m_rot, m_colour, S_Centre );

				uint c = (uint)(app.m_game_timer.Elapsed_Seconds() * 20.0f);
				m_cell = (int)(c & 7);
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Pusher\" \"" + m_name + "\"" );
		}
	}
}
