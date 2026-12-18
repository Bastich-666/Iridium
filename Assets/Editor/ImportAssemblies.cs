// --------------------------------------------------------------------------------------------------------------
// Import Assemblies (refactor Phase 4a): each original data/assemblies/<file>.ass becomes a prefab in
// Assets/Prefabs/Assemblies (Asm_Def > Asm_Part_Def > Asm_Object_Def > Asm_Attach), registered in GameData.
// The prefabs are the master copy; re-running the import overwrites any edits made to them.
//
// The files are read with copies of the original loader's loops (NME_Asm::Load, NME_Asm_Part::Load,
// NME_Asm_Object::Load and Load_System), keeping the values as written: the game applies the zoom, the aspect and
// the path's unit as the loader did. A file is refused when the prefab could not give the game what the file
// loader gave it (or the loader fails on it): a reason is logged. AssemblyCheck compares the game's assemblies
// from the prefabs with the file loader's.
//
// Not imported: "d7b - Copy" (a copy of d7b, James); rota_nasty is refused (ORIGINAL BUG: the Attach comment check
// tests the previous line's last parameter, so its commented-out launcher is read as a system and the loader
// fails). Neither is used by a level.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Iridium.CRT;

namespace Iridium.EditorTools
{
	public static class ImportAssemblies
	{
		public const string FOLDER = "Assets/Prefabs/Assemblies";

		static readonly HashSet<string> s_not_imported = new HashSet<string>( StringComparer.OrdinalIgnoreCase )
		{
			"d7b - Copy",
		};

		// Why the file being read is refused (null: not refused), and notes on what it holds
		static string       s_refused;
		static List<string> s_notes = new List<string>();

		// ----------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Import Assemblies" )]
		public static void Import_Menu()
		{
			if( !EditorUtility.DisplayDialog( "Import Assemblies",
			                                  "Replaces every assembly prefab in " + FOLDER + " with the original .ass files, losing any edits made to them in Unity.\n\nImport anyway?",
			                                  "Import", "Cancel" ) )
				return;

			Import();
		}

