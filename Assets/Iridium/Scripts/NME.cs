// --------------------------------------------------------------------------------------------------------------
// Port of NME.h / NME.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME base class and overall controller
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.SFX_Types;
using static Iridium.Silo_Type;

namespace Iridium
{
	// ==============================================================================================================
	// Globals from NME.cpp
	// ==============================================================================================================
	public static class NMEUtil
	{
		// ----------------------------------------------------------------------------------------------------------
		public static uint Get_Line( CFile f, out string buf, uint size )
		{
			uint l;

			do
			{
				l = f.Get_Line( out buf, size );
			}
			while( (l > 0) && (buf.Length >= 2) && (buf[0] == '/') && (buf[1] == '/') );

			return( l );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Convert a TMX poly into a spline
		public static float Smooth_Spline( Spline2 os, Spline2 ns, bool looped )
		{
			float p, spos, slen, step, r, len;
			uint  cnt;
			v2d   lp, cp, d, t, u, v, w;

			lp = cp = new v2d(0,0);

			// Scan spline to find a true length
			os.Get_Position_Linear( 0.0f, ref lp );
			step = 1.0f / 1000.0f;
			len  = 0.0f;
			p    = step;

			while( p < os.m_length )
			{
				os.Get_Position_Linear( p, ref cp );

				d    = cp - lp;
				r    = d.Magnitude();
				len += r;
				p   += step;
				lp   = cp;
			}

			// Setup calculation
			step = 1.0f / (len * 10.0f);
			slen = 0.02f;
			cnt  = 1;
			p    = step;

			// Add first true point
			os.Get_Position_Linear( 0.0f, ref lp );
			ns.Add_End( lp );

			// Scan allong using true distance measure to find more even spline
			p    = step;
			spos = 0.0f;

			while( p <= 1.0f )
			{
				os.Get_Position_Linear( p, ref cp );

				d     = cp - lp;
				r     = d.Magnitude();
				spos += r;

				if( spos >= slen )
				{
					cnt++;

					ns.Add_End( cp );
					spos -= slen;
				}

				p  += step;
				lp  = cp;
			}

			// Add end point
			os.Get_Position_Linear( 1.0f, ref cp );
			ns.Add_End( cp );

			// Looped - add adjusted start points
			if( looped )
			{
				ns.Get( 1,     out t );
				ns.Get( cnt-2, out u );

				// Start
				ns.Add_Start( u );

				// End
				ns.Add_End( t );
			}

			// Recalcualte linear start / end points
			else
			{
				ns.Get( 0,     out t );
				ns.Get( 1,     out u );
				ns.Get( cnt-2, out v );
				ns.Get( cnt-1, out w );

				// Start
				cp  = t - (u - t);
				ns.Add_Start( cp );

				// End
				cp  = w - (v - w);
				ns.Add_End( cp );
			}

			ns.Update();

			return( len );
		}

		// ----------------------------------------------------------------------------------------------------------
		public static float Make_Spline( Poly src, bool loop, Spline2 spline, ref float unit, bool reverse )
		{
			v2d     t, u, v, w;
			v2d     p;
			uint    i;
			float   slen;
			Spline2 tmp = new Spline2();

			// Clear old if any
			spline.Free();

			// Simply add poly points to spline
			for( i=0; i<src.m_count; i++ )
			{
				p = src.Get_Point_XZ( i ) / (float)App.app.m_level.m_pos_h;

				if( reverse )
					tmp.Add_Start( p );
				else
					tmp.Add_End( p );
			}

			// Looped - add adjusted start points
			uint cnt = src.m_count;

			if( loop )
			{
				tmp.Get( 1,     out t );
				tmp.Get( cnt-2, out u );

				// Start
				tmp.Add_Start( u );

				// End
				tmp.Add_End( t );
			}

			// Recalcualte linear start / end points
			else
			{
				tmp.Get( 0,     out t );
				tmp.Get( 1,     out u );
				tmp.Get( cnt-2, out v );
				tmp.Get( cnt-1, out w );

				// Start
				p  = t - (u - t);
				tmp.Add_Start( p );

				// End
				p  = w - (v - w);
				tmp.Add_End( p );
			}

			tmp.Update();

			unit = (1.0f / tmp.m_length) / 20.0f;

			// Extra smooth
			slen = Smooth_Spline( tmp, spline, loop );
			return( slen );
		}

		// ----------------------------------------------------------------------------------------------------------
		public static uint Count_CSV_Records( CFile f )
		{
			string line;
			uint   cnt = 0;

			// Skip header line
			f.Set_Position( 0 );
			f.Get_Line( out line, 256 );

			// Count number of elelemts
			cnt = 0;

			while( f.Get_Line( out line, 256 ) != 0 )
			{
				if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
					continue;

				if( line.Length < 40 )
					continue;

				cnt++;
			}

			return( cnt );
		}
	}

