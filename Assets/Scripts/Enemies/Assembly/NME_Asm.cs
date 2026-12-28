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
//   - Refactor Phase 4: the assemblies are built from the prefabs (Asm_Def, Assets/Prefabs/Assemblies). The .ass
//     file loaders are editor only (Assets/Editor/Assembly/AssemblyFileLoader.cs, for AssemblyCheck).
//   - Refactor Phase 4c: NME_Asm is the component on the Assembly prefab (Assets/Prefabs/Enemies/Assembly.prefab,
//     made by Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on a pooled instance of the prefab;
//     App drives it. NME_Asm_Object is in NME_Asm_Object.cs.
//   - Refactor Phase 5 (James, 2026-12-21): an assembly flies its object's path spline (Path_Curve; a Bezier
//     Solution spline), in place of the Spline2 NMEUtil.Make_Spline built.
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
	// What the game keeps of the .ass tokens (the tokens and the file loaders are editor only since refactor Phase
	// 4b: Assets/Editor/Assembly/AssemblyFileLoader.cs)
	// ==============================================================================================================
	public static class NSM
	{
		public static uint no_name_counter = 0;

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

		// Refactor Phase 4a: a "damage" / "break" line from the assembly prefab (index -1 when the line gave none,
		// as the original loader left it)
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
					obj = Objects.Make<NME_Asm_Object>();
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
				m_rot += m_spin * app.m_window.Get_Time_Scale() * m_assembly.m_efficiency;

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
									new_asm.Tick( 1.0f );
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

	// Refactor Phase 5 (update order): before the parts and systems it places
	[UnityEngine.DefaultExecutionOrder( -30 )]
	public class NME_Asm : NME
	{
		// An assembly is rendering its parts (App's assembly pass): their bodies show. The ground pass renders some
		// parts too, for their systems; their bodies were cleared again before being drawn
		public static bool s_drawing;

		public const uint MAX_DLevel = 16;

		// Used for export
		public string           m_filename;

		// Damage levels
		public uint             m_dlvl, m_num_dlvls, m_dlvl_sz;

		// Start of the Hierarchy
		public NME_Asm_Part     m_root;

		// Flatterned hierarchy sorted by scale
		[NonSerialized]		// hides Object.m_size: Unity cannot serialize two fields of one name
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
		public Path_Curve       m_spline = new Path_Curve();
		public float            m_spos, m_speed, m_crash, m_cscale;
		public float            m_slen, m_unit;

		public bool             m_loop, m_gravity_crash, m_ground_based, m_reverse;
		public float            m_scale_offset, m_initial_pwr;

		public float            m_left_edge, m_right_edge;

		public float            m_clip_range;

		public NME_Asm          m_original;

		public override void On_Make()
		{
			base.On_Make();

			m_picture = GetComponent<Object_Picture>();
			m_picture.Clear();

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
		// Refactor Phase 4a: Load from the assembly prefab (Assets/Prefabs/Assemblies), as the original loader
		// loaded data/assemblies/<assembly>.ass (AssemblyFileLoader in the editor; AssemblyCheck compares the two)
		// Refactor Phase 5 (James, 2026-12-21): path is the spline the assembly flies (Path_Curve), in place of the
		// polygon Make_Spline built a Spline2 from
		public bool Load( Path_Curve path, string assembly, Asm_Def d, float scale )
		{
			App app = App.app;

			if( d == null )
			{
				return( false );
			}

			m_filename = assembly;

			// Path
			m_spline = path;
			m_slen   = path.m_length;
			m_unit   = path.m_unit;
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

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab (the path from the spline)
		public bool Setup( Spawn_Assembly s )
		{
			App app = App.app;

			if( s.Point_Count() == 0 )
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
			m_parent        = s.m_has_parent ? app.m_objects.Find( s.m_parent_id ) : null;

			if( s.m_reverse )           m_reverse       = true;
			if( s.m_has_delayed_by )    m_delayed_by_id = s.m_delayed_by_id;

			if( !s.Assembly_Mode_Ok() )
				return( false );

			if( !Load( Path_Curve.From_Spawn( s, m_reverse ), s.Asm_Name(), GameData.Get().Find_Assembly( s.Asm_Name() ), s.m_zoom ) )
			{
				App.Error( false, "Failed to load external assembly setup file \"" + s.Asm_Name() + "\"\n" );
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

			NME_Asm new_asm = Objects.Make<NME_Asm>();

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
			app.m_spawner.Add( new_asm );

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
		public override void Tick( float tscale )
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
		public override void Settle()
		{
			if( m_clipped || (m_delayed_by != null) )
				return;

			for( uint i=0; i<m_size; i++ )
			{
				if( m_flat_list[ i ] != null )
					m_flat_list[ i ].Settle();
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

			// The parts' bodies are the assembly's picture, one over another in this order
			m_picture.m_shadow_reach = m_crash;
			s_drawing                = true;

			for( i=0; i<m_size; i++ )
			{
				ao = m_flat_list[ i ];

				if( ao != null )
				{
					ao.Render();
				}
			}

			s_drawing = false;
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
				m_delayed_by = app.m_objects.Find( m_delayed_by_id );

				if( m_delayed_by != null )
					m_delayed_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + m_delayed_by_id );
			}
		}
	}
}
