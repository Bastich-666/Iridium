// --------------------------------------------------------------------------------------------------------------
// Port of Upgrades.h / Upgrades.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Weapon and system upgrade system
//
// Note:  Needs a propper cleanning as its got lots of left over bits
//        from the 2 previous implmentations
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.GFX_Types;
using static Iridium.VFX_Types;
using static Iridium.UTypes;
using static Iridium.WType;
using static Iridium.ZType;
using static Iridium.ORType;

namespace Iridium
{
	// ==============================================================================================================
	// Order of the acual sprites
	// ==============================================================================================================
	public enum UTypes
	{
		UT_Speed_Up,
		UT_Rear_Fire,
		UT_Angled_Fire,
		UT_Forward_Fire,
		UT_Extra_Shield,
		UT_Rockets,
		UT_Plasma,
		UT_Missiles,
		UT_Lasers,
		UT_Orb,
		UT_Pod_Rockets,
		UT_Pod_Missiles,
		UT_Pod_Beam,
	//	UT_Smart_Bomb,

		UT_Max
	}

	// ==============================================================================================================
	//  m_type        - from above
	// *m_name        - description
	// *m_description -
	//  m_max         - max level
	//  m_cost        - this value is used to sort the order of upgrades only
	// *m_price       - price per level shop cost
	//  m_recharge_rate - how fast ammo is restored (rockets / missiles)
	// ==============================================================================================================
	public class Upgrade
	{
		public UTypes   m_type;
		public string   m_name;
		public uint     m_desc_count;
		public string[] m_desc;
		public uint     m_cost, m_max;
		public uint[]   m_price;
		public uint[]   m_level;
		public uint     m_max_ammo;
		public float    m_recharge_rate;
		public Timer    m_recharge = new Timer();

