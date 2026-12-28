// --------------------------------------------------------------------------------------------------------------
// Port of App.cpp: level intro, get ready, game render / update, level setup, camera and misc game helpers
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.IMode;
using static Iridium.GMode;
using static Iridium.FState;
using static Iridium.OType;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.VFX_Types;
using static Iridium.BType;

namespace Iridium
{
	public partial class App
	{
		// ==========================================================================================================
		public void Setup_Level_Intro( bool fade_in )
		{
			m_mode = C_Level_Intro;
			m_fade_timer.Set_Seconds( 0.5f );

			if( fade_in )
			{
				m_fade_state = Fade_In;
			}
			else
			{
				m_fade_state = Fade_Finished;
				m_fade_timer.Reset();

				m_sounds.Stop_All();
				m_voice.Stop_All();

				// Clear weapons
				m_weapons.Clear();

				// Reset and force player position
				m_player.Setup();
				m_player.Tick(0.0f);

				m_explosions.Update(0.0f);
				m_smoke.Update(0.0f);
				m_awards.Update(0.0f);
				m_shields.Update(0.0f);
				m_shockwaves.Update(0.0f);
			}

			// Clip
			Object o = m_objects.m_first;

			while( o != null )
			{
				o.m_clipped = true;
				o.m_osp     = new v2d(-100,-100);
				o = o.m_next;
			}

			// Scroll rate fixed regardless of map length
			Sprite spr = m_level.m_current.m_preview;
			v2d    sz  = new v2d( spr.Get_Texture(0).width, spr.Get_Texture(0).height );
			float  a   = sz.x / sz.y;

			m_timer.Set_Seconds( a * 4.0f );

			// Sounds off
			m_sounds.m_sfx[ (int)SFX_NME_Barrier ].Stop();
			m_sounds.m_sfx[ (int)SFX_NME_Engine  ].Stop();

			// Stop the preview exiting instantly
			m_controls.Clear();
			m_controls.m_timer.Set_Seconds( 0.5f );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Update_Level_Intro()
		{
			if( m_fade_timer.Expired() )
			{
				if( m_fade_state == Fade_Finished )
				{
					if( (m_controls.m_simple & Controls.MC_Select) != 0 )
					{
						m_fade_state = Fade_Out;
						m_fade_timer.Set_Seconds( 0.5f );

						// Clear weapons
						m_weapons.Clear();

						// Reset and force player position
						m_player.Setup();

						// Force correct on scrrne positions
						m_weapons.Clear();
						m_explosions.Init();
						Effect_Debris.Clear();		// (the scorch marks stay between lives: Setup_Level clears them)
						m_objects.Tick( 0.0f );

						// Play sample
						Play_Voice( VFX_Get_ready );
					}
				}
				else
				{
					if( m_fade_state == Fade_Out )
					{
						m_mode = C_Get_Ready;
						Play( SFX_Player_Jump, 1.0f );
						m_timer.Set_Seconds( 1.0f );
					}
					else
					{
						m_fade_state = Fade_Finished;
						m_sounds.Stop_All();
						m_voice.Stop_All();

						// Pause enemy locations (level entrace fade)
						Pause();
					}
				}
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Render_Get_Ready()
		{
			// The game's picture
			Render_Game( m_window );
			Render_HUD();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Update_Get_Ready()
		{
			// Get time scale
			float tscale = m_window.Get_Time_Scale();

			m_explosions.Update( tscale );
			m_smoke.Update( tscale );

			Sprite spr;
			uint   nf, c;
			float  v;
			v2d    p, s;

			spr = m_gfx[ GFX_Player_Enterance ];
			nf  = (uint)spr.Get_Num_Cells();

			v   = (float)(nf - 1) * m_timer.Percent_Elapsed();
			c   = (uint)v;
			p   = m_player.m_osp;
			s   = new v2d( 0.4f, -1 );

			p.x -= 0.06f;

			// Shown with the frame (Show_Entrance)
			m_entrance_gfx   = spr;
			m_entrance_cell  = (int)c;
			m_entrance_pos   = p;
			m_entrance_size  = s;
			m_entrance_frame = Game_World.s_frame;

			m_player.m_invulnerable_t.Set_Seconds( 2.0f );

			if( m_timer.Expired() )
			{
				m_mode = C_Active;

				// Resume enemy locations (level entrace fade)
				Resume();
			}
		}

		// ==========================================================================================================
		// The game's picture, once the camera is in place (Objects.Sync_Transforms): the tile layers, the effects and
		// every object set their renderers
		public void Show_Game()
		{
			Object  o;
			NME_Asm a;

			// The assemblies take their places in the draw order first, as other things may draw among them
			Order_Assemblies();

			m_level.Show_Background();
			m_level.Show_Middle_First();
			m_level.Show_Middle_Remaining();
			m_level.Show_Foreground();

			// (in Effect_Set's order, which decides which of two effects' pictures at one place is over)
			m_background.Show();
			m_weapons.Show();
			m_shields.Show();
			m_shockwaves.Show();
			m_awards.Show();
			m_explosions.Show();
			m_smoke.Show();
			Effect_Charge.Show();

			Show_Entrance();

			// Each object wherever it is seen: what is both on the ground and in the air keeps a picture for each, as the
			// original drew it twice
			for( o = m_objects.m_first; o != null; o = o.m_next )
			{
				if( o.m_type == O_NME_Asm )
				{
					a = (NME_Asm)o;

					if( a.m_block >= 0 )
					{
						a.m_picture.Drawn_On_Assembly( a.m_block );
						a.Show_As( Draw_Order.View.Assembly );		// its parts, and what is mounted on them
					}

					continue;
				}

				if( Shows_Flames( o ) )
					o.Show_As( Draw_Order.View.Flames );

				if( Shows_On_Ground( o ) )
					o.Show_As( Draw_Order.View.Ground );

				if( Shows_In_Air( o ) )
					o.Show_As( Draw_Order.View.Air );
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		// Where an object is seen. What is mounted on an assembly is shown by the assembly
		static bool Shows_Flames( Object o )
		{
			return( (o.m_parent == null) && ((o.m_type == O_NME_Engine) || (o.m_type == O_NME_Pusher)) );
		}

		static bool Shows_On_Ground( Object o )
		{
			if( o.m_parent != null )
			{
				// (a silo with a parent of its own can only be on an assembly)
				if( o.m_parent.m_type == O_NME_Silo )
					return( o.m_parent.m_parent == null );

				return( o.m_parent.m_type != O_NME_Asm_Object );
			}

			return( (o.m_type != O_NME_Path) && (o.m_type != O_NME_Path_Walker) && (o.m_type != O_NME_Laser_Wall) );
		}

		static bool Shows_In_Air( Object o )
		{
			if( o.m_parent != null )
				return( o.m_parent.m_type != O_NME_Asm_Object );

			return( (o.m_type == O_NME_Laser_Wall) || (o.m_type == O_NME_Mine) );
		}

		// --------------------------------------------------------------------------------------------------------------
		// The assemblies, the one nearest the ground first: each takes its places in the draw order
		const int MAX_ASSEMBLY = 64;

		readonly NME_Asm[] m_asm_order = new NME_Asm[ MAX_ASSEMBLY ];

		void Order_Assemblies()
		{
			Object  o;
			NME_Asm a;
			int     i, c = 0;

			for( o = m_objects.m_first; o != null; o = o.m_next )
			{
				if( o.m_type != O_NME_Asm )
					continue;

				a         = (NME_Asm)o;
				a.m_block = -1;

				if( c < MAX_ASSEMBLY )
					m_asm_order[ c++ ] = a;
			}

			// NOTE: qsort is not a stable sort, Array.Sort (introsort) is not either, ties may order differently
			Array.Sort( m_asm_order, 0, c, Comparer_Asm.s_instance );

			for( i=0; i<c; i++ )
			{
				a = m_asm_order[ i ];

				// A shadow while it flies, and engine flames under its parts while the engines run (or it falls)
				if( a.m_gfx != null )
					a.m_block = Draw_Order.Assembly( a.m_gfx, (int)a.m_size, a.m_crash > 0.0f,
					                                 (a.m_crash > 0.0f) && (a.m_gravity_crash || (a.m_efficiency > 0.0f)) );
			}

			Array.Clear( m_asm_order, 0, c );
		}

		static int qsort_asm_objs_zlist( NME_Asm g1, NME_Asm g2 )
		{
			if( g1.m_crash < g2.m_crash )
				return( -1 );

			if( g1.m_crash > g2.m_crash )
				return( 1 );

			return( 0 );
		}

		class Comparer_Asm : System.Collections.Generic.IComparer<NME_Asm>
		{
			public static readonly Comparer_Asm s_instance = new Comparer_Asm();

			public int Compare( NME_Asm a, NME_Asm b ) { return( qsort_asm_objs_zlist( a, b ) ); }
		}

		// --------------------------------------------------------------------------------------------------------------
		// The player's entrance, worked out in the update that runs it and shown with that frame
		Sprite m_entrance_gfx;
		int    m_entrance_cell;
		v2d    m_entrance_pos, m_entrance_size;
		int    m_entrance_frame = -1;

		void Show_Entrance()
		{
			if( m_entrance_frame != Game_World.s_frame )
				return;

			// The entrance is the player's picture (and casts its shadow)
			m_player.m_picture.m_view = Draw_Order.View.Own;
			m_player.m_picture.Keep( m_entrance_gfx, m_entrance_cell, m_entrance_pos, m_entrance_size, 0.0f, RGBA.WHITE,
			                         Anchor.Centre, Blend.Alpha );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Every object's Settle (Object.Settle), in the order the original's drawing passes reached them: a part of an assembly
		// follows the parts and systems it hangs from
		void Settle_Objects()
		{
			Object o;
			int    c;

			// The ground objects
			for( o = m_objects.m_first; o != null; o = o.m_next )
			{
				if( o.m_parent != null )
				{
					if( (o.m_parent.m_type == O_NME_Asm_Object) ||
					    ((o.m_parent.m_type == O_NME_Silo) && (o.m_parent.m_parent != null)) )
						continue;
				}
				else if( (o.m_type == O_NME_Path) || (o.m_type == O_NME_Path_Walker) || (o.m_type == O_NME_Laser_Wall) ||
				         (o.m_type == O_NME_Asm) )
				{
					continue;
				}

				o.Settle();
			}

			// The assemblies, as many as are drawn
			for( o = m_objects.m_first, c = 0; (o != null) && (c < MAX_ASSEMBLY); o = o.m_next )
			{
				if( o.m_type == O_NME_Asm )
				{
					c++;

					if( o.m_gfx != null )
						o.Settle();
				}
			}

			// The air objects
			for( o = m_objects.m_first; o != null; o = o.m_next )
			{
				if( o.m_parent != null )
				{
					if( o.m_parent.m_type != O_NME_Asm_Object )
						o.Settle();
				}
				else if( (o.m_type == O_NME_Laser_Wall) || (o.m_type == O_NME_Mine) )
				{
					o.Settle();
				}
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Render_Game( Game_Window window )
		{
			// Refactor Phase 5 step 2: what this frame shows is the game's picture, seen in a level by the world camera.
			// The renderers are set once the camera is in place (Show_Game)
			Draw_Order.Game_Picture();

			Settle_Objects();

			// Demo_Time_Limit game clock is not defined in the release build
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Update_Game()
		{
			if( m_pause )
				return;

			con_cheat.Real_Time();

			// Get time scale
			float tscale = m_window.Get_Time_Scale();

			m_explosions.Update( tscale );
			m_smoke.Update( tscale );

			m_player.m_upgrades.Update();

			// Update position
			m_nme.Update( tscale );
			// The objects update themselves from here
			Game_Clock.Run( tscale );

			// The rest of the frame follows the objects (Late_Update)
			m_after_objects = After_Objects.Game;
			m_after_tscale  = tscale;
		}

		// --------------------------------------------------------------------------------------------------------------
		// Update_Game once the objects have run: collisions, shots, mode changes and the background
		void Late_Game( float tscale )
		{
			if( m_level.m_current == null )
				return;

			m_awards.Update( tscale );
			m_shields.Update( tscale );
			m_shockwaves.Update( tscale );

			switch( m_mode )
			{
				case C_Active:
					m_weapons.Checker();
					m_awards.Checker();
					break;

				case C_Die:
					if( m_player.m_lives > 0 )
					{
						m_mode = C_Delay;
						m_timer.Set_Seconds( 2.0f );
					}
					else
					{
						m_mode = C_Dead;
						m_timer.Set_Seconds( 4.0f );
					}
					break;

				case C_Delay:
					if( m_timer.Expired() )
					{
						m_mode = C_Active;
						Setup_Level_Intro( true );
					}
					break;
			}

			m_weapons.Update( tscale );

			// Update position
			v2d v = m_vec * 0.25f;

			m_background.Update( v, tscale );

			Update_Explosions();
		}

		// ==========================================================================================================
		public void Start_Tutorial( uint index )
		{
			m_video.Stop();
			m_player.Clear();
			m_awards.Clear();

			m_continue_gid = 0;
			m_game_count  += 1;
			m_game_count  &= 0xffffff;
			m_cheats      |= Cheat_No_Score;
			m_tutorial     = true;
			m_gmode        = GM_Normal;

			Setup_Level( index );

			srand( 2103 );
			look_srand( 2103 );

			m_hisc_index = -1;
			m_awarded    = 0;

			m_shake_timer.Reset();
			m_shake = new v2d(0,0);

			m_game_timer.Reset();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Start_Game( uint slot )
		{
			m_video.Stop();
			m_player.Clear();
			m_awards.Clear();

			m_continue_gid = 0;
			m_game_count  += 1;
			m_game_count  &= 0xffffff;
			m_cheats      &= ~Cheat_No_Score;
			m_tutorial     = false;

			if( slot < MAX_Save_States )
			{
				if( m_states.Restore( slot ) )
					Setup_Level( (uint)m_player.m_level );
				else
					slot = MAX_Save_States;
			}

			if( slot == MAX_Save_States )
			{
				m_player.m_upgrades.Default_Loadout();
				Setup_Level( 0 );
			}

			srand( 2103 );
			look_srand( 2103 );

			m_hisc_index = -1;
			m_awarded    = 0;

			m_shake_timer.Reset();
			m_shake = new v2d(0,0);

			m_game_timer.Reset();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Start_Shop()
		{
			Play_Voice( VFX_Entering_shop );

			m_menu.m_moving = false;
			m_menu.Select( g_shop.m_id, true );
		}

		// --------------------------------------------------------------------------------------------------------------
		public bool Setup_Level( uint level )
		{
			m_player.Update_Level_Time( level );

			if( !m_level.Valid( level ) )
				return( false );

			m_awards.Clear();
			m_explosions.Init();
			Effect_Scorch.Clear();
			Effect_Debris.Clear();
			m_controls.Clear();
			m_weapons.Clear();
			m_smoke.Clear();

			Stop_All_Sounds();

			if( m_tutorial )
			{
				m_player.Clear();
				m_player.m_level = (int)level;
			}

			m_player.Pause();

			// Setup the shop
			if( (!m_tutorial) && (m_mode != C_Shop) && (level > 0) && ((level % 4) == 0) )
			{
				m_mode = C_Shop;
				Start_Shop();
			}

			// Setup level
			else
			{
				m_mode = C_Active;

				m_level.Setup( level );

				m_top_edge    = 0.5f * m_window.Get_Aspect();
				m_bottom_edge = (m_level.m_tile_width * (float)(m_level.m_map_height)) - m_top_edge;
				m_right_edge  = m_level.m_tile_width * (float)(m_level.m_map_width);

				if( m_tutorial )
					m_player.m_upgrades.Tutorial_Loadout( level );

				m_player.Position_At_Start();

				// reset shots / orb / outrig locations
				m_player.m_orbs.Force_Location();
				m_player.m_outriggers.Force_Location();

				m_background.Setup( (int)m_level.m_current.m_seed );

				m_coll.Setup();
				m_spawner.Setup();

				m_level.m_current.m_tasks.Reset();

				m_task_buffer = "";

				Setup_Level_Intro( false );
			}

			return( true );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Complete()
		{
			if( m_tutorial )
			{
				Setup_Frontend( C_Main_Menu );
				m_tutorials_finished = true;
			}
			else
			{
				m_mode = C_Complete;

				m_video.Play_Completion();
				m_completion.Start( -120.0f );

				m_music.Play( MId.MId_Finish );
			}
		}

		// ==========================================================================================================
		public void Sparkle( ref RGBA colour )
		{
			switch( look_rand() % 7 )
			{
				case 0:    colour = new RGBA( 1.0f, 0.0f, 0.0f, 1.0f );    break;
				case 1:    colour = new RGBA( 0.0f, 1.0f, 0.0f, 1.0f );    break;
				case 2:    colour = new RGBA( 0.0f, 0.0f, 1.0f, 1.0f );    break;
				case 3:    colour = new RGBA( 1.0f, 1.0f, 0.0f, 1.0f );    break;
				case 4:    colour = new RGBA( 0.0f, 1.0f, 1.0f, 1.0f );    break;
				case 5:    colour = new RGBA( 1.0f, 0.0f, 1.0f, 1.0f );    break;
				case 6:    colour = new RGBA( 1.0f, 1.0f, 1.0f, 1.0f );    break;
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Add_Score( uint points )
		{
			m_player.Add_Score( points );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Add_Bonus_Health( v2d position, float quantity )
		{
			if( quantity == 0.0f )
				return;

			m_awarded++;
			m_awards.Add_Bonus( GFX_Bonus, B_Health, quantity, position, 0.045f, new v2d(0,0) );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Add_Bonus_Cash( v2d position, uint quantity )
		{
			if( quantity == 0 )
				return;

			float ang, val, size;
			v2d   vec;

			while( quantity > 0 )
			{
				if( quantity > 225 )
				{
					val  = 100.0f;
					size = 0.03f;
				}
				else if( quantity > 75 )
				{
					val  = 50.0f;
					size = 0.02f;
				}
				else if( quantity >= 25 )
				{
					val  = 25.0f;
					size = 0.015f;
				}
				else
				{
					val  = (float)quantity;
					size = 0.015f;
				}

				m_awarded++;

				ang = frand( 0.0f, D360 );
				vec = new v2d( MathF.Sin( ang ), MathF.Cos( ang ) ) * frand( 0.001f, 0.01f );

				m_awards.Add_Bonus( GFX_Bonus, B_Money, val, position, size, vec );

				quantity -= (uint)val;
			}
		}

		// ==========================================================================================================
		public void Pause()
		{
			if( m_pause )
				return;

			m_pause = true;

			m_player.Pause();
			m_explosions.Pause();
			m_weapons.Pause();
			m_shockwaves.Pause();
			m_smoke.Pause();
			m_spawner.Pause();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Resume()
		{
			if( !m_pause )
				return;

			m_pause = false;

			m_player.Resume();
			m_explosions.Resume();
			m_weapons.Resume();
			m_shockwaves.Resume();
			m_smoke.Resume();
			m_spawner.Resume();
		}

		public v2d Rel( v2d p )
		{
			v2d rel = p - m_pos;

			return( rel );
		}

		// ==========================================================================================================
		public void Add_Explosion( GFX_Types explosion_gfx, GFX_Types glow_gfx, v2d pos, v2d base_vec, uint count, v2d rate, float base_size, float size_range, v2d force, v2d sprite, float scale, float delay_seconds = 0.0f, bool relative = true, bool debris = true )
		{
			uint  i;
			v2d   v, p, o;
			float a, anim_rate;

			for( i=0; i<count; i++ )
			{
				anim_rate = frand( rate.x, rate.y ) / 60.0f;

				o = new v2d( 0, frand(0.0f,size_range) );
				a = frand() * D360;
				o.Rotate( a );
				p = pos + o;

				v = new v2d(0.0f, frand( force.x, force.y) );
				v.Rotate( a );

				m_explosions.Add( explosion_gfx, glow_gfx, anim_rate, p, sprite, base_vec + v, scale, delay_seconds, relative );
			}

			if( base_size > 0.025f )
			{
				m_shockwaves.Add( GFX_Shockwave, 0.3f, pos, base_vec, new v2d(base_size*2.5f,-1), scale );

				if( relative && (m_player != null) )		// enhancement: pad vibration
					Rumble.Blast( base_size, pos - m_player.m_pos );

				if( relative )								// enhancement: a mark on any rock beside it
				{
					Effect_Scorch.Add( pos, scale, base_size );

					if( debris && (base_size >= Effect_Debris.MIN_BLAST) )		// chunks from the big things only
						Effect_Debris.Burst( pos, base_vec, scale, base_size );
				}
			}
		}

		// ==========================================================================================================
		public void Shake_Camera( float duration, v2d magnitude )
		{
			m_shake_timer.Set_Seconds( duration );
			m_shake = magnitude;
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Centre_Camera( v2d pos )
		{
			pos.x = Clamp_Value( pos.x, 0.5f, m_right_edge-0.5f );
			pos.y = Clamp_Value( pos.y, m_top_edge, m_bottom_edge );

			if( m_shake_screen > 0 )
			{
				if( !m_shake_timer.Expired() )
				{
					float s, p;
					v2d   v;

					s = (m_shake_screen == 2) ? 0.5f : 0.2f;
					p = m_shake_timer.Percent_Remaining() * s;
					v = m_shake * new v2d( frand(-p,p), frand(-p,p) );

					pos += v;
				}
			}

			m_last_pos = m_pos;
			m_pos      = pos;
			m_vec      = m_pos - m_last_pos;
		}

		// ==========================================================================================================
		public Sprite Add_Extra_GFX( string filename )
		{
			uint   i;
			string n;

			// Check to see if its already loaded
			i = (uint)GFX_NME_EXTRAS_01;

			while( m_gfx[ i ] != null )
			{
				n = m_gfx[ i ].Get_Name();

				if( (n != null) && string.Equals( n, filename, StringComparison.OrdinalIgnoreCase ) )
					return( m_gfx[ i ] );

				i++;
			}

			// Load a new gfx as it was not found
			if( i <= (uint)GFX_NME_EXTRAS_32 )
			{
				m_gfx[ i ] = Safe_GFX_Loader( filename );
				return( m_gfx[ i ] );
			}

			// Error
			Error( false, "Failed to load extra graphic!" );

			return( null );
		}

		// --------------------------------------------------------------------------------------------------------------
		public v2d Get_OSP( v2d pos, float scale )
		{
			v2d osp = Rel( pos ) * (scale + m_level.m_bottom_offset);

			osp.y /= m_window.Get_Aspect();

			return( osp );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Show_Directions( bool up, bool down, bool left, bool right )
		{
			// timeGetTime() is milliseconds since boot
			uint t = (unchecked( (uint)Environment.TickCount ) >> 10) & 1;

			if( t != 0 )
			{
				Sprite   spr    = m_gfx[ GFX_Directions ];
				UI_Quads arrows = Show_View( ref m_arrow_view ).Next_Quads();

				arrows.Clear_Quads();

				if( up )
				{
					arrows.Image( spr, 0, new v2d(0.5f,0.0f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Top );
				}

				if( down )
				{
					arrows.Image( spr, 2, new v2d(0.5f,1.0f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Bottom );
				}

				if( left )
				{
					arrows.Image( spr, 3, new v2d(0.0f,0.5f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Left );
				}

				if( right )
				{
					arrows.Image( spr, 1, new v2d(1.0f,0.5f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Right );
				}
			}
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Give_Upgrade( UTypes type, uint level, uint ammo )
		{
			UOption o = m_player.m_upgrades.Get_Option( type );

			if( o != null )
			{
				o.m_max  = level;
				o.m_lvl  = level;
				o.m_ammo = ammo;
			}
			else
			{
				m_player.m_upgrades.Add_Option( type, level, level, ammo );
			}
		}
	}
}
