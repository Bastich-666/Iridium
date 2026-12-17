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

				// Phase 4a: audio
				Audio_Summary( app );

				// Phase 4b: title, front end page flow and menus
				Menu_Test( app );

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
						           " cmds " + SpriteBatch_Count() + " nme " + NME_Count( app ) );
					}
				}

				Debug.Log( "SMOKE: finished " + frame + " frames, right edge " + app.m_right_edge +
				           " top " + app.m_top_edge + " bottom " + app.m_bottom_edge +
				           " bottom_offset " + app.m_level.m_tmx.m_bottom_offset +
				           " tos " + app.m_level.m_tos_h + "x" + app.m_level.m_tos_v +
				           " map " + app.m_level.m_map_width + "x" + app.m_level.m_map_height );

				// Phase 3: assemblies
				Assembly_Summary( app );
				Assembly_Kill( app );
				Assembly_Load_All( app );		// last: silo Init adds children to the live NME list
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

			foreach( NME e in app.m_nme.m_nme )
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
			foreach( NME e in app.m_nme.m_nme )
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

		// Parse every .ass file (no level placement, so it is not added to the game)
		static void Assembly_Load_All( App app )
		{
			string[] files = System.IO.Directory.GetFiles( Application.dataPath + "/Iridium/Data/assemblies", "*.ass" );

			Poly path = new Poly();

			path.Setup( 2 );
			path.Set_Point( 0, new v3d( 0.0f, 0.0f, 0.0f ) );
			path.Set_Point( 1, new v3d( app.m_level.m_pos_h * 4.0f, 0.0f, 0.0f ) );

			foreach( string file in files )
			{
				string name = System.IO.Path.GetFileNameWithoutExtension( file );

				try
				{
					NME_Asm a  = new NME_Asm();
					bool    ok = a.Load( path, name, 1.0f );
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

			foreach( NME e in app.m_nme.m_nme )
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

		static string SpriteBatch_Count()
		{
			FieldInfo f = typeof( SpriteBatch ).GetField( "s_commands", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public );

			if( f == null )
				return( "?" );

			object v = f.GetValue( null );
			PropertyInfo c = v?.GetType().GetProperty( "Count" );

			return( (c != null) ? c.GetValue( v ).ToString() : "?" );
		}
	}
}
