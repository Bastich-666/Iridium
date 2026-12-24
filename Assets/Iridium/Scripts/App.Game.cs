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
			v2d    sz  = new v2d( spr.Get_Texture(0).Get_Width(), spr.Get_Texture(0).Get_Height() );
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
						Effect_Scorch.Clear();
						Effect_Debris.Clear();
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
			// Render game
			Render_Game( m_jwin );
			Render_HUD();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Update_Get_Ready()
		{
			// Get time scale
			float tscale = m_jwin.Get_Time_Scale();

			m_explosions.Update( tscale );
			m_smoke.Update( tscale );

			Sprite spr;
			uint   nf, c;
			int    f;
			float  v;
			v2d    p, s;

			spr = m_gfx[ GFX_Player_Enterance ];
			nf  = (uint)spr.Get_Num_Cells();

			// Refactor Phase 5 step 2: the entrance frame is the player's, so the backend draws it (and its shadow)
			// again with the player's renderers in the game world
			Sprite.s_owner = m_player;
			f   = spr.Add_Frame();
			Sprite.s_owner = null;
			v   = (float)(nf - 1) * m_timer.Percent_Elapsed();
			c   = (uint)v;
			p   = m_player.m_osp;
			s   = new v2d( 0.4f, -1 );

			p.x -= 0.06f;

			spr.Set_Frame( f, (int)c, p, s, 0.0f, RGBA.WHITE, S_Centre|S_Alpha );

			m_player.m_invulnerable_t.Set_Seconds( 2.0f );

			if( m_timer.Expired() )
			{
				m_mode = C_Active;

				// Resume enemy locations (level entrace fade)
				Resume();
			}
		}

		// ==========================================================================================================
		// All ground targets
		public void Render_Ground_Objs()
		{
			// Render Background
			m_level.Render_Background();
			m_level.Render_Middle_First();

			// Background Engine effects
			Object o = m_objects.m_first;

			while( o != null )
			{
				if( o.m_parent == null )
				{
					if( o.m_type == O_NME_Engine )
						Render_Owned( o );

					if( o.m_type == O_NME_Pusher )
						Render_Owned( o );
				}

				o = o.m_next;
			}

			m_gfx[ GFX_NME_Engine ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clamp|S_Clear );
			m_gfx[ GFX_NME_Pusher ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clamp|S_Clear );

			// Render the middle layers
			m_level.Render_Middle_Remaining();

			// Buffer all ground objects
			bool pass;

			o = m_objects.m_first;

			while( o != null )
			{
				pass = true;

				if( o.m_parent != null )
				{
					switch( o.m_parent.m_type )
					{
						// Ground silo???
						case O_NME_Silo:
							// Double parent can only mean its on an assembly
							if( o.m_parent.m_parent != null )
							{
								pass = false;
							}
							break;

						// On an assembly
						case O_NME_Asm_Object:
							pass = false;
							break;
					}
				}
				else
				{
					switch( o.m_type )
					{
						case O_NME_Path:
						case O_NME_Path_Walker:
						case O_NME_Laser_Wall:
						case O_NME_Asm:
							pass = false;
							break;
					}
				}

				if( pass )
				{
					Render_Owned( o );
				}

				o = o.m_next;
			}

			// Render bufferd objects
			m_gfx[ GFX_NME_Greeble         ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Silo            ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Pilon           ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Glow_Back           ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Homer_Back      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Single   ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Double   ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Triple   ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Gatling  ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Up       ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Down     ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Left     ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Turret_Right    ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Silo_b          ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

			NME_Structure.Render_All( true );

			m_gfx[ GFX_Shield_Back         ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Explosion_Back      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
		}

		// --------------------------------------------------------------------------------------------------------------
		// qsort_asm_objs_zlist
		static int qsort_asm_objs_zlist( NME_Asm g1, NME_Asm g2 )
		{
			if( g1.m_crash < g2.m_crash )
				return( -1 );

			if( g1.m_crash > g2.m_crash )
				return( 1 );

			return( 0 );
		}

		const int MAX_ASSEMBLY = 64;

		public void Render_Assembly_Objs()
		{
			Object    o;
			NME_Asm   a;
			RGBA      clr;
			v2d       off;
			NME_Asm[] buf = new NME_Asm[ MAX_ASSEMBLY ];
			int       i, c;

			o = m_objects.m_first;
			c = 0;

			while( (o != null) && (c<MAX_ASSEMBLY) )
			{
				if( o.m_type == O_NME_Asm )
				{
					buf[ c++ ] = (NME_Asm)o;
				}

				o = o.m_next;
			}

			if( c == 0 )
				return;

			// NOTE: qsort is not a stable sort, Array.Sort (introsort) is not either, ties may order differently
			Array.Sort( buf, 0, c, Comparer_Asm.s_instance );

			for( i=0; i<c; i++ )
			{
				o = buf[ i ];

				// Render base layer
				a = (NME_Asm)o;

				if( a.m_gfx != null )
				{
					// Clear
					a.m_gfx.Clear_Frames();

					// Buffer
					Render_Owned( a );

					// Render shadow
					if( a.m_crash > 0.0f )
					{
						clr = new RGBA(0,0,0,0.1f);
						off = new v2d(0.05f,0.06f) * a.m_crash;

						a.m_gfx.Render( off, new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clamp|S_Use_Z, clr, 0.9f );

						// Render engine effect
						if( a.m_gravity_crash )
						{
							m_gfx[ GFX_NME_Engine2 ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clamp|S_Clear );
						}
						else
						{
							if( a.m_efficiency > 0.0f )
							{
								m_gfx[ GFX_NME_Engine2 ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clamp|S_Clear );
							}
						}
					}

					// Render base
					a.m_gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Reverse_Z|S_Clamp|S_Clear );

					// Render object shadows from an Assembly (mines)
					clr = new RGBA(0,0,0,0.1f);
					off = new v2d(0.05f,0.06f);

					m_gfx[ GFX_NME_Mines              ].Render( off, new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Use_Z, clr );
					m_gfx[ GFX_NME_Mines_Homing       ].Render( off, new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Use_Z, clr );
					m_gfx[ GFX_NME_Mines_Metal_Sphere ].Render( off, new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Use_Z, clr );

					// Remaining assembly items
					m_gfx[ GFX_NME_Greeble2           ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Pilon2             ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Homer_Back2        ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Silo2              ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Mines              ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Mines_Homing       ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Mines_Metal_Sphere ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Single_b    ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Double_b    ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Triple_b    ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Gatling_b   ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Up_b        ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Down_b      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Left_b      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Turret_Right_b     ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
					m_gfx[ GFX_NME_Silo2_b            ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

					NME_Structure.Render_All( false );
				}
			}
		}

		class Comparer_Asm : System.Collections.Generic.IComparer<NME_Asm>
		{
			public static readonly Comparer_Asm s_instance = new Comparer_Asm();

			public int Compare( NME_Asm a, NME_Asm b ) { return( qsort_asm_objs_zlist( a, b ) ); }
		}

		// --------------------------------------------------------------------------------------------------------------
		// All flying targets excluding assemblies as they need a special case becasue of sorting
		static readonly GFX_Types[] s_air_shadows =
		{
			GFX_Player_Rocket, GFX_Player_Orb, GFX_Player_OutRig,
			GFX_NME_Mines, GFX_NME_Mines_Homing, GFX_NME_Mines_Metal_Sphere,
			GFX_NME_Rocket, GFX_NME_Rocket2, GFX_NME_Rocket3, GFX_NME_Rocket4,
			GFX_NME_Scorpion, GFX_NME_GreenViper, GFX_NME_Vulkron, GFX_NME_PacFlyer, GFX_NME_ScorpionRazzor, GFX_NME_Stripper,
			GFX_NME_StarBlade, GFX_NME_CYD_Spinner, GFX_NME_AngelSpark, GFX_NME_Brooder, GFX_NME_Carper, GFX_NME_SpinSquid,
			GFX_NME_DeathBride, GFX_NME_DestroyerDrone, GFX_NME_Donny, GFX_NME_Drammer, GFX_NME_Fizzer, GFX_NME_Nork,
			GFX_NME_FlyingGrazer, GFX_NME_GroundScout, GFX_NME_Hizzorsaur, GFX_NME_Jerry, GFX_NME_KarStinger, GFX_NME_YellowTorpedo,
			GFX_NME_Krak, GFX_NME_OceanScout, GFX_NME_OctoRan, GFX_NME_Pulsar, GFX_NME_Quadopper, GFX_NME_Vixx_Orton,
			GFX_NME_QuadSquire, GFX_NME_RingScorn, GFX_NME_RojanZipper, GFX_NME_Vulcar, GFX_NME_Hoarder, GFX_NME_Shelley,
			GFX_NME_Asteroid, GFX_NME_Asteroid_2, GFX_NME_Asteroid_3,
			GFX_Player_X360, GFX_Player_Y360, GFX_Player_Enterance
		};

		static readonly GFX_Types[] s_air_nme =
		{
			GFX_NME_Mines, GFX_NME_Mines_Homing, GFX_NME_Mines_Metal_Sphere,
			GFX_NME_Rocket, GFX_NME_Rocket2, GFX_NME_Rocket3, GFX_NME_Rocket4,
			GFX_NME_Scorpion, GFX_NME_GreenViper, GFX_NME_Vulkron, GFX_NME_PacFlyer, GFX_NME_ScorpionRazzor, GFX_NME_Stripper,
			GFX_NME_StarBlade, GFX_NME_CYD_Spinner, GFX_NME_AngelSpark, GFX_NME_Brooder, GFX_NME_Carper, GFX_NME_SpinSquid,
			GFX_NME_DeathBride, GFX_NME_DestroyerDrone, GFX_NME_Donny, GFX_NME_Drammer, GFX_NME_Fizzer, GFX_NME_Nork,
			GFX_NME_FlyingGrazer, GFX_NME_GroundScout, GFX_NME_Hizzorsaur, GFX_NME_Jerry, GFX_NME_KarStinger, GFX_NME_YellowTorpedo,
			GFX_NME_Krak, GFX_NME_OceanScout, GFX_NME_OctoRan, GFX_NME_Pulsar, GFX_NME_Quadopper, GFX_NME_Vixx_Orton,
			GFX_NME_QuadSquire, GFX_NME_RingScorn, GFX_NME_RojanZipper, GFX_NME_Vulcar, GFX_NME_Hoarder, GFX_NME_Shelley,
			GFX_NME_Asteroid, GFX_NME_Asteroid_2, GFX_NME_Asteroid_3
		};

		public void Render_Air_Objs()
		{
			// Smoke should be before the assemblies but looks rubish if it does
			m_gfx[ GFX_Smoke_Back ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

			Object o;
			bool   pass;
			RGBA   clr;
			v2d    off;

			o = m_objects.m_first;

			while( o != null )
			{
				if( o.m_parent != null )
				{
					pass = true;

					if( o.m_parent.m_type == O_NME_Asm_Object )
						pass = false;
				}
				else
				{
					pass = false;

					switch( o.m_type )
					{
						case O_NME_Laser_Wall:
						case O_NME_Mine:
							pass = true;
							break;
					}
				}

				if( pass )
				{
					Render_Owned( o );
				}

				o = o.m_next;
			}

			// Render shadows (same order as the C++ list)
			Sprite_Shader.Clip_Alpha( 0.05f );

			clr = new RGBA(0,0,0,0.1f);
			off = new v2d(0.05f,0.06f);

			foreach( GFX_Types g in s_air_shadows )
				m_gfx[ g ].Render( off, new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Use_Z, clr, 0.8f );

			Sprite_Shader.Clip_Alpha( 0.0f );

			// Remaining active items
			m_gfx[ GFX_Player_Blaster      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Plasama      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Laser        ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Beam         ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Rocket       ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Orb          ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Addition|S_Filter|S_Clear );

			foreach( GFX_Types g in s_air_nme )
				m_gfx[ g ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );

			m_gfx[ GFX_Player_OutRig       ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Jets         ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_X360         ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Y360         ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Player_Enterance    ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Shot            ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_NME_OrbOrange       ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_OrbSilver       ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_NME_Laser_Wall      ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Shield              ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Glow                ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Explosion           ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );
			m_gfx[ GFX_Bonus               ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Smoke               ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clear );
			m_gfx[ GFX_Shockwave           ].Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Addition|S_Filter|S_Clear );

			m_level.Render_Foreground();
		}

		// Refactor Phase 5: an object's Render, with the sprite frames it adds marked as its own (Sprite.s_owner),
		// so the backend draws them again as the object's renderers in the game world
		static void Render_Owned( Object o )
		{
			Sprite.s_owner = o;

			o.Render();

			Sprite.s_owner = null;
		}

		// ==========================================================================================================
		public void Render_Background()
		{
			m_background.Render();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Render_Game( JEng_Window jwin )
		{
			// Refactor Phase 5 step 2: what this draws is the game's picture, shown in a level by the world camera
			Render_Backend.Begin_Game_Picture();

			Render_Background();

			m_weapons.Render();
			m_awards.Render();
			m_explosions.Render();
			m_smoke.Render();
			m_shields.Render();
			m_shockwaves.Render();

			jwin.Get_Swap_Chain().Clear_Depth_Stencil(0.0f);

			Render_Ground_Objs();
			Render_Assembly_Objs();
			Render_Air_Objs();

			// Demo_Time_Limit game clock is not defined in the release build

			Render_Backend.End_Game_Picture();
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Update_Game()
		{
			if( m_pause )
				return;

			con_cheat.Real_Time();

			// Get time scale
			float tscale = m_jwin.Get_Time_Scale();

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

			m_hisc_index = -1;
			m_awarded    = 0;

			m_shake_timer.Reset();
			m_shake = new v2d(0,0);

			m_last_shield =
			m_last_health = -1.0f;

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

			m_hisc_index = -1;
			m_awarded    = 0;

			m_shake_timer.Reset();
			m_shake = new v2d(0,0);

			m_last_shield =
			m_last_health = -1.0f;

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

				m_top_edge    = 0.5f * m_jwin.Get_Swap_Chain().Get_Aspect();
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
			switch( rand() % 7 )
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

		// ==========================================================================================================
		public float RelX( float p1, float p2 )
		{
			float relx;

			relx = p1 - p2;

			return( relx );
		}

		public float RelX( float p )
		{
			float relx;

			relx = p - m_player.m_pos.x;

			return( relx );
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

			osp.y /= m_jwin.Get_Swap_Chain().Get_Aspect();

			return( osp );
		}

		// --------------------------------------------------------------------------------------------------------------
		public void Show_Directions( bool up, bool down, bool left, bool right )
		{
			// timeGetTime() is milliseconds since boot
			uint t = (unchecked( (uint)Environment.TickCount ) >> 10) & 1;

			if( t != 0 )
			{
				int    f;
				Sprite spr = m_gfx[ GFX_Directions ];

				if( up )
				{
					f = spr.Add_Frame();
					spr.Set_Frame( f, 0, new v2d(0.5f,0.0f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Top );
				}

				if( down )
				{
					f = spr.Add_Frame();
					spr.Set_Frame( f, 2, new v2d(0.5f,1.0f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Bottom );
				}

				if( left )
				{
					f = spr.Add_Frame();
					spr.Set_Frame( f, 3, new v2d(0.0f,0.5f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Left );
				}

				if( right )
				{
					f = spr.Add_Frame();
					spr.Set_Frame( f, 1, new v2d(1.0f,0.5f), new v2d(0.05f, -1), 0.0f, RGBA.WHITE, S_Centre|S_Right );
				}

				Show_View( ref m_arrow_view ).Next_Batch().Set( spr, S_Alpha|S_Filter|S_Clear );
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
