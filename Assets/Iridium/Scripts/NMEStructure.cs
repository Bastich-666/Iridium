// --------------------------------------------------------------------------------------------------------------
// Port of NME Structure.h / NME Structure.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Reactor / structures
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.ST_Mode;

namespace Iridium
{
	// ==============================================================================================================
	public enum ST_Mode
	{
		SM_Loop,
		SM_Bounce,
		SM_Track,
		SM_Static
	}

	// ==============================================================================================================
	public class NME_Structure_Types
	{
		public string   m_name;
		public ST_Mode  m_mode;

		public Sprite[] m_gfx = new Sprite[ 2 ];
		public float    m_fps;

		public float    m_col_scale;
		public float    m_health;
		public float    m_shield;

		public uint     m_destroyed_frames;
		public uint     m_glow_frames;
		public bool     m_extra_explosions;
		public bool     m_power_source;

		public uint     m_value;
		public uint     m_score;

		public NME_Structure_Types()
		{
			m_name             = null;
			m_mode             = SM_Static;

			m_gfx[ 0 ]         =
			m_gfx[ 1 ]         = null;
			m_fps              = 1.0f / 30.0f;

			m_col_scale        = 1.0f;
			m_health           = 0.0f;
			m_shield           = 0.0f;

			m_destroyed_frames = 0;
			m_glow_frames      = 0;
			m_extra_explosions = true;

			m_value            = 0;
			m_score            = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load_Type( string line )
		{
			string buf;
			uint   l;
			int    p;

			l = (uint)line.Length;
			p = 0;

			// Name
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_name = buf;

			// Sprite textures
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_gfx[ 0 ] = App.Safe_GFX_Loader( buf );
			m_gfx[ 1 ] = App.Safe_GFX_Loader( buf );

			// Animation mode
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			if( _strcmpi( buf, "loop"   ) == 0 )    m_mode = SM_Loop;
			if( _strcmpi( buf, "bounce" ) == 0 )    m_mode = SM_Bounce;
			if( _strcmpi( buf, "track"  ) == 0 )    m_mode = SM_Track;
			if( _strcmpi( buf, "static" ) == 0 )    m_mode = SM_Static;

			// FPS
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_fps = 1.0f / (float)atof( buf );

			// Collision size scale from visible size (TMX dependant)
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_col_scale = (float)atof( buf );

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shield = (float)atof( buf );

			// Number of destroyed frames
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_destroyed_frames = (uint)atoi( buf );

			// Number of glow frames
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_glow_frames = (uint)atoi( buf );

			// extra explosions after death
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_extra_explosions = (_strcmpi( buf, "true" ) == 0) ? true : false;

			// Use health as a measure of power generation
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_power_source = (_strcmpi( buf, "true" ) == 0) ? true : false;

			// Value
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_value = (uint)atoi( buf );

			// Points
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_score = (uint)atoi( buf );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Apply( NME_Structure obj )
		{
			int idx;

			obj.m_sub_type = this;

			obj.m_gfx        = m_gfx[ obj.Ground_Based() ? 0 : 1 ];
			idx              = (int)((uint)obj.m_gfx.Get_Num_Cells() - (m_destroyed_frames + m_glow_frames));
			obj.m_cell       = (idx > 1) ? rand() % idx : 0;
			obj.m_col_rad    = obj.m_size.x * m_col_scale;
			obj.m_max_health =
			obj.m_health     = m_health;
			obj.m_shields    = m_shield;
			obj.m_score      = m_score;
			obj.m_value      = m_value;

			// Apply level scale
			Level_Overrides lo = App.app.m_level.m_current.m_overrides;

			obj.m_health  *= lo.m_health;
			obj.m_shields *= lo.m_shield;
			obj.m_score    = (uint)(obj.m_score * lo.m_score);

			obj.m_max_health = obj.m_health;
		}
	}

	// ==============================================================================================================
	public class NME_Structure : NME
	{
		// Vars (file globals in NME Structure.cpp)
		public static uint                  num_structure_types = 0;
		public static NME_Structure_Types[] structure_types     = null;

		public NME_Structure_Types m_sub_type;
		public int                 m_dir;
		public float               m_aim;
		public Timer               m_glow_timer = new Timer();

		public NME_Structure()
		{
			m_type       = O_NME_Structure;
			m_max_health =
			m_health     = 10.0f;

			m_shields    = 10.0f;
			m_size.x     = 1.0f / (float)(App.app.m_level.m_tos_h >> 2);
			m_size.y     = -1.0f;
			m_isize      = m_size;

			m_bonus      = B_Money;

			m_score      = 1000;
			m_value      = 400;

			m_sub_type = null;
			m_dir      = 0;
			m_aim      = 0.0f;

			m_glow_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Init()
		{
			CFile  f = new CFile();
			string line;
			uint   i;

			if( f.Load( "data/structures.csv" ) )
			{
				// Allocate required number
				num_structure_types = NMEUtil.Count_CSV_Records( f );
				structure_types     = new NME_Structure_Types[ num_structure_types ];
				for( i=0; i<num_structure_types; i++ )
					structure_types[ i ] = new NME_Structure_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( (uint)line.Length < 40 )
						continue;

					if(i < num_structure_types )
					{
						if( !structure_types[i].Load_Type( line ) )
						{
							App.Error( false, "Unable to load structure type " + i + "\n" );
						}

						i++;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static void Render_All( bool ground )
		{
			uint                idx, i;
			NME_Structure_Types obj;
			Sprite              spr;

			idx = ground ? 0u : 1u;

			for(i=0; i<num_structure_types; i++ )
			{
				obj = structure_types[ i ];
				spr = obj.m_gfx[ idx ];

				spr.Render( new v2d(0,0), new v2d(1,1), 0.0f, 0, S_Alpha|S_Filter|S_Clamp|S_Clear );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static NME_Structure_Types Find( string name )
		{
			uint fnd = NME_Structure.Find_Index( name );

			if( fnd != 0xffffffff )
			{
				return( structure_types[ fnd ] );
			}

			App.Error( false, "Invalid Structure Type: " + name );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// ORIGINAL BUG: the C++ casts each entry to NME_Mine_Types* to read m_name (works as both start with m_name)
		public static uint Find_Index( string name )
		{
			uint                i;
			NME_Structure_Types m;

			for( i=0; i<num_structure_types; i++ )
			{
				m = structure_types[ i ];

				if( (m != null) && (_strcmpi( name, m.m_name ) == 0) )
				{
					return( i );
				}
			}

			App.Error( false, "Invalid Structure Type: " + name );

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init( Object parent, string type, v2d pos, v2d size, uint id, float scale, uint drop_credits )
		{
			m_parent       = parent;
			m_gfx          = null;
			m_ipos         =
			m_pos          = pos;
			m_isize        =
			m_size         = size;
			m_id           = id;
			m_scale        = scale;
			m_drop_credits = drop_credits;

			NME_Structure_Types stype = NME_Structure.Find( type );

			stype.Apply( this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Setup( v2d p, v2d sz, TMX_Object_Ex obj )
		{
			// Tile centring
			p += (sz * 0.5f);

			// Aspect fix
			sz.y = -1;

			Init( null, obj.m_type, p, sz, obj.m_id, obj.m_scale, obj.m_drop_credits );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
		{
			App app = App.app;

			// Editor pause
			if( app.m_disable )
			{
				NME_OSP( tscale );
				return;
			}

			// Clipped by any parent?
			if( Clipped() )
			{
				m_clipped = true;
				return;
			}

			uint  n;
			v2d   d;
			float a, ad, aad, rate, br, r;

			if( m_gfx == null )
				return;

			m_vec  = m_pos - m_lpos;
			m_lpos = m_pos;

			Object_Update( tscale );
			m_osp += new v2d(0.5f,0.5f);

			// Off screen
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

			if( m_clipped )
				return;

			n = (uint)m_gfx.Get_Num_Cells() - (m_sub_type.m_destroyed_frames + m_sub_type.m_glow_frames);

			// Note: m_cell (s32) against n (u32) compares unsigned in the C++, kept with (uint) casts
			if( m_health > 0.0f )
			{
				if( m_timer.Expired() )
				{
					m_timer.Set_Seconds( m_sub_type.m_fps );

					switch( m_sub_type.m_mode )
					{
						case SM_Loop:
							if( (uint)(++m_cell) >= n )
								m_cell = 0;
							break;

						case SM_Bounce:
							m_cell += m_dir;

							// Top
							if( (uint)m_cell >= n )
							{
								m_cell = (int)(n-1);
								m_dir  = -1;
							}

							// Bottom
							if( m_cell < 0 )
							{
								m_cell = 1;
								m_dir  = 1;
							}
							break;

						case SM_Track:
							d    = app.m_player.m_pos - m_pos;
							a    = Wrap_Angle( -Calc_Angle( d.x, -d.y ) + D90 );
							ad   = Angle_Diff( a - m_rot, m_aim );
							aad  = Math.Abs( ad );
							rate = D4 * tscale;

							// Face direction
							if( aad < rate )
							{
								m_aim = -m_rot + a;
							}

							// Turn toward direction
							else
							{
								m_aim += ad > 0 ? rate : -rate;
								m_aim  = Wrap_Angle( m_aim );
							}

							br = (m_parent != null) ? m_parent.m_rot + m_irot : m_irot;
							r  = Wrap_Angle( (m_rot + m_aim) - (br + m_irot) );

							m_cell = (int)(n - (uint)(int)((Wrap_Angle(r-D90) / D360 ) * (float)n) - 1);
							break;
					}
				}
			}
			else
			{
				// Is there a damaged frame?
				if( m_sub_type.m_destroyed_frames > 0 )
					// Choose destroyed frame if unset
					if( (uint)m_cell <= n )
						m_cell = (int)(n + ((uint)rand() % m_sub_type.m_destroyed_frames));

				// Trigger explosions etc
				if( m_sub_type.m_extra_explosions )
				{
					if( m_timer.Expired() )
					{
						v2d       bv, ev;
						float     t, scl;
						GFX_Types ex, gl;

						ex  = (m_parent != null) ? GFX_Explosion : GFX_Explosion_Back;
						gl  = (m_parent != null) ? GFX_Glow      : GFX_Glow_Back;
						scl = m_scale * m_scale * m_scale * m_scale * m_scale;
						bv  = new v2d(-m_vec.x, m_vec.y) * 0.75f;

						ev = new v2d( 0, (m_size.x * 0.005f) );
						ev.Rotate( frand()*D360 );

						bv += ev;

						app.Add_Explosion( ex, gl, m_pos, bv, 2, new v2d(1.0f, 1.6f), 0.0f, 0.0025f*scl, new v2d(0.0001f, 0.0001f)*scl, new v2d(0.05f,-1), m_scale );

						t = 1.5f + frand( 0.5f, 6.5f);

						m_timer.Set_Seconds( t );

						m_glow_timer.Set_Seconds( 2.0f );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			// Clipped
			if( m_clipped )
				return;

			// Clipped assembly if any
			if( (m_parent != null) && m_parent.m_disable )
				return;

			int   f, e, nf;
			float t;
			RGBA  clr;

			if( m_gfx != null )
			{
				// Destroyed frame
				f = m_gfx.Add_Frame();
				m_gfx.Set_Frame( f, m_cell, m_osp, m_size, m_rot, m_colour, S_Centre );

				// Fade out glow
				nf = (int)m_sub_type.m_glow_frames;
				if( nf > 0 )
				{
					t = m_glow_timer.Percent_Remaining();
					if( t > 0.0f )
					{
						e = m_gfx.Get_Num_Cells();
						if( nf == 1 )
							e -= 1;
						else
							e -= (rand() % nf);

						f   = m_gfx.Add_Frame();
						clr = new RGBA(1,1,1,t);
						m_gfx.Set_Frame( f, e, m_osp, m_size, m_rot, clr, S_Centre );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
			App   app = App.app;
			float dam = Math.Abs(z.m_damage);
			float oh  = m_health;
			v2d   vec = new v2d( -m_vec.x, m_vec.y );

			GFX_Types ex = (m_parent != null) ? GFX_Explosion : GFX_Explosion_Back;
			GFX_Types sh = (m_parent != null) ? GFX_Shield    : GFX_Shield_Back;
			GFX_Types gl = (m_parent != null) ? GFX_Glow      : GFX_Glow_Back;

			if( m_shields > 0.0f )
			{
				m_shields -= dam;

				if( m_shields < 0.0f )
					m_shields = 0.0f;

				app.m_shields.Add( sh, 0.35f, this );
				app.m_explosions.Add( ex, gl, 0.01f, z.m_pos, new v2d(0.025f,-1), vec, m_scale );
			}
			else
			{
				m_health -= dam;

				if( m_health <= 0.0f )
					Kill();
				else
					app.m_explosions.Add( ex, gl, 0.01f, z.m_pos, new v2d(0.025f,-1), (z.m_vec * -0.125f), m_scale );
			}

			z.Destroy( oh, false, m_vec );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Structure\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override uint Get_Value()
		{
			return( m_sub_type.m_value );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			App app = App.app;

			GFX_Types ex = (m_parent != null) ? GFX_Explosion : GFX_Explosion_Back;
			GFX_Types sh = (m_parent != null) ? GFX_Shield    : GFX_Shield_Back;
			GFX_Types gl = (m_parent != null) ? GFX_Glow      : GFX_Glow_Back;

			m_health = 0.0f;

			// Inform parent about demise
			Inform_All();

			// Update exit critea incase it is depending on this object
			app.m_level.Exit_ID_Check( (int)m_id );

			app.Add_Bonus_Cash( m_pos, m_value );
			app.Add_Score( m_score );

			app.Play_Explosion( 1.0f );
			if( m_sub_type.m_power_source )
			{
				app.Play( SFX_Boom_Reactor, 1.0f );
				app.Shake_Camera( 1.0f, new v2d(0.0125f, 0.025f) );
				app.Add_Explosion( ex, gl, m_pos, -m_vec,  3, new v2d(2.2f, 3.2f), m_size.x*2.2f,  0.0f,  new v2d(0.00025f, 0.0003125f), new v2d(0.125f,-1), m_scale );
				app.Add_Explosion( ex, gl, m_pos, -m_vec, 10, new v2d(1.2f, 1.8f), 0.0f,           0.06f, new v2d(0.001f,   0.0025f),    new v2d(0.08f,-1), m_scale );
			}
			else
			{
				app.Play_Explosion( 1.0f );
				app.Add_Explosion( ex, gl, m_pos, -m_vec, 2, new v2d(2.2f, 3.2f), m_size.x*1.1f,  0.0f,  new v2d(0.00025f, 0.0003125f), new v2d(0.125f,-1), m_scale );
				app.Add_Explosion( ex, gl, m_pos, -m_vec, 6, new v2d(1.2f, 1.8f), 0.0f,           0.03f, new v2d(0.001f,   0.0025f),    new v2d(0.08f,-1), m_scale );
			}

			app.m_smoke.Add_Emitter( 0.25f, this );

			Drop_Credits();
		}
	}
}
