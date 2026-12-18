// --------------------------------------------------------------------------------------------------------------
// Port of NME Silo.h / NME Silo.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Current NME types (needs splitting)
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.GMode;
using static Iridium.Silo_Mode;
using static Iridium.Silo_Type;

namespace Iridium
{
	// ==============================================================================================================
	public enum Silo_Mode
	{
		SM_Open,
		SM_Wait,
		SM_Close,
		SM_Regenerate,
		SM_Idle
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	public enum Silo_Type
	{
		ST_Turret,
		ST_Homer,
		ST_Mine,
		ST_Rocket,

		ST_Invalid
	}

	// ==============================================================================================================
	public class NME_Silo : NME
	{
		public const int MAX_SDendancies = 256;

		public bool      m_open;
		public Silo_Mode m_silo_mode;
		public Silo_Type m_silo_type;
		public uint      m_silo_preset;

		public Sprite    m_pre;

		public float     m_detection_range;
		public float     m_open_s,
		                 m_rise_s,
		                 m_regenerate_s;

		public uint      m_shells;		// Multiple mine layers
		public float     m_gap;			// layer gap size

		public uint      m_max_child;
		public Object[]  m_children = new Object[ MAX_SDendancies ];

		public float     m_speed, m_radius;

		public Timer     m_orbit_timer = new Timer();
		public uint      m_bonus_drops;
		public uint      m_max_regen;

		// Extents for orbit
		public float     m_left_edge, m_right_edge;

		public NME_Silo()
		{
			m_type            = O_NME_Silo;

			m_open            = false;
			m_silo_mode       = SM_Idle;
			m_silo_type       = ST_Invalid;
			m_silo_preset     = 0xffffffff;

			m_detection_range = 0.75f;

			m_open_s          = 1.0f;
			m_regenerate_s    = 8.0f;

			m_shells          = 1;
			m_gap             = 0.0f;

			m_max_child       = 0;

			for( uint i=0; i<MAX_SDendancies; i++ )
			{
				m_children[ i ] = null;
			}

			m_speed           =
			m_radius          = 0.0f;

			m_orbit_timer.Reset();

			m_bonus_drops     = 2;
			m_max_regen       = 2;

			m_left_edge       = float.MaxValue;
			m_right_edge      = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init_Launcher( Object parent, string sub_type, v2d p, v2d sz, uint id, float scale, uint drop_credits, uint max_regen )
		{
			App app = App.app;

			m_silo_preset = app.m_nme.Find_Launcher_Index( sub_type );
			if( m_silo_preset == 0xffffffff )
				return( false );

			m_parent       = parent;
			m_ipos         =
			m_pos          = p;
			m_size         = sz * 2.0f;
			m_gfx          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2   : GFX_NME_Silo ];
			m_pre          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2_b : GFX_NME_Silo_b ];
			m_silo_type    = ST_Homer;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;
			m_regenerate_s = 6.0f;
			m_max_regen    = max_regen;

			Open();
			Setup_Edges();

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init_Turret( Object parent, string sub_type, v2d p, v2d sz, uint id, float scale, uint drop_credits, uint max_regen )
		{
			App app = App.app;

			m_silo_preset = app.m_nme.Find_Turret_Index( sub_type );
			if( m_silo_preset == 0xffffffff )
				return( false );

			m_parent       = parent;
			m_ipos         =
			m_pos          = p;
			m_size         = sz * 2.0f;
			m_gfx          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2   : GFX_NME_Silo ];
			m_pre          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2_b : GFX_NME_Silo_b ];
			m_silo_type    = ST_Turret;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;
			m_regenerate_s = 2.0f;
			m_max_regen    = max_regen;

			Open();
			Setup_Edges();

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init_Mines( Object parent, string sub_type, v2d p, v2d sz, uint id, float scale, uint drop_credits, uint max_regen, uint max_child, float radius, float speed, uint shells, float gap )
		{
			App app = App.app;

			m_silo_preset = app.m_nme.Find_Mine_Index( sub_type );
			if( m_silo_preset == 0xffffffff )
				return( false );

			m_parent       = parent;
			m_ipos         =
			m_pos          = p;
			m_size         = sz * 2.0f;
			m_gfx          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2   : GFX_NME_Silo ];
			m_pre          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2_b : GFX_NME_Silo_b ];
			m_silo_type    = ST_Mine;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;
			m_regenerate_s = 1.0f;
			m_max_regen    = max_regen;
			m_max_child    = max_child;
			m_radius       = radius;
			m_speed        = speed;
			m_shells       = shells;
			m_gap          = gap;

