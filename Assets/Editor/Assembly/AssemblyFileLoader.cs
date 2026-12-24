// --------------------------------------------------------------------------------------------------------------
// The original .ass file loader, editor only since refactor Phase 4b: the game builds its assemblies from the
// prefabs (Asm_Def). AssemblyCheck builds the same assemblies with this copy from the original files to compare,
// and Import Assemblies reads the files with the same tokens.
//
// Copies of NME_Asm::Load, NME_Asm_Part::Load, NME_Asm_Object::Load, NME_Asm_Object::Load_System and
// NME_Asm_Link::Load (C++: NME Assembly.cpp) as the port had them before 4b, on the game's classes, plus the setup
// from a level spawn (NME_Asm.Setup) with the file in place of the prefab.
// --------------------------------------------------------------------------------------------------------------

using static Iridium.CRT;
using static Iridium.MiscMath;
using static Iridium.NME_AMode;

namespace Iridium.EditorTools
{
	// ==============================================================================================================
	// Tokens (the port's NSM)
	// ==============================================================================================================
	public static class Asm_Tokens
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

		public static IOToken nsm_tokens = Make_Tokens();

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
	}

	// ==============================================================================================================
	// The loader
	// ==============================================================================================================
	public static class AssemblyFileLoader
	{
		// NME_Asm.Setup( Spawn_Assembly ), loading data/assemblies/<s.m_assembly>.ass from the original folder
		public static bool Setup( NME_Asm a, Spawn_Assembly s )
		{
			App app = App.app;

			if( s.Point_Count() == 0 )
			{
				App.Error( false, "Assembly ships require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			// Default paramter values
			a.m_id            = s.m_id;
			a.m_loop          = s.m_loop;
			a.m_ground_based  = s.m_ground_based;
			a.m_gravity_crash = s.m_gravity_crash;
			a.m_speed         = s.m_has_speed ? s.m_speed : 0.001f;
			a.m_parent        = s.m_has_parent ? app.m_objects.Find( s.m_parent_id ) : null;

			if( s.m_reverse )           a.m_reverse       = true;
			if( s.m_has_delayed_by )    a.m_delayed_by_id = s.m_delayed_by_id;

			if( !s.Assembly_Mode_Ok() )
				return( false );

			if( !Load( a, Path_Curve.From_Spawn( s, a.m_reverse ), s.m_assembly, s.m_zoom ) )
			{
				App.Error( false, "Failed to load external assembly setup file \"" + s.m_assembly + "\"\n" );
				return( false );
			}

			a.Delayed( null, s.m_delay_range, s.m_delay_seconds );

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm::Load, from the original folder (refactor Phase 5: path is the path spline's curve, as NME_Asm.Load)
		public static bool Load( NME_Asm a, Path_Curve path, string assembly, float scale )
		{
			App    app = App.app;
			CFile  f   = new CFile();
			string buf;

			uint   token, fp;
			int    ignore;

			buf = "data/assemblies/" + assembly + ".ass";

			// From the original folder (the project has no copies since refactor Phase 4b)
			string root = Game_Files.s_import_root;
			bool   ok;

			Game_Files.s_import_root = ImportDataTables.ORIGINAL_ROOT;

			try
			{
				ok = f.Load( buf );
			}
			finally
			{
				Game_Files.s_import_root = root;
			}

			if( !ok )
			{
				return( false );
			}

			a.m_filename = assembly;

			// Build spline
			a.m_spline = path;
			a.m_slen   = path.m_length;
			a.m_unit   = path.m_unit;
			a.m_gfx  = app.Add_Extra_GFX( assembly );

			// Default parameters
			a.m_spline.Get_Position( 0.0f, out a.m_pos );

			a.m_vec        = new v2d(0,0);
			a.m_efficiency = 1.0f;
			a.m_mode       = BLM_Active;

			ignore = 0;

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
				{
					break;
				}

				// Skip comments
				if( Asm_Tokens.Is_Comment( buf ) )
				{
					f.Set_Position( fp );

					f.Get_Line( out buf, 512 );
					continue;
				}

				// Match token
				token = Asm_Tokens.nsm_tokens.Match( buf );

				// Handle block comments
				switch( token )
				{
					case Asm_Tokens.NSM_comment_begin:    ignore++;    break;
					case Asm_Tokens.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
				{
					continue;
				}

				if( token == Asm_Tokens.NSM_block_end )
				{
					if( a.m_root != null )
					{
						a.Flatten();
					}

					// Scale factor to bottom layer
					a.m_scale_offset -= app.m_level.m_bottom_offset;

					a.Get_Engine_Efficiency();

					a.m_initial_pwr = a.m_max_health;

					a.Setup_Edges();
					return( true );
				}

				switch( token )
				{
					case Asm_Tokens.NSM_name:
						f.Get_String( out buf, 512 );
						a.m_name = buf;
						break;

					case Asm_Tokens.NSM_num_levels:
						f.Get_u32( out a.m_num_dlvls );
						if( a.m_num_dlvls > NME_Asm.MAX_DLevel )
							App.Error( false, string.Format( "Error reading damage levels at {0:x} ???", f.Get_Position() ) );
						else
							if( (a.m_gfx != null) && (a.m_num_dlvls > 0) )
								a.m_dlvl_sz = (uint)a.m_gfx.Get_Num_Cells() / a.m_num_dlvls;
						break;

					case Asm_Tokens.NSM_part:
						a.m_root = new NME_Asm_Part();

						Load_Part( a.m_root, f, a, null, scale );
						break;

					case Asm_Tokens.NSM_clip_range:
						f.Get_Float( out a.m_clip_range );
						break;
				}
			}

			return( false );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Part::Load
		static bool Load_Part( NME_Asm_Part p, CFile f, NME_Asm assembly, NME_Asm_Part parent, float scale )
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

			p.m_assembly = assembly;
			p.m_parent   = parent;

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
					break;

				// Skip comments
				if( Asm_Tokens.Is_Comment( buf ) )
				{
					f.Set_Position( fp );

					f.Get_Line( out buf, 512 );
					continue;
				}

				// Match token
				token = Asm_Tokens.nsm_tokens.Match( buf );

				// Handle block comments
				switch( token )
				{
					case Asm_Tokens.NSM_comment_begin:    ignore++;    break;
					case Asm_Tokens.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
					continue;

				if( token == Asm_Tokens.NSM_block_end )
					return( true );

				switch( token )
				{
					case Asm_Tokens.NSM_name:
						f.Get_String( out buf, 512 );
						p.m_name = buf;
						break;

					case Asm_Tokens.NSM_break:
						f.Get_Line( out buf, 512 );
						Load_Link( p.m_break, buf );
						break;

					case Asm_Tokens.NSM_Explode:
						f.Get_Bool( out p.m_explode );
						break;

					case Asm_Tokens.NSM_spline:
						f.Get_Float( out p.m_ispline );
						p.m_ispline *= scale;
						p.m_spline = p.m_ispline * p.m_assembly.m_unit;
						break;

					case Asm_Tokens.NSM_facing:
						f.Get_Bool( out p.m_face_heading );
						break;

					case Asm_Tokens.NSM_offset:
						f.Get_v2d( ref p.m_offset );
						p.m_offset *= scale;
						break;

					case Asm_Tokens.NSM_angle:
						f.Get_Float( out p.m_angle );
						p.m_angle *= Deg2Rad;
						break;

					case Asm_Tokens.NSM_spin:
						f.Get_Float( out p.m_spin );
						break;

					case Asm_Tokens.NSM_num_objects:
						f.Get_u32( out p.m_num_objects );

						if( p.m_num_objects > 0 )
							p.m_objects = new NME_Asm_Object[ p.m_num_objects ];

						for( i=0; i<p.m_num_objects; i++ )
							p.m_objects[ i ] = null;
						break;

					case Asm_Tokens.NSM_object:
						obj = Objects.Make<NME_Asm_Object>();
						if( Load_Object( obj, f, assembly, p, scale ) )
							p.m_objects[ cidx++ ] = obj;
						break;

					case Asm_Tokens.NSM_num_parts:
						f.Get_u32( out p.m_num_parts );

						if( p.m_num_parts > 0 )
						{
							p.m_parts = new NME_Asm_Part[ p.m_num_parts ];

							for( i=0; i<p.m_num_parts; i++ )
							{
								p.m_parts[ i ] = null;
							}
						}
						break;

					case Asm_Tokens.NSM_part:
						part = new NME_Asm_Part();
						if( Load_Part( part, f, assembly, p, scale ) )
							p.m_parts[ pidx++ ] = part;
						break;
				}
			}

			return( false );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Object::Load
		static bool Load_Object( NME_Asm_Object o, CFile f, NME_Asm assembly, NME_Asm_Part part, float scale )
		{
			string buf;
			uint   token, fp;
			int    ignore;

			ignore = 0;

			o.m_gfx      = assembly.m_gfx;
			o.m_assembly = assembly;
			o.m_part     = part;

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
				{
					break;
				}

				// Skip comments
				if( Asm_Tokens.Is_Comment( buf ) )
				{
					f.Set_Position( fp );

					f.Get_Line( out buf, 512 );
					continue;
				}

				// Match token
				token = Asm_Tokens.nsm_tokens.Match( buf );

				// Handle block comments
				switch( token )
				{
					case Asm_Tokens.NSM_comment_begin:    ignore++;    break;
					case Asm_Tokens.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
				{
					continue;
				}

				if( token == Asm_Tokens.NSM_block_end )
				{
					if( o.m_name == null )
					{
						buf      = string.Format( "NoName{0,3}", ++NSM.no_name_counter );
						o.m_name = buf;
					}

					return( true );
				}

				switch( token )
				{
					case Asm_Tokens.NSM_name:
						f.Get_String( out buf, 512 );
						o.m_name = buf;
						break;

					case Asm_Tokens.NSM_damage:
						f.Get_Line( out buf, 512 );
						Load_Link( o.m_damage, buf );
						break;

					case Asm_Tokens.NSM_spridx:
						f.Get_s32( out o.m_icell );
						break;

					case Asm_Tokens.NSM_scale:
						f.Get_Float( out o.m_scale );
						break;

					case Asm_Tokens.NSM_offset:
						f.Get_v2d( ref o.m_offset );
						o.m_offset *= scale;
						break;

					case Asm_Tokens.NSM_angle:
						f.Get_Float( out o.m_irot );
						o.m_irot *= Deg2Rad;
						break;

					case Asm_Tokens.NSM_size:
						f.Get_v2d( ref o.m_size );
						o.m_size *= scale;
						break;

					case Asm_Tokens.NSM_spin:
						f.Get_Float( out o.m_spin );
						break;

					case Asm_Tokens.MSM_relative:
						f.Get_Bool( out o.m_relative );
						break;

					case Asm_Tokens.NSM_attach:
						Load_System( o, f, scale );
						break;

					case Asm_Tokens.NSM_hidden_by:
						f.Get_String( out buf, 512 );
						o.m_hidden_by = buf;
						break;
				}
			}

			return( false );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Object::Load_System
		static bool Load_System( NME_Asm_Object o, CFile f, float scale )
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
			f.Get_u32( out o.m_num_systems );

			if( o.m_num_systems == 0 )
			{
				return( true );
			}

			// Allocate
			o.m_systems = new Object[ o.m_num_systems ];

			// Skip open bracket
			f.Get_Line( out line, 512 );

			// Load m_num_attach object definitions
			aspect = app.m_window.Get_Viewport_Aspect();
			i      = 0;

			while( i < o.m_num_systems )
			{
				l = f.Get_Line( out line, 512 );

				// Skip comments
				// ORIGINAL BUG: tests buf (the previous line's last parameter) instead of line, so comment lines
				// inside an Attach block are never skipped.
				if( Asm_Tokens.Is_Comment( buf ) )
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

				sz *= scale;

				if( sz.y > 0 )
				{
					sz.y *= aspect;
				}

				p *= o.m_size.x;

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				angle = (float)atof( buf ) * -Deg2Rad;

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

				if( _strcmpi( buf, "reactor") == 0 )
				{
					n = nme_structure = Objects.Make<NME_Structure>();
					nme_structure.Init( o, "Reactor", p, sz, 0xffffffff, 1.0f, 0 );

					nme_structure.m_critical = true;
				}
				else if( _strcmpi( buf, "turret") == 0 )
				{
					n = nme_turret = Objects.Make<NME_Turret>();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_turret.Init( o, buf, p, sz, 0xffffffff, 1.0f, 0 );
				}
				else if( _strcmpi( buf, "launcher") == 0 )
				{
					n = nme_launcher = Objects.Make<NME_Launcher>();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_launcher.Init( o, buf, p, 0.0f, sz, 0xffffffff, 1.0f, 0 );
				}
				else if( _strcmpi( buf, "silo_turret") == 0 )
				{
					n = nme_silo = Objects.Make<NME_Silo>();

					CFile.Get_String( line, l, para++, out sub_type, 64, CF_Mode.CFM_Standard );

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) > 0 )
						max_regen = (uint)atoi( buf );
					else
						max_regen = 0xffff;

					nme_silo.Init_Turret( o, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
				}
				else if( _strcmpi( buf, "silo_launcher") == 0 )
				{
					n = nme_silo = Objects.Make<NME_Silo>();

					CFile.Get_String( line, l, para++, out sub_type, 64, CF_Mode.CFM_Standard );

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) > 0 )
						max_regen = (uint)atoi( buf );
					else
						max_regen = 0xffff;

					nme_silo.Init_Launcher( o, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
				}
				else if( _strcmpi( buf, "silo_mine") == 0 )
				{
					n = nme_silo = Objects.Make<NME_Silo>();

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

					nme_silo.Init_Mines( o, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen, max_child, radius, speed, shells, gap );
				}
				else if( _strcmpi( buf, "silo_rocket") == 0 )
				{
					n = nme_silo = Objects.Make<NME_Silo>();

					CFile.Get_String( line, l, para++, out sub_type, 64, CF_Mode.CFM_Standard );

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) > 0 )
						max_regen = (uint)atoi( buf );
					else
						max_regen = 0xffff;

					nme_silo.Init_Rocket( o, sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
				}
				else if( _strcmpi( buf, "engine") == 0 )
				{
					n = nme_engine = Objects.Make<NME_Engine>();

					nme_engine.Init( o, p, angle, sz, 0, 1.0f, 0 );
				}

				else if( _strcmpi( buf, "Radar") == 0 )
				{
					n = nme_structure = Objects.Make<NME_Structure>();
					nme_structure.Init( o, "Radar_Track", p, sz, 0xffffffff, 1.0f, 0 );
				}
				else if( _strcmpi( buf, "Greeble") == 0 )
				{
					n = nme_greeble = Objects.Make<NME_Greeble>();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_greeble.Init( o, (uint)atoi(buf), p, 0.0f, sz, 0xffffffff, o.m_scale, 0 );
				}
				else if( _strcmpi( buf, "structure") == 0 )
				{
					n = nme_structure = Objects.Make<NME_Structure>();

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

					nme_structure.Init( o, buf, p, sz, 0xffffffff, 1.0f, 0 );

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
				n.m_id = o.m_id;

				// Setup scale to match object the sytem is attached to
				n.m_iscale  =
				n.m_scale   = o.m_scale;

				// Add it
				o.m_systems[ i++ ] = n;
			}

			// Skip close bracket
			f.Get_Line( out buf, 512 );

			// All done
			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Link::Load
		static void Load_Link( NME_Asm_Link k, string line )
		{
			string buf;
			uint   l;

			l = (uint)line.Length;

			CFile.Get_String( line, l, 0, out buf, 256, CF_Mode.CFM_Standard );
			k.m_name[ k.m_count ] = buf;

			if( CFile.Get_String( line, l, 1, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
				k.m_index[ k.m_count ] = (int)atoi( buf );

			// NOTE: no MAX_ALINK bounds check, as the original
			k.m_count++;
		}
	}
}
