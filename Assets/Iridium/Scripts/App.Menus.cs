// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: menus, options, key / joypad redefine, title, main menu and the front end page flow
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEngine;
using static Iridium.AppDefs;
using static Iridium.MenuDefs;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.IMode;
using static Iridium.GMode;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.VFX_Types;
using static Iridium.MId;
using static Iridium.App.MI;

namespace Iridium
{
	// ==============================================================================================================
	// Screen modes for the options menu (App.h / App.cpp)
	// ==============================================================================================================
	public class Mode
	{
		public uint m_index;
		public int  m_mode_id;
		public int  m_w, m_h;

		public Mode()
		{
			m_mode_id =
			m_w       =
			m_h       = -1;
		}
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public class Resolutions
	{
		public uint   m_count;
		public Mode[] m_mode;

		public Resolutions()
		{
			m_count = 0;
			m_mode  = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Build resolution list. The original walks the DXGI display modes (sorted by size, one entry per
		// refresh rate) and keeps each size once. Unity's Screen.resolutions has the same layout.
		public void Init()
		{
			App.Log( "Build resolution list for UI use..." );

			uint         i;
			int          resx, resy;
			Resolution[] dis = Screen.resolutions;

			// Port helper: no display modes in batch mode (or some editor setups), so use the current size
			if( (dis == null) || (dis.Length == 0) )
			{
				Resolution r = new Resolution();
				r.width  = Screen.width;
				r.height = Screen.height;
				dis = new Resolution[] { r };
			}

			for( i=0, m_count=0, resx=-1, resy=-1; i<dis.Length; i++ )
			{
				Resolution m = dis[ i ];

				if( (m.width != resx) || (m.height != resy ) )
				{
					resx = m.width;
					resy = m.height;

					m_count++;
				}
			}

			if( m_count == 0 )
				App.Error( true, "Failed to build screen resolution list!\n" );

			m_mode = new Mode[ m_count ];

			for( i=0; i<m_count; i++ )
				m_mode[ i ] = new Mode();

			// NOTE: resx / resy are not reset, so a list with a single size gets no entries in this pass (the
			// last size matches). Same as the original.
			for( i=0, m_count=0; i<dis.Length; i++ )
			{
				Resolution m = dis[ i ];

				if( (m.width != resx) || (m.height != resy ) )
				{
					m_mode[ m_count ].m_index   = m_count;
					m_mode[ m_count ].m_mode_id = (int)i;
					m_mode[ m_count ].m_w       = m.width;
					m_mode[ m_count ].m_h       = m.height;

					resx = m.width;
					resy = m.height;

					m_count++;
				}
			}

			App.Log( "Found " + m_count + " unique resolutions\n" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Mode Find( int width, int height )
		{
			uint i;
			Mode r;

			for( i=0; i<m_count; i++ )
			{
				r = m_mode[ i ];

				if( (r.m_w == width) && (r.m_h == height) )
					return( r );
			}

			return( null );
		}
	}

	// ==============================================================================================================
	public partial class App
	{
		static readonly uint[] keys = { DIK.DIK_ESCAPE,
		                                DIK.DIK_1,      DIK.DIK_2,      DIK.DIK_3,    DIK.DIK_4,    DIK.DIK_5,    DIK.DIK_6,    DIK.DIK_7,     DIK.DIK_8,      DIK.DIK_9,        DIK.DIK_0,
		                                DIK.DIK_A,      DIK.DIK_B,      DIK.DIK_C,    DIK.DIK_D,    DIK.DIK_E,    DIK.DIK_F,    DIK.DIK_G,     DIK.DIK_H,      DIK.DIK_I,        DIK.DIK_J,
		                                DIK.DIK_K,      DIK.DIK_L,      DIK.DIK_M,    DIK.DIK_N,    DIK.DIK_O,    DIK.DIK_P,    DIK.DIK_Q,     DIK.DIK_R,      DIK.DIK_S,        DIK.DIK_T,
		                                DIK.DIK_U,      DIK.DIK_V,      DIK.DIK_W,    DIK.DIK_X,    DIK.DIK_Y,    DIK.DIK_Z,    DIK.DIK_F1,    DIK.DIK_F2,     DIK.DIK_F3,       DIK.DIK_F4,
		                                DIK.DIK_F5,     DIK.DIK_F6,     DIK.DIK_F7,   DIK.DIK_F8,   DIK.DIK_F9,   DIK.DIK_F10,  DIK.DIK_SPACE, DIK.DIK_RETURN, DIK.DIK_LCONTROL, DIK.DIK_RCONTROL,
		                                DIK.DIK_LSHIFT, DIK.DIK_RSHIFT, DIK.DIK_LALT, DIK.DIK_RALT, DIK.DIK_LWIN, DIK.DIK_RWIN, //DIK_UP,    DIK_DOWN,   DIK_LEFT,     DIK_RIGHT,
		                                DIK.DIK_GRAVE,  DIK.DIK_TAB,    DIK.DIK_PGUP, DIK.DIK_PGDN, 0xffffffff };

		// ==========================================================================================================
		// Option handlers
		// ==========================================================================================================
		public void Setup_Proximity()
		{
			Menu_Item itm = m_menu.Get( (uint)MI_Proximity );

			m_proximity = itm.Get_Value();

			switch( m_proximity )
			{
				case 0:    itm.Text( "Proximity Warning: |c255255000Full"  );    break;
				case 1:    itm.Text( "Proximity Warning: |c255255000Basic" );    break;
				case 2:    itm.Text( "Proximity Warning: |c255255000Off"   );    break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Music_Volume()
		{
			Menu_Item itm;

			// Update display
			itm = m_menu.Get( (uint)MI_Music );
			itm.Text( " Music Volume " );
			m_music.Set_Volume( itm.Get_Value() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Enable_User_Music
		public void Setup_Music_Track( uint menu_id, MId track_id, string desc, bool play )
		{
			Menu_Item itm;
			uint      v;

			itm = m_menu.Get( menu_id );
			v = m_music.m_links[ (int)track_id ] = itm.Get_Value();
			itm.Set_Value( (int)v, (int)m_music.m_count );
			itm.Text( desc + m_music.m_tracks[ v ].m_title );

			if( play )
				m_music.Play( track_id );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Music_Track( uint menu_id, bool play )
		{
			const string title    = "Title - |c255255000";
			const string name     = "Name Entry - |c255255000";
			const string dread    = "Dreadnought - |c255255000";
			const string level_1  = "Level 1 - |c255255000";
			const string level_2  = "Level 2 - |c255255000";
			const string level_3  = "Level 3 - |c255255000";
			const string level_4  = "Level 4 - |c255255000";
			const string level_5  = "Level 5 - |c255255000";
			const string level_6  = "Level 6 - |c255255000";
			const string complete = "Complete - |c255255000";

			// No track items in the menu
			if( !Music_Handler.CUSTOM_MUSIC )
				return;

			if( menu_id == 0xffffffff )
			{
				Setup_Music_Track( (uint)MI_Music_Title, MId_Title,       title,    false );
				Setup_Music_Track( (uint)MI_Music_Name,  MId_Name,        name,     false );
				Setup_Music_Track( (uint)MI_Music_Dread, MId_Dreadnought, dread,    false );
				Setup_Music_Track( (uint)MI_Music_L1,    MId_Level_1,     level_1,  false );
				Setup_Music_Track( (uint)MI_Music_L2,    MId_Level_2,     level_2,  false );
				Setup_Music_Track( (uint)MI_Music_L3,    MId_Level_3,     level_3,  false );
				Setup_Music_Track( (uint)MI_Music_L4,    MId_Level_4,     level_4,  false );
				Setup_Music_Track( (uint)MI_Music_L5,    MId_Level_5,     level_5,  false );
				Setup_Music_Track( (uint)MI_Music_L6,    MId_Level_6,     level_6,  false );
				Setup_Music_Track( (uint)MI_Music_End,   MId_Finish,      complete, false );
			}
			else
			{
				switch( (MI)menu_id )
				{
					case MI_Music_Title:
						Setup_Music_Track( menu_id, MId_Title, title, play );
						break;

					case MI_Music_Name:
						Setup_Music_Track( menu_id, MId_Name, name, play );
						break;

					case MI_Music_Dread:
						Setup_Music_Track( menu_id, MId_Dreadnought, dread, play );
						break;

					case MI_Music_L1:
						Setup_Music_Track( menu_id, MId_Level_1, level_1, play );
						break;

					case MI_Music_L2:
						Setup_Music_Track( menu_id, MId_Level_2, level_2, play );
						break;

					case MI_Music_L3:
						Setup_Music_Track( menu_id, MId_Level_3, level_3, play );
						break;

					case MI_Music_L4:
						Setup_Music_Track( menu_id, MId_Level_4, level_4, play );
						break;

					case MI_Music_L5:
						Setup_Music_Track( menu_id, MId_Level_5, level_5, play );
						break;

					case MI_Music_L6:
						Setup_Music_Track( menu_id, MId_Level_6, level_6, play );
						break;

					case MI_Music_End:
						Setup_Music_Track( menu_id, MId_Finish, complete, play );
						break;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_SFX_Volume( bool play = true )
		{
			Menu_Item itm;

			itm = m_menu.Get( (uint)MI_SFX );

			itm.Text( " Sound Volume " );

			m_sfx_volume        = itm.Get_Value();
			m_sfx_volume_scale  = (float)m_sfx_volume / 10.0f;

			if( play )
				Play( SFX_Player_Shot_1, m_sfx_volume_scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_VFX_Bank( bool play = true )
		{
			Menu_Item itm;
			uint      v;

			itm = m_menu.Get( (uint)MI_VFX_Bank );
			v = itm.Get_Value();

			if( v != 0xffffffff )
			{
				m_voice.Set_Bank( v );

				if( play )
				{
					Play_Voice( VFX_Get_ready );
				}

				itm.Text( "Voice Bank: |C255255000" + m_voice.m_active.m_name );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_VFX_Volume( bool play = true )
		{
			uint      c,v;
			Menu_Item itm;

			itm = m_menu.Get( (uint)MI_VFX );

			v = itm.Get_Value();
			c = (v > 10) ? 10 : v;

			itm.Text( " Voice Volume " );

			m_vfx_volume        = v;
			m_vfx_volume_scale  = (float)m_vfx_volume / 10.0f;

			if( play )
				Play_Voice( VFX_Get_ready );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Resolution()
		{
			Menu_Item itm;

			itm = m_menu.Get( (uint)MI_Resolution );

			m_res = m_resolutions.m_mode[ itm.Get_Value() ];

			itm.Text( "Resolution: |C255255000" + m_res.m_w + " x " + m_res.m_h + " pixels" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Mode()
		{
			Menu_Item itm;
			string    buf = "";

			itm = m_menu.Get( (uint)MI_Mode );

			switch( itm.Get_Value() )
			{
				case 0:
					m_full       = false;
					m_borderless = false;
					buf = "Screen mode: |C255255000Window";
					break;

				case 1:
					m_full       = false;
					m_borderless = true;
					buf = "Screen mode: |C255255000Borderless Window";
					break;

				case 2:
					m_full = true;
					buf = "Screen mode: |C255255000Full Screen";
					break;
			}

			itm.Text( buf );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Charged()
		{
			Menu_Item itm;
			string    buf = "";

			itm = m_menu.Get( (uint)MI_Charged );

			m_charged_notification_type = itm.Get_Value();

			switch( m_charged_notification_type )
			{
				case 0:
					buf = "Fully Charge: |C255255000Voice only";
					break;

				case 1:
					buf = "Fully Charge: |C255255000Voice and Flash";
					break;

				case 2:
					buf = "Fully Charge: |C255255000Flash only";
					break;
			}

			itm.Text( buf );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Shake_Screen()
		{
			Menu_Item itm;
			string    buf = "";

			itm = m_menu.Get( (uint)MI_Shake );

			m_shake_screen = itm.Get_Value();

			switch( m_shake_screen )
			{
				case 0:
					buf = "Shake screen: |C255255000None";
					break;

				case 1:
					buf = "Shake screen: |C255255000Moderate";
					break;

				case 2:
					buf = "Shake screen: |C255255000Dynamic";
					break;
			}

			itm.Text( buf );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Dynamic_Smoke()
		{
			Menu_Item itm;
			string    buf = "";

			itm = m_menu.Get( (uint)MI_Smoke );

			m_dynamic_smoke = itm.Get_Value();

			switch( m_dynamic_smoke )
			{
				case 0:
					buf = "Dynamic Smoke: |C255255000None";
					break;

				case 1:
					buf = "Dynamic Smoke: |C255255000Standard";
					break;

				case 2:
					buf = "Dynamic Smoke: |C255255000Everything";
					break;
			}

			itm.Text( buf );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Enhancement (James, 2026-12-23): the blast ripple can be turned off
		public void Setup_Distortion()
		{
			Menu_Item itm = m_menu.Get( (uint)MI_Distortion );

			m_distortion = itm.Get_Value();

			itm.Text( (m_distortion != 0) ? "Distortion: |C255255000On" : "Distortion: |C255255000Off" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Enhancement (James, 2026-12-23): pad vibration
		public void Setup_Rumble()
		{
			Menu_Item itm = m_menu.Get( (uint)MI_Rumble );

			m_rumble = itm.Get_Value();

			itm.Text( (m_rumble != 0) ? "Rumble: |C255255000On" : "Rumble: |C255255000Off" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Steam leaderboard upload (Steam_Integration). Out of scope: Steam is not ported.
		public void Setup_Upload( uint table_id, bool upload )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Keys()
		{
			Menu_Item itm;
			string    buf;

			buf = "Left - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Left );
			itm = m_menu.Get( (uint)MI_Key_Left );
			itm.Text( buf );

			buf = "Right - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Right );
			itm = m_menu.Get( (uint)MI_Key_Right );
			itm.Text( buf );

			buf = "Up - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Up );
			itm = m_menu.Get( (uint)MI_Key_Up );
			itm.Text( buf );

			buf = "Down - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Down );
			itm = m_menu.Get( (uint)MI_Key_Down );
			itm.Text( buf );

			buf = "Flip - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Flip );
			itm = m_menu.Get( (uint)MI_Key_Flip );
			itm.Text( buf );

			buf = "Buy - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Buy );
			itm = m_menu.Get( (uint)MI_Key_Buy );
			itm.Text( buf );

			buf = "Fire 1 - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Fire1 );
			itm = m_menu.Get( (uint)MI_Key_Fire_1 );
			itm.Text( buf );

			buf = "Fire 2 - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Fire2 );
			itm = m_menu.Get( (uint)MI_Key_Fire_2 );
			itm.Text( buf );

			buf = "Speed Boost - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Turbo );
			itm = m_menu.Get( (uint)MI_Key_Turbo );
			itm.Text( buf );

			buf = "Pause - |c255255000";
			m_controls.ASCII( ref buf, Controls.KY_Pause );
			itm = m_menu.Get( (uint)MI_Key_Pause );
			itm.Text( buf );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Key_Read( uint id )
		{
			Menu_Item itm = m_menu.Get( id );

			if( itm != null )
			{
				m_redefine = id;

				switch( (MI)id )
				{
					case MI_Key_Left:      itm.Text( "Press Key For - |c255255000Left"   );    break;
					case MI_Key_Right:     itm.Text( "Press Key For - |c255255000Right"  );    break;
					case MI_Key_Up:        itm.Text( "Press Key For - |c255255000Up"     );    break;
					case MI_Key_Down:      itm.Text( "Press Key For - |c255255000Down"   );    break;
					case MI_Key_Buy:       itm.Text( "Press Key For - |c255255000Buy"    );    break;
					case MI_Key_Fire_1:    itm.Text( "Press Key For - |c255255000Fire 1" );    break;
					case MI_Key_Fire_2:    itm.Text( "Press Key For - |c255255000Fire 2" );    break;
					case MI_Key_Turbo:     itm.Text( "Press Key For - |c255255000Turbo"  );    break;
					case MI_Key_Pause:     itm.Text( "Press Key For - |c255255000Pause"  );    break;
					case MI_Key_Flip:      itm.Text( "Press Key For - |c255255000Flip"   );    break;
				}

				m_mode = C_Define_Key;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Process_Key_Read()
		{
			uint k = Key_Released();

			if( k != 0xffffffff )
			{
				if( k != DIK.DIK_ESCAPE )
				{
					switch( (MI)m_redefine )
					{
						case MI_Key_Left:      m_controls.m_map[ Controls.KY_Left  ] = (int)k;    break;
						case MI_Key_Right:     m_controls.m_map[ Controls.KY_Right ] = (int)k;    break;
						case MI_Key_Up:        m_controls.m_map[ Controls.KY_Up    ] = (int)k;    break;
						case MI_Key_Down:      m_controls.m_map[ Controls.KY_Down  ] = (int)k;    break;
						case MI_Key_Flip:      m_controls.m_map[ Controls.KY_Flip  ] = (int)k;    break;
						case MI_Key_Buy:       m_controls.m_map[ Controls.KY_Buy   ] = (int)k;    break;
						case MI_Key_Fire_1:    m_controls.m_map[ Controls.KY_Fire1 ] = (int)k;    break;
						case MI_Key_Fire_2:    m_controls.m_map[ Controls.KY_Fire2 ] = (int)k;    break;
						case MI_Key_Turbo:     m_controls.m_map[ Controls.KY_Turbo ] = (int)k;    break;
						case MI_Key_Pause:     m_controls.m_map[ Controls.KY_Pause ] = (int)k;    break;
					}
				}

				m_mode = C_Main_Menu;

				Setup_Keys();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Joypad()
		{
			Input_Devices     i;
			Menu_Item itm;
			uint      v;

			i  = m_window.Get_Input();
			if( m_menu.m_selected )
				i.Refresh();

			itm = m_menu.Get( (uint)MI_Joypad );
			if( itm != null )
			{
				uint nc = i.Get_Num_Controllers();

				itm.Set_Value( (int)itm.Get_Value(), (int)nc );

				m_controls.m_joypad = null;

				if( nc > 0 )
				{
					v = itm.Get_Value();

					if( v >= nc )
						v = nc - 1;

					m_controls.m_joypad_index = (int)v;
					m_controls.m_joypad       = i.Get_Controller( (int)v );
				}

				if( m_controls.m_joypad != null )
					itm.Text( m_controls.m_joypad.Name() );
				else
					itm.Text( "Refresh List" );

				itm = m_menu.Get( (uint)MI_Joypad_Left );
				itm.Text( "Left - |c255255000" + m_controls.Description( Controls.JP_Left ) );

				itm = m_menu.Get( (uint)MI_Joypad_Right );
				itm.Text( "Right - |c255255000" + m_controls.Description( Controls.JP_Right ) );

				itm = m_menu.Get( (uint)MI_Joypad_Up );
				itm.Text( "Up - |c255255000" + m_controls.Description( Controls.JP_Up ) );

				itm = m_menu.Get( (uint)MI_Joypad_Down );
				itm.Text( "Down - |c255255000" + m_controls.Description( Controls.JP_Down ) );

				itm = m_menu.Get( (uint)MI_Joypad_Flip );
				itm.Text( "Flip - |c255255000" + m_controls.Description( Controls.JP_Flip ) );

				itm = m_menu.Get( (uint)MI_Joypad_Buy );
				itm.Text( "Buy - |c255255000" + m_controls.Description( Controls.JP_Buy ) );

				itm = m_menu.Get( (uint)MI_Joypad_Fire_1 );
				itm.Text( "Fire 1 - |c255255000" + m_controls.Description( Controls.JP_Fire1 ) );

				itm = m_menu.Get( (uint)MI_Joypad_Fire_2 );
				itm.Text( "Fire 2 - |c255255000" + m_controls.Description( Controls.JP_Fire2 ) );

				itm = m_menu.Get( (uint)MI_Joypad_Turbo );
				itm.Text( "Speed Boost - |c255255000" + m_controls.Description( Controls.JP_Turbo ) );

				itm = m_menu.Get( (uint)MI_Joypad_Pause );
				itm.Text( "Pause - |c255255000" + m_controls.Description( Controls.JP_Pause ) );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_JInput_Read( uint id )
		{
			Menu_Item itm = m_menu.Get( id );

			if( itm != null )
			{
				m_mode       = C_Define_Input;
				m_redefine   = id;
				m_last_input = 1000000;

				switch( (MI)id )
				{
					case MI_Joypad_Left:      itm.Text( "Press Input For - |c255255000Left"   );    break;
					case MI_Joypad_Right:     itm.Text( "Press Input For - |c255255000Right"  );    break;
					case MI_Joypad_Up:        itm.Text( "Press Input For - |c255255000Up"     );    break;
					case MI_Joypad_Down:      itm.Text( "Press Input For - |c255255000Down"   );    break;
					case MI_Joypad_Buy:       itm.Text( "Press Input For - |c255255000Buy"    );    break;
					case MI_Joypad_Fire_1:    itm.Text( "Press Input For - |c255255000Fire 1" );    break;
					case MI_Joypad_Fire_2:    itm.Text( "Press Input For - |c255255000Fire 2" );    break;
					case MI_Joypad_Turbo:     itm.Text( "Press Input For - |c255255000Turbo"  );    break;
					case MI_Joypad_Flip:      itm.Text( "Press Input For - |c255255000Flip"   );    break;
					case MI_Joypad_Pause:     itm.Text( "Press Input For - |c255255000Pause"  );    break;
				}

				// The else belongs to the inner if (as the original)
				if( m_controls.m_joypad != null )
				{
					if( m_controls.Pad_Held( Controls.JP_Fire1 ) )
						m_controls.m_debounce = true;
					else
						m_controls.Snap_Shot();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Process_JInput_Read()
		{
			// Abort
			if( (Key_Released() == DIK.DIK_ESCAPE) || (m_controls.m_joypad == null) )
			{
				Setup_Joypad();
				m_mode = C_Main_Menu;
				return;
			}

			if( (m_controls.m_joypad != null) && m_controls.m_debounce )
			{
				if( m_controls.Pad_Released( Controls.JP_Fire1 ) )
				{
					m_controls.m_debounce = false;
					m_controls.Snap_Shot();
				}
				return;
			}

			// Decode and store
			int inp = m_controls.Change();

			if( inp < 1000000 )
			{
				m_last_input = inp;
			}
			else
			{
				if( m_last_input < 1000000 )
				{
					switch( (MI)m_redefine )
					{
						case MI_Joypad_Left:    m_controls.m_map[ Controls.JP_Left  ] = m_last_input;    break;
						case MI_Joypad_Right:   m_controls.m_map[ Controls.JP_Right ] = m_last_input;    break;
						case MI_Joypad_Up:      m_controls.m_map[ Controls.JP_Up    ] = m_last_input;    break;
						case MI_Joypad_Down:    m_controls.m_map[ Controls.JP_Down  ] = m_last_input;    break;
						case MI_Joypad_Flip:    m_controls.m_map[ Controls.JP_Flip  ] = m_last_input;    break;
						case MI_Joypad_Buy:     m_controls.m_map[ Controls.JP_Buy   ] = m_last_input;    break;
						case MI_Joypad_Fire_1:  m_controls.m_map[ Controls.JP_Fire1 ] = m_last_input;    break;
						case MI_Joypad_Fire_2:  m_controls.m_map[ Controls.JP_Fire2 ] = m_last_input;    break;
						case MI_Joypad_Turbo:   m_controls.m_map[ Controls.JP_Turbo ] = m_last_input;    break;
						case MI_Joypad_Pause:   m_controls.m_map[ Controls.JP_Pause ] = m_last_input;    break;
					}

					Setup_Joypad();
					m_mode = C_Main_Menu;
				}
			}
		}

		// ==========================================================================================================
		public void Setup_Menu()
		{
			Sprite bkg, bar;

			float     left, width, height, scale, offset;
			uint      i, j;
			Menu_Item prx, sfx, vbk, vfx, msx, crg, shk, smk, dst, rmb;

			bar = m_gfx[ GFX_Menu_Value ];

			// Frontend menus - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
			left         = 0.15f;
			width        = 1.0f - (left * 2.0f);
			scale        = 0.08f;
			bkg          = m_gfx[ GFX_Menu_Background ];
			g_main       = m_menu.Add( new v2d(left, 0.30f), new v2d(width,0.15f), m_menu_font, "Main Menu",       scale, "", 0.0f, bkg, 0 );
			g_levels     = m_menu.Add( new v2d(left, 0.40f), new v2d(width,0.15f), m_menu_font, "Game Type",       scale, "", 0.0f, bkg, 0 );
			g_tutorial   = m_menu.Add( new v2d(left, 0.40f), new v2d(width,0.15f), m_menu_font, "Tutorials",       scale, "", 0.0f, bkg, 0 );
			g_difficulty = m_menu.Add( new v2d(left, 0.35f), new v2d(width,0.15f), m_menu_font, "Game Difficulty", scale, "", 0.0f, bkg, 0 );
			g_exit       = m_menu.Add( new v2d(left, 0.40f), new v2d(width,0.15f), m_menu_font, "Exit",            scale, "", 0.0f, bkg, 0 );
			g_continues  = m_menu.Add( new v2d(left, 0.35f), new v2d(width,0.10f), m_menu_font, "Continue From",   scale, "", 0.0f, bkg, 0 );
			g_options    = m_menu.Add( new v2d(left, 0.12f), new v2d(width,0.10f), m_menu_font, "Options",         scale, "Screen mode and resolution changes will not take effect until Iridium is next loaded", 0.025f, bkg, 0 );
			g_joypad     = m_menu.Add( new v2d(left, 0.11f), new v2d(width,0.10f), m_menu_font, "Joypad",          scale, "Select refresh list if your joypad has not been detected", 0.025f, bkg, 0 );
			// Without custom music the menu is only the volume and Back, so it sits lower like the other short menus
			g_music      = m_menu.Add( new v2d(left, Music_Handler.CUSTOM_MUSIC ? 0.12f : 0.40f), new v2d(width,0.10f), m_menu_font, "Music", scale,
			                           Music_Handler.CUSTOM_MUSIC ? "User music can be added to the \"user_tracks.txt\" file" : "", 0.025f, bkg, 0 );
			g_keyboard   = m_menu.Add( new v2d(left, 0.13f), new v2d(width,0.10f), m_menu_font, "Keyboard",        scale, "", 0.0f, bkg, 0 );

			bkg    = m_gfx[ GFX_Menu_Buttons ];
			height = 0.1f;
			scale  = 0.05f;

			g_main      .Add( (uint)MI_Start,        new v2d(width,height), m_menu_font, "Start",             scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_main      .Add( (uint)MI_Continue,     new v2d(width,height), m_menu_font, "Continue",          scale, bkg, 1, g_continues.m_id,    0,                           0,                     0, null, 0          );
			g_main      .Add( (uint)MI_Na,           new v2d(width,height), m_menu_font, "Options",           scale, bkg, 1, g_options.m_id,      0,                           0,                     0, null, 0          );
			g_main      .Add( (uint)MI_Na,           new v2d(width,height), m_menu_font, "Exit",              scale, bkg, 1, g_exit.m_id,         0,                           0,                     0, null, DIK.DIK_ESCAPE );

			g_levels    .Add( (uint)MI_Tutorial,     new v2d(width,height), m_menu_font, "Tutorials",         scale, bkg, 1, g_tutorial.m_id,     0,                           0,                     0, null, 0          );
			g_levels    .Add( (uint)MI_Standard,     new v2d(width,height), m_menu_font, "Standard",          scale, bkg, 1, g_difficulty.m_id,   0,                           0,                     0, null, 0          );
			g_levels    .Add( (uint)MI_Time_Attack,  new v2d(width,height), m_menu_font, "Time Attack",       scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_levels    .Add( (uint)MI_Na,           new v2d(width,height), m_menu_font, "Back",              scale, bkg, 1, GI_Back,             0,                           0,                     0, null, DIK.DIK_ESCAPE );

			g_tutorial  .Add( (uint)MI_Tutorial_1,   new v2d(width,height), m_menu_font, "Avoiding Walls",    scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_tutorial  .Add( (uint)MI_Tutorial_2,   new v2d(width,height), m_menu_font, "Turning Around",    scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_tutorial  .Add( (uint)MI_Tutorial_3,   new v2d(width,height), m_menu_font, "Ship Upgrades",     scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_tutorial  .Add( (uint)MI_Na,           new v2d(width,height), m_menu_font, "Back",              scale, bkg, 1, GI_Back,             0,                           0,                     0, null, DIK.DIK_ESCAPE );

			g_difficulty.Add( (uint)MI_Easy,         new v2d(width,height), m_menu_font, "Normal",            scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_difficulty.Add( (uint)MI_Normal,       new v2d(width,height), m_menu_font, "Hard",              scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_difficulty.Add( (uint)MI_Hard,         new v2d(width,height), m_menu_font, "Nightmare",         scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );
			g_difficulty.Add( (uint)MI_Na,           new v2d(width,height), m_menu_font, "Back",              scale, bkg, 1, GI_Back,             0,                           0,                     0, null, DIK.DIK_ESCAPE );

			g_exit      .Add( (uint)MI_Na,           new v2d(width,height), m_menu_font, "No",                scale, bkg, 1, GI_Back,             0,                           0,                     0, null, DIK.DIK_ESCAPE );
			g_exit      .Add( (uint)MI_Exit,         new v2d(width,height), m_menu_font, "Yes",               scale, bkg, 1, GI_None,             0,                           0,                     0, null, 0          );

			height = 0.06f;
			scale  = 0.033f;
			g_continues.Add( (uint)MI_Load_Slot_1,   new v2d(width,height), m_menu_font, "Slot 1",   scale, bkg, 1, GI_None,                0,                           0,                     0, null, 0          );
			g_continues.Add( (uint)MI_Load_Slot_2,   new v2d(width,height), m_menu_font, "Slot 2",   scale, bkg, 1, GI_None,                0,                           0,                     0, null, 0          );
			g_continues.Add( (uint)MI_Load_Slot_3,   new v2d(width,height), m_menu_font, "Slot 3",   scale, bkg, 1, GI_None,                0,                           0,                     0, null, 0          );
			g_continues.Add( (uint)MI_Load_Slot_4,   new v2d(width,height), m_menu_font, "Slot 4",   scale, bkg, 1, GI_None,                0,                           0,                     0, null, 0          );
			g_continues.Add( (uint)MI_Load_Slot_5,   new v2d(width,height), m_menu_font, "Slot 5",   scale, bkg, 1, GI_None,                0,                           0,                     0, null, 0          );
			g_continues.Add( (uint)MI_Load_Slot_6,   new v2d(width,height), m_menu_font, "Slot 6",   scale, bkg, 1, GI_None,                0,                           0,                     0, null, 0          );
			g_continues.Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Back",     scale, bkg, 1, GI_Back,                0,                           0,                     0, null, DIK.DIK_ESCAPE );

			bkg    = m_gfx[ GFX_Menu_Buttons_Wide ];
			height = 0.055f;
			scale  = 0.0375f;
			// Enhancement: two more rows (Distortion, Rumble), so the rows are a little closer (0.055 in the original)
			height = 0.048f;
			      g_options  .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Keyboard", scale, bkg, 1, g_keyboard.m_id,        0,                           0,                     0, null, 0          );
			      g_options  .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Joypad",   scale, bkg, 1, g_joypad.m_id,          0,                           0,                     0, null, 0          );
			      g_options  .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Music",    scale, bkg, 1, g_music.m_id,           0,                           0,                     0, null, 0          );
			prx = g_options  .Add( (uint)MI_Proximity,     new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_proximity,                 3,                     0, null, 0          );
			sfx = g_options  .Add( (uint)MI_SFX,           new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_sfx_volume,                11,                    0, bar,  0          );
			vbk = g_options  .Add( (uint)MI_VFX_Bank,      new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_voice.m_selected,          m_voice.m_num_banks,   1, bar,  0          );
			vfx = g_options  .Add( (uint)MI_VFX,           new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_vfx_volume,                11,                    0, bar,  0          );
			// ORIGINAL BUG: m_res is NULL (a crash here) when the configured screen size is not a display mode
			      g_options  .Add( (uint)MI_Resolution,    new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                (m_res != null) ? m_res.m_index : 0, m_resolutions.m_count, 0, bar,  0          );
			      g_options  .Add( (uint)MI_Mode,          new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_full?2u:m_borderless?1u:0u, 3,                    0, null, 0          );
			crg = g_options  .Add( (uint)MI_Charged,       new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_charged_notification_type, 3,                     0, null, 0          );
			shk = g_options  .Add( (uint)MI_Shake,         new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_shake_screen,              3,                     0, null, 0          );
			smk = g_options  .Add( (uint)MI_Smoke,         new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_dynamic_smoke,             3,                     0, null, 0          );
			dst = g_options  .Add( (uint)MI_Distortion,    new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_distortion,                2,                     0, null, 0          );
			rmb = g_options  .Add( (uint)MI_Rumble,        new v2d(width,height), m_menu_font, "",         scale, bkg, 1, GI_None,                m_rumble,                    2,                     0, null, 0          );
			      g_options  .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Back",     scale, bkg, 1, GI_Back,                0,                           0,                     0, null, DIK.DIK_ESCAPE );

			height = 0.055f;
			scale  = 0.0375f;
			i = m_window.Get_Input().Get_Num_Controllers();
			j = (uint)m_controls.m_joypad_index;
			g_joypad   .Add( (uint)MI_Joypad,        new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          j,                   i,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Left,   new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Right,  new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Up,     new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Down,   new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Flip,   new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Buy,    new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Fire_1, new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Fire_2, new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Turbo,  new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Joypad_Pause,  new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_joypad   .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Back",           scale, bkg, 1, GI_Back,          0,                   0,                     0, null, DIK.DIK_ESCAPE );

			// Enable_User_Music
			height = 0.055f;
			scale  = 0.0375f;
			msx = g_music    .Add( (uint)MI_Music,         new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_volume,    11,                    0, bar,  0          );
			if( Music_Handler.CUSTOM_MUSIC )
			{
				      g_music    .Add( (uint)MI_Music_Title,   new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[0],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_Name,    new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[1],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_Dread,   new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[2],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_L1,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[3],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_L2,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[4],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_L3,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[5],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_L4,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[6],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_L5,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[7],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_L6,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[8],  0,                     0, bar,  0          );
				      g_music    .Add( (uint)MI_Music_End,     new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          m_music.m_links[9],  0,                     0, bar,  0          );
			}
			      g_music    .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Back",           scale, bkg, 1, GI_Back,          0,                   0,                     0, null, DIK.DIK_ESCAPE );

			height = 0.055f;
			scale  = 0.0375f;
			g_keyboard .Add( (uint)MI_Key_Left,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Right,     new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Up,        new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Down,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Flip,      new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Buy,       new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Fire_1,    new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Fire_2,    new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Turbo,     new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Key_Pause,     new v2d(width,height), m_menu_font, "",               scale, bkg, 1, GI_None,          0,                   0,                     0, null, 0          );
			g_keyboard .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Back",           scale, bkg, 1, GI_Back,          0,                   0,                     0, null, DIK.DIK_ESCAPE );

			// In game menu - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
			left   = 0.15f;
			width  = 1.0f - (left * 2.0f);
			scale  = 0.08f;
			bkg    = m_gfx[ GFX_Menu_Background ];
			g_quit = m_menu.Add( new v2d(left, 0.18f), new v2d(width,0.10f), m_menu_font, "Game Options", scale, "", 0.0f, bkg, 0 );

			bkg    = m_gfx[ GFX_Menu_Buttons_Wide ];
			height = 0.06f;
			scale  = 0.04f;
			g_quit     .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Continue",       scale, bkg, 1, GI_None,          0,               0,                         0, null, 0          );
			g_quit     .Add( prx, false );		// Menu item reuse
			g_quit     .Add( msx, false );		// Menu item reuse
			g_quit     .Add( sfx, false );		// Menu item reuse
			g_quit     .Add( vbk, false );		// Menu item reuse
			g_quit     .Add( vfx, false );		// Menu item reuse
			g_quit     .Add( crg, false );		// Menu item reuse
			g_quit     .Add( shk, false );		// Menu item reuse
			g_quit     .Add( smk, false );		// Menu item reuse
			g_quit     .Add( dst, false );		// Menu item reuse
			g_quit     .Add( rmb, false );		// Menu item reuse
			g_quit     .Add( (uint)MI_Exit,          new v2d(width,height), m_menu_font, "Quit",           scale, bkg, 1, GI_None,          0,               0,                         0, null, 0          );

			// Shop menu - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
			left    = -0.03f;
			width   =  0.64f;
			offset  =  0.1f;
			scale   =  0.065f;
			bkg     =  m_gfx[ GFX_Menu_Background ];
			g_shop  =  m_menu.Add( new v2d(left, 0.347f), new v2d(width,0.10f), m_menu_font, "Shop",          scale, "", 0.0f, null, 0, new v2d( offset, 0.02f ) );
			g_saves =  m_menu.Add( new v2d(left, 0.327f), new v2d(width,0.10f), m_menu_font, "Save Progress", scale, "", 0.0f, null, 0, new v2d( offset, 0.0f ) );

			g_shop .m_slide_down = false;
			g_saves.m_slide_down = false;

			bkg    = m_gfx[ GFX_Menu_Buttons ];
			height = 0.14f;
			scale  = 0.04f;
			offset =  0.2f;
			g_shop    .Add( (uint)MI_Item,          new v2d(width,height), m_menu_font, "< Select Upgrade >", scale, bkg, 1, GI_None,          0,               (uint)UTypes.UT_Max,   0, null, 0,           offset);
			g_shop    .Add( (uint)MI_Buy,           new v2d(width,height), m_menu_font, "Buy Upgrade",        scale, bkg, 1, GI_None,          0,               0,                     0, null, 0,           offset);
			g_shop    .Add( (uint)MI_Progress,      new v2d(width,height), m_menu_font, "Save Progress",      scale, bkg, 1, g_saves.m_id,     0,               0,                     0, null, 0,           offset);
			g_shop    .Add( (uint)MI_Exit,          new v2d(width,height), m_menu_font, "Exit Shop",          scale, bkg, 1, GI_None,          0,               0,                     0, null, 0,           offset);

			height = 0.077f;
			scale  = 0.03f;
			g_saves   .Add( (uint)MI_Save_Slot_1,   new v2d(width,height), m_menu_font, "Slot 1   >",   scale, bkg, 1, GI_None,                    0,               0,                     0, null, 0,           offset);
			g_saves   .Add( (uint)MI_Save_Slot_2,   new v2d(width,height), m_menu_font, "Slot 2   >",   scale, bkg, 1, GI_None,                    0,               0,                     0, null, 0,           offset);
			g_saves   .Add( (uint)MI_Save_Slot_3,   new v2d(width,height), m_menu_font, "Slot 3   >",   scale, bkg, 1, GI_None,                    0,               0,                     0, null, 0,           offset);
			g_saves   .Add( (uint)MI_Save_Slot_4,   new v2d(width,height), m_menu_font, "Slot 4   >",   scale, bkg, 1, GI_None,                    0,               0,                     0, null, 0,           offset);
			g_saves   .Add( (uint)MI_Save_Slot_5,   new v2d(width,height), m_menu_font, "Slot 5   >",   scale, bkg, 1, GI_None,                    0,               0,                     0, null, 0,           offset);
			g_saves   .Add( (uint)MI_Save_Slot_6,   new v2d(width,height), m_menu_font, "Slot 6   >",   scale, bkg, 1, GI_None,                    0,               0,                     0, null, 0,           offset);
			scale  = 0.04f;
			g_saves   .Add( (uint)MI_Na,            new v2d(width,height), m_menu_font, "Back",     scale, bkg, 1, GI_Back,                    0,               0,                     0, null, DIK.DIK_ESCAPE,  offset);

			// Set text on dynamic items
			Setup_Proximity();
			Setup_Music_Volume();
			Setup_Music_Track( 0xffffffff, false );
			Setup_SFX_Volume( false );
			Setup_VFX_Bank( false );
			Setup_VFX_Volume( false );
			Setup_Resolution();
			Setup_Mode();
			Setup_Charged();
			Setup_Shake_Screen();
			Setup_Dynamic_Smoke();
			Setup_Distortion();
			Setup_Rumble();
			Setup_Upload( 0, false );
			Setup_Keys();
			Setup_Joypad();

			// Select main menu
			m_menu.Select( g_main.m_id, true );
			m_menu.Menu_On();
		}

		// ==========================================================================================================
		public uint Key_Pressed()
		{
			Key_States kb = m_window.Get_Input().Get_Keyboard();
			uint        i,k;

			if( kb != null )
			{
				i = 0;

				while( (k = keys[ i++ ]) != 0xffffffff )
				{
					if( kb.m_key[ k ].Pressed() )
					{
						m_controls.Clear();

						return( k );
					}
				}
			}

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Key_Released()
		{
			uint k = m_controls.Released_Key( keys );

			if( k != 0xffffffff )
				m_controls.Clear();

			return( k );
		}

		// ==========================================================================================================
		public void Page_Change( IMode next, IMode prev, bool timeout )
		{
			IMode mode = m_mode;

			if( (m_controls.m_simple & Controls.MC_Left) != 0 )
				m_mode = prev;

			if( (m_controls.m_simple & Controls.MC_Right) != 0 )
				m_mode = next;

			if( timeout && m_timer.Expired() )
				m_mode = next;

			if( (m_controls.m_simple & Controls.MC_Select) != 0 )
			{
				if( m_mode != C_Main_Menu )
				{
					Setup_Main_Menu();
					m_menu.Menu_On();
					Play( SFX_Menu_Select, 1.0f );
				}
			}

			if( mode != m_mode )
			{
				switch( m_mode )
				{
					case C_Main_Menu:
						Setup_Main_Menu();
						break;

					case C_Instructions:
						Start_Instructions();
						break;

					case C_Story:
						Start_Story();
						break;

					case C_Backers:
						Start_Backers();
						break;

					case C_Hiscores_Normal:
					case C_Hiscores_Hard:
					case C_Hiscores_Nightmare:
					case C_Hiscores_Speed_1:
					case C_Hiscores_Speed_2:
					case C_Hiscores_Speed_3:
					case C_Hiscores_Speed_4:
					case C_Hiscores_Speed_5:
					case C_Hiscores_Speed_6:
						Start_Hiscores();
						break;

					case C_Credits:
						Start_Credits();
						break;

					default:
						m_timer.Set_Seconds( 10.0f );
						break;
				}
			}
		}

		// ==========================================================================================================
		public void Update_State_Info( uint id, uint slot )
		{
			Menu_Item itm = m_menu.Get( id );

			if( itm != null )
			{
				string buf;

				if( m_states.Info( slot, out buf, 128 ) )
					itm.Text( buf );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 6: the menus and pause menu on the UI, with the page arrows and the splash fade, which
		// are drawn over them
		UI_View m_menu_view, m_arrow_view, m_splash_view;

		// What m_menu.Render has laid out, in the order the batches were drawn
		void Draw_Menu()
		{
			UI_View view = Show_View( ref m_menu_view );

			view.Next_Batch().Set( m_gfx[ GFX_Menu_Background   ], S_Alpha|S_Filter|S_Clear );
			view.Next_Batch().Set( m_gfx[ GFX_Menu_Buttons      ], S_Alpha|S_Filter|S_Clear );
			view.Next_Batch().Set( m_gfx[ GFX_Menu_Buttons_Wide ], S_Alpha|S_Filter|S_Clear );
			view.Next_Batch().Set( m_gfx[ GFX_Menu_Value        ], S_Alpha|S_Filter|S_Clear );
			view.Next_Batch().Set( m_menu_font,                    S_Alpha|S_Filter|S_Clear );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Splash_Fade()
		{
			if( !m_splash_fade.Expired() )
			{
				float p   = m_splash_fade.Percent_Remaining();
				RGBA  clr = new RGBA(1,1,1,p);

				// Refactor Phase 6: on the UI, over everything else
				Show_View( ref m_splash_view ).Next_Batch().Set( m_splash, S_Alpha|S_Filter|S_Top_Left, 1, clr );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Logo( v2d pos, RGBA clr )
		{
			if( pos.y < -0.2f )
				return;

			v2d   vec  = m_logo_pos - pos;
			float spd  = 0.01f * m_window.Get_Time_Scale();
			float spd2 = spd * spd;

			if( vec.Magnitude2() < spd2 )
			{
				m_logo_pos = pos;
			}
			else
			{
				vec.Set_Length( spd );

				m_logo_pos -= vec;
			}

			Sprite g;
			float  t;

			t = m_stimer.Elapsed_Seconds() * 0.6f;

			m_logo_v1 = new v2d(7.2f, 13.3f);
			m_logo_v2 = new v2d(4.3f, 9.3f);
			m_logo_v3 = new v2d(1.7f, 3.2f);

			m_logo_v1.x =  7.2f * (0.9925f + ((float)Math.Cos( t*0.5f ) * 0.0025f) );
			m_logo_v1.y = 13.3f * (0.995f  + ((float)Math.Sin( t*0.2f ) * 0.005f ) );

			m_logo_v2.x = 4.3f * (0.9925f + ((float)Math.Cos( t*0.6f ) * 0.0025f) );
			m_logo_v2.y = 9.3f * (0.995f  + ((float)Math.Sin( t*0.3f ) * 0.005f ) );

			m_logo_v3.x = 1.7f * (0.995f + ((float)Math.Cos( t ) * 0.005f) );
			m_logo_v3.y = 3.2f * (0.995f + ((float)Math.Sin( t ) * 0.005f) );

			m_logo_sz = new v2d( 0.13f, 0.12f );

			float v = ((float)Math.Sin((t*0.5f)-D90) + 1.0f) * 0.5f;
			if( v < 0.5f )
			{
				v /= 0.5f;

				m_logo_sz *= v;

				// Reset timer to avoid logo getting fater and fater until its a blur
				if( v < 0.001f )
				{
					// Dont reset if its already just reset
					if( t > 1.0f )
					{
						m_stimer.Reset();
						t = 0.0f;
					}
				}
			}

			Sprite_Shader.Set_Time(t);
			Sprite_Shader.Set_Pixel_Parameters();
			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Distort );
			Sprite_Shader.Set_Size( m_logo_sz.x, m_logo_sz.y );
			Sprite_Shader.Set_Values( m_logo_v1, m_logo_v2, m_logo_v3, new v2d(0,0) );

			g = m_gfx[GFX_Title];
			g.Render( m_logo_pos, new v2d(1.35f, 1.35f), 0.0f, 0, S_Alpha | S_Filter | S_Clamp, clr );

			Sprite_Shader.Set_Pixel_Shader( Spr_PShaders.SPS_Normal );

			// version info
			m_font.Clear_Frames();

			m_font.String( new v2d(0.0f, 0.0f), new v2d(1.0f, 1.0f), 0.03f, clr*new RGBA(1,1,1,0.75f), S_Top_Right, version );

			m_font.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
		}

		// ==========================================================================================================
		// Title
		// ==========================================================================================================
		public void Render_Title()
		{
			m_video.Render();

			Render_Logo( new v2d(0.5f, 0.5f), RGBA.WHITE );

			m_gfx[ GFX_Black ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_font.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

			Show_Directions( false, false, true, true );

			Render_Splash_Fade();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Title()
		{
			Page_Change( C_Main_Menu, C_Credits, true );
		}

		// ==========================================================================================================
		// Main menu
		// ==========================================================================================================
		public void Setup_Main_Menu()
		{
			m_mode = C_Main_Menu;
			m_timer.Set_Seconds( 30.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render_Main_Menu()
		{
			m_video.Render();

			Menu_Group m = m_menu.Current();

			if( (m == g_options) || (m == g_keyboard) || (m == g_joypad ) )
				Render_Logo( new v2d(0.5f, -0.2f), RGBA.WHITE );
			else
				Render_Logo( new v2d(0.5f, 0.2f), RGBA.WHITE );

			m_menu.Render();

			Draw_Menu();

			Show_Directions( true, true, true, true );

			Render_Splash_Fade();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Main_Menu()
		{
			uint id;

			// NOTE: id is uninitialised in the original for other modes (only these three call here)
			id = 0xffffffff;

			// Update menu
			switch( m_mode )
			{
				case C_Main_Menu:
					id = m_menu.Update( m_window, m_controls.m_simple );

					if( id != 0xffffffff )
						m_timer.Set_Seconds( 30.0f );

					if( (m_controls.m_simple & Controls.MC_Back) != 0 )
						return;
					break;

				case C_Define_Key:
					id = 0xffffffff;
					Process_Key_Read();
					return;

				case C_Define_Input:
					id = 0xffffffff;
					Process_JInput_Read();
					return;
			}

			// Resrore title screen music if returning from the music menu
			if( m_menu.m_menu_change )
				if( m_menu.m_last == g_music.m_id )
					m_music.Play( MId_Title );

			// Process option
			switch( (MI)id )
			{
				case MI_Start:
					if( m_tutorials_finished )
						m_menu.Change_Menu( g_levels.m_id );
					else
						m_menu.Change_Menu( g_tutorial.m_id );
					break;

				case MI_Tutorial_1:
					Start_Tutorial( 0 );
					break;

				case MI_Tutorial_2:
					Start_Tutorial( 1 );
					break;

				case MI_Tutorial_3:
					Start_Tutorial( 2 );
					break;

				case MI_Time_Attack:
					m_gmode = GM_Speed;
					Start_Game( MAX_Save_States );
					break;

				case MI_Easy:
					m_gmode = GM_Easy;
					Start_Game( MAX_Save_States );
					break;

				case MI_Normal:
					m_gmode = GM_Normal;
					Start_Game( MAX_Save_States );
					break;

				case MI_Hard:
					m_gmode = GM_Hard;
					Start_Game( MAX_Save_States );
					break;

				case MI_Continue:
					Update_State_Info( (uint)MI_Load_Slot_1, 0 );
					Update_State_Info( (uint)MI_Load_Slot_2, 1 );
					Update_State_Info( (uint)MI_Load_Slot_3, 2 );
					Update_State_Info( (uint)MI_Load_Slot_4, 3 );
					Update_State_Info( (uint)MI_Load_Slot_5, 4 );
					Update_State_Info( (uint)MI_Load_Slot_6, 5 );
					break;

				case MI_Load_Slot_1:
				case MI_Load_Slot_2:
				case MI_Load_Slot_3:
				case MI_Load_Slot_4:
				case MI_Load_Slot_5:
				case MI_Load_Slot_6:
					Start_Game( id - (uint)MI_Load_Slot_1 );
					break;

				case MI_Exit:
					Game_Window.Close();
					break;

				case MI_Proximity:
					Setup_Proximity();
					break;

				case MI_Music:
					Setup_Music_Volume();
					break;

				case MI_Music_Title:
				case MI_Music_Name:
				case MI_Music_Dread:
				case MI_Music_End:
				case MI_Music_L1:
				case MI_Music_L2:
				case MI_Music_L3:
				case MI_Music_L4:
				case MI_Music_L5:
				case MI_Music_L6:
					Setup_Music_Track( id, true );
					break;

				case MI_SFX:
					Setup_SFX_Volume();
					break;

				case MI_VFX_Bank:
					Setup_VFX_Bank();
					break;

				case MI_VFX:
					Setup_VFX_Volume();
					break;

				case MI_Resolution:
					Setup_Resolution();
					break;

				case MI_Mode:
					Setup_Mode();
					break;

				case MI_Charged:
					Setup_Charged();
					break;

				case MI_Shake:
					Setup_Shake_Screen();
					break;

				case MI_Smoke:
					Setup_Dynamic_Smoke();
					break;

				case MI_Distortion:
					Setup_Distortion();
					break;

				case MI_Rumble:
					Setup_Rumble();
					break;

				case MI_Upload:
					Setup_Upload( id, true );
					break;

				case MI_Key_Left:
				case MI_Key_Right:
				case MI_Key_Up:
				case MI_Key_Down:
				case MI_Key_Flip:
				case MI_Key_Buy:
				case MI_Key_Fire_1:
				case MI_Key_Fire_2:
				case MI_Key_Turbo:
				case MI_Key_Pause:
					Setup_Key_Read( id );
					break;

				case MI_Joypad:
					Setup_Joypad();
					break;

				case MI_Joypad_Left:
				case MI_Joypad_Right:
				case MI_Joypad_Up:
				case MI_Joypad_Down:
					Setup_JInput_Read( id );
					break;

				case MI_Joypad_Flip:
				case MI_Joypad_Buy:
				case MI_Joypad_Fire_1:
				case MI_Joypad_Fire_2:
				case MI_Joypad_Turbo:
				case MI_Joypad_Pause:
					Setup_JInput_Read( id );
					break;
			}

			Menu_Group mg = m_menu.Current();

			if( mg == g_main )
				Page_Change( C_Instructions, C_Title, true );
		}

		// ==========================================================================================================
		// Story, backers, instructions, credits (scrolling text pages)
		// ==========================================================================================================
		public void Start_Story()
		{
			m_mode = C_Story;
			m_story.Start( -40.0f );
		}

		public void Render_Story()
		{
			m_video.Render();

			m_story.Render( true, true );

			Show_Directions( true, true, true, true );

			Render_Splash_Fade();
		}

		public void Update_Story()
		{
			if( m_story.Update() )
				Start_Backers();

			Page_Change( C_Backers, C_Instructions, false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Start_Backers()
		{
			m_mode = C_Backers;
			m_backer.Start( -120.0f );
		}

		public void Render_Backers()
		{
			m_video.Render();

			m_backer.Render( true, true );

			Show_Directions( true, true, true, true );

			Render_Splash_Fade();
		}

		public void Update_Backers()
		{
			if( m_backer.Update() )
				m_mode = C_Instructions;

			Page_Change( C_Hiscores_Normal, C_Story, false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Start_Instructions()
		{
			m_mode = C_Instructions;
			m_instructions.Start( -40.0f );
		}

		public void Render_Instructions()
		{
			m_video.Render();

			m_instructions.Render( true, true );

			Show_Directions( true, true, true, true );

			Render_Splash_Fade();
		}

		public void Update_Instructions()
		{
			if( m_instructions.Update() )
				m_mode = C_Hiscores_Normal;

			Page_Change( C_Story, C_Main_Menu, false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Start_Credits()
		{
			m_mode = C_Credits;
			m_credits.Start( -60.0f );
		}

		public void Render_Credits()
		{
			m_video.Render();

			m_credits.Render( true, true );

			Show_Directions( true, true, true, true );

			Render_Splash_Fade();
		}

		public void Update_Credits()
		{
			if( m_credits.Update() )
				m_mode = C_Title;

			Page_Change( C_Title, C_Hiscores_Speed_6, false );
		}

		// ==========================================================================================================
		// Hiscore pages (the table itself is drawn by Render_Hiscores, Phase 4c)
		// ==========================================================================================================
		public void Start_Hiscores()
		{
			m_timer.Set_Seconds( 10.0f );

			m_hisc_y   = 0.0f;
			m_hisc_spd = 0.0f;
		}

		public void Update_Hiscores()
		{
			switch( m_mode )
			{
				case C_Hiscores_Normal:		Page_Change( C_Hiscores_Hard,       C_Backers,             true );			break;
				case C_Hiscores_Hard:		Page_Change( C_Hiscores_Nightmare,  C_Hiscores_Normal,     true );			break;
				case C_Hiscores_Nightmare:	Page_Change( C_Hiscores_Speed_1,    C_Hiscores_Hard,       true );			break;
				case C_Hiscores_Speed_1:	Page_Change( C_Hiscores_Speed_2,    C_Hiscores_Nightmare,  true );			break;
				case C_Hiscores_Speed_2:	Page_Change( C_Hiscores_Speed_3,    C_Hiscores_Speed_1,    true );			break;
				case C_Hiscores_Speed_3:	Page_Change( C_Hiscores_Speed_4,    C_Hiscores_Speed_2,    true );			break;
				case C_Hiscores_Speed_4:	Page_Change( C_Hiscores_Speed_5,    C_Hiscores_Speed_3,    true );			break;
				case C_Hiscores_Speed_5:	Page_Change( C_Hiscores_Speed_6,    C_Hiscores_Speed_4,    true );			break;
				case C_Hiscores_Speed_6:	Page_Change( C_Credits,             C_Hiscores_Speed_5,    true );			break;
			}
		}
	}
}