			Open();
			Pre_Launch();
			Setup_Edges();

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Init_Rocket( Object parent, string sub_type, v2d p, v2d sz, uint id, float scale, uint drop_credits, uint max_regen )
		{
			App app = App.app;

			m_silo_preset = app.m_nme.Find_Rocket_Index( sub_type );
			if( m_silo_preset == 0xffffffff )
				return( false );

			m_parent       = parent;
			m_ipos         =
			m_pos          = p;
			m_size         = sz * 2.0f;
			m_gfx          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2   : GFX_NME_Silo ];
			m_pre          = app.m_gfx[ (m_parent != null) ? GFX_NME_Silo2_b : GFX_NME_Silo_b ];
			m_silo_type    = ST_Rocket;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;
			m_regenerate_s = 2.0f;
			m_max_regen    = max_regen;

			Open();
			Setup_Edges();

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Correct_Mode macro (returns false where the macro would return( false ) from Setup)
		static bool Correct_Mode( TMX_Object_Ex obj, uint ln, ref int c )
		{
			App    app = App.app;
			string buf;

			if( CFile.Get_String( obj.m_type, ln, c, out buf, 64, CF_Mode.CFM_Standard ) != 0 )
			{
				if( char.ToUpperInvariant( buf[0] ) == 'H' )
				{
					c++;
					if( app.m_gmode != GM_Hard )
						return( false );
				}
				if( char.ToUpperInvariant( buf[0] ) == 'N' )
				{
					c++;
					if( app.m_gmode == GM_Hard )
						return( false );
				}
			}

			return( true );
		}

