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
//   - Refactor Phase 4c: NME_Asm_Object is the component on the AssemblyObject prefab
//     (Assets/Prefabs/Enemies/AssemblyObject.prefab, made by Iridium > Make Enemy Prefabs). Objects.Make puts a
//     fresh one on a pooled instance of the prefab; App drives it. Split from NME_Asm.cs (one class per file, so
//     that each can be a prefab component).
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
	// ==============================================================================================================
	// Refactor Phase 5 (update order): after its assembly, before the systems on it, which read its clipping
	[UnityEngine.DefaultExecutionOrder( -25 )]
	public class NME_Asm_Object : NME
	{
		[NonSerialized]		// hides Object.m_parent: Unity cannot serialize two fields of one name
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

		public override void On_Make()
		{
			base.On_Make();

			Effect_Scorch.Forget( this );		// (the marks of the part this object was before)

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
			aspect = app.m_window.Get_Viewport_Aspect();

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
						n = nme_structure = Objects.Make<NME_Structure>();
						nme_structure.Init( this, "Reactor", p, sz, 0xffffffff, 1.0f, 0 );

						nme_structure.m_critical = true;
						break;

					case Asm_Attach_Kind.Turret:
						n = nme_turret = Objects.Make<NME_Turret>();
						nme_turret.Init( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Launcher:
						n = nme_launcher = Objects.Make<NME_Launcher>();
						nme_launcher.Init( this, a.m_sub_type, p, 0.0f, sz, 0xffffffff, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Silo_Turret:
						n = nme_silo = Objects.Make<NME_Silo>();
						max_regen = a.m_has_max_regen ? a.m_max_regen : 0xffff;
						nme_silo.Init_Turret( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
						break;

					case Asm_Attach_Kind.Silo_Launcher:
						n = nme_silo = Objects.Make<NME_Silo>();
						max_regen = a.m_has_max_regen ? a.m_max_regen : 0xffff;
						nme_silo.Init_Launcher( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
						break;

					case Asm_Attach_Kind.Silo_Mine:
						n = nme_silo = Objects.Make<NME_Silo>();

						if( a.m_has_max_regen )
							max_regen = a.m_max_regen;
						else
							// ORIGINAL BUG: reads the silo's m_max_child / m_shells before Init_Mines has set them
							// (the local max_child / shells were probably meant).
							max_regen = (nme_silo.m_max_child >> 1) * nme_silo.m_shells;

						nme_silo.Init_Mines( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen, a.m_max_child, a.m_radius, a.m_speed, a.m_shells, a.m_gap );
						break;

					case Asm_Attach_Kind.Silo_Rocket:
						n = nme_silo = Objects.Make<NME_Silo>();
						max_regen = a.m_has_max_regen ? a.m_max_regen : 0xffff;
						nme_silo.Init_Rocket( this, a.m_sub_type, p, sz, 0xffffffff, 1.0f, 0, max_regen );
						break;

					case Asm_Attach_Kind.Engine:
						n = nme_engine = Objects.Make<NME_Engine>();
						nme_engine.Init( this, p, angle, sz, 0, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Radar:
						n = nme_structure = Objects.Make<NME_Structure>();
						nme_structure.Init( this, "Radar_Track", p, sz, 0xffffffff, 1.0f, 0 );
						break;

					case Asm_Attach_Kind.Greeble:
						n = nme_greeble = Objects.Make<NME_Greeble>();
						nme_greeble.Init( this, a.m_greeble, p, 0.0f, sz, 0xffffffff, m_scale, 0 );
						break;

					case Asm_Attach_Kind.Structure:
						n = nme_structure = Objects.Make<NME_Structure>();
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

			app.m_spawner.Add( (NME)this );

			if( m_hidden_by != null )
				return;

			for( uint i=0; i<m_num_systems; i++ )
				app.m_spawner.Add( (NME)m_systems[ i ] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Remove()
		{
			App app = App.app;

			for( uint i=0; i<m_num_systems; i++ )
			{
				app.m_spawner.Remove( (NME)m_systems[ i ] );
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

			app.m_spawner.Add( (NME)this );

			for( uint i=0; i<m_num_systems; i++ )
			{
				app.m_spawner.Add( (NME)m_systems[ i ] );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Hidden, or a bare part of an assembly that is out of action: neither it nor what is on it is drawn or settled
		bool Part_Hidden()
		{
			if( m_hidden_by_obj != null )
				return( true );

			if( m_part.m_hide )
				return( true );

			return( (m_num_systems == 0) && ((m_assembly.m_mode == BLM_Disabled) || (m_assembly.m_mode == BLM_Destroyed)) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Whether the part is on the screen and the cell for its damage, then what is on it
		public override void Settle()
		{
			int   f;
			float r;

			if( Part_Hidden() )
				return;

			if( m_gfx != null )
			{
				// Off screen
				r         = m_assembly.m_clip_range;
				m_clipped = App.Clip_Screen( m_osp, new v2d(r,r) );

				if( m_clipped )
					return;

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
			}

			for( f=0; f<m_num_systems; f++ )
			{
				m_systems[ f ].Settle();

				if( m_systems[ f ].m_type == O_NME_Silo )
					((NME_Silo)m_systems[ f ]).Settle_Children();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		protected override void Show( Draw_Order.View view )
		{
			int f;

			if( Part_Hidden() )
				return;

			// What is mounted here is part of this assembly, with the part in view or not. (A part's ground and air views
			// are only for what is mounted on it, and mark nothing)
			if( view == Draw_Order.View.Assembly )
				Mark_Mounted();

			if( m_gfx != null )
			{
				if( m_clipped )
					return;

				if( view == Draw_Order.View.Assembly )
				{
					Object_Picture hull  = m_assembly.m_picture;
					int            shown = hull.Bodies_Used;

					hull.Keep( m_gfx, m_cell, m_osp, m_size * m_scale, m_rot, m_colour, Anchor.Centre, Blend.Alpha_Clamp );

					if( hull.Bodies_Used > shown )
						Effect_Scorch.Hull_Shown( this, hull.Body( shown ) );
				}
			}

			for( f=0; f<m_num_systems; f++ )
			{
				m_systems[ f ].Show_As( view );

				if( m_systems[ f ].m_type == O_NME_Silo )
				{
					NME_Silo silo = (NME_Silo)m_systems[ f ];

					silo.Show_Children( view );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Tells the pictures of what is mounted here which assembly they are on
		void Mark_Mounted()
		{
			for( int f=0; f<m_num_systems; f++ )
			{
				if( !ReferenceEquals( m_systems[ f ].m_picture, null ) )
					m_systems[ f ].m_picture.Drawn_On_Assembly( m_assembly.m_block );

				if( m_systems[ f ].m_type == O_NME_Silo )
					((NME_Silo)m_systems[ f ]).Mark_Children( m_assembly.m_block );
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

				app.m_spawner.Remove( o );
			}

			m_parent = null;

			app.m_spawner.Remove( this );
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
						app.m_spawner.Add( (NME)m_systems[ i ] );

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

			app.Add_Explosion( ex, gl, m_pos, new v2d(0,0), 6, new v2d(0.9f, 1.1f), m_size.x*1.6f, 0.04f, new v2d(0.00025f, 0.00125f), new v2d(0.085f,-1), m_scale, frand(), debris: m_size.x >= Effect_Debris.MIN_OBJECT );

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
				n = app.m_spawner.m_nme[ i ];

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
}