		public Upgrade()
		{
			m_type          = UT_Max;

			m_name          = null;
			m_desc_count    = 0;
			m_desc          = null;
			m_cost          = 0;
			m_max           = 0;
			m_price         = null;
			m_max_ammo      = 0;
			m_recharge_rate = 0.0f;

			m_recharge.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load( UTypes type, string filename )
		{
			CFile  f = new CFile();
			string buf;
			uint   i;

			// ORIGINAL BUG: called as Error( "Unable to load config file: %s\n", filename ), the only Error is
			// Error( bool faital, fmt, ... ) so the literal becomes faital = true and the filename the message
			if( !f.Load( filename ) )
				App.Error( true, filename );

			m_type = type;

			f.Get_String( out buf, 256 );
			m_name = buf;

			f.Get_u32( out m_desc_count );
			m_desc = new string[ m_desc_count ];
			for( i=0; i<m_desc_count; i++ )
			{
				f.Get_String( out buf, 256 );
				m_desc[i] = buf;
			}

			f.Get_u32( out m_cost );
			f.Get_u32( out m_max );

			m_price = new uint[ m_max ];
			for( i=0; i<m_max; i++ )
				f.Get_u32( out m_price[ i ] );

			m_level = new uint[ m_max ];
			for( i=0; i<m_max; i++ )
				f.Get_u32( out m_level[ i ] );

			f.Get_u32( out m_max_ammo );
			f.Get_Float( out m_recharge_rate );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Available_Yet( uint level )
		{
			if( level < m_max )
			{
				uint plevel = (uint)(App.app.m_player.m_level >> 2);

				if( level > 0 )
					level--;

				if( plevel >= m_level[ level ] )
					return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Upgrade_Available( uint level )
		{
			if( level < m_max )
				return( true );

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Upgrade_Cost( uint level )
		{
			if( Upgrade_Available( level ) )
			{
				return( m_price[ level ] );
			}

			return( 0xffffffff );
		}
	}

	// ==============================================================================================================
	// UOption is actually just the slot the true upgrade is occupiying.
	// The position in the list is dependant on whats been purchased in the shop
	// ==============================================================================================================
	public class UOption
	{
		public Upgrade m_upgrade;
		public uint    m_lvl, m_max, m_ammo;

		public UOption()
		{
			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( UTypes type, uint level, uint max, uint ammo )
		{
			m_upgrade = App.app.m_player.m_upgrades.m_upgrade[ (int)type ];
			m_lvl     = level;
			m_max     = max;
			m_ammo    = ammo;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			m_upgrade = null;
			m_lvl     =
			m_max     =
			m_ammo    = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Upgrade()
		{
			if( m_lvl < m_max )
			{
				return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Upgrade_Cost()
		{
			uint val = 0xffffffff;

			if( (m_upgrade != null) && (m_lvl < m_upgrade.m_max) )
			{
				val = m_upgrade.m_price[ m_lvl ];
			}

			return( val );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Only used to sort the list
		public uint Cost()
		{
			if( m_upgrade != null )
				return( m_upgrade.m_cost );

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Available()
		{
			uint lvl, max;

			switch( m_upgrade.m_type )
			{
				case UT_Orb:
					lvl = m_lvl;
					max = m_max << 1;
					break;

				case UT_Pod_Beam:
				case UT_Pod_Rockets:
				case UT_Pod_Missiles:
					lvl = m_lvl - 1;
					max = 2;
					break;

				default:
					lvl = m_lvl;
					max = m_max;
					break;
			}

			if( lvl < max )
				return( true );

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Has_Ammo()
		{
			if( (m_upgrade != null) && (m_upgrade.m_max_ammo > 0) )
			{
				return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// operator =
		public void Assign( UOption option )
		{
			m_upgrade = option.m_upgrade;
			m_lvl     = option.m_lvl;
			m_max     = option.m_max;
			m_ammo    = option.m_ammo;
		}
	}

	// ==============================================================================================================
	public enum WType
	{
		WT_Blaster = ZType.Z_Blaster,
		WT_Plasma  = ZType.Z_Plasma,
		WT_Laser   = ZType.Z_Laser,

		WT_MAX
	}

	public class WRate
	{
		public const int WLevels = 3;

		public float[] forward = new float[ WLevels ];
		public float[] angled  = new float[ WLevels ];
		public float[] rear    = new float[ WLevels ];
		public float   angle;

		public WRate() { }

		public WRate( float[] f, float[] a, float[] r, float ang )
		{
			forward = f;
			angled  = a;
			rear    = r;
			angle   = ang;
		}
	}

	// ==============================================================================================================
	public class Upgrades
	{
		public const int MAX_UOptions = 16;

		// Setup database
		public Upgrade[]  m_upgrade      = new Upgrade[ (int)UT_Max ];
		public WRate[]    m_main_weapons = new WRate  [ (int)WT_MAX ];
		public Timer      m_timer        = new Timer();

		// Player current load out
		public UOption[]  m_options = new UOption[ MAX_UOptions ];
		public UOption[]  m_list    = new UOption[ MAX_UOptions ];

		public int        m_credits;
		public int        m_current;
		public bool       m_new_option;
		public Timer      m_flash = new Timer(), m_anim = new Timer(), m_new = new Timer();

		public Upgrades()
		{
			// memset( m_main_weapons, 0, ... ) / memset( m_upgrade, 0, ... )
			for( int i=0; i<(int)WT_MAX; i++ )
				m_main_weapons[ i ] = new WRate();

			for( int i=0; i<(int)UT_Max; i++ )
				m_upgrade[ i ] = new Upgrade();

			for( int i=0; i<MAX_UOptions; i++ )
				m_options[ i ] = new UOption();

			m_timer.Reset();

			for( uint i=0; i<MAX_UOptions; i++ )
				m_list[ i ] = null;

			m_credits = 0;
			m_current = -1;

			m_new_option = false;

			m_flash.Reset();
			m_anim.Reset();
			m_new.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			m_main_weapons[ (int)WT_Blaster ]  = new WRate( new float[] {0.2f,   0.15f,  0.1125f },
			                                                new float[] {0.2f,   0.15f,  0.1125f },
			                                                new float[] {0.3f,   0.2f,   0.13f },
			                                                0.0f );

			m_main_weapons[ (int)WT_Plasma ]   = new WRate( new float[] {0.175f,  0.1375f, 0.1125f   },
			                                                new float[] {0.175f,  0.1375f, 0.1125f   },
			                                                new float[] {0.275f,  0.1875f, 0.13f  },
			                                                0.0f );

			m_main_weapons[ (int)WT_Laser ]    = new WRate( new float[] {0.15f,  0.125f, 0.1f   },
			                                                new float[] {0.15f,  0.125f, 0.1f   },
			                                                new float[] {0.25f,  0.175f, 0.13f  },
			                                                0.0f );

			m_upgrade[ (int)UT_Speed_Up     ].Load( UT_Speed_Up,     "data/upgrades/speed_up.txt"     );

			m_upgrade[ (int)UT_Rear_Fire    ].Load( UT_Rear_Fire,    "data/upgrades/rear_fire.txt"    );
			m_upgrade[ (int)UT_Angled_Fire  ].Load( UT_Angled_Fire,  "data/upgrades/angled_fire.txt"  );
			m_upgrade[ (int)UT_Forward_Fire ].Load( UT_Forward_Fire, "data/upgrades/blaster.txt"      );
			m_upgrade[ (int)UT_Rockets      ].Load( UT_Rockets,      "data/upgrades/rockets.txt"      );

			m_upgrade[ (int)UT_Extra_Shield ].Load( UT_Extra_Shield, "data/upgrades/extra_shield.txt" );

			m_upgrade[ (int)UT_Plasma       ].Load( UT_Plasma,       "data/upgrades/plasma.txt"       );
			m_upgrade[ (int)UT_Missiles     ].Load( UT_Missiles,     "data/upgrades/missiles.txt"     );
			m_upgrade[ (int)UT_Lasers       ].Load( UT_Lasers,       "data/upgrades/lasers.txt"       );

			m_upgrade[ (int)UT_Orb          ].Load( UT_Orb,          "data/upgrades/orb.txt"          );
			m_upgrade[ (int)UT_Pod_Rockets  ].Load( UT_Pod_Rockets,  "data/upgrades/pod_rockets.txt"  );
			m_upgrade[ (int)UT_Pod_Missiles ].Load( UT_Pod_Missiles, "data/upgrades/pod_missiles.txt" );
			m_upgrade[ (int)UT_Pod_Beam     ].Load( UT_Pod_Beam,     "data/upgrades/pod_beam.txt"     );

			m_current = -1;
			m_credits =  0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Generate( float y, float alpha )
		{
			App      app = App.app;
			Sprite   spr;
			v2d      up, us, us2, us3, us4;

			int      i, credits, l, a, c, max, lvl;
			int      f, found;
			UOption  o;
			v2d      hilight;
			RGBA     clr, bclr;
			string   txt;
			bool     anounce, not_animating;
			float    p, t;

			up   = new v2d( 0.315f,  y  );
			us   = new v2d( 0.085f, 0.11f );
			us2  = new v2d( us.x, us.y * 0.5f );
			us3  = new v2d( us.x * 0.7f, -1 );
			us4  = us * 1.8f;
			bclr = new RGBA( 1.0f, 1.0f, 1.0f, 0.5f*alpha );

			hilight = new v2d(0,0);	// Note: uninitialised in the C++, only used when found >= 0 which sets it

			// Cash background
			spr = app.m_gfx[ GFX_Ugd_Cash ];
			spr.Add_Frame();
			spr.Set_Frame( 0, 0, new v2d(0.218f,y), new v2d(0.12f,us.y), 0.0f, bclr, S_Centre );

			// Cash
			clr = new RGBA( 1.0f, 1.0f, 0.0f, 1.0f*alpha );
			txt = app.m_player.Get_Cash().ToString();
			app.m_font.String( new v2d(0.155f,y-0.03f), new v2d(0.16f,0.06f), 0.03f, clr, S_Centre, txt );

			// Find active option
			found         = Find_Available( false );
			i             = 0;
			credits       = (int)app.m_player.Get_Credits() - 1;
			a             = 0;
			anounce       = false;
			not_animating = true;

			while( i < MAX_UOptions )
			{
				// Valid option
				o = m_list[ i ];

				if( (o == null) || (o.m_upgrade == null) )
					break;

				if( o.m_upgrade.m_max_ammo > 0 )
				{
					i++;
					continue;
				}

				// Get level and max
				// Pods show their max level unlike other
				// options that show how many have been purchased

				switch( o.m_upgrade.m_type )
				{
					case UT_Orb:
						lvl = (int)(o.m_lvl >> 1);
						max = 3;
						break;

					case UT_Pod_Beam:
					case UT_Pod_Rockets:
					case UT_Pod_Missiles:
						lvl = (int)o.m_max;
						max = 3;
						break;

					default:
						lvl = (int)o.m_lvl;
						max = 3;
						break;
				}

				// Background
				spr = app.m_gfx[ GFX_Ugd_Bkg ];
				f = spr.Add_Frame();
				spr.Set_Frame( f, 0, up, us, 0.0f, bclr, S_Centre );

				clr = new RGBA( 1.0f, 1.0f, 1.0f, alpha );

				if( a <= credits )
				{
					spr = app.m_gfx[ GFX_Ugd_Progress ];
					f = spr.Add_Frame();
					not_animating = m_anim.Expired();

					if( (a < credits) || not_animating )
						l = 20;
					else
						l = (int)(m_anim.Percent_Elapsed() * 20.0f);

					spr.Set_Frame( f, l, up, us, 0.0f, clr, S_Centre );
				}

				spr = app.m_gfx[ GFX_Ugd_Panel ];
				f = spr.Add_Frame();
				spr.Set_Frame( f, 0, up, us, 0.0f, clr, S_Centre );

				spr = app.m_gfx[ GFX_Ugd_Level ];
				f = spr.Add_Frame();
				c = (lvl < max) ? (int)o.m_lvl : 3;

				if( max > 0 )
					c = (int)(uint)(((float)lvl / (float)max) * 3.0f);
				else
					c = 0;

				if( c > max )
					c = max;

				spr.Set_Frame( f, c, up, us2, 0.0f, clr, S_Bottom );

				// Fade out non available options
				spr = app.m_gfx[ GFX_Ugd_Icons ];
				f   = spr.Add_Frame();

				switch( o.m_upgrade.m_type )
				{
					case UT_Orb:
						lvl = (int)o.m_lvl;
						max = (int)(o.m_max << 1);
						break;

					case UT_Pod_Beam:
					case UT_Pod_Rockets:
					case UT_Pod_Missiles:
						lvl = (int)o.m_lvl - 1;
						max = 2;
						break;

					default:
						lvl = (int)o.m_lvl;
						max = (int)o.m_max;
						break;
				}

				if( lvl >= max )
					clr = new RGBA( 1.0f, 1.0f, 1.0f, 0.15f*alpha );
				else
					clr = new RGBA( 1.0f, 1.0f, 1.0f, alpha );

				spr.Set_Frame( f, (int)o.m_upgrade.m_type, up, us3, 0.0f, clr, S_Centre );

				if( i == found )
				{
					hilight = up;

					if( lvl < max )
						anounce = true;
				}

				up.x += us.x * 0.85f;

				a++;
				i++;
			}

			if( found >= 0 && not_animating)
			{
				t   = m_flash.Elapsed_Seconds();
				clr = new RGBA( 1.0f, 1.0f, 1.0f, alpha );

				if( t > 0.5f )
				{
					spr = app.m_gfx[ GFX_Ugd_Hilight ];
					f = spr.Add_Frame();
					spr.Set_Frame( f, 0, hilight, us, 0.0f, clr, S_Centre );
				}

				if( t > 1.0f )
				{
					m_flash.Reset();
				}

				if( anounce && (found != m_current) )
				{
					m_new_option = true;
					m_new.Set_Seconds( 0.4f );

					m_current = found;

					switch( m_list[ m_current ].m_upgrade.m_type )
					{
						case UT_Speed_Up:
							app.Play_Voice( VFX_Speed_up_available );
							break;

						case UT_Rear_Fire:
							app.Play_Voice( VFX_Rear_shot_available );
							break;

						case UT_Angled_Fire:
							app.Play_Voice( VFX_Diagonal_shot_available );
							break;

						case UT_Forward_Fire:
							app.Play_Voice( VFX_Blasters_available );
							break;

						case UT_Extra_Shield:
							app.Play_Voice( VFX_Shields_available );
							break;

						case UT_Rockets:
							app.Play_Voice( VFX_Rockets_available );
							break;

						case UT_Plasma:
							app.Play_Voice( VFX_Plasma_available );
							break;

						case UT_Missiles:
							app.Play_Voice( VFX_Misiles_available );
							break;

						case UT_Lasers:
							app.Play_Voice( VFX_Lasers_available );
							break;

						case UT_Orb:
							app.Play_Voice( VFX_Orb_available );
							break;

						case UT_Pod_Rockets:
							app.Play_Voice( VFX_Rocket_pod_available );
							break;

						case UT_Pod_Missiles:
							app.Play_Voice( VFX_Missile_pod_available );
							break;

						case UT_Pod_Beam:
							app.Play_Voice( VFX_Laser_cannon_available );
							break;
					}
				}

				if( m_new_option )
				{
					if( m_new.Expired() )
					{
						m_new_option = false;
					}
					else
					{
						spr = app.m_gfx[ GFX_Ugd_Flash ];

						p = m_new.Percent_Elapsed();
						c = (int)(p * (float)(spr.Get_Num_Cells() - 1));

						f = spr.Add_Frame();
						spr.Set_Frame( f, c, hilight, us4, 0.0f, clr, S_Centre );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update()
		{
			Upgrade u;
			uint    i;
			UOption o;
			float   t;

			for( i=0; i<MAX_UOptions; i++ )
			{
				o = m_list[ i ];

				if( (o != null) && (o.m_upgrade != null) )
				{
					u = o.m_upgrade;

					if( o.m_ammo < u.m_max_ammo )
					{
						if( u.m_recharge_rate > 0.0f )
						{
							t = u.m_recharge.Elapsed_Seconds();
							if( t > u.m_recharge_rate )
							{
								o.m_ammo++;

								u.m_recharge.Reset();
							}

						}
					}
					else if( o.m_ammo > u.m_max_ammo )
					{
						o.m_ammo = u.m_max_ammo;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public int Find_Available( bool ignore_level )
		{
			int     c, i, f, l;
			UOption o;

			// Get credits
			c = (int)App.app.m_player.Get_Credits();

			if( c == 0 )
			{
				return( -1 );
			}

			c--;

			// Find which is curently available
			i = 0;
			f = 0;
			l = -1;

			while( i < MAX_UOptions )
			{
				o = m_list[ i ];

				// Invalid???
				if( (o == null) || (o.m_upgrade == null) )
				{
					f = l;
					break;
				}

				// Skip if it has ammo / secondary weapon
				if( o.Has_Ammo() )
				{
					i++;

					continue;
				}

				// Option available
				if( o.Available() || ignore_level )
				{
					// Remember incase we go past
					l = i;

					// Credit match
					if( f == c )
					{
						f = i;
						break;
					}

				}

				// Abort???
				if( f >= c )
				{
					f = l;
					break;
				}

				// Next
				f++;
				i++;
			}

			// Nothing availble default to the
			if( f >= MAX_UOptions )
			{
				f = l;
			}

			return( f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Add upgrade equal to credit if within limit
		public bool Collect()
		{
			App     app = App.app;
			int     f;
			UOption o;
			Upgrade u;
			Player  p;

			f = Find_Available( false );
			if( f < 0 )
			{
				return( false );
			}

			o = m_list[ f ];
			u = o.m_upgrade;
			p = app.m_player;

			// Select weapon only
			switch( u.m_type )
			{
				case UT_Forward_Fire:
					p.m_weapon = Z_Blaster;
					break;

				case UT_Plasma:
					p.m_weapon = Z_Plasma;
					break;

				case UT_Lasers:
					p.m_weapon = Z_Laser;
					break;
			}

			// Purchase ???
			switch( u.m_type )
			{
				case UT_Speed_Up:
					app.Play_Voice( VFX_Speed_up_purchased );
					o.m_lvl++;

					switch( o.m_lvl )
					{
						case 1:    p.m_spd = new v2d( 0.0004f,  0.0003f  );   p.m_limit = new v2d( 0.006f, 0.003f );   break;
						case 2:    p.m_spd = new v2d( 0.00045f, 0.00035f );   p.m_limit = new v2d( 0.007f, 0.004f );   break;
						case 3:    p.m_spd = new v2d( 0.0005f,  0.0004f  );   p.m_limit = new v2d( 0.008f, 0.005f );   break;
					}
					break;

				case UT_Rear_Fire:
					app.Play_Voice( VFX_Rear_shot_purchased );
					o.m_lvl++;

					p.m_fire_rear_rate = m_main_weapons[ (int)p.m_weapon ].rear[ o.m_lvl-1 ];
					break;

				case UT_Angled_Fire:
					app.Play_Voice( VFX_Diagonal_shot_purchased );
					o.m_lvl++;

					p.m_fire_angled_rate = m_main_weapons[ (int)p.m_weapon ].angled[ o.m_lvl-1 ];
					break;

				case UT_Forward_Fire:
					app.Play_Voice( VFX_Blasters_purchased );
					o.m_lvl++;

					p.m_fire_rate = m_main_weapons[ (int)p.m_weapon ].forward[ o.m_lvl-1 ];
					break;

				case UT_Extra_Shield:
					app.Play_Voice( VFX_Shields_purchased );
					o.m_lvl++;

					p.Health( 1.0f );

					p.m_shield_max = (float)(o.m_lvl + 1.0f) * 0.5f;
					break;

				case UT_Plasma:
					app.Play_Voice( VFX_Plasma_purchased );
					o.m_lvl++;

					p.m_fire_rate = m_main_weapons[ (int)p.m_weapon ].forward[ o.m_lvl-1 ];
					break;

				case UT_Lasers:
					app.Play_Voice( VFX_Lasers_purchased );
					o.m_lvl++;

					p.m_fire_rate = m_main_weapons[ (int)p.m_weapon ].forward[ o.m_lvl-1 ];
					break;

				case UT_Orb:
					if( o.m_lvl < (o.m_max << 1) )
					{
						app.Play_Voice( VFX_Orb_purchased );
						o.m_lvl++;

						p.m_orbs.m_pos[ o.m_lvl-1 ] = p.m_pos;
					}
					break;

				case UT_Pod_Beam:
					app.Play_Voice( VFX_Laser_cannon_purchased );
					p.m_outriggers.Add( o, ORT_Beam );
					break;

				case UT_Pod_Rockets:
					app.Play_Voice( VFX_Rocket_pod_purchased );
					p.m_outriggers.Add( o, ORT_Rocket );
					break;

				case UT_Pod_Missiles:
					app.Play_Voice( VFX_Missile_pod_purchased );
					p.m_outriggers.Add( o, ORT_Missile );
					break;
			}

			app.m_player.Set_Credits( 0 );

			m_current = -1;

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			m_current = -1;

			for( uint i=0; i<MAX_UOptions; i++ )
				m_options[i].Clear();

			m_new_option = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Default_Loadout()
		{
			Clear();

			m_timer.Reset();

			Add_Option( UT_Speed_Up,     1,  2, 0  );

			Add_Option( UT_Rear_Fire,    0,  1, 0  );
			Add_Option( UT_Angled_Fire,  0,  1, 0  );
			Add_Option( UT_Forward_Fire, 1,  2, 0  );

			Add_Option( UT_Extra_Shield, 0,  1, 0  );
			Add_Option( UT_Rockets,      0,  1, 20 );
			Add_Option( UT_Orb,          0,  1, 0  );

			Sort_Options();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Tutorial_Loadout( uint level )
		{
			Clear();

			m_timer.Reset();

			Player  p = App.app.m_player;
			UOption o = null;

			switch( level )
			{
				case 0:
					Add_Option( UT_Speed_Up,     2, 3,  0  );

					Add_Option( UT_Angled_Fire,  1, 3,  0  );
					Add_Option( UT_Forward_Fire, 1, 3,  0  );

					Add_Option( UT_Rockets,      0, 1, 20 );
					Add_Option( UT_Orb,          2,	1,  0  );

					Sort_Options();
					break;

				case 1:
					Add_Option( UT_Speed_Up,     2, 3,  0  );

					Add_Option( UT_Angled_Fire,  1, 3,  0  );
					Add_Option( UT_Forward_Fire, 1, 3,  0  );

					Add_Option( UT_Rockets,      0, 1, 20 );
					Add_Option( UT_Orb,          2,	1,  0  );

					Add_Option( UT_Pod_Rockets,  2, 2,  0  );

					Sort_Options();

					p.m_spd = new v2d( 0.00045f, 0.00035f );
					p.m_limit = new v2d( 0.007f, 0.004f );

					p.m_weapon     = Z_Blaster;
					p.m_shield_max = 1.5f;

					p.m_fire_rate        = m_main_weapons[ (int)Z_Blaster ].forward[ 1 ];
					p.m_fire_angled_rate = m_main_weapons[ (int)Z_Blaster ].angled [ 1 ];

					o = Get_Option( UT_Pod_Rockets );
					p.m_outriggers.Add( o, ORT_Rocket );
					p.m_outriggers.Add( o, ORT_Rocket );
					break;

				case 2:
					Add_Option( UT_Speed_Up,    2,  3,           0 );

					Add_Option( UT_Angled_Fire, 0,  2,           0 );
					Add_Option( UT_Plasma,      0,  3,           0 );

					Add_Option( UT_Rockets,     0,  1,          20 );
					Add_Option( UT_Orb,         0,  Orbs.MAX_Orb>>1,  0 );

					Add_Option( UT_Lasers,      0,  3,           0 );

					Add_Option( UT_Pod_Rockets, 1,  2,           0 );
					Add_Option( UT_Pod_Beam,    1,  2,           0 );

					Sort_Options();

					p.m_spd = new v2d( 0.00045f, 0.00035f );
					p.m_limit = new v2d( 0.007f, 0.004f );

					p.m_shield_max = 1.5f;
					break;
			}

		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Max_Loadout()
		{
			Clear();

			m_timer.Reset();

			Add_Option( UT_Speed_Up,     2,        2,          0  );

			Add_Option( UT_Rear_Fire,    2,        2,          0  );
			Add_Option( UT_Angled_Fire,  2,        2,          0  );
			Add_Option( UT_Forward_Fire, 2,        2,          0  );

			Add_Option( UT_Extra_Shield, 2,        2,          0  );
			Add_Option( UT_Rockets,      2,        2,          20 );
			Add_Option( UT_Missiles,     2,        2,          20 );
			Add_Option( UT_Orb,          Orbs.MAX_Orb,  Orbs.MAX_Orb>>1, 0  );

			Add_Option( UT_Pod_Rockets,  2,        2,          0  );
			Add_Option( UT_Pod_Missiles, 2,        2,          0  );
			Add_Option( UT_Pod_Beam,     2,        2,          0  );

			Sort_Options();


			Player p = App.app.m_player;

			p.m_spd   = new v2d( 0.0005f,  0.0004f );
			p.m_limit = new v2d( 0.008f,   0.005f  );

			p.m_weapon     = Z_Laser;
			p.m_shield_max = 1.5f;

			p.m_fire_rate        = m_main_weapons[ (int)Z_Laser ].forward[ 2 ];
			p.m_fire_angled_rate = m_main_weapons[ (int)Z_Laser ].angled [ 2 ];
			p.m_fire_rear_rate   = m_main_weapons[ (int)Z_Laser ].rear   [ 2 ];



			UOption o = null;

			o = Get_Option( UT_Pod_Rockets );
			p.m_outriggers.Add( o, ORT_Rocket );
			p.m_outriggers.Add( o, ORT_Rocket );

			o = Get_Option( UT_Pod_Missiles );
			p.m_outriggers.Add( o, ORT_Missile );
			p.m_outriggers.Add( o, ORT_Missile );

			// ORIGINAL BUG: ORT_Beam is an ORType, so this calls Get_Option( u32 index ) and returns the option in
			// slot ORT_Beam rather than the UT_Pod_Beam upgrade
			o = Get_Option( (uint)ORT_Beam );
			p.m_outriggers.Add( o, ORT_Beam );
			p.m_outriggers.Add( o, ORT_Beam );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Option( uint index, UTypes type, uint level, uint max, uint ammo )
		{
			UOption o;

			if( index < MAX_UOptions )
			{
				o = m_options[ index ];

				o.m_upgrade = m_upgrade[ (int)type ];
				o.m_lvl     = level;
				o.m_max     = max;
				o.m_ammo    = ammo;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public UOption Get_Option( uint index )
		{
			if( index < MAX_UOptions )
				return( m_options[ index ] );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Upgrade Add_Option( UTypes type, uint level, uint max, uint ammo )
		{
			Upgrade u;
			uint    i;
			UOption o;

			u = m_upgrade[ (int)type ];

			// Update an existing option
			for( i=0; i<MAX_UOptions; i++ )
			{
				o = m_options[ i ];

				if( o.m_upgrade == u )
				{
					o.m_lvl   = level;
					o.m_max   = max;
					o.m_ammo += ammo;
					return( u );
				}
			}

			// Add a option
			for( i=0; i<MAX_UOptions; i++ )
			{
				o = m_options[ i ];

				if( o.m_upgrade == null )
				{
					o.m_upgrade = u;
					o.m_lvl     = level;
					o.m_max     = max;
					o.m_ammo    = ammo;
					return( u );
				}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Del_Option( UTypes type )
		{
			Upgrade u;
			uint    i;
			UOption o;

			u = m_upgrade[ (int)type ];

			// Find an existing option
			for( i=0; i<MAX_UOptions; i++ )
			{
				o = m_options[ i ];

				if( (o != null) && (o.m_upgrade == u) )
				{
					o.Clear();
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public UOption Get_Option( UTypes type )
		{
			Upgrade u;
			uint    i;
			UOption o;

			u = m_upgrade[ (int)type ];

			for( i=0; i<MAX_UOptions; i++ )
			{
				o = m_list[ i ];

				if( (o != null) && (o.m_upgrade == u) )
				{
					return( o );
				}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		static int upgrades_sort( UOption a, UOption b )
		{
			uint d1 = (a == null) ? 0xffffffff : a.Cost();
			uint d2 = (b == null) ? 0xffffffff : b.Cost();

			if( d1 > d2 )
				return( 1 );

			if( d1 < d2 )
				return( -1 );

			return( 0 );
		}

		// Note: qsort is not stable and neither is Array.Sort, so options with equal costs (all empty slots) may
		// land in a different order to the original. Only empty slots share a cost in the data.
		public void Sort_Options()
		{
			for( uint i=0; i<MAX_UOptions; i++ )
			{
				m_list[ i ] = m_options[ i ];
			}

			Array.Sort( m_list, upgrades_sort );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Available( uint from )
		{
			if( (from >= MAX_UOptions) || ((m_list[from] != null) && (m_list[from].m_upgrade == null)) )
				return( false );

			UOption h = m_list[ from ];
			if( h.m_lvl < h.m_max )
				return( true );

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Get_Credits()
		{
			return( (uint)m_credits );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Credits( int credits )
		{
			m_credits += credits;

			if( credits > 0 )
			{
				m_anim.Set_Seconds( 0.5f );
				m_flash.Reset();
			}

			if( m_credits < 0 )
				m_credits = 0;

			if( m_credits > MAX_UOptions )
				m_credits = MAX_UOptions;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Credits( int credits )
		{
			m_credits = credits;

			if( m_credits < 0 )
				m_credits = 0;
		}
	}
}