		// Regeneration macro
		static void Regeneration( TMX_Object_Ex obj, uint ln, ref int c, ref uint max_regen )
		{
			string buf;

			if( CFile.Get_String( obj.m_type, ln, c, out buf, 64, CF_Mode.CFM_Standard ) != 0 )
			{
				c++;
				max_regen = (uint)atoi( buf );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( Silo_Type type, v2d p, v2d sz, TMX_Object_Ex obj )
		{
			uint   ln;
			int    c;
			uint   max_regen, max_child, shells;
			string sub_type, buf;
			float  radius, speed, gap;

			// Get sub type string
			ln = (uint)obj.m_type.Length;
			c  = 0;

			if( CFile.Get_String( obj.m_type, ln, c++, out sub_type, 64, CF_Mode.CFM_Standard ) == 0 )
			{
				App.Error( false, "Silo requires knowing what type it is\n" );
				return( false );
			}

			// Tile centring
			p  += (sz * 0.5f);

			max_regen = 5;

			switch( type )
			{
				case ST_Homer:
					if( !Correct_Mode( obj, ln, ref c ) )
						return( false );
					Regeneration( obj, ln, ref c, ref max_regen );

					return( Init_Launcher( null, sub_type, p,sz, obj.m_id, obj.m_scale, obj.m_drop_credits, max_regen ) );

				case ST_Turret:
					if( !Correct_Mode( obj, ln, ref c ) )
						return( false );
					Regeneration( obj, ln, ref c, ref max_regen );

					return( Init_Turret( null, sub_type, p,sz, obj.m_id, obj.m_scale, obj.m_drop_credits, max_regen ) );

				case ST_Mine:
					CFile.Get_String( obj.m_type, ln, c++, out buf, 64, CF_Mode.CFM_Standard );
					max_child = (uint)atoi( buf );

					CFile.Get_String( obj.m_type, ln, c++, out buf, 64, CF_Mode.CFM_Standard );
					radius = (float)atof( buf );

					CFile.Get_String( obj.m_type, ln, c++, out buf, 64, CF_Mode.CFM_Standard );
					speed = (float)atof( buf );

					CFile.Get_String( obj.m_type, ln, c++, out buf, 64, CF_Mode.CFM_Standard );
					shells = (uint)atoi( buf );

					CFile.Get_String( obj.m_type, ln, c++, out buf, 64, CF_Mode.CFM_Standard );
					gap = (float)atof( buf );

					if( !Correct_Mode( obj, ln, ref c ) )
						return( false );
					Regeneration( obj, ln, ref c, ref max_regen );

					return( Init_Mines( null, sub_type, p,sz, obj.m_id, obj.m_scale, obj.m_drop_credits, max_regen, max_child, radius, speed, shells, gap ) );

				case ST_Rocket:
					if( !Correct_Mode( obj, ln, ref c ) )
						return( false );
					Regeneration( obj, ln, ref c, ref max_regen );

					return( Init_Rocket( null, sub_type, p,sz, obj.m_id, obj.m_scale, obj.m_drop_credits, max_regen ) );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab (the importer leaves out silos without a sub type)
		public bool Setup( v2d p, v2d sz, Spawn_Silo s )
		{
			// Tile centring
			p  += (sz * 0.5f);

			if( !s.Mode_Ok() )
				return( false );

			switch( s.m_silo_type )
			{
				case ST_Homer:
					return( Init_Launcher( null, s.m_sub_type, p,sz, s.m_id, s.m_scale, s.m_drop_credits, s.m_max_regen ) );

				case ST_Turret:
					return( Init_Turret( null, s.m_sub_type, p,sz, s.m_id, s.m_scale, s.m_drop_credits, s.m_max_regen ) );

				case ST_Mine:
					return( Init_Mines( null, s.m_sub_type, p,sz, s.m_id, s.m_scale, s.m_drop_credits, s.m_max_regen, s.m_max_child, s.m_radius, s.m_speed, s.m_shells, s.m_gap ) );

				case ST_Rocket:
					return( Init_Rocket( null, s.m_sub_type, p,sz, s.m_id, s.m_scale, s.m_drop_credits, s.m_max_regen ) );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Deploy( float t )
		{
			App                app = App.app;
			NME_Turret         turret;
			NME_Turret_Types   tt;
			NME_Launcher       launcher;
			NME_Launcher_Types lt;
			NME_Mine           mine;
			NME_Mine_Types     mt;
			NME_Rocket         rocket;
			NME_Rocket_Types   rt;
			uint               i, j, k, cnt;
			float              r, spin;

			switch( m_silo_type )
			{
				case ST_Turret:
					turret          = new NME_Turret();
					turret.m_ipos   =
					turret.m_pos    = new v2d(0,0);
					turret.m_parent = this;
					turret.m_bonus  = (m_bonus_drops > 0) ? B_Money : B_Unknown;
					turret.m_scale  = m_scale;

					if( m_silo_preset != 0xffffffff )
					{
						tt = app.m_nme.m_turret_types[ m_silo_preset ];
						tt.Apply( turret );
					}

					app.m_nme.Add( turret );

					m_max_child = 1;
					m_children[ 0 ] = turret;

					m_size = m_isize = turret.m_size * 1.5f;
					return( true );

				case ST_Homer:
					launcher          = new NME_Launcher();
					launcher.m_gfx    = app.m_gfx[ (m_parent != null) ? GFX_NME_Pilon2      : GFX_NME_Pilon      ];
					launcher.m_pre    = app.m_gfx[ (m_parent != null) ? GFX_NME_Homer_Back2 : GFX_NME_Homer_Back ];
					launcher.m_ipos   =
					launcher.m_pos    = new v2d(0,0);
					launcher.m_parent = this;
					launcher.m_bonus  = (m_bonus_drops > 0) ? B_Money : B_Unknown;
					launcher.m_scale  = m_scale;

					if( m_silo_preset != 0xffffffff )
					{
						lt = app.m_nme.m_launcher_types[ m_silo_preset ];
						lt.Apply( launcher );
					}

					app.m_nme.Add( launcher );

					m_max_child = 1;
					m_children[ 0 ] = launcher;

					m_size = m_isize = launcher.m_size * 2.5f;
					return( true );

				case ST_Rocket:
					rocket          = new NME_Rocket();
					rocket.m_ipos   =
					rocket.m_pos    = m_pos;
					rocket.m_parent = this;
					rocket.m_bonus  = (m_bonus_drops > 0) ? B_Money : B_Unknown;
					rocket.m_scale  = m_scale;

					if( m_silo_preset != 0xffffffff )
					{
						rt = app.m_nme.m_rocket_types[ m_silo_preset ];
						rt.Apply( rocket );
					}

					app.m_nme.Add( rocket );

					m_max_child = 1;
					m_children[ 0 ] = rocket;

					m_size = m_isize = rocket.m_size * 2.5f;
					break;

				case ST_Mine:
					for( j=0; j<m_shells; j++ )
					{
						spin = 0.0f;
						cnt  = 0;

						for( i=0; i<m_max_child; i++ )
						{
							k    = (j * m_max_child) + i;
							mine = (NME_Mine)m_children[ k ];

							if( mine != null )
							{
								spin += mine.m_spin;
								cnt  += 1;
							}
						}

						if( cnt > 0 )
						{
							spin /= (float)cnt;
						}



						for( i=0; i<m_max_child; i++ )
						{
							k = (j * m_max_child) + i;

							if( m_children[ k ] == null )
							{
								r = (m_radius * t) - (j * m_gap);

								mine  = new NME_Mine();

								mine.m_ipos    = m_ipos;
								mine.m_pos     = m_pos;
								mine.m_parent  = this;
								mine.m_radius  = m_radius - (j * m_gap);
								mine.m_rot     = (D360 / (float)m_max_child) * (float)i;
								mine.m_spin    = spin;
								mine.m_cradius = (r >= 0.0f) ? r : 0.0f;
								mine.m_bonus   = (m_bonus_drops > 0) ? B_Money : B_Unknown;

								if( m_silo_preset == 0xffffffff )
								{
									App.Error( false, "Unknown mine type!!!" );
									return( false );
								}

								mt = app.m_nme.m_mine_types[ m_silo_preset ];
								mt.Apply( mine );

								// Overide speed with rotation speed
								mine.m_speed = m_speed;

								app.m_nme.Add( mine );

								m_children[ k ] = mine;

								m_size = m_isize = mine.m_size * 1.5f;
							}
						}
					}
					break;
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Wait( float tscale )
		{
			switch( m_silo_type )
			{
				case ST_Turret:
				case ST_Homer:
				case ST_Rocket:
					if( m_children[ 0 ] != null )
					{
						return( true );
					}
					break;

				case ST_Mine:
					break;
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Regenerate( float tscale )
		{
			uint i, c;

			switch( m_silo_type )
			{
				case ST_Turret:
				case ST_Homer:
				case ST_Rocket:
					if( m_timer.Expired() )
					{
						return( true );
					}
					break;

				case ST_Mine:
					for( i=0, c=0; i<MAX_SDendancies; i++ )
					{
						if( m_children[ i ] != null )
						{
							c++;
						}
					}

					if( c < (m_max_child * m_shells) )
					{
						return( true );
					}
					break;
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Open()
		{
			m_silo_mode = SM_Open;

			m_timer.Set_Seconds( m_open_s );

			Deploy( 0.0f );

			if( m_bonus_drops > 0 )
				m_bonus_drops--;

			if( m_max_regen > 0 )
				m_max_regen--;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Close()
		{
			m_silo_mode = SM_Close;

			m_timer.Set_Seconds( m_open_s );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
		{
			App app = App.app;

			// Refresh is on an assembly
			if( m_parent != null )
				Setup_Edges();

			// Clip
			if( (app.m_player.m_pos.x < m_left_edge) || (app.m_player.m_pos.x > m_right_edge) )
			{
				m_clipped = true;
				return;
			}

			// Clipped by any parent?
			if( Clipped() )
			{
				m_clipped = true;
				return;
			}

			m_clipped = false;

			m_vec  = m_pos - m_lpos;
			m_lpos = m_pos;

			NME_OSP( tscale );

			// Do nothing if zero time
			if( tscale == 0.0f )
				return;

			// Update positions if needed
			NME n;

			switch( m_silo_type )
			{
				case ST_Turret:
				case ST_Homer:
					n = (NME)m_children[ 0 ];

					if( n != null )
						n.m_pos = m_pos;
					break;

				case ST_Rocket:
				case ST_Mine:
					break;
			}

			// Mode dependant
			switch( m_silo_mode )
			{
				case SM_Open:
					if( m_timer.Expired() )
						m_silo_mode = SM_Wait;

					break;

				case SM_Wait:
					if( !Wait( tscale ) )
						Close();
					break;

				case SM_Close:
					if( m_timer.Expired() )
					{
						m_open = false;

						switch( m_silo_type )
						{
							case ST_Turret:
							case ST_Homer:
							case ST_Rocket:
								if( m_children[ 0 ] != null )
								{
									m_children[ 0 ].m_parent = null;

									app.m_nme.Remove( m_children[ 0 ] );

									m_children[ 0 ] = null;
								}
								break;
						}

						if( m_max_regen > 0 )
						{
							m_silo_mode = SM_Regenerate;
							m_timer.Set_Seconds( m_regenerate_s );
						}
						else
						{
							m_silo_mode = SM_Idle;
						}
					}
					break;

				case SM_Regenerate:
					if( Regenerate( tscale ) )
						Open();
					break;

				case SM_Idle:
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			App app = App.app;

			// Clipped
			if( m_clipped )
				return;

			float  p, s;
			int    f;
			uint   nc;
			Sprite spr;

			nc  = (uint)(m_gfx.Get_Num_Cells() - 5);

			switch( m_silo_mode )
			{
				case SM_Open:
					p      = m_timer.Percent_Elapsed();
					s      = 0.75f;
					m_cell = (int)(uint)(p * (float)nc);
					break;

				case SM_Wait:
					m_cell = (int)(nc-1);
					break;

				case SM_Close:
					p      = m_timer.Percent_Remaining();
					m_cell = (int)(uint)(p * (float)nc);
					break;

				case SM_Regenerate:
				case SM_Idle:
					m_cell = 0;
					break;
			}

			// Open so draw the gfx behind
			m_size.y = -1;
			s = app.m_level.m_bottom_offset + m_scale;

			if( m_silo_mode == SM_Wait )
				spr = m_gfx;
			else
				spr = m_pre;

			if( spr != null )
			{
				f = spr.Add_Frame();
				spr.Set_Frame( f, m_cell, m_osp, m_size * s, m_rot+m_irot, m_colour, S_Centre );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Render_Children()
		{
			for( uint i=0; i<MAX_SDendancies; i++ )
				if( m_children[i] != null )
					m_children[i].Render();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			for( uint i=0; i<MAX_SDendancies; i++ )
				if( m_children[ i ] != null )
					m_children[ i ].Kill();

			m_max_regen = 0;

			Close();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
			uint i;

			switch( m_silo_type )
			{
				case ST_Mine:
				case ST_Rocket:
					for( i=0; i<MAX_SDendancies; i++ )
					{
						if( nme == m_children[ i ] )
						{
							// Locally remove object
							m_children[ i ] = null;

							// Exit loop
							break;
						}
					}
					break;

				default:
					Close();
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override Timer Get_Timer()
		{
			return( m_orbit_timer );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Offset( v2d off, float zr )
		{
			uint i;
			NME  n;
			v2d  o;

			if( zr == 0.0f )
			{
				o = m_ipos;
			}
			else
			{
				o = m_ipos;
				o.Rotate(-zr);
			}

			m_pos = o + off;

			for( i=0; i<MAX_SDendancies; i++ )
			{
				n = (NME)m_children[ i ];

				if( n != null )
				{
					n.Offset( off, m_rot );
				}
			}

		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Pre_Launch()
		{
			uint i, j;

			switch( m_silo_type )
			{
				case ST_Turret:
				case ST_Homer:
				case ST_Rocket:
					break;

				case ST_Mine:
					for( j=0; j<m_shells; j++ )
						for( i=0; i<m_max_child; i++ )
							Deploy( 1.0f );

					m_silo_mode = SM_Wait;
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"|c255000000Silo\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Edges()
		{
			NME_Turret   turret;
			NME_Launcher launch;
			NME_Rocket   rocket;
			float        drng;

			// Fix small area
			switch( m_silo_type )
			{
				case ST_Turret:
					turret       = (NME_Turret)m_children[0];
					drng         = (turret != null) ? turret.m_sub_type.m_detection_range : 0.5f;
					m_left_edge  = m_pos.x - drng - 1.0f;
					m_right_edge = m_pos.x + drng + 1.0f;
					break;

				case ST_Homer:
					launch       = (NME_Launcher)m_children[0];
					drng         = (launch != null) ? launch.m_detection_range : 0.5f;
					m_left_edge  = m_pos.x - drng - 1.0f;
					m_right_edge = m_pos.x + drng + 1.0f;
					break;

				case ST_Mine:
					m_left_edge  = m_pos.x - m_radius - m_size.x - 1.0f;
					m_right_edge = m_pos.x + m_radius + m_size.x + 1.0f;
					break;

				case ST_Rocket:
					rocket       = (NME_Rocket)m_children[0];
					drng         = (rocket != null) ? rocket.m_sub_type.m_detection_range : 0.5f;
					m_left_edge  = m_pos.x - drng - 1.0f;
					m_right_edge = m_pos.x + drng + 1.0f;
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Set_Scale( float scale )
		{
			m_scale = scale;

			for( uint i=0; i<MAX_SDendancies; i++ )
				if( m_children[i] != null )
					m_children[i].Set_Scale( scale );
		}
	}
}
