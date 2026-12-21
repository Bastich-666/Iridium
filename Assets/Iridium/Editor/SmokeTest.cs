// --------------------------------------------------------------------------------------------------------------
// Headless boot test (development aid, not part of the original game)
//
//   Unity.exe -batchmode -nographics -projectPath <project> -executeMethod Iridium.EditorTools.SmokeTest.Run -quit
//
// Boots App outside play mode, steps frames (Begin_Frame / Update / Render) and pushes past the level intro
// so the game loop runs in C_Active. Logs mode, player and camera positions, and any exception.
// Input devices are not available headless, so the player only coasts on its starting velocity.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Reflection;
using System.Threading;
using UnityEngine;
using static Iridium.IMode;

namespace Iridium.EditorTools
{
	public static class SmokeTest
	{
		public static void Run()
		{
			GameObject go = new GameObject( "SmokeTest App" );

			try
			{
				App app = go.AddComponent<App>();

				Invoke( app, "Awake" );

				Debug.Log( "SMOKE: boot ok, mode " + app.m_mode + ", levels " + app.m_level.m_count + "+" + app.m_level.m_tutorials );
			Debug.Log( "SMOKE: video attract " + ((app.m_video.m_attract != null) ? (app.m_video.m_attract.m_width + "x" + app.m_video.m_attract.m_height + " " + app.m_video.m_attract.Get_Duration() + "ms") : "none") + " completion " + ((app.m_video.m_completion != null) ? (app.m_video.m_completion.m_width + "x" + app.m_video.m_completion.m_height) : "none") + " current is attract " + (app.m_video.m_current == app.m_video.m_attract) );

			// Phase 1 refactor: data tables against the original text files (assets, then what the game loaded)
			Debug.Log( "SMOKE: data table check assets " + DataTableCheck.Check_Assets() + " game " + DataTableCheck.Check_Runtime( app ) );

			// Phase 2 refactor: sprite sheet assets against the original .spr files
			Debug.Log( "SMOKE: sprite sheet check " + SpriteSheetCheck.Check() );
			Debug.Log( "SMOKE: level check " + LevelCheck.Check() + " game " + LevelCheck.Check_Game( app ) );
			{
				Shader sh = Shader.Find( "Iridium/Sprite" );
				UnityEditor.ShaderUtil.CompilePass( new Material( sh ), 0, true );
				UnityEditor.ShaderMessage[] msgs = UnityEditor.ShaderUtil.GetShaderMessages( sh );
				Debug.Log( "SMOKE: shader Sprite has error " + UnityEditor.ShaderUtil.ShaderHasError( sh ) + " messages " + msgs.Length + " passes " + sh.passCount );
				foreach( UnityEditor.ShaderMessage m in msgs )
					Debug.Log( "SMOKE: shader message " + m.severity + " line " + m.line + ": " + m.message );
			}

				// Phase 4a: audio
				Audio_Summary( app );

				// Phase 4b: title, front end page flow and menus
				Menu_Test( app );

				// Phase 4c: hiscore and save slot files, name entry
				Hiscore_Test( app );

				// Main Menu > Start > Standard > Normal
				app.m_gmode = GMode.GM_Normal;
				app.Start_Game( AppDefs.MAX_Save_States );

				Debug.Log( "SMOKE: game started, mode " + app.m_mode );

				int frame;

				for( frame=0; frame<2000; frame++ )
				{
					// Skip the (stubbed, black) level preview and the get ready delay
					if( (app.m_mode == C_Level_Intro) && (frame == 5) )
					{
						app.m_mode = C_Get_Ready;
						app.m_timer.Set_Seconds( 0.0f );
					}

					Thread.Sleep( 1 );

					Invoke( app, "Update" );

					if( (frame % 100) == 0 )
					{
						Debug.Log( "SMOKE: frame " + frame + " mode " + app.m_mode +
						           " player " + app.m_player.m_pos.x + "," + app.m_player.m_pos.y +
						           " vec " + app.m_player.m_vec.x + "," + app.m_player.m_vec.y +
						           " cam " + app.m_pos.x + "," + app.m_pos.y +
						           " osp " + app.m_player.m_osp.x + "," + app.m_player.m_osp.y +
						           " health " + app.m_player.m_health + " shield " + app.m_player.m_shield +
						           " cmds " + Draw_Count() + " nme " + NME_Count( app ) );
					}
				}

				{
					int targets = 0;

					foreach( Render_Backend.Command c in Render_Backend.Commands )
						if( c.type == Render_Backend.Cmd_Type.Set_Target )  targets++;

					// Phase 2 refactor: the frame as Unity renderers
					Debug.Log( "SMOKE: render last frame: commands " + Render_Backend.Commands.Count + " renderers " + Render_Backend.s_draws +
					           " glow sequences " + Render_Backend.s_glow_sequences + " glow draws " + Render_Backend.s_glow_draws + " tilemaps " + Render_Backend.s_tilemap_draws + " tilemap glows " + Render_Backend.s_tilemap_glow_draws + " tilemap warnings " + Render_Backend.s_tilemap_warnings +
					           " meshes built " + Render_Backend.s_meshes_built + " kept " + Render_Backend.s_meshes_kept +
					           " depth warnings " + Render_Backend.s_depth_warnings + " clear warnings " + Render_Backend.s_clear_warnings +
					           " target switches " + targets + " stack ok " + (targets == (2 * Render_Backend.s_glow_sequences)) );		// glow outline: into the glow buffer and back
				}

				Debug.Log( "SMOKE: finished " + frame + " frames, right edge " + app.m_right_edge +
				           " top " + app.m_top_edge + " bottom " + app.m_bottom_edge +
				           " bottom_offset " + app.m_level.m_bottom_offset +
				           " tos " + app.m_level.m_tos_h + "x" + app.m_level.m_tos_v +
				           " map " + app.m_level.m_map_width + "x" + app.m_level.m_map_height );

				// Phase 3: assemblies
				Assembly_Summary( app );
				Assembly_Kill( app );

				// Phase 4d: HUD state, shop, level intro, game over
				Shop_Test( app );

				// Phase 4e: console commands and cheats
				Console_Test( app );
				Assembly_Load_All( app );		// silo Init adds children to the live NME list

				// Refactor Phase 4a: the assembly prefabs against the original .ass files (last: it sets up each level)
				Debug.Log( "SMOKE: assembly check " + AssemblyCheck.Check( app ) );
			}
			catch( Exception e )
			{
				Debug.LogError( "SMOKE: exception " + e );
			}
			finally
			{
				App app = go.GetComponent<App>();

				if( app != null )
					Invoke( app, "OnDestroy" );

				UnityEngine.Object.DestroyImmediate( go );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		// Front end: let the title run, then drive the menus with synthetic controls through Update_Main_Menu
		static void Menu_Test( App app )
		{
			Debug.Log( "SMOKE: menu groups " + Menu_Group_Count( app ) + " resolutions " + app.m_resolutions.m_count +
			           " res " + ((app.m_res != null) ? (app.m_res.m_w + "x" + app.m_res.m_h + " #" + app.m_res.m_index) : "null") );

			// Title page and the attract loop (title > main menu after 10 seconds, so force it)
			for( int i=0; i<5; i++ )
			{
				Thread.Sleep( 1 );
				Invoke( app, "Update" );
			}

			Debug.Log( "SMOKE: title mode " + app.m_mode );

			app.Setup_Main_Menu();
			app.m_menu.Menu_On();
			Menu_Settle( app );
			Menu_Dump( app );

			// Attract pages: right moves on through the instructions, story and backers scrollers
			Menu_Press( app, Controls.MC_Right );
			Debug.Log( "SMOKE: right from main menu, mode " + app.m_mode + " scroller pos " + app.m_instructions.m_pos + " len " + app.m_instructions.m_l );

			app.m_controls.m_simple = Controls.MC_Right;
			app.Update_Instructions();
			Debug.Log( "SMOKE: right again, mode " + app.m_mode + " story len " + app.m_story.m_l );

			app.m_controls.m_simple = Controls.MC_Select;
			app.Update_Story();
			app.m_controls.m_simple = 0;
			Menu_Settle( app );
			Debug.Log( "SMOKE: select from story, mode " + app.m_mode );

			// Main menu > Options (down x2, select)
			Menu_Press( app, Controls.MC_Down );
			Menu_Press( app, Controls.MC_Down );
			Menu_Press( app, Controls.MC_Select );
			Menu_Settle( app );
			Menu_Dump( app );

			// Options: down to Sound Volume (index 4), right twice
			float before = app.m_sfx_volume_scale;

			for( int i=0; i<4; i++ )
				Menu_Press( app, Controls.MC_Down );

			Menu_Press( app, Controls.MC_Right );
			Menu_Press( app, Controls.MC_Left );
			Menu_Press( app, Controls.MC_Left );

			Debug.Log( "SMOKE: sfx volume " + before + " -> " + app.m_sfx_volume_scale + " item value " + app.m_menu.Get( (uint)App.MI.MI_SFX ).Get_Value() +
			           " cell " + app.m_menu.Get( (uint)App.MI.MI_SFX ).m_value_cell );

			// Options > Keyboard (up to index 0, select)
			for( int i=0; i<4; i++ )
				Menu_Press( app, Controls.MC_Up );

			Menu_Press( app, Controls.MC_Select );
			Menu_Settle( app );
			Menu_Dump( app );

			// Back, back to the main menu
			Menu_Press( app, Controls.MC_Back );
			Menu_Settle( app );
			Menu_Press( app, Controls.MC_Back );
			Menu_Settle( app );

			Debug.Log( "SMOKE: back x2, group '" + app.m_menu.Current().m_title + "' mode " + app.m_mode );

			// Restore the volume for the rest of the run
			// (the main menu remembers its last item, Options)
			Menu_Press( app, Controls.MC_Select );
			Menu_Settle( app );

			for( int i=0; i<4; i++ )
				Menu_Press( app, Controls.MC_Down );

			Menu_Press( app, Controls.MC_Right );

			Debug.Log( "SMOKE: sfx volume restored " + app.m_sfx_volume_scale );

			Menu_Press( app, Controls.MC_Back );
			Menu_Settle( app );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Files: redirect the user data folder to a temp folder, copy in the original exe's hiscore files (read only
		// copies, the originals are never written), load them, export them again and compare the bytes. Then a save
		// slot round trip and a name entry run.
		static void Hiscore_Test( App app )
		{
			string tmp = Application.temporaryCachePath.Replace( '\\', '/' ) + "/smoke_data/";
			string org = Environment.GetFolderPath( Environment.SpecialFolder.UserProfile ) + "/Saved Games/Nebula-Design/Iridium/";

			if( System.IO.Directory.Exists( tmp ) )
				System.IO.Directory.Delete( tmp, true );

			System.IO.Directory.CreateDirectory( tmp );

			typeof( JEng ).GetField( "s_path_data", BindingFlags.Static | BindingFlags.NonPublic ).SetValue( null, tmp );

			int copied = 0;

			for( int i=1; i<=9; i++ )
			{
				string n = (i <= 3) ? ("hiscores - score " + i + ".dat") : ("hiscores - speed " + (i-3) + ".dat");

				if( System.IO.File.Exists( org + n ) )
				{
					System.IO.File.Copy( org + n, tmp + n );
					copied++;
				}
			}

			Debug.Log( "SMOKE: hiscore files copied " + copied );

			// Load the original files
			Hiscore h = new Hiscore();

			for( int t=0; t<9; t++ )
			{
				HSdata d0 = h.Get_Data( (HTable)t, 0 );
				HSdata d1 = h.Get_Data( (HTable)t, 1 );
				Debug.Log( "SMOKE: table " + (HTable)t + " #1 '" + d0.name + "' " + d0.value + " lvl " + (d0.info & 255) + " gid " + (d0.info >> 8) +
				           "  #2 '" + d1.name + "' " + d1.value );
			}

			// Export and compare (the 4 bytes after the records are uninitialised memory in the original, so they
			// and the CRC that covers them may differ)
			if( copied > 0 )
			{
				byte[] a = System.IO.File.ReadAllBytes( tmp + "hiscores - score 1.dat" );
				h.Save();
				byte[] b = System.IO.File.ReadAllBytes( tmp + "hiscores - score 1.dat" );

				int diff = 0;

				for( int i=4; i<Math.Min( a.Length, b.Length ) - 4; i++ )
					if( a[ i ] != b[ i ] )
						diff++;

				Debug.Log( "SMOKE: hiscore re-export size " + a.Length + " -> " + b.Length + ", bytes differing (excluding crc and tail) " + diff );

				Hiscore h2 = new Hiscore();
				Debug.Log( "SMOKE: hiscore reload #1 '" + h2.Get_Data( HTable.HT_Easy, 0 ).name + "' " + h2.Get_Data( HTable.HT_Easy, 0 ).value );
			}

			// Name filter
			Debug.Log( "SMOKE: name filter 'JAMES' -> '" + h.Name_Filter( "JAMES" ) + "', 'GLASS' -> '" + h.Name_Filter( "GLASS" ) + "'" );

			// Save slot round trip
			app.m_player.Clear();
			app.m_player.m_upgrades.Default_Loadout();
			app.m_player.m_level = 5;
			app.m_player.m_lives = 3;
			app.m_player.m_score = 123456;
			app.m_player.Set_Cash( 789 );
			app.m_gmode = GMode.GM_Hard;

			app.m_states.Save( 2 );

			byte[] slot = System.IO.File.ReadAllBytes( tmp + "slot 2.dat" );

			Save_Manager sm = new Save_Manager();
			string info;
			bool   ok = sm.Info( 2, out info, 128 );

			Debug.Log( "SMOKE: slot 2 size " + slot.Length + " reload " + ok + " '" + info + "' slot 0 " + sm.Info( 0, out info, 128 ) );

			app.m_player.m_score = 0;
			app.m_player.m_level = 0;
			bool rs = sm.Restore( 2 );
			Debug.Log( "SMOKE: restore " + rs + " level " + app.m_player.m_level + " score " + app.m_player.m_score + " lives " + app.m_player.m_lives +
			           " cash " + app.m_player.Get_Cash() + " gmode " + app.m_gmode + " weapon " + app.m_player.m_weapon );

			// Continue menu text
			app.m_states = sm;
			app.Update_State_Info( (uint)App.MI.MI_Load_Slot_3, 2 );
			Debug.Log( "SMOKE: continue slot 3 text '" + app.m_menu.Get( (uint)App.MI.MI_Load_Slot_3 ).m_text + "'" );

			// Name entry: a normal game ending with a score that makes the table
			app.m_continue_gid = 0;
			app.m_cheats       = 0;
			app.m_gmode        = GMode.GM_Normal;
			app.m_player.m_score = 50000000;
			app.m_player.m_level = 9;

			app.Game_Finished();

			Debug.Log( "SMOKE: game finished, mode " + app.m_mode + " hisc_index " + app.m_hisc_index );

			Name_Press( app, Controls.MC_Select );			// A
			Name_Press( app, Controls.MC_Right );
			Name_Press( app, Controls.MC_Select );			// B
			Name_Press( app, Controls.MC_Down );
			Name_Press( app, Controls.MC_Select );			// O
			Name_Press( app, Controls.MC_Back );			// delete
			Name_Press( app, Controls.MC_Select );			// delete again (the cursor is now on delete)
			Name_Press( app, Controls.MC_Up );
			Name_Press( app, Controls.MC_Select );			// row 3, column 0 is '0' -> up from delete (39) goes to 26
			Debug.Log( "SMOKE: name so far '" + app.m_hisc_name + "' col " + app.m_hisc_col + " idx " + app.m_hisc_idx );

			for( int i=0; i<3; i++ )
				Name_Press( app, Controls.MC_Down );			// to the bottom row

			// 26 -> 39 -> 41 (end), and down again stays on 41
			Name_Press( app, Controls.MC_Select );

			HSdata e = app.m_hiscore.Get_Data( HTable.HT_Normal, (uint)app.m_hisc_index );
			Debug.Log( "SMOKE: name entry done, mode " + app.m_mode + " entry #" + (app.m_hisc_index+1) + " '" + e.name + "' " + e.value + " lvl " + (e.info & 255) +
			           " saved " + System.IO.File.Exists( tmp + "hiscores - score 2.dat" ) );

			// Render the table and name entry pages once each
			app.m_mode = IMode.C_Hiscores_Hard;
			app.Start_Hiscores();
			Invoke( app, "Update" );
			Debug.Log( "SMOKE: hiscore page rendered, mode " + app.m_mode );
		}

		// --------------------------------------------------------------------------------------------------------------
		// HUD state after the game run, then finish a level into the shop, buy an upgrade, save, exit to the level
		// intro, and finally a game over into the hiscore check
		static void Shop_Test( App app )
		{
			Debug.Log( "SMOKE: hud task '" + app.m_task_buffer + "' stat bars health " + app.m_stat_bars.m_health + " shields " + app.m_stat_bars.m_shields +
			           " overlay edge frames " + Frame_Count( app.m_gfx[ GFX_Types.GFX_Overlay_Edge ] ) );

			app.m_mode = C_Active;
			app.m_player.m_level = 3;
			app.m_player.Set_Cash( 100000 );
			app.m_player.Finish_Level();

			Menu_Settle( app );
			// Headless the mouse is at (0,0), which is inside every item until the first render places them
			app.Render_Shop( app.m_jwin );
			app.g_shop.m_index = 0;
			Shop_Press( app, 0 );
			Debug.Log( "SMOKE: shop mode " + app.m_mode + " group '" + app.m_menu.Current().m_title + "' sel " + app.m_shop_sel + " cash " + app.m_player.Get_Cash() );

			// Next upgrade, then buy it
			Shop_Press( app, Controls.MC_Right );
			uint cash = app.m_player.Get_Cash();
			Upgrade u = app.m_player.m_upgrades.m_upgrade[ app.m_shop_sel ];
			Shop_Press( app, Controls.MC_Down );
			Shop_Press( app, Controls.MC_Select );
			UOption o = app.m_player.m_upgrades.Get_Option( u.m_type );
			Debug.Log( "SMOKE: bought '" + u.m_name + "' (sel " + app.m_shop_sel + ") cash " + cash + " -> " + app.m_player.Get_Cash() +
			           " option " + ((o != null) ? ("max " + o.m_max) : "none") );

			// Save Progress > Slot 1, back
			Shop_Press( app, Controls.MC_Down );
			Shop_Press( app, Controls.MC_Select );
			Menu_Settle( app );
			app.Render_Shop( app.m_jwin );
			app.g_saves.m_index = 0;
			Debug.Log( "SMOKE: shop group '" + app.m_menu.Current().m_title + "'" );
			Shop_Press( app, Controls.MC_Select );
			string info;
			Debug.Log( "SMOKE: saved slot 1 " + app.m_states.Info( 0, out info, 128 ) + " '" + info + "'" );
			Shop_Press( app, Controls.MC_Back );
			Menu_Settle( app );

			// Exit shop (index 3)
			Shop_Press( app, Controls.MC_Down );
			Shop_Press( app, Controls.MC_Select );
			Debug.Log( "SMOKE: exit shop, mode " + app.m_mode + " level " + app.m_player.m_level + " desc '" + app.m_level.m_current.m_desc[ 0 ] + "'" );

			for( int i=0; i<5; i++ )
			{
				Thread.Sleep( 1 );
				Invoke( app, "Update" );
			}

			Debug.Log( "SMOKE: level intro rendered, mode " + app.m_mode + " preview frames ok" );

			// Game over: C_Dead with the timer run out goes to the hiscore check
			app.m_mode = C_Get_Ready;
			app.m_timer.Set_Seconds( 0.0f );
			for( int i=0; i<5; i++ )
			{
				Thread.Sleep( 1 );
				Invoke( app, "Update" );
			}

			app.m_mode = C_Dead;
			app.m_timer.Set_Seconds( 0.0f );
			app.m_player.m_score = 1000;
			Thread.Sleep( 2 );
			Invoke( app, "Update" );
			Debug.Log( "SMOKE: game over -> mode " + app.m_mode + " hisc_index " + app.m_hisc_index );

			// Back into a game for the remaining tests
			app.m_gmode = GMode.GM_Normal;
			app.Start_Game( AppDefs.MAX_Save_States );
			app.m_mode = C_Get_Ready;
			app.m_timer.Set_Seconds( 0.0f );
			for( int i=0; i<5; i++ )
			{
				Thread.Sleep( 1 );
				Invoke( app, "Update" );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		// Console: commands go through the same path as Return (Get_String word 0, command list, then m_unknown)
		static void Console_Test( App app )
		{
			Console con = app.m_jwin.Get_Console();

			Con_Run( con, "help" );
			Debug.Log( "SMOKE: console help -> '" + Con_Line( con, 0 ) + "' state hidden " + con.Get_State() );

			string t = "sl";
			con.Expand_CLI( ref t );
			string t2 = "dam";
			bool alias = con.Expand_CLI( ref t2 );
			Debug.Log( "SMOKE: console expand 'sl' -> '" + t + "', 'dam' alias " + alias );

			Con_Run( con, "amiga" );
			Debug.Log( "SMOKE: console amiga -> '" + Con_Line( con, 1 ) + "'" );

			Con_Run( con, "dev walls" );
			Debug.Log( "SMOKE: console locked dev -> '" + Con_Line( con, 0 ) + "' cheats " + app.m_cheats );

			Con_Run( con, "dev 5734" );
			Con_Run( con, "dev cash 1234" );
			Con_Run( con, "dev lives 7" );
			Debug.Log( "SMOKE: console dev -> '" + Con_Line( con, 0 ) + "' cheats " + app.m_cheats + " lives " + app.m_player.m_lives );

			int before = (int)app.m_player.Get_Cash();
			Con_Run( con, "kerching" );
			Con_Run( con, "kerching" );
			Debug.Log( "SMOKE: console kerching cash " + before + " -> " + app.m_player.Get_Cash() + " second '" + Con_Line( con, 1 ) + "'" );

			Con_Run( con, "plazma" );
			UOption o = app.m_player.m_upgrades.Get_Option( UTypes.UT_Plasma );
			Debug.Log( "SMOKE: console plazma weapon " + app.m_player.m_weapon + " option " + ((o != null) ? ("lvl " + o.m_lvl + " max " + o.m_max) : "none") );

			Con_Run( con, "dev sfx list" );
			Debug.Log( "SMOKE: console sfx list last '" + Con_Line( con, 0 ) + "'" );

			con.Set_State( false );
			Timer.Update();
			con.Update();
			con.Render();
			Debug.Log( "SMOKE: console open render ok, game controls blocked " + !con.Get_State() );
			con.Set_State( true );

			app.m_cheats = 0;
			app.m_player.m_lives = 3;
		}

		static void Con_Run( Console con, string cmd )
		{
			con.m_cli.Set( cmd );

			// Same as the Return branch of Console::Update
			string buf;
			bool   found = false;
			con.Print( cmd );
			CFile.Get_String( cmd, (uint)cmd.Length, 0, out buf, 1024, CF_Mode.CFM_Standard );

			for( Con_Cmd here = con.m_commands; here != null; here = here.next )
				if( CRT._strcmpi( here.cmd, buf ) == 0 )
				{
					here.Process( cmd, con );
					found = true;
					break;
				}

			if( !found && (con.m_unknown != null) )
				con.m_unknown.Process( cmd, con );

			con.m_cli.Set( "" );
		}

		static string Con_Line( Console con, int i )
		{
			FieldInfo fi = typeof( Console ).GetField( "m_lines", BindingFlags.Instance | BindingFlags.NonPublic );
			return( ((string[])fi.GetValue( con ))[ i ] );
		}

		static void Shop_Press( App app, uint controls )
		{
			Timer.Update();
			app.m_controls.m_simple = controls;
			app.Update_Shop();
			app.m_controls.m_simple = 0;
			app.Render_Shop( app.m_jwin );
		}

		static int Frame_Count( Sprite s )
		{
			FieldInfo fi = typeof( Sprite ).GetField( "m_frame_count", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public );
			return( (fi != null) ? Convert.ToInt32( fi.GetValue( s ) ) : -1 );
		}

		static void Name_Press( App app, uint controls )
		{
			Timer.Update();
			app.m_controls.m_simple = controls;
			app.Update_Name_Entry();
			app.Render_Name_Entry();
			app.m_controls.m_simple = 0;
		}

		static void Menu_Press( App app, uint controls )
		{
			Timer.Update();		// the frame begin refreshes the cached timer counter

			app.m_controls.m_simple = controls;

			switch( app.m_mode )
			{
				case C_Main_Menu:  app.Update_Main_Menu();  break;
				case C_Title:      app.Update_Title();      break;
				default:           break;
			}

			app.m_controls.m_simple = 0;
		}

		static void Menu_Settle( App app )
		{
			for( int i=0; (i<100) && app.m_menu.m_moving; i++ )
			{
				Thread.Sleep( 10 );
				Timer.Update();
				app.m_menu.Render();
			}
		}

		static int Menu_Group_Count( App app )
		{
			int n = 0;

			for( int i=0; i<app.m_menu.m_groups.Length; i++ )
				if( app.m_menu.m_groups[ i ] != null )
					n++;

			return( n );
		}

		static void Menu_Dump( App app )
		{
			Menu_Group g = app.m_menu.Current();
			string     s = "SMOKE: menu '" + g.m_title + "' (mode " + app.m_mode + ", index " + g.m_index + "):";

			for( int i=0; i<g.m_items.Length; i++ )
				if( g.m_items[ i ] != null )
					s += " [" + g.m_items[ i ].m_text + (g.m_items[ i ].m_range > 0 ? "=" + g.m_items[ i ].Get_Value() : "") + "]";

			Debug.Log( s );
		}

		// --------------------------------------------------------------------------------------------------------------
		static void Audio_Summary( App app )
		{
			int loaded = 0;

			for( int i=0; i<app.m_sounds.m_sfx.Length; i++ )
			{
				SFX s = app.m_sounds.m_sfx[ i ];

				if( s.m_sound != null )
				{
					loaded++;

					Debug.Log( "SMOKE: sfx " + (SFX_Types)i + " vol " + s.m_base_volume + " \"" + s.m_sound.Get_Filename() +
					           "\" " + s.m_sound.m_sound.frequency + "Hz " + s.m_sound.Get_Duration().ToString( "F2" ) + "s ch " + s.m_sound.Get_Num_Channels() );
				}
			}

			Debug.Log( "SMOKE: sfx loaded " + loaded + " of " + app.m_sounds.m_sfx.Length + " (Welcome is not used)" );

			for( uint b=0; b<app.m_voice.m_num_banks; b++ )
			{
				Voice_Bank bank = app.m_voice.m_banks[ b ];
				int        n    = 0;

				for( int i=0; i<bank.m_speach.Length; i++ )
					if( (bank.m_speach[ i ] != null) && (bank.m_speach[ i ].m_sound != null) )
						n++;

				Debug.Log( "SMOKE: voice bank " + b + " \"" + bank.m_name + "\" " + n + " of " + bank.m_speach.Length );
			}

			Debug.Log( "SMOKE: voice selected " + app.m_voice.m_selected );

			Music_Handler m = app.m_music;

			Debug.Log( "SMOKE: music tracks " + m.m_count + " volume " + m.m_volume + " scale " + m.m_volume_scale );

			for( uint i=0; i<m.m_count; i++ )
				Debug.Log( "SMOKE: music " + i + " \"" + m.m_tracks[ i ].m_title + "\" " + m.m_tracks[ i ].m_path +
				           " found " + (JEng.Get_Asset( m.m_tracks[ i ].m_path ) is AudioClip) );

			m.Play( MId.MId_Title );

			Debug.Log( "SMOKE: music playing \"" + m.m_last + "\" stream " + ((m.m_stream != null) ? m.m_stream.m_sound.name : "null") +
			           " gain " + ((m.m_stream != null) ? m.m_stream.m_channel[ 0 ].m_channel.volume.ToString( "F3" ) : "-") );

			// DirectSound channel rules: free channel allocation, last channel for Playing / Set_Frequency, stop all
			Sound snd = app.m_sounds.m_sfx[ (int)SFX_Types.SFX_Boom_1 ].m_sound;

			app.Play( SFX_Types.SFX_Boom_1, 1.0f );
			app.Play( SFX_Types.SFX_Boom_1, 1.0f );
			app.Play( SFX_Types.SFX_Boom_1, 1.0f );

			int playing = 0;

			for( int i=0; i<snd.m_channel.Length; i++ )
				if( snd.m_channel[ i ].Playing() )
					playing++;

			app.Set_Frequency( SFX_Types.SFX_Boom_1, 11025 );

			Debug.Log( "SMOKE: boom x3 last channel " + snd.m_last_channel + " channels playing " + playing +
			           " Playing() " + app.Playing( SFX_Types.SFX_Boom_1 ) + " freq " + snd.Get_Frequency() +
			           " gain " + snd.m_channel[ snd.m_last_channel ].m_channel.volume.ToString( "F3" ) +
			           " (sfx scale " + app.m_sfx_volume_scale + ", base " + app.m_sounds.m_sfx[ (int)SFX_Types.SFX_Boom_1 ].m_base_volume + ")" );

			app.Stop( SFX_Types.SFX_Boom_1 );

			playing = 0;

			for( int i=0; i<snd.m_channel.Length; i++ )
				if( snd.m_channel[ i ].Playing() )
					playing++;

			Debug.Log( "SMOKE: boom stop all, channels playing " + playing );

			app.m_sounds.Stop_All();
		}

		static void Invoke( App app, string method )
		{
			MethodInfo m = typeof( App ).GetMethod( method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null );

			try
			{
				m.Invoke( app, null );
			}
			catch( TargetInvocationException e )
			{
				System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture( e.InnerException ).Throw();
			}
		}

		static string NME_Count( App app )
		{
			int n = 0;
			System.Collections.Generic.Dictionary<string,int> types = new System.Collections.Generic.Dictionary<string,int>();

			foreach( NME e in app.m_spawner.m_nme )
			{
				if( e == null )
					continue;

				n++;
				string t = e.GetType().Name;
				types[ t ] = types.TryGetValue( t, out int c ) ? c + 1 : 1;
			}

			string s = n.ToString() + " [";
			foreach( var kv in types )
				s += " " + kv.Key + "=" + kv.Value;

			return( s + " ]" );
		}

		// Every assembly in the current level
		static void Assembly_Summary( App app )
		{
			foreach( NME e in app.m_spawner.m_nme )
			{
				NME_Asm a = e as NME_Asm;

				if( a == null )
					continue;

				Debug.Log( "SMOKE: asm '" + a.m_name + "' file " + a.m_filename + " id " + a.m_id + " mode " + a.m_mode +
				           " objs " + a.m_size + " dlvls " + a.m_num_dlvls + "x" + a.m_dlvl_sz + " delayed " + a.m_delayed +
				           " clipped " + a.m_clipped + " spos " + a.m_spos + " speed " + a.m_speed +
				           " pos " + a.m_pos.x + "," + a.m_pos.y + " edges " + a.m_left_edge + ".." + a.m_right_edge +
				           " eff " + a.m_efficiency + " pwr " + a.m_health + "/" + a.m_max_health );
			}
		}

		// Load every assembly prefab (no level placement, so it is not added to the game)
		static void Assembly_Load_All( App app )
		{
			// A straight path four screens long (refactor Phase 5: a Unity spline, as the levels' paths)
			UnityEngine.Splines.Spline line = new UnityEngine.Splines.Spline();

			line.Add( new UnityEngine.Splines.BezierKnot( new Unity.Mathematics.float3( 0.0f, 0.0f, 0.0f ) ), UnityEngine.Splines.TangentMode.AutoSmooth );
			line.Add( new UnityEngine.Splines.BezierKnot( new Unity.Mathematics.float3( app.m_level.m_pos_h * 4.0f, 0.0f, 0.0f ) ), UnityEngine.Splines.TangentMode.AutoSmooth );

			Path_Curve path = new Path_Curve( line, new v2d( 0.0f, 0.0f ), (float)app.m_level.m_pos_h, false );

			foreach( Asm_Def d in GameData.Get().m_assemblies )
			{
				string name = d.m_file;

				try
				{
					NME_Asm a  = Objects.Make<NME_Asm>();
					bool    ok = a.Load( path, name, d, 1.0f );
					uint    systems = 0;

					for( uint i=0; i<a.m_size; i++ )
						systems += a.m_flat_list[ i ].m_num_systems;

					Debug.Log( "SMOKE: ass '" + name + "' ok " + ok + " name '" + a.m_name + "' objs " + a.m_size +
					           " systems " + systems + " dlvls " + a.m_num_dlvls + "x" + a.m_dlvl_sz +
					           " pwr " + a.m_max_health + " clip " + a.m_clip_range );
				}
				catch( Exception e )
				{
					Debug.LogError( "SMOKE: ass '" + name + "' exception " + e );
				}
			}
		}

		// Park the player near the first active assembly, knock out its power sources, and watch it crash and explode
		static void Assembly_Kill( App app )
		{
			NME_Asm a = null;

			foreach( NME e in app.m_spawner.m_nme )
			{
				a = e as NME_Asm;

				if( (a != null) && (a.m_size > 0) && (a.m_mode == NME_AMode.BLM_Active) && !a.m_delayed )
					break;

				a = null;
			}

			if( a == null )
			{
				Debug.Log( "SMOKE: kill test, no active assembly" );
				return;
			}

			Debug.Log( "SMOKE: kill test on '" + a.m_name + "' gravity_crash " + a.m_gravity_crash );

			for( int frame=0; frame<400; frame++ )
			{
				app.m_player.m_pos.x = a.m_pos.x - 0.6f;
				app.m_player.m_health = 1.0f;

				if( frame == 20 )
				{
					for( uint i=0; i<a.m_size; i++ )
					{
						NME_Asm_Object o = a.m_flat_list[ i ];

						for( uint j=0; j<o.m_num_systems; j++ )
						{
							NME_Structure s = o.m_systems[ j ] as NME_Structure;

							if( (s != null) && s.m_sub_type.m_power_source )
								s.m_health = 0.0f;
						}
					}
				}

				Thread.Sleep( 1 );

				Invoke( app, "Update" );

				if( (frame % 25) == 0 )
				{
					int ex = 0, sw = 0;

					foreach( Explosion x in app.m_explosions.m_explosions )
						if( x.m_gfx != null )
							ex++;

					foreach( Shockwave x in app.m_shockwaves.m_shockwaves )
						if( x.m_gfx != null )
							sw++;

					Debug.Log( "SMOKE: kill frame " + frame + " mode " + a.m_mode + " app " + app.m_mode + " eff " + a.m_efficiency +
					           " crash " + a.m_crash + " cscale " + a.m_cscale + " dlvl " + a.m_dlvl + " clipped " + a.m_clipped +
					           " explosions " + ex + " shockwaves " + sw + " smoke " + app.m_smoke.m_emitter_max +
					           " nme " + NME_Count( app ) );
				}
			}
		}

		static string Draw_Count()
		{
			return( Render_Backend.Commands.Count.ToString() );
		}
	}
}
