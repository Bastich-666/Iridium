// --------------------------------------------------------------------------------------------------------------
// Port of NME Assembly.h / NME Assembly.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Assemblies / Multi part NME ship control
//
// Notes:
//   - NME_Asm_Object declares its own m_parent (an NME_Asm_Object) that hides Object::m_parent, exactly as the
//     C++ does. Object::m_parent of an assembly object stays null; the attached systems point at the assembly
//     object through Object::m_parent.
//   - NME_Asm declares its own m_size (the flat list count) that hides Object::m_size, as the C++ does.
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.GFX_Types;
using static Iridium.GMode;
using static Iridium.AppDefs;
using static Iridium.NME_AMode;

namespace Iridium
{
	// ==============================================================================================================
	// Tokens
	// ==============================================================================================================
	public static class NSM
	{
		public const uint NSM_comment_begin = 0;
		public const uint NSM_comment_end   = 1;
		public const uint NSM_block_begin   = 2;
		public const uint NSM_block_end     = 3;

		public const uint NSM_name          = 4;
		public const uint NSM_num_levels    = 5;
		public const uint NSM_part          = 6;
		public const uint NSM_clip_range    = 7;
		public const uint NSM_damage        = 8;
		public const uint NSM_break         = 9;
		public const uint NSM_Explode       = 10;
		public const uint NSM_hidden_by     = 11;
		public const uint NSM_num_objects   = 12;
		public const uint NSM_num_parts     = 13;
		public const uint NSM_object        = 14;
		public const uint NSM_child         = 15;
		public const uint NSM_parent        = 16;
		public const uint NSM_spridx        = 17;
		public const uint NSM_scale         = 18;
		public const uint NSM_spline        = 19;
		public const uint NSM_facing        = 20;
		public const uint NSM_angle         = 21;
		public const uint NSM_offset        = 22;
		public const uint NSM_size          = 23;
		public const uint NSM_spin          = 24;
		public const uint MSM_relative      = 25;
		public const uint NSM_attach        = 26;

		public static uint    no_name_counter = 0;
		public static IOToken nsm_tokens      = Make_Tokens();

		static IOToken Make_Tokens()
		{
			IOToken t = new IOToken();

			new IOTokenData( t, "/*",           NSM_comment_begin );
			new IOTokenData( t, "*/",           NSM_comment_end   );
			new IOTokenData( t, "{",            NSM_block_begin   );
			new IOTokenData( t, "}",            NSM_block_end     );

			new IOTokenData( t, "name",         NSM_name          );
			new IOTokenData( t, "num_levels",   NSM_num_levels    );
			new IOTokenData( t, "part",         NSM_part          );
			new IOTokenData( t, "clip_range",   NSM_clip_range    );

			new IOTokenData( t, "damage",       NSM_damage        );
			new IOTokenData( t, "break",        NSM_break         );
			new IOTokenData( t, "explode",      NSM_Explode       );
			new IOTokenData( t, "hidden_by",    NSM_hidden_by     );
			new IOTokenData( t, "num_objects",  NSM_num_objects   );
			new IOTokenData( t, "num_parts",    NSM_num_parts     );
			new IOTokenData( t, "object",       NSM_object        );
			new IOTokenData( t, "child",        NSM_child         );
			new IOTokenData( t, "parent",       NSM_parent        );
			new IOTokenData( t, "spridx",       NSM_spridx        );
			new IOTokenData( t, "scale",        NSM_scale         );
			new IOTokenData( t, "spline",       NSM_spline        );
			new IOTokenData( t, "facing",       NSM_facing        );
			new IOTokenData( t, "angle",        NSM_angle         );
			new IOTokenData( t, "offset",       NSM_offset        );
			new IOTokenData( t, "size",         NSM_size          );
			new IOTokenData( t, "spin",         NSM_spin          );
			new IOTokenData( t, "relative",     MSM_relative      );
			new IOTokenData( t, "attach",       NSM_attach        );

			return( t );
		}

		// (buf[0] == '/') && (buf[1] == '/') on a C string
		public static bool Is_Comment( string buf )
		{
			return( (buf != null) && (buf.Length >= 2) && (buf[0] == '/') && (buf[1] == '/') );
		}

		// buf[ index ] on a C string ('\0' past the end)
		public static char Ch( string buf, int index )
		{
			if( (buf == null) || (index >= buf.Length) )
				return( '\0' );

			return( buf[ index ] );
		}

		// (char*)&buf[ 1 ]
		public static string Tail( string buf )
		{
			if( (buf == null) || (buf.Length < 1) )
				return( "" );

			return( buf.Substring( 1 ) );
		}
	}

	// ==============================================================================================================
	// ==============================================================================================================
	public class NME_Asm_Link
	{
		public const int MAX_ALINK = 64;

		public uint             m_count;

		public string[]         m_name  = new string        [ MAX_ALINK ];
		public int[]            m_index = new int           [ MAX_ALINK ];
		public NME_Asm_Object[] m_link  = new NME_Asm_Object[ MAX_ALINK ];