	// ==============================================================================================================
	// NME Base class
	// ==============================================================================================================
	public class NME : Object
	{
		public uint  m_score;
		public uint  m_value;
		public float m_fire_rate,
		             m_health,
		             m_max_health,
		             m_shields,
		             m_col_rad;
		public v2d   m_path,
		             m_acc,
		             m_lpos,
		             m_vec;
		public BType m_bonus;

		public NME()
		{
			m_type        = O_Invalid;

			m_score       = 100;
			m_value       = 0;
			m_isize       =
			m_size        = new v2d( 0.0333f, -1.0f );
			m_path        =
			m_acc         = new v2d( 0.0f, 0.0f );
			m_max_health  =
			m_health      = 0.0f;
			m_shields     = 0.0f;
			m_col_rad     = 1.0f / 32.0f;
			m_fire_rate   = 0.1f;
			m_bonus       = B_Unknown;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override bool Colide( Object o )
		{
			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Update position and on screen location
		public override void Update( float tscale )
		{
			NME_OSP( tscale );

			// Off screen
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

			if( m_clipped )
				return;

			if( m_anims != null )
				m_anims.Update( tscale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			Drop_Credits();

			m_health = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Damage( float amount )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Damage( Zap z )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Offset( v2d off, float zr )
		{
			if( zr == 0.0f )
			{
				m_pos = m_ipos + off;
			}
			else
			{
				v2d o = m_ipos;
				o.Rotate(-zr);
				m_pos = o + off;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void OSP( float tscale )
		{
			NME_OSP( tscale );
		}

		// Non virtual Object::Update (the C++ calls Object::Update explicitly from derived classes)
		protected void Object_Update( float tscale )
		{
			base.Update( tscale );
		}

		// Non virtual NME::OSP (the C++ calls NME::OSP explicitly)
		protected void NME_OSP( float tscale )
		{
			base.Update( tscale );

			m_osp += new v2d(0.5f,0.5f);
		}

		// Non virtual NME::Update (the C++ calls NME::Update explicitly from derived classes)
		protected void NME_Update( float tscale )
		{
			NME_OSP( tscale );

			// Off screen
			m_clipped = App.Clip_Screen( m_osp, new v2d(m_size.x, m_size.x) );

			if( m_clipped )
				return;

			if( m_anims != null )
				m_anims.Update( tscale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Enemy\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override uint Get_Value()
		{
			return( m_value );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual bool Wall_Bounce( float tscale, ref float damage )
		{
			App app = App.app;
			v2d vec = m_vec * tscale;

			// Dont bother checking for a collion and move as normal
			if( app.m_level.Check_Coll_NME( m_pos ) == 0xffffffff )
			{
				m_pos += vec;
			}
			// Check for wall collion
			else
			{
				// Bounce off wall?
				if( app.m_coll.Collide( ref m_pos, ref vec, ref damage, true ) )
				{
					vec *= 0.5f;
					m_vec = vec / tscale;

					return( true );
				}
				// Move normally
				else
				{
					m_pos += vec;
				}
			}

			return( false );
		}
	}

	// ==============================================================================================================
	// Handles NME spawning and overal level completion status
	// ==============================================================================================================
	public class NME_Handler
	{
		public const int MAX_Paths = 256;

		public NME[]                m_nme = new NME[ MAX_NME ];

		public uint                 m_num_nme_craft_types;
		public NME_Craft_Types[]    m_craft_types;

		public uint                 m_num_turret_types;
		public NME_Turret_Types[]   m_turret_types;

		public uint                 m_num_launcher_types;
		public NME_Launcher_Types[] m_launcher_types;

		public uint                 m_num_mine_types;
		public NME_Mine_Types[]     m_mine_types;

		public uint                 m_num_greeble_types;
		public float[]              m_greeble_health;

		public uint                 m_num_rocket_types;
		public NME_Rocket_Types[]   m_rocket_types;

		public NME_Formations       m_formation = new NME_Formations();

		public float  m_freq;
		public Timer  m_refresh = new Timer();
		public uint   m_max_path;
		public float  m_barrier_vol,     m_barrier_last,     m_barrier_val;
		public float  m_engine_vol,      m_engine_last,      m_engine_val;
		public float  m_homing_mine_vol, m_homing_mine_last, m_homing_mine_val;

		public NME_Handler()
		{
			uint i;

			for( i=0; i<MAX_NME; i++ )
				m_nme[ i ] = null;

			m_num_nme_craft_types = 0;
			m_craft_types         = null;

			m_num_turret_types  = 0;
			m_turret_types      = null;

			m_num_launcher_types  = 0;
			m_launcher_types      = null;

			m_num_mine_types  = 0;
			m_mine_types      = null;

			m_freq = 0.0f;
			m_refresh.Reset();
			m_max_path = 0;

			m_barrier_vol      =
			m_barrier_val      =
			m_barrier_last     =
			m_engine_vol       =
			m_engine_val       =
			m_engine_last      =
			m_homing_mine_vol  =
			m_homing_mine_val  =
			m_homing_mine_last =  0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// First char of a C string: an empty string reads as the terminating '\0' like the C++ char buffer
		static char P0( string s )
		{
			return( string.IsNullOrEmpty( s ) ? '\0' : s[0] );
		}

		public void Init()
		{
			CFile  f = new CFile();
			string line;
			uint   i;

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/Craft.csv" ) )
			{
				// Allocate required number
				m_num_nme_craft_types = NMEUtil.Count_CSV_Records( f );
				m_craft_types         = new NME_Craft_Types[ m_num_nme_craft_types ];
				for( i=0; i<m_num_nme_craft_types; i++ )
					m_craft_types[ i ] = new NME_Craft_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_nme_craft_types )
					{
						if( !m_craft_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load craft type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/turrets.csv" ) )
			{
				// Allocate required number
				m_num_turret_types = NMEUtil.Count_CSV_Records( f );
				m_turret_types = new NME_Turret_Types[ m_num_turret_types ];
				for( i=0; i<m_num_turret_types; i++ )
					m_turret_types[ i ] = new NME_Turret_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_turret_types )
					{
						if( !m_turret_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load turret type " + i + "\n" );

						i++;
					}
				}
			}


			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/launchers.csv" ) )
			{
				// Allocate required number
				m_num_launcher_types = NMEUtil.Count_CSV_Records( f );
				m_launcher_types     = new NME_Launcher_Types[ m_num_launcher_types ];
				for( i=0; i<m_num_launcher_types; i++ )
					m_launcher_types[ i ] = new NME_Launcher_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_launcher_types )
					{
						if( !m_launcher_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load launcher type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/mines.csv" ) )
			{
				// Allocate required number
				m_num_mine_types = NMEUtil.Count_CSV_Records( f );
				m_mine_types     = new NME_Mine_Types[ m_num_mine_types ];
				for( i=0; i<m_num_mine_types; i++ )
					m_mine_types[ i ] = new NME_Mine_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_mine_types )
					{
						if( !m_mine_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load mine type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/rockets.csv" ) )
			{
				// Allocate required number
				m_num_rocket_types = NMEUtil.Count_CSV_Records( f );
				m_rocket_types     = new NME_Rocket_Types[ m_num_rocket_types ];
				for( i=0; i<m_num_rocket_types; i++ )
					m_rocket_types[ i ] = new NME_Rocket_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_rocket_types )
					{
						if( !m_rocket_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load rocket type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/greeble.txt") )
			{
				string param = "";
				uint   l, pl = 0;

				// ORIGINAL BUG: none of these loops break once a valid value is found, so they read to the end of
				// the file and every value comes from the last line. Also (param[0] == '/') is tested twice.
				// With the shipped greeble.txt the last line is only tabs, so param is empty, atoi gives 0 and there are
				// no greeble types (every greeble keeps its constructor health of 0.5).
				while( f.Get_Line( out line, 256 ) != 0 )
				{
					l  = (uint)line.Length;
					pl = CFile.Get_String( line, l, 0, out param, 128, CF_Mode.CFM_Standard );

					if( pl == 0 )
						continue;

					if( pl > 2 )
					{
						if( (P0( param ) == '/') && (P0( param ) == '/') )
							continue;
					}
				}

				if( pl == 0 )
					App.Error( true, "Failed to find greeble count\n" );

				m_num_greeble_types = (uint)atoi( param );
				m_greeble_health    = new float [ m_num_greeble_types  ];

				for( i=0; i<m_num_greeble_types; i++ )
				{
					// default value
					m_greeble_health[ i ] = 0.5f;

					// Find valid string
					while( f.Get_Line( out line, 256 ) != 0 )
					{
						l  = (uint)line.Length;
						pl = CFile.Get_String( line, l, 0, out param, 128, CF_Mode.CFM_Standard );

						if( pl == 0 )
							continue;

						if( pl > 2 )
						{
							if( (P0( param ) == '/') && (P0( param ) == '/') )
								continue;
						}
					}

					if( pl == 0 )
						App.Error( true, "Failed to find greeble count\n" );

					// Read health
					m_greeble_health[ i ] = (float)atof( param );
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			m_formation.Load();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add( NME nme )
		{
			for( uint i=0; i<MAX_NME; i++ )
			{
				if( m_nme[ i ] == null )
				{
					m_nme[ i ] = nme;
					break;
				}
			}

			App.app.Add_Object( nme );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Remove( Object nme )
		{
			if( nme != null )
			{
				// Remove local lookup
				for( uint i=0; i<MAX_NME; i++ )
				{
					if( m_nme[ i ] == nme )
					{
						App.app.m_smoke.Remove_Emitter( nme );

						m_nme[ i ] = null;
					}
				}

				nme.Inform_All();

				// flag system removal
				nme.m_remove = true;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			// Free memory
			App.app.Clear_Objects();

			// Clear pointers
			for( uint i=0; i<MAX_NME; i++ )
				m_nme[ i ] = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Looped_SFX( ref float vol, ref float val, ref float last, SFX_Types sample )
		{
			App   app = App.app;
			SFX   snd;
			float dif, vscale, volume;

			snd = app.m_sounds.m_sfx[ (int)sample ];

			if( snd != null )
			{
				if( val > 1.0f )
					val = 1.0f;

				if( val > vol )
				{
					vol = val;
				}
				else
				{
					vscale = 0.01f * app.m_jwin.Get_Time_Scale();

					if( vol > vscale )
						vol -= vscale;
					else
						vol = 0.0f;
				}

				if( vol > 0.0f )
				{
					volume = vol * app.m_sfx_volume_scale;

					if( !snd.Playing( 0 ) )
					{
						snd.Loop( 0.0f, 0 );
						snd.Set_Volume( volume, 0 );
					}
					else
					{
						dif = volume - last;

						if( Math.Abs( dif ) > 0.05f )
						{
							snd.Set_Volume( volume, 0 );
							last = volume;
						}
					}
				}
				else
				{
					snd.Stop( 0 );
				}
			}

			val  = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			Update_Looped_SFX( ref m_barrier_vol,     ref m_barrier_val,     ref m_barrier_last,     SFX_NME_Barrier     );
			Update_Looped_SFX( ref m_engine_vol,      ref m_engine_val,      ref m_engine_last,      SFX_NME_Engine      );
			Update_Looped_SFX( ref m_homing_mine_vol, ref m_homing_mine_val, ref m_homing_mine_last, SFX_NME_Homing_Mine );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( string filename )
		{
			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup()
		{
			App     app = App.app;
			uint    o;
			string  lname;

			Clear();

			m_freq = 0.5f;
			m_refresh.Set_Seconds( m_freq );

			m_max_path = 0;

			TMX_Map              tmx;
			NME_Launcher         launcher;
			NME_Turret           turret;
			NME_Engine           engine;
			NME_Pusher           pusher;
			NME_Silo             silo;
			NME_Path             path;
			NME_Laser_Wall       wall;
			NME_Mine             mine;
			NME_Greeble          greeble;
			NME_Asm              assembly;
			NME_Asteroid_Spawner asteroids;
			NME_Structure        structure;
			NME_Rocket           rocket;

			float aspect = app.m_jwin.Get_Viewport(0xffffffff).Get_Aspect();

			tmx   = app.m_level.m_tmx;
			lname = app.m_level.m_tmx.m_filename;

			if( tmx.m_num_olayers > 0 )
			{
				TMX_Object_Ex obj;
				v2d           p, sz;
				float         s;

				for( o=0; o<tmx.m_num_olayers; o++ )
				{
					obj = (TMX_Object_Ex)tmx.m_olayers[ o ].m_objects;

					while( obj != null )
					{
						if( obj.m_name != null )
						{
							// Tile index
							s = (float)app.m_level.m_tile_pixel_width;
							p = obj.m_pos / s;

							// Tile position
							p *= app.m_level.m_tile_width;

							// Map is shifted instead of the objects as of 15/5/20

							// Tile size
							sz  = obj.m_size / s;
							sz *= app.m_level.m_tile_width;

							if( _strcmpi( obj.m_name, "Launcher") == 0 )
							{
								launcher = new NME_Launcher();

								if( launcher.Setup( p, sz, obj ) )
									Add( launcher );
							}
							else if( _strcmpi( obj.m_name, "Turret") == 0 )
							{
								turret = new NME_Turret();

								if( turret.Setup( p, sz, obj ) )
									Add( turret );
							}

							else if( _strcmpi( obj.m_name, "Mine") == 0 )
							{
								mine = new NME_Mine();

								if( mine.Setup( p, obj ) )
									Add( mine );
							}
							else if( _strcmpi( obj.m_name, "Engine") == 0 )
							{
								engine = new NME_Engine();

								if( engine.Setup( p, sz, obj ) )
									Add( engine );
							}
							else if( _strcmpi( obj.m_name, "Pusher") == 0 )
							{
								pusher = new NME_Pusher();

								if( pusher.Setup( p, sz, obj ) )
									Add( pusher );
							}
							else if( _strcmpi( obj.m_name, "Silo_Launcher") == 0 )
							{
								silo = new NME_Silo();

								if( silo.Setup( ST_Homer, p, sz, obj ) )
									Add( silo );
							}
							else if( _strcmpi( obj.m_name, "Silo_Turret") == 0 )
							{
								silo = new NME_Silo();

								if( silo.Setup( ST_Turret, p, sz, obj ) )
									Add( silo );
							}
							else if( _strcmpi( obj.m_name, "Silo_Mine") == 0 )
							{
								silo = new NME_Silo();

								if( silo.Setup( ST_Mine, p, sz, obj ) )
									Add( silo );
							}
							else if( _strcmpi( obj.m_name, "Silo_Rocket") == 0 )
							{
								silo = new NME_Silo();

								if( silo.Setup( ST_Rocket, p, sz, obj ) )
									Add( silo );
							}
							else if( _strcmpi( obj.m_name, "Path") == 0 )
							{
								path = new NME_Path();

								if( path.Setup( obj ) )
									Add( path );
							}
							else if( _strcmpi( obj.m_name, "Formation") == 0 )
							{
								path = new NME_Path();

								if( path.Setup_Formation( obj ) )
									Add( path );
							}
							else if( _strcmpi( obj.m_name, "Laser_Wall") == 0 )
							{
								wall = new NME_Laser_Wall();

								if( wall.Setup( obj ) )
									Add( wall );
							}

							else if( _strcmpi( obj.m_name, "Greeble") == 0 )
							{
								greeble = new NME_Greeble();

								if( greeble.Setup( p, sz, obj ) )
									Add( greeble );
							}

							else if( _strcmpi( obj.m_name, "Assembly") == 0 )
							{
								assembly = new NME_Asm();

								if( assembly.Setup( obj ) )
									Add( assembly );
							}

							else if( _strcmpi( obj.m_name, "Asteroids") == 0 )
							{
								asteroids = new NME_Asteroid_Spawner();

								if( asteroids.Setup( obj ) )
									Add( asteroids );
							}
							else if( _strcmpi( obj.m_name, "Radar") == 0 )
							{
								p += (sz * 0.5f);
								sz.y = -1;
								structure = new NME_Structure();
								structure.Init( null, "Radar", p, sz, obj.m_id, obj.m_scale, obj.m_drop_credits );
								Add( structure );
							}
							else if( _strcmpi( obj.m_name, "Reactor") == 0 )
							{
								p += (sz * 0.5f);
								sz.y = -1;
								structure = new NME_Structure();
								structure.Init( null, "Reactor", p, sz, obj.m_id, obj.m_scale, obj.m_drop_credits );
								Add( structure );
							}
							else if( _strcmpi( obj.m_name, "Structure") == 0 )
							{
								structure = new NME_Structure();

								if( structure.Setup( p, sz, obj ) )
									Add( structure );
							}
							else if( _strcmpi( obj.m_name, "Rocket") == 0 )
							{
								rocket = new NME_Rocket();

								if( rocket.Setup( p, sz, obj ) )
									Add( rocket );
							}
						}

						obj = (TMX_Object_Ex)obj.m_next;
					}
				}
			}

			app.m_level.m_current.Cache();

			for( uint i=0; i<MAX_NME; i++ )
				if( m_nme[ i ] != null )
					m_nme[ i ].Find_Refs();
		}

		// ==========================================================================================================
		public NME_Craft_Types Find_Craft( string name )
		{
			uint            i;
			NME_Craft_Types t;

			for( i=0; i<m_num_nme_craft_types; i++ )
			{
				t = m_craft_types[ i ];

				if( (t != null) && (_strcmpi( name, t.m_name ) == 0) )
				{
					return( t );
				}
			}

			App.Log( "Invalid Craft Type: " + name );

			return( null );
		}

		// ==========================================================================================================
		public NME_Turret_Types Find_Turret( string name )
		{
			string buf;

			CFile.Get_String( name, (uint)name.Length, 0, out buf, 256, CF_Mode.CFM_Standard );
			uint fnd = Find_Turret_Index( buf );

			if( fnd != 0xffffffff )
			{
				return( m_turret_types[ fnd ] );
			}

			App.Error( false, "Invalid Turret Type: " + name );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Find_Turret_Index( string name )
		{
			uint             i;
			NME_Turret_Types t;
			string           buf;

			CFile.Get_String( name, (uint)name.Length, 0, out buf, 256, CF_Mode.CFM_Standard );

			for( i=0; i<m_num_turret_types; i++ )
			{
				t = m_turret_types[ i ];

				if( (t != null) && (_strcmpi( buf, t.m_name ) == 0) )
				{
					return( i );
				}
			}

			App.Error( false, "Invalid Turret Type: " + name );

			return( 0xffffffff );
		}

		// ==========================================================================================================
		public NME_Launcher_Types Find_Launcher( string name )
		{
			uint fnd = Find_Launcher_Index( name );

			if( fnd != 0xffffffff )
			{
				return( m_launcher_types[ fnd ] );
			}

			App.Error( false, "Invalid Launcher Type: " + name );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Find_Launcher_Index( string name )
		{
			uint               i;
			NME_Launcher_Types l;

			for( i=0; i<m_num_launcher_types; i++ )
			{
				l = m_launcher_types[ i ];

				if( (l != null) && (_strcmpi( name, l.m_name ) == 0) )
				{
					return( i );
				}
			}

			App.Error( false, "Invalid Launcher Type: " + name );

			return( 0xffffffff );
		}

		// ==========================================================================================================
		public NME_Mine_Types Find_Mine( string name )
		{
			uint fnd = Find_Mine_Index( name );

			if( fnd != 0xffffffff )
			{
				return( m_mine_types[ fnd ] );
			}

			App.Error( false, "Invalid Mine Type: " + name );

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Find_Mine_Index( string name )
		{
			uint           i;
			NME_Mine_Types m;

			for( i=0; i<m_num_mine_types; i++ )
			{
				m = m_mine_types[ i ];

				if( (m != null) && (_strcmpi( name, m.m_name ) == 0) )
				{
					return( i );
				}
			}

			App.Error( false, "Invalid Mine Type: " + name );

			return( 0xffffffff );
		}

		// ==========================================================================================================
		public NME_Rocket_Types Find_Rocket( string name )
		{
			uint fnd = Find_Rocket_Index( name );

			if( fnd != 0xffffffff )
			{
				return( m_rocket_types[ fnd ] );
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Find_Rocket_Index( string name )
		{
			uint             i;
			NME_Rocket_Types r;

			for( i=0; i<m_num_rocket_types; i++ )
			{
				r = m_rocket_types[ i ];

				if( (r != null) && (_strcmpi( name, r.m_name ) == 0) )
				{
					return( i );
				}
			}

			App.Error( false, "Invalid Rocket Type: " + name );

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Pause()
		{
			uint i;
			NME  n;

			for( i=0; i<MAX_NME; i++ )
			{
				n = m_nme[ i ];

				if( n != null )
					n.Pause();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resume()
		{
			uint i;
			NME  n;

			for( i=0; i<MAX_NME; i++ )
			{
				n = m_nme[ i ];

				if( n != null )
					n.Resume();
			}
		}
	}
}