		// Batch mode: -executeMethod Iridium.EditorTools.ImportAssemblies.Import
		public static void Import()
		{
			string dir = ImportDataTables.ORIGINAL_ROOT + "data/assemblies";

			if( !Directory.Exists( dir ) )
			{
				Debug.LogError( "ASSEMBLIES: original folder not found: " + dir );
				return;
			}

			string[] files = Directory.GetFiles( dir, "*.ass" );

			Array.Sort( files, StringComparer.Ordinal );

			ImportLevels.Make_Folder( FOLDER );

			List<Asm_Def> defs     = new List<Asm_Def>();
			List<string>  refused  = new List<string>();
			int           objects  = 0, systems = 0;

			foreach( string file in files )
			{
				string name = Path.GetFileNameWithoutExtension( file );

				if( s_not_imported.Contains( name ) )
					continue;

				GameObject root = Parse( name );

				foreach( string n in s_notes )
					Debug.Log( "ASSEMBLIES: " + name + ": " + n );

				if( root == null )
				{
					refused.Add( name );
					Debug.LogWarning( "ASSEMBLIES: " + name + " not imported: " + s_refused );
					continue;
				}

				objects += root.GetComponentsInChildren<Asm_Object_Def>( true ).Length;
				systems += root.GetComponentsInChildren<Asm_Attach>( true ).Length;

				GameObject prefab = PrefabUtility.SaveAsPrefabAsset( root, FOLDER + "/" + name + ".prefab" );

				UnityEngine.Object.DestroyImmediate( root );

				defs.Add( prefab.GetComponent<Asm_Def>() );
			}

			GameData gd = GameData.Get();

			gd.m_assemblies = defs.ToArray();
			gd.Reset_Lookup();
			EditorUtility.SetDirty( gd );
			AssetDatabase.SaveAssets();

			Debug.Log( "ASSEMBLIES: " + defs.Count + " assemblies written to " + FOLDER + " (" + objects + " objects, " + systems +
			           " systems); not imported: " + string.Join( ", ", s_not_imported ) +
			           (refused.Count > 0 ? "; refused: " + string.Join( ", ", refused ) : "") );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The prefab's hierarchy (not saved), or null if refused (s_refused says why)
		public static GameObject Parse( string file )
		{
			s_refused = null;
			s_notes.Clear();

			GameObject root = ImportLevels.With_Originals( () => Parse_Assembly( file ) );

			if( (root != null) && (s_refused != null) )
			{
				UnityEngine.Object.DestroyImmediate( root );
				root = null;
			}

			return( root );
		}

		static void Refuse( string why )
		{
			if( s_refused == null )
				s_refused = why;
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm::Load
		static GameObject Parse_Assembly( string file )
		{
			CFile f = new CFile();

			if( !f.Load( "data/assemblies/" + file + ".ass" ) )
			{
				Refuse( "file not found" );
				return( null );
			}

			GameObject go = new GameObject( file );
			Asm_Def    d  = go.AddComponent<Asm_Def>();
			string     buf;
			uint       token, fp;
			int        ignore = 0, parts = 0;
			bool       closed = false;

			d.m_file = file;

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

				token = Asm_Tokens.nsm_tokens.Match( buf );

				switch( token )
				{
					case Asm_Tokens.NSM_comment_begin:    ignore++;    break;
					case Asm_Tokens.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
					continue;

				if( token == Asm_Tokens.NSM_block_end )
				{
					closed = true;
					break;
				}

				switch( token )
				{
					case Asm_Tokens.NSM_name:
						f.Get_String( out buf, 512 );
						d.m_name = Name( buf, "assembly name" );
						break;

					case Asm_Tokens.NSM_num_levels:
						f.Get_u32( out d.m_num_levels );
						if( d.m_num_levels > NME_Asm.MAX_DLevel )
							s_notes.Add( "num_levels " + d.m_num_levels + " is over " + NME_Asm.MAX_DLevel + " (the loader reports it and has no damage levels)" );
						break;

					case Asm_Tokens.NSM_part:
						if( ++parts > 1 )
							Refuse( "more than one root part" );

						d.m_root = Parse_Part( f, go.transform );
						break;

					case Asm_Tokens.NSM_clip_range:
						f.Get_Float( out d.m_clip_range );
						break;
				}
			}

			if( !closed )
				Refuse( "the assembly block is not closed (the loader fails)" );

			return( go );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Part::Load
		static Asm_Part_Def Parse_Part( CFile f, Transform parent )
		{
			GameObject   go = new GameObject( "part" );
			Asm_Part_Def p  = go.AddComponent<Asm_Part_Def>();
			string       buf;
			uint         token, fp, cidx = 0, pidx = 0;
			int          ignore = 0;
			v2d          v      = new v2d( 0, 0 );
			bool         objects_given = false, parts_given = false;

			go.transform.SetParent( parent, false );

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
					break;

				if( Asm_Tokens.Is_Comment( buf ) )
				{
					f.Set_Position( fp );
					f.Get_Line( out buf, 512 );
					continue;
				}

				token = Asm_Tokens.nsm_tokens.Match( buf );

				switch( token )
				{
					case Asm_Tokens.NSM_comment_begin:    ignore++;    break;
					case Asm_Tokens.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
					continue;

				if( token == Asm_Tokens.NSM_block_end )
				{
					if( cidx < p.m_num_objects )
						s_notes.Add( "part " + p.m_name + " declares " + p.m_num_objects + " objects and has " + cidx );

					if( pidx < p.m_num_parts )
						s_notes.Add( "part " + p.m_name + " declares " + p.m_num_parts + " parts and has " + pidx );

					go.name = "part " + p.m_name;
					return( p );
				}

				switch( token )
				{
					case Asm_Tokens.NSM_name:
						f.Get_String( out buf, 512 );
						p.m_name = Name( buf, "part name" );
						break;

					case Asm_Tokens.NSM_break:
						f.Get_Line( out buf, 512 );
						p.m_break.Add( Parse_Link( buf ) );

						if( p.m_break.Count > NME_Asm_Link.MAX_ALINK )
							Refuse( "part " + p.m_name + " has more than " + NME_Asm_Link.MAX_ALINK + " break lines" );
						break;

					case Asm_Tokens.NSM_Explode:
						f.Get_Bool( out p.m_explode );
						break;

					case Asm_Tokens.NSM_spline:
						f.Get_Float( out p.m_spline );
						p.m_has_spline = true;
						break;

					case Asm_Tokens.NSM_facing:
						f.Get_Bool( out p.m_facing );
						break;

					case Asm_Tokens.NSM_offset:
						f.Get_v2d( ref v );
						p.m_offset = new Vector2( v.x, v.y );
						break;

					case Asm_Tokens.NSM_angle:
						f.Get_Float( out p.m_angle );
						break;

					case Asm_Tokens.NSM_spin:
						f.Get_Float( out p.m_spin );
						break;

					case Asm_Tokens.NSM_num_objects:
						if( objects_given || (cidx > 0) )
							Refuse( "part " + p.m_name + " declares num_objects again or after its objects" );

						objects_given = true;
						f.Get_u32( out p.m_num_objects );
						break;

					case Asm_Tokens.NSM_object:
					{
						Asm_Object_Def o = Parse_Object( f, go.transform );

						if( o != null )
						{
							if( cidx++ >= p.m_num_objects )
								Refuse( "part " + p.m_name + " has more objects than num_objects (the loader fails)" );

							p.m_children.Add( o );
						}
						break;
					}

					case Asm_Tokens.NSM_num_parts:
						if( parts_given || (pidx > 0) )
							Refuse( "part " + p.m_name + " declares num_parts again or after its parts" );

						parts_given = true;
						f.Get_u32( out p.m_num_parts );
						break;

					case Asm_Tokens.NSM_part:
					{
						Asm_Part_Def c = Parse_Part( f, go.transform );

						if( c != null )
						{
							if( pidx++ >= p.m_num_parts )
								Refuse( "part " + p.m_name + " has more parts than num_parts (the loader fails)" );

							p.m_children.Add( c );
						}
						break;
					}
				}
			}

			Refuse( "part " + p.m_name + " is not closed" );
			return( null );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Object::Load
		static Asm_Object_Def Parse_Object( CFile f, Transform parent )
		{
			GameObject     go = new GameObject( "object" );
			Asm_Object_Def o  = go.AddComponent<Asm_Object_Def>();
			string         buf;
			uint           token, fp;
			int            ignore   = 0;
			v2d            v        = new v2d( 0, 0 );
			bool           attached = false;

			go.transform.SetParent( parent, false );

			while( true )
			{
				fp = f.Get_Position();

				if( f.Get_String( out buf, 512 ) == 0 )
					break;

				if( Asm_Tokens.Is_Comment( buf ) )
				{
					f.Set_Position( fp );
					f.Get_Line( out buf, 512 );
					continue;
				}

				token = Asm_Tokens.nsm_tokens.Match( buf );

				switch( token )
				{
					case Asm_Tokens.NSM_comment_begin:    ignore++;    break;
					case Asm_Tokens.NSM_comment_end:      ignore--;    break;
				}

				if( ignore != 0 )
					continue;

				if( token == Asm_Tokens.NSM_block_end )
				{
					if( string.IsNullOrEmpty( o.m_name ) )
						s_notes.Add( "an object has no name (the game names it NoName<n>)" );

					go.name = "object " + o.m_name;
					return( o );
				}

				// The systems are made with the object's values as they stand at "attach": the prefab gives them the
				// final values, so nothing may follow it
				if( attached && (token != 0xffffffff) && (token <= Asm_Tokens.NSM_attach) )
					Refuse( "object " + o.m_name + " gives " + buf + " after attach" );

				switch( token )
				{
					case Asm_Tokens.NSM_name:
						f.Get_String( out buf, 512 );
						o.m_name = Name( buf, "object name" );
						break;

					case Asm_Tokens.NSM_damage:
						f.Get_Line( out buf, 512 );
						o.m_damage.Add( Parse_Link( buf ) );

						if( o.m_damage.Count > NME_Asm_Link.MAX_ALINK )
							Refuse( "object " + o.m_name + " has more than " + NME_Asm_Link.MAX_ALINK + " damage lines" );
						break;

					case Asm_Tokens.NSM_spridx:
						f.Get_s32( out o.m_spridx );
						break;

					case Asm_Tokens.NSM_scale:
						f.Get_Float( out o.m_scale );
						break;

					case Asm_Tokens.NSM_offset:
						f.Get_v2d( ref v );
						o.m_offset = new Vector2( v.x, v.y );
						break;

					case Asm_Tokens.NSM_angle:
						f.Get_Float( out o.m_angle );
						break;

					case Asm_Tokens.NSM_size:
						f.Get_v2d( ref v );
						o.m_size = new Vector2( v.x, v.y );
						break;

					case Asm_Tokens.NSM_spin:
						f.Get_Float( out o.m_spin );
						break;

					case Asm_Tokens.MSM_relative:
						f.Get_Bool( out o.m_relative );
						break;

					case Asm_Tokens.NSM_attach:
						if( attached )
							Refuse( "object " + o.m_name + " has two attach blocks" );

						attached = true;
						Parse_Systems( f, o );
						break;

					case Asm_Tokens.NSM_hidden_by:
						f.Get_String( out buf, 512 );
						o.m_hidden_by = Name( buf, "hidden_by" );
						break;
				}
			}

			Refuse( "object " + o.m_name + " is not closed" );
			return( null );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Object::Load_System
		static void Parse_Systems( CFile f, Asm_Object_Def o )
		{
			string line, buf, sub_type;
			uint   i, l, num;
			int    para;

			// C++ buf is an uninitialised local, it then holds whatever the last Get_String put in it
			buf = "";

			f.Get_u32( out num );

			if( num == 0 )
				return;

			// Skip open bracket
			f.Get_Line( out line, 512 );

			i = 0;

			while( i < num )
			{
				l = f.Get_Line( out line, 512 );

				// ORIGINAL BUG: tests buf (the previous line's last parameter) instead of line. As buf does not change,
				// the loader would skip lines for ever
				if( Asm_Tokens.Is_Comment( buf ) )
				{
					Refuse( "object " + o.m_name + ": attach line after one ending in a comment (the loader never ends)" );
					return;
				}

				para = 0;

				GameObject go = new GameObject( "system" );
				Asm_Attach a  = go.AddComponent<Asm_Attach>();

				go.transform.SetParent( o.transform, false );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				a.m_pos.x = (float)atof( buf );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				a.m_pos.y = (float)atof( buf );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				a.m_size.x = (float)atof( buf );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				a.m_size.y = (float)atof( buf );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
				a.m_angle = (float)atof( buf );

				CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );

				if( _strcmpi( buf, "reactor" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Reactor;
				}
				else if( _strcmpi( buf, "turret" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Turret;
					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_sub_type = buf;
				}
				else if( _strcmpi( buf, "launcher" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Launcher;
					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_sub_type = buf;
				}
				else if( (_strcmpi( buf, "silo_turret" ) == 0) || (_strcmpi( buf, "silo_launcher" ) == 0) || (_strcmpi( buf, "silo_rocket" ) == 0) )
				{
					a.m_kind = (_strcmpi( buf, "silo_turret" ) == 0)   ? Asm_Attach_Kind.Silo_Turret :
					           (_strcmpi( buf, "silo_launcher" ) == 0) ? Asm_Attach_Kind.Silo_Launcher : Asm_Attach_Kind.Silo_Rocket;

					CFile.Get_String( line, l, para++, out sub_type, 64, CF_Mode.CFM_Standard );
					a.m_sub_type = sub_type;

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) > 0 )
					{
						a.m_has_max_regen = true;
						a.m_max_regen     = (uint)atoi( buf );
					}
				}
				else if( _strcmpi( buf, "silo_mine" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Silo_Mine;

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_max_child = (uint)atoi( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_radius = (float)atof( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_speed = (float)atof( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_shells = (uint)atoi( buf );

					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_gap = (float)atof( buf );

					CFile.Get_String( line, l, para++, out sub_type, 256, CF_Mode.CFM_Standard );
					a.m_sub_type = sub_type;

					if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
					{
						a.m_has_max_regen = true;
						a.m_max_regen     = (uint)atoi( buf );
					}
				}
				else if( _strcmpi( buf, "engine" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Engine;
				}
				else if( _strcmpi( buf, "Radar" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Radar;
				}
				else if( _strcmpi( buf, "Greeble" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Greeble;
					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_greeble = (uint)atoi( buf );
				}
				else if( _strcmpi( buf, "structure" ) == 0 )
				{
					a.m_kind = Asm_Attach_Kind.Structure;
					CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard );
					a.m_sub_type = buf;
				}
				else
				{
					Refuse( "object " + o.m_name + ": unknown system \"" + buf + "\" (the loader fails)" );
					return;
				}

				// Last parameter is number of credits to drop if any
				if( CFile.Get_String( line, l, para++, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
				{
					a.m_has_credits = true;
					a.m_credits     = (uint)atoi( buf );
				}

				go.name = a.m_kind + (string.IsNullOrEmpty( a.m_sub_type ) ? "" : " " + a.m_sub_type);
				o.m_attach.Add( a );
				i++;
			}

			// Skip close bracket
			f.Get_Line( out buf, 512 );
		}

		// ----------------------------------------------------------------------------------------------------------
		// NME_Asm_Link::Load
		static Asm_Link Parse_Link( string line )
		{
			Asm_Link link = new Asm_Link();
			string   buf;
			uint     l = (uint)line.Length;

			CFile.Get_String( line, l, 0, out buf, 256, CF_Mode.CFM_Standard );
			link.m_name = Name( buf, "link name" );

			if( CFile.Get_String( line, l, 1, out buf, 256, CF_Mode.CFM_Standard ) != 0 )
				link.m_index = (int)atoi( buf );

			return( link );
		}

		// A name: the prefab cannot tell an empty name from a missing one
		static string Name( string s, string what )
		{
			if( string.IsNullOrEmpty( s ) )
				Refuse( "empty " + what );

			return( s );
		}
	}
}