		public NME_Asm_Link()
		{
			m_count = 0;

			for( uint i=0; i<MAX_ALINK; i++ )
			{
				m_name  [ i ] = null;
				m_index [ i ] = -1;
				m_link  [ i ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add( string child )
		{
			if( m_count < MAX_ALINK )
			{
				m_name [ m_count++ ] = child;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public NME_Asm_Object Get( uint index )
		{
			if( index < m_count )
			{
				return( m_link[ index ] );
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load( string line )
		{
			string buf;
			uint   l;

			l = (uint)line.Length;

			CFile.Get_String( line, l, 0, out buf, 256, CF_Mode.CFM_Standard );
			m_name[ m_count ] = buf;

			if( CFile.Get_String( line, l, 1, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
				m_index[ m_count ] = (int)atoi( buf );

			// NOTE: no MAX_ALINK bounds check, as the original
			m_count++;
		}

		// Refactor Phase 4a: a line from the assembly prefab (index -1 when the line gave none, as Load leaves it)
		public void Load( Asm_Link link )
		{
			m_name [ m_count ] = link.m_name;
			m_index[ m_count ] = link.m_index;

			// NOTE: no MAX_ALINK bounds check, as the original (Import Assemblies refuses more)
			m_count++;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resolve( NME_Asm assembly, bool critical )
		{
			uint           i;
			NME_Asm_Object ao;

			for( i=0; i<m_count; i++ )
			{
				ao = m_link[i] = assembly.Find_Object( m_name[i] );

//				if( critical )
//					if( ao )
//						if( m_index[i] < ao->m_num_systems )
//							ao->m_systems[ m_index[i] ]->m_critical = true;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Level( uint lvls )
		{
			uint l,r;

			l = 0;

			for( uint i=0; i<m_count; i++ )
			{
				if( m_link[i] != null )
				{
					if( (m_link[i].m_type != O_NME_Engine) && (m_link[i].m_type != O_NME_Pusher) )
						if( m_link[ i ].m_dlvl > 0 )
							l += (m_link[ i ].m_dlvl-1);
				}
				else
				{
					l += lvls-1;
				}
			}

			if( m_count > 0 )
				r = (uint)( (float)l / (float)m_count );
			else
				r = 0;

			return( r );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Break( float threshold )
		{
			float          e, c, r;
			NME_Asm_Object obj;
			NME            nme;

			e = 0.0f;
			c = 0.0f;

			for( uint i=0; i<m_count; i++ )
			{
				obj = m_link[ i ];

				if( obj != null )
				{
					// s32 vs u32 compare in the C++: an index of -1 becomes 0xffffffff and never passes
					if( unchecked((uint)m_index[ i ]) < obj.m_num_systems )
					{
						nme = (NME)obj.m_systems[ m_index[ i ] ];

						e += nme.m_health;
						c += nme.m_max_health;
					}
				}
			}

			if( c > 0.0f)
				r = e / c;
			else
				r = 0.0f;

			if( r < threshold )
				return( true );

			return( false );
		}
	}

	// ==============================================================================================================
	// ==============================================================================================================
	public class NME_Asm_Object : NME
	{
		public new NME_Asm_Object m_parent;			// Parent object

		public NME_Asm_Link    m_damage = new NME_Asm_Link();	// Objets that determine the damage level

		public uint            m_dlvl;				// current damage level (output)
		public v2d             m_offset;			// Local / Initial offset
		public float           m_angle;				// Local / Initial angle
		public float           m_spin;				// Auto rotate rate
		public bool            m_relative;			// Relative or Absolute angle relative to parent
		public float           m_initial_pwr;		// Initial engine power

		public v2d             m_com_offset;		// Combined position of hierarchy
		public float           m_com_rot;			// Combined rotation of hierarchy

		public float           m_efficiency;		// Percentage of total   (output)

		public uint            m_num_systems;		// System attached
		public Object[]        m_systems;			//
		public float           m_max_sys_health;	// Maximum systems health
		public float           m_sys_health;		// Systems health

		public NME_Asm         m_assembly;			// Controlling asembly
		public NME_Asm_Part    m_part;				// Controlling part

		public string          m_hidden_by;			// Text name of object hiding this one
		public NME_Asm_Object  m_hidden_by_obj;		// Local pointer to object

		public bool            m_exploded;

		public NME_Asm_Object()
		{
			m_type          = O_NME_Asm_Object;
			m_name          = null;
			m_parent        = null;
			m_dlvl          = 0;
			m_offset        = new v2d(0,0);
			m_angle         = 0.0f;
			m_spin          = 0.0f;
			m_size          = new v2d(0,0);
			m_relative      = true;
			m_initial_pwr   = 0.0f;
			m_com_offset    = new v2d(0,0);
			m_com_rot       = 0.0f;
			m_efficiency    = 0.0f;
			m_num_systems   = 0;
			m_systems       = null;
			m_sys_health    = 0.0f;
			m_assembly      = null;
			m_part          = null;
			m_hidden_by     = null;
			m_hidden_by_obj = null;
			m_exploded      = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( CFile f, NME_Asm assembly, NME_Asm_Part part, float scale )
		{
			string buf;
			uint   token, fp;
			int    ignore;

			ignore = 0;

			m_gfx      = assembly.m_gfx;
			m_assembly = assembly;
			m_part     = part;

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
				{
					break;
				}

				// Skip comments
				if( NSM.Is_Comment( buf ) )
				{
					f.Set_Position( fp );

					f.Get_Line( out buf, 512 );
					continue;
				}

				// Match token
				token = NSM.nsm_tokens.Match( buf );

				// Handle block comments
				switch( token )
				{
					case NSM.NSM_comment_begin:    ignore++;    break;
					case NSM.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
				{
					continue;
				}

				if( token == NSM.NSM_block_end )
				{
					if( m_name == null )
					{
						buf    = string.Format( "NoName{0,3}", ++NSM.no_name_counter );
						m_name = buf;
					}

					return( true );
				}

				switch( token )
				{
					case NSM.NSM_name:
						f.Get_String( out buf, 512 );
						m_name = buf;
						break;

					case NSM.NSM_damage:
						f.Get_Line( out buf, 512 );
						m_damage.Load( buf );
						break;

					case NSM.NSM_spridx:
						f.Get_s32( out m_icell );
						break;

					case NSM.NSM_scale:
						f.Get_Float( out m_scale );
//						m_scale *= scale;
						break;

					case NSM.NSM_offset:
						f.Get_v2d( ref m_offset );
						m_offset *= scale;
						break;

					case NSM.NSM_angle:
						f.Get_Float( out m_irot );
						m_irot *= Deg2Rad;
//						m_angle = m_irot;
						break;

					case NSM.NSM_size:
						f.Get_v2d( ref m_size );
						m_size *= scale;
						break;

					case NSM.NSM_spin:
						f.Get_Float( out m_spin );
						break;

					case NSM.MSM_relative:
						f.Get_Bool( out m_relative );
						break;

					case NSM.NSM_attach:
						Load_System( f, scale );
						break;

					case NSM.NSM_hidden_by:
						f.Get_String( out buf, 512 );
						m_hidden_by = buf;
						break;
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load_System( CFile f, float scale )
		{
			App           app = App.app;
			string        line, buf, sub_type;
			uint          i, l;
			int           para;
			v2d           p, sz;
			float         aspect, angle;
			Object        n;
			NME_Turret    nme_turret;
			NME_Launcher  nme_launcher;
			NME_Silo      nme_silo;
			NME_Engine    nme_engine;
			NME_Greeble   nme_greeble;
			NME_Structure nme_structure;
			float         radius, speed, gap;
			uint          max_regen, max_child, shells;

			// C++ buf is an uninitialised local, it then holds whatever the last Get_String put in it
			buf = "";

			// Find number required
			f.Get_u32( out m_num_systems );

			if( m_num_systems == 0 )
			{
				return( true );
			}

			// Allocate
			m_systems = new Object[ m_num_systems ];

			// Skip open bracket
			f.Get_Line( out line, 512 );

			// Load m_num_attach object definitions
			aspect = app.m_jwin.Get_Viewport(0xffffffff).Get_Aspect();
			i      = 0;

			while( i < m_num_systems )
			{
				l = f.Get_Line( out line, 512 );

				// Skip comments
				// ORIGINAL BUG: tests buf (the previous line's last parameter) instead of line, so comment lines
				// inside an Attach block are never skipped.
				if( NSM.Is_Comment( buf ) )
				{
					continue;
				}

				para = 0;

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				p.x = (float)atof( buf );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				p.y = (float)atof( buf );


				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				sz.x = (float)atof( buf );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				sz.y = (float)atof( buf );

//				p  *= scale;
				sz *= scale;

				if( sz.y > 0 )
				{
					sz.y *= aspect;
				}

				p *= m_size.x;

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				angle = (float)atof( buf ) * -Deg2Rad;

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

				if( _strcmpi( buf, "reactor") == 0 )
				{
					n = nme_structure = new NME_Structure();
					nme_structure.Init( this, "Reactor", p, sz, 0xffffffff, 1.0f, 0 );

					nme_structure.m_critical = true;
				}
				else if( _strcmpi( buf, "turret") == 0 )
				{
					n = nme_turret = new NME_Turret();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_turret.Init( this, buf, p, sz, 0xffffffff, 1.0f, 0 );
				}
				else if( _strcmpi( buf, "launcher") == 0 )
				{
					n = nme_launcher = new NME_Launcher();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_launcher.Init( this, buf, p, 0.0f, sz, 0xffffffff, 1.0f, 0 );
				}
				else if( _strcmpi( buf, "silo_turret") == 0 )
				{
					n = nme_silo = new NME_Silo();

					CFile.Get_String( line, l, para++, out sub_type, 64, CF_Mode.CFM_Standard );

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) > 0 )
						max_regen = (uint)atoi( buf );
					else
						max_regen = 0xffff;

					nme_silo.Init_Turret( this, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
				}
				else if( _strcmpi( buf, "silo_launcher") == 0 )
				{
					n = nme_silo = new NME_Silo();

					CFile.Get_String( line, l, para++, out sub_type, 64, CF_Mode.CFM_Standard );

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) > 0 )
						max_regen = (uint)atoi( buf );
					else
						max_regen = 0xffff;

					nme_silo.Init_Launcher( this, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
				}
				else if( _strcmpi( buf, "silo_mine") == 0 )
				{
					n = nme_silo = new NME_Silo();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					max_child = (uint)atoi( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					radius = (float)atof( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					speed = (float)atof( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					shells = (uint)atoi( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					gap = (float)atof( buf );

					CFile.Get_String( line, l, para++, out sub_type, 256, CF_Mode.CFM_Standard );

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
						max_regen = (uint)atoi( buf );
					else
						// ORIGINAL BUG: reads the silo's m_max_child / m_shells before Init_Mines has set them
						// (the local max_child / shells were probably meant).
						max_regen = (nme_silo.m_max_child >> 1) * nme_silo.m_shells;

					nme_silo.Init_Mines( this, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen, max_child, radius, speed, shells, gap );
				}
				else if( _strcmpi( buf, "silo_rocket") == 0 )
				{
					n = nme_silo = new NME_Silo();

					CFile.Get_String( line, l, para++, out sub_type, 64, CF_Mode.CFM_Standard );

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) > 0 )
						max_regen = (uint)atoi( buf );
					else
						max_regen = 0xffff;

					nme_silo.Init_Rocket( this, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
				}
				else if( _strcmpi( buf, "engine") == 0 )
				{
					n = nme_engine = new NME_Engine();

					nme_engine.Init( this, p, angle, sz, 0, 1.0f, 0 );
				}

				else if( _strcmpi( buf, "Radar") == 0 )
				{
					n = nme_structure = new NME_Structure();
					nme_structure.Init( this, "Radar_Track", p, sz, 0xffffffff, 1.0f, 0 );
				}
				else if( _strcmpi( buf, "Greeble") == 0 )
				{
					n = nme_greeble = new NME_Greeble();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_greeble.Init( this, (uint)atoi(buf), p, 0.0f, sz, 0xffffffff, m_scale, 0 );
				}
				else if( _strcmpi( buf, "structure") == 0 )
				{
					n = nme_structure = new NME_Structure();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_structure.Init( this, buf, p, sz, 0xffffffff, 1.0f, 0 );

					if( nme_structure.m_sub_type.m_power_source )
						nme_structure.m_critical = true;
				}
				else
				{
					n = null;
				}

				if( n == null )
				{
					App.Error( true, string.Format( "Error reading ass file at {0:x}\n{1}", f.Get_Position(), f.Get_Filename() ) );
				}

				// Last parameter is number of crdits to drop if any
				if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
				{
					n.m_drop_credits = (uint)atoi( buf );
				}

				// Set ID
				n.m_id = m_id;

				// Setup scale to match object the sytem is attached to
				n.m_iscale  =
				n.m_scale   = m_scale;

				// Add it
				m_systems[ i++ ] = n;
			}

			// Skip close bracket
			f.Get_Line( out buf, 512 );

			// All done
			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 4a: Load from the assembly prefab. The prefab holds the values as the file wrote them, and
		// each is applied as the file loader applied it ("attach" comes last in every object: Import Assemblies).
		public bool Load( Asm_Object_Def d, NME_Asm assembly, NME_Asm_Part part, float scale )
		{
			m_gfx      = assembly.m_gfx;
			m_assembly = assembly;
			m_part     = part;

			m_name = Asm_Def.Name_Or_Null( d.m_name );

			foreach( Asm_Link link in d.m_damage )
				m_damage.Load( link );

			m_icell = d.m_spridx;
			m_scale = d.m_scale;

			m_offset  = new v2d( d.m_offset.x, d.m_offset.y );
			m_offset *= scale;

			m_irot  = d.m_angle;
			m_irot *= Deg2Rad;

			m_size  = new v2d( d.m_size.x, d.m_size.y );
			m_size *= scale;

			m_spin      = d.m_spin;
			m_relative  = d.m_relative;
			m_hidden_by = Asm_Def.Name_Or_Null( d.m_hidden_by );

			Load_System( d.m_attach, scale );

			// Block end
			if( m_name == null )
				m_name = string.Format( "NoName{0,3}", ++NSM.no_name_counter );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 4a: Load_System from the assembly prefab's attach lines
		public bool Load_System( System.Collections.Generic.List<Asm_Attach> attach, float scale )
		{
			App           app = App.app;
			uint          i;
			v2d           p, sz;
			float         aspect, angle;
			Object        n;
			NME_Turret    nme_turret;
			NME_Launcher  nme_launcher;
			NME_Silo      nme_silo;
			NME_Engine    nme_engine;
			NME_Greeble   nme_greeble;
			NME_Structure nme_structure;
			uint          max_regen;

			// Find number required
			m_num_systems = (uint)attach.Count;

			if( m_num_systems == 0 )
			{
				return( true );
			}

			// Allocate
			m_systems = new Object[ m_num_systems ];

			// Load m_num_attach object definitions
			aspect = app.m_jwin.Get_Viewport(0xffffffff).Get_Aspect();

			for( i=0; i<m_num_systems; )
			{
				Asm_Attach a = attach[ (int)i ];

				p  = new v2d( a.m_pos.x,  a.m_pos.y  );
				sz = new v2d( a.m_size.x, a.m_size.y );

				sz *= scale;

				if( sz.y > 0 )
				{
					sz.y *= aspect;
				}

				p *= m_size.x;

				angle = a.m_angle * -Deg2Rad;

				switch( a.m_kind )
				{
					case Asm_Attach_Kind.Reactor:
						n = nme_structure = new NME_Structure();
						nme_structure.Init( this, "Reactor", p, sz, 0xffffffff, 1.0f, 0 );

						nme_structure.m_critical = true;
						break;

					case Asm_Attach_Kind.Turret:
						n = nme_turret = new NME_Turret();
						nme_turret.Init( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Launcher:
						n = nme_launcher = new NME_Launcher();
						nme_launcher.Init( this, a.m_sub_type, p, 0.0f, sz, 0xffffffff, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Silo_Turret:
						n = nme_silo = new NME_Silo();
						max_regen = a.m_has_max_regen ? a.m_max_regen : 0xffff;
						nme_silo.Init_Turret( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
						break;

					case Asm_Attach_Kind.Silo_Launcher:
						n = nme_silo = new NME_Silo();
						max_regen = a.m_has_max_regen ? a.m_max_regen : 0xffff;
						nme_silo.Init_Launcher( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
						break;

					case Asm_Attach_Kind.Silo_Mine:
						n = nme_silo = new NME_Silo();

						if( a.m_has_max_regen )
							max_regen = a.m_max_regen;
						else
							// ORIGINAL BUG: reads the silo's m_max_child / m_shells before Init_Mines has set them
							// (the local max_child / shells were probably meant).
							max_regen = (nme_silo.m_max_child >> 1) * nme_silo.m_shells;

						nme_silo.Init_Mines( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen, a.m_max_child, a.m_radius, a.m_speed, a.m_shells, a.m_gap );
						break;

					case Asm_Attach_Kind.Silo_Rocket:
						n = nme_silo = new NME_Silo();
						max_regen = a.m_has_max_regen ? a.m_max_regen : 0xffff;
						nme_silo.Init_Rocket( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
						break;

					case Asm_Attach_Kind.Engine:
						n = nme_engine = new NME_Engine();
						nme_engine.Init( this, p, angle, sz, 0, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Radar:
						n = nme_structure = new NME_Structure();
						nme_structure.Init( this, "Radar_Track", p, sz, 0xffffffff, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Greeble:
						n = nme_greeble = new NME_Greeble();
						nme_greeble.Init( this, a.m_greeble, p, 0.0f, sz, 0xffffffff, m_scale, 0 );
						break;

					case Asm_Attach_Kind.Structure:
						n = nme_structure = new NME_Structure();
						nme_structure.Init( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0 );

						if( nme_structure.m_sub_type.m_power_source )
							nme_structure.m_critical = true;
						break;

					default:
						App.Error( true, "Unknown assembly system kind " + a.m_kind + " in " + m_assembly.m_filename + "\n" );
						return( false );
				}

				// Last parameter is number of crdits to drop if any
				if( a.m_has_credits )
				{
					n.m_drop_credits = a.m_credits;
				}

				// Set ID
				n.m_id = m_id;

				// Setup scale to match object the sytem is attached to
				n.m_iscale  =
				n.m_scale   = m_scale;

				// Add it
				m_systems[ i++ ] = n;
			}

			// All done
			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resolve()
		{
			m_damage.Resolve( m_assembly, false );

			if( m_hidden_by != null )
			{
				if( m_hidden_by_obj == null )
					m_hidden_by_obj = m_assembly.Find_Object( m_hidden_by );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add()
		{
			App app = App.app;

			app.m_nme.Add( (NME)this );

			if( m_hidden_by != null )
				return;

			for( uint i=0; i<m_num_systems; i++ )
				app.m_nme.Add( (NME)m_systems[ i ] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Remove()
		{
			App app = App.app;

			for( uint i=0; i<m_num_systems; i++ )
			{
				app.m_nme.Remove( (NME)m_systems[ i ] );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Hierarchy( v2d pos, float rot )
		{
			uint  i;
			v2d   l;
			float scale;

			// Store last position
			m_lpos = m_pos;

			// Get health ratings
			Update_Status();

			// Crash scale
			scale = m_scale * m_assembly.m_cscale;

			// Update local rotation
			m_angle += (m_spin * scale * m_assembly.m_efficiency);

			// Follow parent
			if( m_parent != null )
			{
				if( m_relative )
					m_com_rot = m_parent.m_rot + m_irot + m_angle;
				else
					m_com_rot = m_irot + m_angle;

				l = m_offset * m_scale;
				l.Rotate( -m_com_rot );

				m_com_offset = m_parent.m_com_offset + l;
			}

			// Follow spline
			else
			{
				if( m_relative )
					m_com_rot = m_part.m_rot + m_irot + m_angle;
				else
					m_com_rot = m_irot + m_angle;

				l = m_offset * m_scale;
				l.Rotate( -m_com_rot );

				m_com_offset = m_part.m_pos + l;
			}

			m_rot = m_com_rot;
			m_pos = m_com_offset;

			// Movement vector
			m_vec = m_pos - m_lpos;

			// Update attached NME objects
			v2d p;
			NME n;
/*
			float  maxh;

			maxh         = 0.0f;
			m_health     = 0.0f;
			m_sys_health = 0.0f;
*/
			for( i=0; i<m_num_systems; i++ )
			{
				n = (NME)m_systems[ i ];

				if( n != null )
				{
					p = n.m_ipos;// * scale;
					p.Rotate( -m_com_rot );

					n.m_rot = Wrap_Angle( m_com_rot + n.m_irot );
					n.Locate( m_com_offset + p, n.m_rot );
					n.m_size = n.m_isize * scale;
//					n->m_scale = scale;

//					maxh     += n->m_max_health;
//					m_health += n->m_health;
				}
			}

			switch( m_assembly.m_mode )
			{
				case BLM_Destroyed:
					m_dlvl = m_assembly.m_num_dlvls - 1;
					break;

				case BLM_Crash:
					break;

				case BLM_Active:
//					// Relative health of child parts
//					if( maxh > 0.0f )
//						m_health /= maxh;
//					else
//						m_health = 1.0f;

					// Get damage level
					if( m_damage.m_count > 0 )
					{
						m_dlvl = m_damage.Level( m_assembly.m_num_dlvls-1 );
					}
					else
					{
						if( m_assembly.m_num_dlvls > 1 )
						{
							float lvs = (float)m_assembly.m_num_dlvls - 2.0f;
							float dam = 1.0f - m_sys_health;//1.0f - m_health;
							m_dlvl = (uint)( lvs * dam );
						}
						else
						{
							m_dlvl = 0;
						}
					}
					break;

				default:
					if( m_damage.m_count > 0 )
						m_dlvl = m_assembly.m_num_dlvls - 1;
					else
						m_dlvl = 0;
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Status()
		{
			NME           nme;
			uint          i;
			NME_Engine    engine;
			NME_Structure structure;

			// Find reactor status
			m_health         =
			m_max_health     =
			m_max_sys_health =
			m_sys_health     = 0.0f;

			for( i=0; i<m_num_systems; i++ )
			{
				nme = (NME)m_systems[ i ];

				if( nme != null )
				{
					if( nme.m_type == O_NME_Structure )
					{
						structure = (NME_Structure)nme;

						if( structure.m_sub_type.m_power_source )
						{
							m_health     += nme.m_health;
							m_max_health += nme.m_max_health;
						}
					}

					if( (nme.m_type != O_NME_Engine) && (nme.m_type != O_NME_Pusher) )
					{
						m_sys_health     += nme.m_health;
						m_max_sys_health += nme.m_max_health;
					}
				}
			}

			// Calculate engine efficiency
			if( m_health > m_max_health )
				m_health = m_max_health;

			if( m_max_health > 0.0f )
				m_efficiency = m_health / m_max_health;
			else
				m_efficiency = 1.0f;

			// Calculate systems health
			if( m_sys_health > m_max_sys_health )
				m_sys_health = m_max_sys_health;

			if( m_max_sys_health > 0.0f )
				m_sys_health /= m_max_sys_health;
			else
				m_sys_health = 1.0f;

			// Set engine sizes according to reactror health
			float e = m_efficiency;// > 0.25f ? m_efficiency : 0.25f;

			for( i=0; i<m_num_systems; i++ )
			{
				nme = (NME)m_systems[ i ];

				if( nme != null )
				{
					if( nme.m_type == O_NME_Engine )
					{
						engine = (NME_Engine)nme;

						engine.Efficiency( e );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Engine_Efficiency( float efficiency )
		{
			uint       i;
			Object     c;
			NME_Engine e;

			for( i=0; i<m_num_systems; i++ )
			{
				c = m_systems[ i ];

				if( (c != null) && ((c.m_type == O_NME_Engine) || (c.m_type == O_NME_Pusher)) )
				{
					// ORIGINAL BUG: the C++ also casts a Pusher (not derived from NME_Engine) to NME_Engine. Load_System
					// never attaches pushers (only the editor could), so in game this never happens. The port skips
					// the invalid cast rather than writing into a Pusher.
					e = c as NME_Engine;

					if( e != null )
						e.Efficiency( efficiency );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Get_Engine_Efficiency( ref float current, ref float initial )
		{
			uint          i;
			Object        c;
			NME_Structure s;

			for( i=0; i<m_num_systems; i++ )
			{
				c = m_systems[ i ];

				if( (c != null) && (c.m_type == O_NME_Structure) )
				{
					s = (NME_Structure)c;

					if( s.m_sub_type.m_power_source )
					{
						current += s.m_health;
						initial += s.m_max_health;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delayed_Start()
		{
			App app = App.app;

			app.m_nme.Add( (NME)this );

			for( uint i=0; i<m_num_systems; i++ )
			{
				app.m_nme.Add( (NME)m_systems[ i ] );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			int   f;
			float r;

			if( m_hidden_by_obj != null )
				return;

			if( m_part.m_hide )
				return;

			if( m_num_systems == 0 )
				if( (m_assembly.m_mode == BLM_Disabled) || (m_assembly.m_mode == BLM_Destroyed) )
					return;

			if( m_gfx != null )
			{
				// Off screen
				r         = m_assembly.m_clip_range;
				m_clipped = App.Clip_Screen( m_osp, new v2d(r,r) );

				if( m_clipped )
					return;

				f = m_gfx.Add_Frame();

				m_cell = m_icell;

				// s32 vs u32 compare in the C++ (a cell of -1 counts as huge)
				unchecked
				{
					if( (uint)m_cell >= m_assembly.m_dlvl_sz )
					{
						m_cell = (int)(m_assembly.m_dlvl_sz-1);
						App.Log( "ERORR!!!! - NME_Asm_Object::Render cell calculation error\n" );
					}

					if( m_assembly.m_dlvl_sz > 0 )
						m_cell += (int)(m_dlvl * m_assembly.m_dlvl_sz);
				}

				m_gfx.Set_Frame( f, m_cell, m_osp, m_size * m_scale, m_rot, m_colour, S_Centre );
			}

			for( f=0; f<m_num_systems; f++ )
			{
				m_systems[ f ].Render();

				if( m_systems[ f ].m_type == O_NME_Silo )
				{
					NME_Silo silo = (NME_Silo)m_systems[ f ];

					silo.Render_Children();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Rescale( float scale, float interp )
		{
			App   app = App.app;
			float hfs, fh;
			uint  i;
			v2d   off, v;

//			// min scale relative to bottom layer
//			m_scale = m_iscale + (scale * (1.0f - interp));

			// Limit minimum scale
			if( m_assembly.m_mode == BLM_Crash )
			{
				hfs = -1.0f;

				for( i=0; i<m_num_systems; i++ )
				{
					fh = app.m_level.Find_Floor_Scale( m_systems[ i ].m_pos );

					if( fh < 1.03f )
						if( hfs <= fh )
							hfs = fh;
				}

				// ALL OBJECTS NEED to check centre and corners if no systems attached
				// >>>> OR ALWAYS ADD some non visible systems to set check locations <<<<
				if( hfs < 0.0f )
				{
					fh = app.m_level.Find_Floor_Scale( m_pos );
					if(fh > m_scale)
						hfs = m_scale;
					else
						hfs = fh;

					off = m_size * 0.2f;

					// NOTE: the corners are rotated by m_angle (the local spin) and not m_rot, as the original
					v = new v2d( -off.x, -off.y );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					v = new v2d( off.x, -off.y );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					v = new v2d( off.x, off.y );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					v = new v2d( -off.x, off.y );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					off = m_size * 0.25f;

					v = new v2d( -off.x, 0.0f );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					v = new v2d( off.x, 0.0f );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					v = new v2d( 0.0f, off.y );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					// ORIGINAL BUG: (0, off.y) is checked twice, (0, -off.y) was probably intended here
					v = new v2d( 0.0f, off.y );
					v.Rotate( -m_angle );
					fh = app.m_level.Find_Floor_Scale( m_pos + v );
					if(fh > m_scale)
						hfs += m_scale;
					else
						hfs += fh;

					hfs /= 9.0f;
				}

				scale = 1.0f - hfs;
			}

			// Effect child objects
			for( i=0; i<m_num_systems; i++ )
				m_systems[ i ].Set_Scale( m_scale );
//				m_systems[ i ]->m_scale = m_scale;

			// min scale relative to bottom layer
			m_scale = m_iscale - (scale * (1.0f - interp));

//Log( "%.3f   %.3f", scale, interp );
//Log( "     %.3f\n", m_scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Destroy()
		{
			App    app = App.app;
			uint   i;
			Object o;

			for( i=0; i<m_num_systems; i++ )
			{
				o = m_systems[ i ];

				o.m_parent = null;
				o.Kill();

				app.m_nme.Remove( o );
			}

			m_parent = null;

			app.m_nme.Remove( this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Kill()
		{
			uint   i;
			Object o;

			for( i=0; i<m_num_systems; i++ )
			{
				o = m_systems[ i ];
				o.Kill();
			}

			Explode( false, true );

			Drop_Credits();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"|c000255255Assembly Sub Object\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Default_Name( string base_name )
		{
			string name, comp;
			uint   i, id;

			id = 0;

			do
			{
				name = base_name + (++id);

				for( i=0; i<m_assembly.m_size; i++ )
				{
					comp = m_assembly.m_flat_list[i].m_name;

					if( comp != null )
					{
						if( string.Equals( comp, name, StringComparison.Ordinal ) )
						{
							break;
						}
					}
				}
			}
			while( i < m_assembly.m_size );

			Set_Name( name );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_System( Object obj )
		{
			uint i;

			// Add to exisiting list
			if( m_systems != null )
			{
				for( i=0; i<m_num_systems; i++ )
				{
					if( m_systems[ i ] == null )
					{
						obj.m_iscale  =
						obj.m_scale   = m_scale;

						m_systems[ i ] = obj;
						return;
					}
				}
			}

			// Make new list
			Object[] nlist = new Object[ m_num_systems+1 ];

			for( i=0; i<m_num_systems; i++ )
			{
				nlist[i] = m_systems[i];
			}

			// Add new object
			nlist[i] = obj;
			m_num_systems++;

			// Clean up and assign
			m_systems = nlist;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Set_Scale( float scale )
		{
			m_iscale = m_scale = scale;

			uint   i;
			Object o;

			for( i=0; i<m_num_systems; i++ )
			{
				o = m_systems[ i ];
				if( o != null )
					o.m_iscale = o.m_scale = scale;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clip( bool state )
		{
			m_disable = state;

			uint   i;
			Object o;

			for( i=0; i<m_num_systems; i++ )
			{
				o = m_systems[i];
				if( o != null )
					o.m_disable = state;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Reveal( NME_Asm_Object destroyed )
		{
			App app = App.app;

			if( m_hidden_by_obj != null )
			{
				if( m_hidden_by_obj == destroyed )
				{
					// Add hidden systems
					for( uint i=0; i<m_num_systems; i++ )
						app.m_nme.Add( (NME)m_systems[ i ] );

					// Do not process this again
					m_hidden_by_obj = null;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Explode( bool front, bool emitter )
		{
			App       app = App.app;
			uint      i;
			GFX_Types ex, gl;

			if( m_exploded )
				return;

			m_exploded = true;

			ex  = front ? GFX_Explosion : GFX_Explosion_Back;
			gl  = front ? GFX_Glow      : GFX_Glow_Back;

			app.Add_Explosion( ex, gl, m_pos, new v2d(0,0), 6, new v2d(0.9f, 1.1f), m_size.x*1.6f, 0.04f, new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), m_scale, frand() );

			for( i=0; i<m_num_systems; i++ )
				app.Add_Explosion( ex, gl, m_systems[i].m_pos, new v2d(0,0), 3, new v2d(1.0f, 1.6f), 0.0f, 0.01f*m_scale, new v2d(0.0001f, 0.0001f)*m_scale, new v2d(0.025f,-1), 2.0f*m_scale, frand() );

			if( !m_part.m_explode )
				if( emitter )
					app.m_smoke.Add_Emitter( 0.75f, this );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Squish()
		{
			App  app = App.app;
			uint i;
			NME  n;
			v2d  vec, hsz;

			hsz = new v2d( m_size.x * 0.7f, m_size.x * 0.7f );

			for( i=0; i<MAX_NME; i++ )
			{
				n = app.m_nme.m_nme[ i ];

				// Valid nme and type
				if( n != null )
				{
					switch( n.m_type )
					{
						case O_NME_Launcher:
						case O_NME_Turret:
						case O_NME_Engine:
						case O_NME_Pusher:
						case O_NME_Silo:
						case O_NME_Greeble:
						case O_NME_Structure:
						case O_NME_Rocket:
							// Dont damage assemblies
							if( n.Ground_Based() )
							{
								vec = n.m_pos - m_pos;

								if( (vec.x > -hsz.x) && (vec.x < hsz.x) )
								{
									if( (vec.y > -hsz.y) && (vec.y < hsz.y) )
									{
										n.Kill();
									}
								}
							}
							break;
					}
				}
			}
		}
	}

	// ==============================================================================================================
	// Base position for this part and associated objects / children
	// ==============================================================================================================
	public class NME_Asm_Part
	{
		public string           m_name;				// Used for linking

		public NME_Asm_Part     m_parent;			// Parent object

		public NME_Asm_Link     m_break = new NME_Asm_Link();	// Objets that determine if this link breaks
		public bool             m_explode;			// Explode or split on break
		public bool             m_hide;				// Hidden after explosion

		public float            m_ispline, m_spline;	// Spline offset (MAX_FLT == no spline)
		public bool             m_face_heading;		// Face along spline

		public v2d              m_offset;			// Local base offset
		public float            m_angle;			// Local base angle
		public float            m_spin;				// Auto rotate rate

		public v2d              m_pos, m_lpos;		// last recorded position (output)
		public v2d              m_vec;				// last recorded vector   (output)
		public float            m_rot;				// last recorded rotation (output)

		public uint             m_num_objects;		// Attached sprites / objects
		public NME_Asm_Object[] m_objects;			//

		public uint             m_num_parts;		// Child parts
		public NME_Asm_Part[]   m_parts;			//

		public NME_Asm          m_assembly;			// Controlling asembly

		public NME_Asm_Part()
		{
			m_name         = null;

			m_parent       = null;

			m_explode      = false;
			m_hide         = false;

			m_ispline      =
			m_spline       = float.MaxValue;
			m_face_heading = true;

			m_offset       = new v2d(0,0);
			m_angle        = 0.0f;
			m_spin         = 0.0f;

			m_pos          = new v2d(0,0);
			m_lpos         = new v2d(0,0);
			m_vec          = new v2d(0,0);
			m_rot          = 0.0f;

			m_num_objects  = 0;
			m_objects      = null;

			m_num_parts    = 0;
			m_parts        = null;

			m_assembly     = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( CFile f, NME_Asm assembly, NME_Asm_Part parent, float scale )
		{
			string         buf;
			uint           cidx, pidx, i;
			NME_Asm_Object obj;
			NME_Asm_Part   part;

			uint           token, fp;
			int            ignore;

			ignore = 0;
			cidx   = 0;
			pidx   = 0;

			m_assembly = assembly;
			m_parent   = parent;

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
					break;

				// Skip comments
				if( NSM.Is_Comment( buf ) )
				{
					f.Set_Position( fp );

					f.Get_Line( out buf, 512 );
					continue;
				}

				// Match token
				token = NSM.nsm_tokens.Match( buf );

				// Handle block comments
				switch( token )
				{
					case NSM.NSM_comment_begin:    ignore++;    break;
					case NSM.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
					continue;

				if( token == NSM.NSM_block_end )
					return( true );

				switch( token )
				{
					case NSM.NSM_name:
						f.Get_String( out buf, 512 );
						m_name = buf;
						break;

					case NSM.NSM_break:
						f.Get_Line( out buf, 512 );
						m_break.Load( buf );
						break;

					case NSM.NSM_Explode:
						f.Get_Bool( out m_explode );
						break;

					case NSM.NSM_spline:
						f.Get_Float( out m_ispline );
						m_ispline *= scale;
						m_spline = m_ispline * m_assembly.m_unit;
						break;

					case NSM.NSM_facing:
						f.Get_Bool( out m_face_heading );
						break;

					case NSM.NSM_offset:
						f.Get_v2d( ref m_offset );
						m_offset *= scale;
						break;

					case NSM.NSM_angle:
						f.Get_Float( out m_angle );
						m_angle *= Deg2Rad;
						break;

					case NSM.NSM_spin:
						f.Get_Float( out m_spin );
						break;

					case NSM.NSM_num_objects:
						f.Get_u32( out m_num_objects );

						if( m_num_objects > 0 )
							m_objects = new NME_Asm_Object[ m_num_objects ];

						for( i=0; i<m_num_objects; i++ )
							m_objects[ i ] = null;
						break;

					case NSM.NSM_object:
						obj = new NME_Asm_Object();
						if( obj.Load( f, assembly, this, scale ) )
							m_objects[ cidx++ ] = obj;
						break;

					case NSM.NSM_num_parts:
						f.Get_u32( out m_num_parts );

						if( m_num_parts > 0 )
						{
							m_parts = new NME_Asm_Part[ m_num_parts ];

							for( i=0; i<m_num_parts; i++ )
							{
								m_parts[ i ] = null;
							}
						}
						break;

					case NSM.NSM_part:
						part = new NME_Asm_Part();
						if( part.Load( f, assembly, this, scale ) )
							m_parts[ pidx++ ] = part;
						break;
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 4a: Load from the assembly prefab. The objects and sub-parts are made in the file's order
		// (making an object makes its systems); the arrays are declared before them in every file (Import Assemblies).
		public bool Load( Asm_Part_Def d, NME_Asm assembly, NME_Asm_Part parent, float scale )
		{
			uint           cidx, pidx, i;
			NME_Asm_Object obj;
			NME_Asm_Part   part;

			cidx = 0;
			pidx = 0;

			m_assembly = assembly;
			m_parent   = parent;

			m_name = Asm_Def.Name_Or_Null( d.m_name );

			foreach( Asm_Link link in d.m_break )
				m_break.Load( link );

			m_explode = d.m_explode;

			if( d.m_has_spline )
			{
				m_ispline  = d.m_spline;
				m_ispline *= scale;
				m_spline   = m_ispline * m_assembly.m_unit;
			}

			m_face_heading = d.m_facing;

			m_offset  = new v2d( d.m_offset.x, d.m_offset.y );
			m_offset *= scale;

			m_angle  = d.m_angle;
			m_angle *= Deg2Rad;

			m_spin = d.m_spin;

			m_num_objects = d.m_num_objects;

			if( m_num_objects > 0 )
				m_objects = new NME_Asm_Object[ m_num_objects ];

			for( i=0; i<m_num_objects; i++ )
				m_objects[ i ] = null;

			m_num_parts = d.m_num_parts;

			if( m_num_parts > 0 )
			{
				m_parts = new NME_Asm_Part[ m_num_parts ];

				for( i=0; i<m_num_parts; i++ )
				{
					m_parts[ i ] = null;
				}
			}

			foreach( UnityEngine.Component c in d.m_children )
			{
				if( c is Asm_Object_Def od )
				{
					obj = new NME_Asm_Object();
					if( obj.Load( od, assembly, this, scale ) )
						m_objects[ cidx++ ] = obj;
				}
				else if( c is Asm_Part_Def pd )
				{
					part = new NME_Asm_Part();
					if( part.Load( pd, assembly, this, scale ) )
						m_parts[ pidx++ ] = part;
				}
			}

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resolve()
		{
			m_break.Resolve( m_assembly, true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update_Hierarchy()
		{
			App  app = App.app;
			uint i;

			if( !m_hide )
			{
				// Store last position
				m_lpos = m_pos;

				// Apply spin
				m_rot += m_spin * app.m_jwin.Get_Time_Scale() * m_assembly.m_efficiency;

				// Drift to a halt / crash to the floor
				if( m_assembly.m_mode != BLM_Active )
				{
//					if( m_assembly->m_mode == BLM_Crash )
//						m_vec *= 0.9975f;
//
//					if( m_assembly->m_mode != BLM_Destroyed )
//						m_pos += m_vec;
//					else
//						m_vec = v2d(0,0);
					if( m_assembly.m_mode != BLM_Destroyed )
					{
						m_vec *= 0.998f;
						m_pos += m_vec;
					}
				}

				// Normal opperation
				else
				{
					// Hierarchy mode
					if( m_spline >= 1000000.0f )
					{
						// Inherited pos / rot
						if( m_parent != null )
						{
							m_rot = m_parent.m_rot + m_angle;

							m_pos = m_offset;
							m_pos.Rotate( -m_rot );

							m_pos += m_parent.m_pos;
						}
						// Local pos / rot only
						else
						{
							m_rot = m_angle;

							m_pos = m_offset;
							m_pos.Rotate( -m_rot );
						}

						m_vec = m_pos - m_lpos;
					}

					// Spline mode
					else
					{
						if( m_assembly.m_mode != BLM_Destroyed )
						{
							float t = m_assembly.m_spos - m_spline;

							m_assembly.m_spline.Get_Position_Linear( t, ref m_pos );

							if( m_offset.Magnitude2() > 0.0f )
							{
								v2d off = m_offset;
								off.Rotate( -m_angle );
								m_pos += off;
							}

							m_vec = m_pos - m_lpos;
						}
						else
						{
							m_vec = new v2d(0,0);
						}
					}
				}

				// Automatically calculate spline heading
				if( m_face_heading )
					if( m_vec.Magnitude2() > 0.0f )
						m_rot = Calc_Angle( m_vec.x, m_vec.y ) + D90;
			}

			// Apply to attached sprites / objects
			for( i=0; i<m_num_objects; i++ )
				m_objects[ i ].Update_Hierarchy( m_pos, m_rot );

			// Apply to children
			for( i=0; i<m_num_parts; i++ )
				if( m_parts[ i ] != null )
					m_parts[ i ].Update_Hierarchy();

			// Break apart ???
			if( !m_hide )
			{
				if( (m_parent != null) && (m_break.m_count > 0) )
				{
					if( m_break.Break( 0.05f ) )
					{
						// Kaboom!!!
						if( m_explode )
						{
							m_assembly.Explode( this, true );

							// Kill all attached systems
							for( i=0; i<m_num_objects; i++ )
								m_objects[ i ].Kill();
						}

						// Split and adopt new parts / objects into the new assembly
						else
						{
							if( m_assembly.m_mode == BLM_Active )
							{
								NME_Asm new_asm = m_assembly.Split( this );

								if( new_asm != null )
								{
//									// Call revel on the old assembly with all adopted objects
//									for( u32 i=0; i<new_asm->m_size; i++ )
//										m_assembly->Reveal( new_asm->m_flat_list[i] );

									// Add an extra bang
									new_asm.Update( 1.0f );
									new_asm.Explode();
								}
							}
						}
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add( bool resurse )
		{
			uint i;

			for( i=0; i<m_num_objects; i++ )
			{
				m_objects[ i ].Add();
			}

			if( resurse )
			{
				for( i=0; i<m_num_parts; i++ )
				{
					m_parts[ i ].Add( false );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Name( string name )
		{
			m_name = name;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Allocate_Objects( uint size )
		{
			if( size == 0 )
			{
				return;
			}

			NME_Asm_Object[] objects_list;
			uint             i;

			objects_list = new NME_Asm_Object[ size ];

			// extend / shink old list
			if( m_objects != null )
			{
				for( i=0; i<size; i++ )
				{
					if( i < m_num_objects )
						objects_list[i] = m_objects[i];
					else
						objects_list[i] = null;
				}
			}

			// Clean empty list
			else
			{
				for( i=0; i<size; i++ )
					objects_list[ i ] = null;
			}

			m_num_objects = size;
			m_objects     = objects_list;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Remove_Object( NME_Asm_Object obj )
		{
			for( uint i=0; i<m_num_objects; i++ )
			{
				if( m_objects[ i ] == obj )
				{
					m_objects[ i ] = null;		// SAFE_DELETE

					return( i );
				}
			}

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Object( NME_Asm_Object obj )
		{
			uint i;

			// Add in to an existing slot???
			// ORIGINAL BUG: tests m_parts instead of m_objects
			if( m_parts != null )
			{
				for( i=0; i<m_num_objects; i++ )
				{
					if( m_objects[i] == null )
					{
						m_objects[i] = obj;
						return;
					}
				}
			}

			// No exisiting space
			i = m_num_objects;							// Remember last index
			Allocate_Objects( m_num_objects + 1 );		// Allocate size + 1
			m_objects[i] = obj;							// Store
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delete_Object( NME_Asm_Object obj )
		{
			if( m_objects == null )
				return;

			// Find and delete
			uint i = Remove_Object( obj );

			// Fail???
			if( i == 0xffffffff )
				return;

			// Shunt existing ones down into this space
			// ORIGINAL BUG: "m_objects[i] = m_objects[++i]" is unsequenced in C++14. With the right hand side
			// evaluated first (C++17 rules, and MSVC) it is a self assignment, so nothing is shunted down and the
			// last entry is lost below. Editor only (Editor.cpp), never called in game.
			while( i < (m_num_objects - 1) )
			{
				++i;
				m_objects[i] = m_objects[i];
			}

			// Clear end
			m_objects[i] = null;

			// Make smaller list
			if( m_num_objects > 1 )
				Allocate_Objects( m_num_objects-1 );

			// Delete list
			else
				m_objects = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Allocate_Parts( uint size )
		{
			if( size == 0 )
			{
				return;
			}

			NME_Asm_Part[] parts_list;
			uint           i;

			parts_list = new NME_Asm_Part[ size ];

			// extend / shink old list
			if( m_parts != null )
			{
				for( i=0; i<size; i++ )
				{
					if( i < m_num_parts )
						parts_list[i] = m_parts[i];
					else
						parts_list[i] = null;
				}
			}

			// Clean empty list
			else
			{
				for( i=0; i<size; i++ )
					parts_list[ i ] = null;
			}

			m_num_parts = size;
			m_parts     = parts_list;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Remove_Part( NME_Asm_Part part )
		{
			for( uint i=0; i<m_num_parts; i++ )
			{
				if( m_parts[ i ] == part )
				{
					m_parts[ i ] = null;
// if this is deleted it breaks the split opperation
//					SAFE_DELETE( m_parts[ i ] );

					return( i );
				}
			}

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Part( NME_Asm_Part part )
		{
			uint i;

			// Add in to an existing slot???
			if( m_parts != null )
			{
				for( i=0; i<m_num_parts; i++ )
				{
					if( m_parts[i] == null )
					{
						m_parts[i] = part;
						return;
					}
				}
			}

			// No exisiting space
			i = m_num_parts;						// Remember last index
			Allocate_Parts( m_num_parts+1 );		// Allocate size + 1
			m_parts[i] = part;						// Store
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delete_Part( NME_Asm_Part part )
		{
			if( m_parts == null )
				return;

			// Find and delete
			uint i = Remove_Part( part );

			// Fail???
			if( i == 0xffffffff )
				return;

			// Shunt existing ones down into this space
			// ORIGINAL BUG: same unsequenced "m_parts[i] = m_parts[++i]" as Delete_Object. Editor only.
			while( i < (m_num_parts - 1) )
			{
				++i;
				m_parts[i] = m_parts[i];
			}

			// Clear end
			m_parts[i] = null;

			// Make smaller list
			if( m_num_parts > 1 )
				Allocate_Parts( m_num_parts-1 );

			// Delete list
			else
				m_parts = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Default_Name( string base_name )
		{
			string name;
			uint   id;

			id = 0;

			do
			{
				name = base_name + (++id);

				if( m_assembly.Find_Part( name ) == null )
					break;
			}
			while( id < m_assembly.m_size );

			Set_Name( name );
		}
	}

	// ==============================================================================================================
	// Overall control,
	// monitors base objects to determine mode of opperation etc
	// ==============================================================================================================
	public enum NME_AMode
	{
		BLM_Active,
		BLM_Crash,
		BLM_Explode,
		BLM_Disabled,
		BLM_Destroyed,

		BLM_Invalid
	}

	public class NME_Asm : NME
	{
		public const uint MAX_DLevel = 16;

		// Used for export
		public string           m_filename;

		// Damage levels
		public uint             m_dlvl, m_num_dlvls, m_dlvl_sz;

		// Start of the Hierarchy
		public NME_Asm_Part     m_root;

		// Flatterned hierarchy sorted by scale
		public new uint         m_size;
		public NME_Asm_Object[] m_flat_list;

		// Delayed allocation
		public bool             m_delayed;
		public uint             m_delayed_by_id;
		public Object           m_delayed_by;
		public float            m_delayed_range;
		public Timer            m_delayed_timer = new Timer();

		// Control
		public NME_AMode        m_mode;
		public float            m_efficiency;
		public Spline2          m_spline = new Spline2();
		public float            m_spos, m_speed, m_crash, m_cscale;
		public float            m_slen, m_unit;

		public bool             m_loop, m_gravity_crash, m_ground_based, m_reverse;
		public float            m_scale_offset, m_initial_pwr;

		public float            m_left_edge, m_right_edge;

		public float            m_clip_range;

		public NME_Asm          m_original;

		public NME_Asm()
		{
			m_type               = O_NME_Asm;

			m_filename           = null;
			m_name               = null;
			m_dlvl               = 0;
			m_num_dlvls          = 0;
			m_dlvl_sz            = 0;

			m_root               = null;

			m_size               = 0;
			m_flat_list          = null;

			m_delayed            = false;
			m_delayed_by_id      = 0;
			m_delayed_by         = null;
			m_delayed_range      = 0.0f;
			m_delayed_timer.Reset();

			m_mode               = BLM_Active;
			m_efficiency         = 1.0f;
			m_spos               = 0.0f;
			m_speed              = 0.0f;
			m_crash              = 1.0f;
			m_cscale             = 1.0f;
			m_slen               = 0.0f;
			m_unit               = 0.0f;

			m_loop               = true;
			m_gravity_crash      = false;
			m_ground_based       = false;
			m_reverse            = false;
			m_scale_offset       = 0.0f;
			m_initial_pwr        = 0.0f;

			m_health             = 0.0f;
			m_max_health         = 0.0f;

			m_left_edge          = float.MaxValue;
			m_right_edge         = 0;

			m_clip_range         = 0.5f;
			m_original           = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( Poly path, string assembly, float scale )
		{
			App    app = App.app;
			CFile  f   = new CFile();
			string buf;

			uint   token, fp;
			int    ignore;

			buf = "data/assemblies/" + assembly + ".ass";

			if( !f.Load( buf ) )
			{
				return( false );
			}

			m_filename = assembly;

			// Build spline
			m_slen = NMEUtil.Make_Spline( path, m_loop, m_spline, ref m_unit, m_reverse );
			m_gfx  = app.Add_Extra_GFX( assembly );

//			Setup_Edges();

			// Default parameters
			m_spline.Get_Position( 0.0f, out m_pos );

			m_vec        = new v2d(0,0);
			m_efficiency = 1.0f;
			m_mode       = BLM_Active;

			ignore = 0;

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
				{
					break;
				}

				// Skip comments
				if( NSM.Is_Comment( buf ) )
				{
					f.Set_Position( fp );

					f.Get_Line( out buf, 512 );
					continue;
				}

				// Match token
				token = NSM.nsm_tokens.Match( buf );

				// Handle block comments
				switch( token )
				{
					case NSM.NSM_comment_begin:    ignore++;    break;
					case NSM.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
				{
					continue;
				}

				if( token == NSM.NSM_block_end )
				{
					if( m_root != null )
					{
						Flatten();
					}

					// Scale factor to bottom layer
					m_scale_offset -= app.m_level.m_bottom_offset;

					Get_Engine_Efficiency();

					m_initial_pwr = m_max_health;

					Setup_Edges();
					return( true );
				}

				switch( token )
				{
					case NSM.NSM_name:
						f.Get_String( out buf, 512 );
						m_name = buf;
						break;

					case NSM.NSM_num_levels:
						f.Get_u32( out m_num_dlvls );
						if( m_num_dlvls > MAX_DLevel )
							App.Error( false, string.Format( "Error reading damage levels at {0:x} ???", f.Get_Position() ) );
						else
							if( (m_gfx != null) && (m_num_dlvls > 0) )
								m_dlvl_sz = (uint)m_gfx.Get_Num_Cells() / m_num_dlvls;
						break;

					case NSM.NSM_part:
						m_root = new NME_Asm_Part();

						m_root.Load( f, this, null, scale );
						break;

					case NSM.NSM_clip_range:
						f.Get_Float( out m_clip_range );
						break;
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 4a: Load from the assembly prefab (Assets/Prefabs/Assemblies), as the file loader above
		// loads data/assemblies/<assembly>.ass. AssemblyCheck compares the two.
		public bool Load( Poly path, string assembly, Asm_Def d, float scale )
		{
			App app = App.app;

			if( d == null )
			{
				return( false );
			}

			m_filename = assembly;

			// Build spline
			m_slen = NMEUtil.Make_Spline( path, m_loop, m_spline, ref m_unit, m_reverse );
			m_gfx  = app.Add_Extra_GFX( assembly );

			// Default parameters
			m_spline.Get_Position( 0.0f, out m_pos );

			m_vec        = new v2d(0,0);
			m_efficiency = 1.0f;
			m_mode       = BLM_Active;

			// The assembly's values (none depends on another)
			m_name = Asm_Def.Name_Or_Null( d.m_name );

			m_num_dlvls = d.m_num_levels;
			if( m_num_dlvls > MAX_DLevel )
				App.Error( false, "Error reading damage levels in " + assembly + " ???" );
			else
				if( (m_gfx != null) && (m_num_dlvls > 0) )
					m_dlvl_sz = (uint)m_gfx.Get_Num_Cells() / m_num_dlvls;

			if( d.m_root != null )
			{
				m_root = new NME_Asm_Part();

				m_root.Load( d.m_root, this, null, scale );
			}

			m_clip_range = d.m_clip_range;

			// Block end
			if( m_root != null )
			{
				Flatten();
			}

			// Scale factor to bottom layer
			m_scale_offset -= app.m_level.m_bottom_offset;

			Get_Engine_Efficiency();

			m_initial_pwr = m_max_health;

			Setup_Edges();
			return( true );
		}

		// Refactor Phase 4a: true to load the original .ass file instead of the prefab (AssemblyCheck only)
		public static bool s_from_file;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab (the path from the spline)
		public bool Setup( Spawn_Assembly s )
		{
			App  app  = App.app;
			Poly poly = s.Make_Poly();

			if( poly.m_count == 0 )
			{
				App.Error( false, "Assembly ships require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			// Default paramter values
			m_id            = s.m_id;
			m_loop          = s.m_loop;
			m_ground_based  = s.m_ground_based;
			m_gravity_crash = s.m_gravity_crash;
			m_speed         = s.m_has_speed ? s.m_speed : 0.001f;
			m_parent        = s.m_has_parent ? app.Find_Object( s.m_parent_id ) : null;

			if( s.m_reverse )           m_reverse       = true;
			if( s.m_has_delayed_by )    m_delayed_by_id = s.m_delayed_by_id;

			if( !s.Assembly_Mode_Ok() )
				return( false );

			bool loaded = s_from_file ? Load( poly, s.m_assembly, s.m_zoom )
			                          : Load( poly, s.m_assembly, GameData.Get().Find_Assembly( s.m_assembly ), s.m_zoom );

			if( !loaded )
			{
				App.Error( false, "Failed to load external assembly setup file \"" + s.m_assembly + "\"\n" );
				return( false );
			}

			Delayed( null, s.m_delay_range, s.m_delay_seconds );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delayed( Object delayed_by, float delay_range, float delay_start )
		{
			// Setup delay if any
			if( (delayed_by != null) || (delay_start > 0.0f) || (delay_range > 0.0f) )
			{
				m_delayed = true;

// Find_refs
//				if( delayed_by )
//				{
//					m_delayed_by = delayed_by;
//					m_delayed_by->Inform_Add( this );
//				}

				m_delayed_range = delay_range;

				m_delayed_timer.Set_Seconds( delay_start );
			}

			// If not delayed then add assembly to scene and cancel delay :D
			else
			{
				Delayed_Start();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Count( NME_Asm_Part here, ref uint count )
		{
			uint         i;
			NME_Asm_Part p;

			count += here.m_num_objects;

			for( i=0; i<here.m_num_parts; i++ )
			{
				p = here.m_parts[ i ];

				if( p != null )
				{
					Count( p, ref count );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Populate( NME_Asm_Part here, ref uint index )
		{
			uint         i;
			NME_Asm_Part p;

			for( i=0; i<here.m_num_objects; i++ )
			{
				m_flat_list[ index++ ] = here.m_objects[ i ];
			}

			for( i=0; i<here.m_num_parts; i++ )
			{
				p = here.m_parts[ i ];

				if( p != null )
				{
					Populate( p, ref index );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Flatten()
		{
			// Clear old
			m_flat_list = null;

			// Count children in the hierarchy
			m_size = 0;

			Count( m_root, ref m_size );

			// Allocate flat list
			m_flat_list = new NME_Asm_Object[ m_size ];

			for( uint i=0; i<m_size; i++ )
				m_flat_list[i] = null;

			// Populate list with children from the hierarchy
			uint index = 0;

			Populate( m_root, ref index );

			Sort();

			Resolve( m_root );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Resolve( NME_Asm_Part here )
		{
			uint         i;
			NME_Asm_Part p;

			here.Resolve();

			for( i=0; i<here.m_num_objects; i++ )
			{
				here.m_objects[ i ].Resolve();
			}

			for( i=0; i<here.m_num_parts; i++ )
			{
				p = here.m_parts[ i ];

				if( p != null )
				{
					Resolve( p );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		static int qsort_asm_objects( NME_Asm_Object p1, NME_Asm_Object p2 )
		{
			if( p1.m_scale < p2.m_scale )
				return( -1 );

			if( p1.m_scale > p2.m_scale )
				return( 1 );

			return( 0 );
		}

		class Comparer_Asm_Objects : System.Collections.Generic.IComparer<NME_Asm_Object>
		{
			public static readonly Comparer_Asm_Objects s_instance = new Comparer_Asm_Objects();

			public int Compare( NME_Asm_Object a, NME_Asm_Object b ) { return( qsort_asm_objects( a, b ) ); }
		}

		public void Sort()
		{
			// NOTE: qsort is not a stable sort, Array.Sort (introsort) is not either, ties may order differently
			Array.Sort( m_flat_list, 0, (int)m_size, Comparer_Asm_Objects.s_instance );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		static NME_Asm_Part Find_Part_Recurse( NME_Asm_Part here, string part_name )
		{
			uint         i;
			NME_Asm_Part p, f;

			if( here != null )
			{
				if( (here.m_name != null) && string.Equals( here.m_name, part_name, StringComparison.Ordinal ) )
				{
					return( here );
				}

				for( i=0, f=null; i<here.m_num_parts; i++ )
				{
					p = here.m_parts[ i ];

					if( p != null )
					{
						f = Find_Part_Recurse( p, part_name );

						if( f != null )
						{
							return( f );
						}
					}
				}
			}

			return( null );
		}

		public NME_Asm_Part Find_Part( string part_name )
		{
			NME_Asm_Part part = Find_Part_Recurse( m_root, part_name );

			return( part );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public NME_Asm_Object Find_Object( string object_name )
		{
			uint           i;
			NME_Asm_Object fnd;

			for( i=0; i<m_size; i++ )
			{
				fnd = m_flat_list[ i ];

				if( (fnd != null) && (fnd.m_name != null) )
				{
					if( _strcmpi( fnd.m_name, object_name ) == 0 )
					{
						return( fnd );
					}
				}
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public NME_Asm Split( NME_Asm_Part here )
		{
			App    app = App.app;
			string buf;
			uint   i;

			// duplicate neccesary data (not all)
			buf = "Broken_" + here.m_name;

			NME_Asm new_asm = new NME_Asm();

			new_asm.m_name          = buf;
			new_asm.m_gfx           = m_gfx;

			new_asm.m_dlvl          = m_dlvl;
			new_asm.m_num_dlvls     = m_num_dlvls;
			new_asm.m_dlvl_sz       = m_dlvl_sz;

			new_asm.m_root          = here;

			new_asm.m_mode          = m_mode;
			new_asm.m_efficiency    = m_efficiency;

			new_asm.m_speed         = m_speed;
			new_asm.m_crash         = m_crash;
			new_asm.m_cscale        = m_cscale;

			new_asm.m_slen          = m_slen;
			new_asm.m_unit          = m_unit;

			new_asm.m_loop          = m_loop;
			new_asm.m_gravity_crash = m_gravity_crash;
			new_asm.m_ground_based  = m_ground_based;
			new_asm.m_scale_offset  = m_scale_offset;
			new_asm.m_initial_pwr   = m_initial_pwr;

			new_asm.m_left_edge     = m_left_edge;
			new_asm.m_right_edge    = m_right_edge;

			new_asm.m_original      = this;

			// Sever
			here.m_parent.Remove_Part( here );
			here.m_parent = null;
			here.m_hide   = false;

			// Re-flatten remaining parts
			Flatten();

			// Finalise new assembly
			new_asm.Flatten();
			new_asm.Adopt( here );
			new_asm.Destroy();

			// Add into the system
			app.m_nme.Add( new_asm );

			// Reveal any sections dependant on what just split away
			for( i=0; i<new_asm.m_size; i++ )
				Reveal( new_asm.m_flat_list[ i ] );

			return( new_asm );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Adopt( NME_Asm_Part here )
		{
			uint i;

			here.m_assembly = this;

			for( i=0; i<here.m_num_objects; i++ )
				if( here.m_objects[ i ] != null )
					here.m_objects[ i ].m_assembly = this;

			for( i=0; i<here.m_num_parts; i++ )
				if( here.m_parts[ i ] != null )
					Adopt( here.m_parts[ i ] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Reactor_Health()
		{
			return( 0.0f );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Get_Engine_Efficiency()
		{
			NME_Asm_Object o;
			uint           i;

			m_health     = 0.0f;
			m_max_health = 0.0f;

			for( i=0; i<m_size; i++ )
			{
				o = m_flat_list[ i ];
				if( o != null )
				{
					o.Get_Engine_Efficiency( ref m_health, ref m_max_health );
				}
			}

			if( m_initial_pwr == 0.0f )
			{
				m_initial_pwr = m_max_health;
			}

			if( m_initial_pwr > 0.0f )
			{
				m_efficiency = m_health / m_initial_pwr;
			}
			else
			{
				m_efficiency = 0.0f;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delayed_Start()
		{
			m_delayed    = false;
			m_delayed_by = null;

			for( uint i=0; i<m_size; i++ )
			{
				m_flat_list[ i ].Add();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Destroy()
		{
			m_efficiency = 0.0f;

			if( m_gravity_crash )
			{
				m_timer.Set_Seconds( 2.0f );
				m_mode  = BLM_Crash;
				m_crash = 1.0f;
			}
			else
			{
//				m_mode  = BLM_Explode;//BLM_Disabled;
//				m_mode  = BLM_Disabled;
				m_mode  = BLM_Explode;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Update( float tscale )
		{
			App app = App.app;

			// Clip
			if( (app.m_player.m_pos.x < m_left_edge) || (app.m_player.m_pos.x > m_right_edge) )
			{
				if( !m_clipped )
					Clip( true );

				m_clipped = true;

				// Force an osp update to fix task star highlights
				if( m_osp.x >= 0.0f )
					return;
			}

//			// If it was clipped renamble
//			if( m_clipped )
//				Clip( false );

			m_clipped = false;

			NME_Asm_Object p;
			int            i, j;
			v2d            v;
			float          eff, vec, rh, r;//, cval, ival, nval;
			uint           val;

			// Any delayed activity ?
			if( m_delayed )
			{
				// Start if not waiting for an object and the timer has run out
				if( m_delayed_by == null )
				{
					if( m_delayed_range > 0.0f )
					{
						r = Math.Abs( app.m_player.m_pos.x - m_pos.x);

						if( r < m_delayed_range )
							Delayed_Start();
					}
					else
					{
						if( m_delayed_timer.Expired() )
							Delayed_Start();
					}
				}

				OSP( tscale );
				return;
			}

			// Get current combined engine efficency
			Get_Engine_Efficiency();

			// Update
			m_root.Update_Hierarchy();

			// Get a clamped efficency value so engines do not totatlly disappear
			if( m_max_health > 0.0f )
				eff = (m_efficiency < 0.5f) ? 0.5f : m_efficiency;
			else
				eff = 1.0f;

			// Overide if destroyed
			if( m_mode == BLM_Destroyed )
				eff = 0.0f;

			// Sync this assemblys position and speed
			bool overide = false;

			if( (m_parent != null) && (m_parent.m_type == O_NME_Asm) )
			{
				NME_Asm pa = (NME_Asm)m_parent;

				if( pa.m_health > 0.0f )
				{
					switch( m_mode )
					{
						case BLM_Active:
						case BLM_Crash:
							m_speed = pa.m_speed;
							m_spos  = pa.m_spos;
							overide = true;
							break;
					}
				}
			}

			// Editor pause
			if( app.m_disable )
				return;

			// Normal opperation
			if( !overide )
			{
				vec = (m_speed * tscale) * eff;

				switch( m_mode )
				{
					case BLM_Active:
					case BLM_Crash:
						m_spos += vec;

						if( m_spos >= 1.0f )
							m_spos -= 1.0f;
						break;
				}
			}

			// Any damage levels
			if( m_efficiency < 1.0f )
			{
				if( m_dlvl_sz > 1 )
				{
					// Alive or dead frames only
					if( m_dlvl_sz == 2 )
					{
						m_dlvl = (m_crash > 0.0) ? 0u : 1u;
					}

					// Some damage levels
					else
					{
						// Not crashed yet
						if( m_crash > 0.0 )
						{
							if( (m_max_health > 0.0f) && (m_efficiency > 0.0f) )
							{
								float ie = 1.0f - m_efficiency;
								float dl = (float)(m_num_dlvls - 2);

								m_dlvl = (uint)(ie * dl);
							}
							else
							{
								m_dlvl = m_num_dlvls - 2;
							}
						}

						// Crashed
						else
						{
							m_dlvl = m_num_dlvls - 1;
						}
					}
				}
			}
			else
			{
				m_dlvl = 0;
			}

			// Update part and object hierarchy
			for( i=0, rh=0; i<m_size; i++ )
			{
				p = m_flat_list[ i ];

				if( p != null )
				{
					p.Update_Hierarchy( m_pos, m_rot );
				}
			}

			// Find asemblies nearest position
			float nr = float.MaxValue;

			m_clipped = true;

			for( i=0, m_pos=new v2d(0,0), m_osp=new v2d(0,0); i<m_size; i++ )
			{
				p = m_flat_list[ i ];

				if( p != null )
				{
					// Clipp status
					if( !p.m_clipped )
						m_clipped = false;

					// Find nearest part to the player
					v = p.m_pos - app.m_player.m_pos;
					r = v.Magnitude();

					if( r < nr )
					{
						nr    = r;
						m_pos = p.m_pos;
						m_osp = p.m_osp;
					}
				}
			}

			Clip( m_clipped );

			// Current mode
			switch( m_mode )
			{
				case BLM_Active:
					if( m_max_health > 0.0f )
					{
						float teff = (float)rh / (float)m_max_health;
						float tdif = m_efficiency - teff;

						if( m_efficiency < 0.01f )
						{
							Destroy();
						}
					}
					else
					{
						m_efficiency = 1.0f;
					}
					break;

				case BLM_Crash:
					m_crash  = m_timer.Percent_Remaining();
					m_cscale = 0.75f + (m_crash * 0.25f);

					for( i=0; i<m_size; i++ )
					{
						p = m_flat_list[ i ];

						if( p != null )
						{
//							p->Get_Engine_Efficiency( &cval, &ival );
//
//							nval = m_crash * 0.5f;
//							if( nval > cval )
//								nval = cval;
//
							p.Set_Engine_Efficiency( m_crash * 0.5f );

//m_scale_offset = m_iscale * -0.5f;

							p.Rescale( m_scale_offset, m_crash );
						}
					}

					if( m_crash == 0.0f )
					{
						m_mode = BLM_Explode;
					}
					break;

				case BLM_Explode:
					app.Shake_Camera( 1.0f, new v2d(0.015f, 0.0275f) );


					for( i=0; i<m_size; i++ )
					{
						val = 0;
						p = m_flat_list[ i ];

						if( p != null )
						{
							p.Squish();

							for( j=0; j<p.m_num_systems; j++ )
							{
								Object o = p.m_systems[ j ];

								if( o != null )
									val += o.Get_Value();
							}

							p.Set_Engine_Efficiency( 0.0f );
							p.Kill();

							app.Add_Bonus_Cash( p.m_pos, val );
						}
					}

					m_mode = BLM_Destroyed;

					// Now that the assembly is gone can we exit the level???
					app.m_level.Exit_ID_Check( (int)m_id );
					Inform_All();
					break;

				case BLM_Disabled:
				case BLM_Destroyed:
					for( i=0; i<m_size; i++ )
					{
						p = m_flat_list[ i ];

						if( p != null )
						{
							p.Set_Engine_Efficiency( 0.0f );
							p.m_vec = new v2d(0,0);
						}
					}

					m_speed = 0.0f;
					break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Render()
		{
			if( m_clipped )
				return;

			if( m_delayed_by != null )
				return;

			uint           i;
			NME_Asm_Object ao;

			for( i=0; i<m_size; i++ )
			{
				ao = m_flat_list[ i ];

				if( ao != null )
				{
					ao.Render();
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Damage( Zap z )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"|c000255000Assembly\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
			// Waiting for a special object to start?
			if( m_delayed && (nme == m_delayed_by) )
			{
				Delayed_Start();
				return;
			}

			// Remove
			// ORIGINAL BUG: the flat list is deleted but m_size is left as is, so the next Update dereferences a
			// null list. Only reachable when an object informs a running assembly (no shipped level does this).
			for( uint i=0; i<m_size; i++ )
			{
				m_flat_list[ i ].Remove();
			}

			m_flat_list = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public v2d Get_Checkpoint()
		{
			App   app = App.app;
			uint  i;
			v2d   s, d, b, v, z;
			float r, n;
			bool  f;

			// C++ b and f are uninitialised locals, set to 0 here
			b = new v2d(0,0);
			f = false;

			/*
			z = m_flat_list[ 0 ]->m_pos;

			for( i=0, n=0.0f, v=v2d(0,0); i<m_size; i++ )
			{
				if( m_flat_list[i] )
				{
					s = m_flat_list[i]->m_pos;
					d = s - z;
					r = d.Magnitude();

					if( r >= n )
					{
						n = r;
						b = s;
						f = true;
					}
				}
			}

			if( f )
			{
				v = z - b;
				v.Set_Length( 0.5f );

				b -= v;
			}
			*/

			z = app.m_player.m_pos;

			for( i=0, n=float.MaxValue; i<m_size; i++ )
			{
				if( m_flat_list[i] != null )
				{
					s = m_flat_list[i].m_pos;
					d = s - z;
					r = d.Magnitude();

					if( r < n )
					{
						n = r;
						b = s;
						f = true;
					}
				}
			}

			// ORIGINAL BUG: f is never initialised in the C++ (it only matters for an empty flat list)
			if( f )
			{
				v = z - b;
				v.Set_Length( 0.5f );

				b += v;
			}

			return( b );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Edges()
		{
			float step, sloc;
			uint  i;
			v2d   pos;

			m_left_edge  = float.MaxValue;
			m_right_edge = 0.0f;
			step         = 1.0f / 100.0f;
			sloc         = 0.0f;
			pos          = new v2d(0,0);

			for( i=0; i<100; i++ )
			{
				m_spline.Get_Position_Linear( sloc, ref pos );

				if( pos.x < m_left_edge )
					m_left_edge = pos.x;

				if( pos.x > m_right_edge )
					m_right_edge = pos.x;

				sloc += step;
			}

			// Add abit extra
			m_left_edge  -= 1.0f;
			m_right_edge += 1.0f;

			// Extra for BIG assemblies
			m_left_edge  -= m_clip_range;
			m_right_edge += m_clip_range;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clip( bool state )
		{
			uint           i;
			NME_Asm_Object o;

			for( i=0; i<m_size; i++ )
			{
				o = m_flat_list[ i ];
				if( o != null )
					o.Clip( state );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Reveal( NME_Asm_Object destroyed )
		{
			uint           i;
			NME_Asm_Object o;

			for( i=0; i<m_size; i++ )
			{
				o = m_flat_list[ i ];
				if( o != null )
					o.Reveal( destroyed );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Explode( NME_Asm_Part here, bool recurse )
		{
			uint           i;
			NME_Asm_Object o;

			here.m_hide = true;

			for( i=0; i<here.m_num_objects; i++ )
			{
				o = here.m_objects[i];
				if( o != null )
				{
					Reveal( o );
					o.Explode( true, false );
				}
			}

			if( recurse )
				for( i=0; i<here.m_num_parts; i++ )
					Explode( here.m_parts[i], recurse );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Explode()
		{
			uint           i;
			NME_Asm_Object o;

			for( i=0; i<m_size; i++ )
			{
				o = m_flat_list[ i ];
				if( o != null )
					o.Explode( true, false );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Find_Refs()
		{
			App app = App.app;

			if( m_delayed_by_id > 0 )
			{
				m_delayed_by = app.Find_Object( m_delayed_by_id );

				if( m_delayed_by != null )
					m_delayed_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + m_delayed_by_id );
			}
		}
	}
}
