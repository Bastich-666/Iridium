// --------------------------------------------------------------------------------------------------------------
// Port of NME Path Walker.h / NME Path Walker.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: NME Path Walker / Simple NME attack patterns
//
// Refactor Phase 4c: NME_Path is the component on the Path prefab (Assets/Prefabs/Enemies/Path.prefab, made by
// Iridium > Make Enemy Prefabs). Objects.Make puts a fresh one on a pooled instance of the prefab; App drives it.
// Split from NME_Path_Walker.cs (one class per file, so that each can be a prefab component).
//
// Refactor Phase 5 (James, 2026-12-21): the walkers fly the object's path spline (Path_Curve; a Bezier Solution
// spline) in place of the Spline2 NMEUtil.Make_Spline built from its points. A path's ships stand child gap x the craft's size apart
// (James: "space between each ship e.g value * graphic size").
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.GMode;
using static Iridium.ZMode;
using static Iridium.ZType;

namespace Iridium
{
	// ==============================================================================================================
	// Refactor Phase 5 (update order): before the ships it places
	[UnityEngine.DefaultExecutionOrder( -30 )]
	public class NME_Path : NME
	{
		public bool              m_active;
		public Path_Curve        m_spline = new Path_Curve();
		public float             m_slen, m_unit;
		public new Timer         m_timer  = new Timer();	// Hides Object::m_timer like the C++ member

		public NME_Craft_Types   m_craft_type;

		public uint              m_num_children;
		public NME_Path_Walker[] m_children;

		public float             m_length;
		public bool              m_loop;
		public bool              m_reverse;

		// Delayed allocation
		public bool              m_delayed;
		public uint              m_delayed_by_id;
		public Object            m_delayed_by;
		public Timer             m_delayed_timer = new Timer();

		// Disable
		public bool              m_disabled;
		public uint              m_disabled_by_id;
		public Object            m_disabled_by;

		// Grouping
		public float             m_child_gap;
		public uint              m_batch_count;
		public uint              m_batch_size;
		public NME_Formation     m_formation;

		// Extents
		public float             m_left_edge, m_right_edge;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void On_Make()
		{
			base.On_Make();

			m_type         = O_NME_Path;

			m_num_children = 0;
			m_children     = null;

			m_active = false;
			m_slen   =
			m_unit   = 0.0f;

			m_craft_type = null;

			m_num_children = 0;
			m_children = null;

			m_length  = 0.0f;
			m_loop    = false;
			m_reverse = false;

			m_delayed       = false;
			m_delayed_by_id = 0;
			m_delayed_by    = null;
			m_delayed_timer.Reset();

			m_disabled       = false;
			m_disabled_by_id = 0;
			m_disabled_by    = null;

			m_child_gap = 0.0f;
			m_batch_count =
			m_batch_size = 0;
			m_formation = null;

			m_left_edge = float.MaxValue;
			m_right_edge = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab (the path from the spline)
		public bool Setup( Spawn_Path s )
		{
			App app = App.app;

			if( s.Point_Count() == 0 )
			{
				App.Error( false, "Paths require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			Clear();

			m_active = true;

			m_craft_type = app.m_nme.Find_Craft( s.Craft_Name() );

			if( s.m_loop )               m_loop           = true;
			if( s.m_has_delayed_by )     m_delayed_by_id  = s.m_delayed_by_id;
			if( s.m_has_disabled_by )    m_disabled_by_id = s.m_disabled_by_id;
			if( s.m_reverse )            m_reverse        = true;

			if( s.m_hard_only && (app.m_gmode != GM_Hard) )
				return( false );

			Setup_Spline( s, m_reverse );
			Setup_Edges();
			Setup_Children( s.m_child_gap, s.m_batch_count, s.m_batch_size, null, s.m_delay_seconds, null );

			m_timer.Set_Seconds( s.m_duration );
			m_id  = s.m_id;

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from the level prefab (the path from the spline)
		public bool Setup_Formation( Spawn_Formation s )
		{
			App app = App.app;

			if( s.Point_Count() == 0 )
			{
				App.Error( false, "Paths require a poly with at least 1 section / 2 points\n" );
				return( false );
			}

			Object        delay_object, disable_object;
			NME_Formation formation;

			Clear();

			m_active = true;

			formation = app.m_nme.m_formation.Find( s.m_formation );

			delay_object   = s.m_has_delayed_by  ? app.m_objects.Find( s.m_delayed_by_id )  : null;
			disable_object = s.m_has_disabled_by ? app.m_objects.Find( s.m_disabled_by_id ) : null;

			if( s.m_loop )       m_loop    = true;
			if( s.m_reverse )    m_reverse = true;

			if( !s.Mode_Ok() )
				return( false );

			Setup_Spline( s, m_reverse );
			Setup_Edges();
			Setup_Children( s.m_batch_count, formation, delay_object, s.m_delay_seconds, disable_object );

			m_timer.Set_Seconds( s.m_duration );
			m_id  = s.m_id;

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			m_active = false;
			m_slen   =
			m_unit   = 0.0f;

			m_delayed    = false;
			m_delayed_by = null;
			m_delayed_timer.Reset();

			m_num_children = 0;
			m_children     = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clip_Children()
		{
			for( uint i=0; i<m_num_children; i++ )
				if( m_children[ i ] != null )
					m_children[ i ].m_clipped = true;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Tick( float tscale )
		{
			App app = App.app;

			// Editor pause
			if( app.m_disable )
				return;

			// Any delayed activity ?
			if( m_delayed )
			{
				// Start if the timer has run out?
				if( (m_delayed_by == null) && m_delayed_timer.Expired() )
					Delayed_Start();

				m_clipped = true;
				Clip_Children();
				return;
			}

			// Clip
			if( (app.m_player.m_pos.x < m_left_edge) || (app.m_player.m_pos.x > m_right_edge) )
			{
				m_clipped = true;
				Clip_Children();
				return;
			}

			m_clipped = false;

			// Directly update children
			uint            i;
			v2d             vec;
			NME_Path_Walker n;

			for( i=0; i<m_num_children; i++ )
			{
				// ORIGINAL BUG: children removed via Remove() are set to NULL and then dereferenced here
				n = m_children[ i ];

				if( m_timer.Expired() )
					m_timer.Restart();

				float pct = m_timer.Percent_Elapsed();
				float off = pct - n.m_spos;

				if( off >= 1.0f)
					off -= 1.0f;

				if( off <  0.0f)
					off += 1.0f;

				if( off < 0.05f )
				{
					if( n.m_health <= 0.0f )
					{
						if( !m_loop )
						{
							if( m_disabled )
							{
								n.m_health = 0.0f;
							}
							else
							{
								n.m_osp = new v2d(-1,-1);
								n.m_craft_type.Apply( n );
							}
						}
					}
				}

				// Get base position
				m_spline.Get_Position_Linear( off, ref n.m_pos );

				// Is this on or nearly on the screen
				n.m_osp  = app.Get_OSP( n.m_pos, n.m_scale );
				n.m_osp += new v2d(0.5f,0.5f);

				n.m_clipped = App.Clip_Screen( n.m_osp, new v2d(0.5f,0.5f) );

				// Yes so calc 2nd spline poisition and angle
				if( !n.m_clipped )
				{
					// Find target heading
					m_spline.Get_Position_Linear( off+m_unit, ref n.m_target );

					// Calc facing
					vec    = n.m_pos - n.m_target;
					n.m_rot = Calc_Angle( vec.x, vec.y ) - D90;

					// Build offset vcector
					vec = n.m_offset;
					vec.Rotate( -n.m_rot );

					// Apply it
					n.m_pos    += vec;
					n.m_target += vec;

					// Recalc due to offset
					n.m_osp  = app.Get_OSP( n.m_pos, n.m_scale );
					n.m_osp += new v2d(0.5f,0.5f);
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Remove( Object nme )
		{
			// Waiting for a special object to start path?
			if( m_delayed && (nme == m_delayed_by) )
			{
				Delayed_Start();
				return;
			}

			// Waiting for a special object to stop path?
			if( !m_disabled && (nme == m_disabled_by) )
			{
				m_disabled = true;
				return;
			}

			for( uint i=0; i<m_num_children; i++ )
			{
				if( m_children[i] == nme )
				{
					m_children[i] = null;
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Delayed_Start()
		{
			m_delayed = false;

			Setup_Children( m_child_gap, m_batch_count, m_batch_size, null, 0.0f, m_disabled_by );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5: the object's path spline (Path_Curve; the loop is in the spline: a loop for a circuit)
		public void Setup_Spline( Level_Path_Spawn s, bool reverse )
		{
			m_spline = Path_Curve.From_Spawn( s, reverse );
			m_slen   = m_spline.m_length;
			m_unit   = m_spline.m_unit;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Find extents so we can clip the entire path
		public void Setup_Edges()
		{
			float step, sloc;
			uint  i;
			v2d   pos = new v2d(0,0);	// Note: uninitialised in the C++, always written below

			m_left_edge  = float.MaxValue;
			m_right_edge = 0.0f;
			step         = 1.0f / 100.0f;
			sloc         = 0.0f;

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
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup_Children( uint batch_count, NME_Formation formation, Object delayed_by, float delay_start, Object disabled_by )
		{
			App app = App.app;

			if( batch_count == 0    ) return;
			if( formation   == null ) return;

			// Store for later use :p
			if( disabled_by != null )
			{
				m_disabled_by = disabled_by;
				m_disabled_by.Inform_Add( this );
			}

			// Store for later setup :p
			if( (delayed_by != null) || (delay_start > 0.0f) )
			{
				m_delayed = true;

				// Condition 1
				if( delayed_by != null )
				{
					m_delayed_by = delayed_by;
					m_delayed_by.Inform_Add( this );
				}

				// Condition 2
				m_delayed_timer.Set_Seconds( delay_start );

				// Parameters
				m_formation = formation;
				return;
			}

			// Setup now :D
			uint            b,c,i,nc,path_frame_start;

			float           batch_gap;
			NME_Path_Walker n;
			NME_Form        form;

			nc               =
			path_frame_start = 0;
			batch_gap        = 1.0f / batch_count;

			m_formation      = formation;
			m_num_children   = m_formation.m_size * batch_count;
			m_children       = new NME_Path_Walker [ m_num_children ];

			for( b=0, i=0; b<batch_count; b++ )
			{
				for( c=0; c<m_formation.m_size; c++ )
				{
					form = m_formation.m_data[c];

					n = m_children[ i++ ] = Objects.Make<NME_Path_Walker>();

					n.Set_Craft_Type( form.m_type );
					nc = (uint)n.m_anims.m_gfx.Get_Num_Cells();

					n.m_ispos  =
					n.m_spos   = (b * batch_gap) + (form.m_offset_s * m_unit);
					n.m_parent = this;

					m_spline.Get_Position_Linear( n.m_spos, ref n.m_pos );

					m_spline.Get_Position_Linear( n.m_spos, ref n.m_target );

					n.m_offset = form.m_offset_xz;

					while( path_frame_start >= nc )
					{
						path_frame_start -= nc;
					}

					n.m_anims.m_frame = (int)path_frame_start;
					n.m_drop_cash     = m_loop;

					path_frame_start += 2;

					app.m_spawner.Add( n );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5 (James, 2026-12-21): ship c of a batch stands c x child gap x the craft's size (screen
		// widths) behind the first, as a time along the path (was c x child gap x m_unit)
		float Child_Gap( uint c, float child_gap )
		{
			float size = (m_craft_type != null) ? m_craft_type.m_size : 0.0f;

			return( ((m_spline != null) && (m_spline.m_length > 0.0f)) ? (c * child_gap * size / m_spline.m_length) : 0.0f );
		}

		public void Setup_Children( float child_gap, uint batch_count, uint batch_size, Object delayed_by, float delay_start, Object disabled_by )
		{
			App app = App.app;

			if( batch_count == 0 ) return;
			if( batch_size  == 0 ) return;

			// Store for later setup :p
			if( (delayed_by != null) || (delay_start > 0.0f) )
			{
				m_delayed = true;

				// Condition 2
				m_delayed_timer.Set_Seconds( delay_start );

				// Parameters
				m_child_gap   = child_gap;
				m_batch_count = batch_count;
				m_batch_size  = batch_size;
				return;
			}


			// Setup now :D
			uint            b,c,i,nc,path_frame_start;

			float           batch_gap;
			NME_Path_Walker n;

			nc               =
			path_frame_start = 0;
			batch_gap        = 1.0f / batch_count;
			m_num_children   = batch_size * batch_count;

			m_children = new NME_Path_Walker [ m_num_children ];

			for( b=0, i=0; b<batch_count; b++ )
			{
				for( c=0; c<batch_size; c++ )
				{
					n = m_children[ i++ ] = Objects.Make<NME_Path_Walker>();

					n.Set_Craft_Type( m_craft_type );

					if( n.m_anims != null )
					{
						nc = (uint)n.m_anims.m_gfx.Get_Num_Cells();

						n.m_ispos  =
						n.m_spos   = (b * batch_gap) + Child_Gap( c, child_gap );
						n.m_parent = this;

						m_spline.Get_Position_Linear( n.m_spos, ref n.m_pos );

						while( path_frame_start >= nc )
						{
							path_frame_start -= nc;
						}

						n.m_anims.m_frame = (int)path_frame_start;
						n.m_drop_cash     = m_loop;

						path_frame_start += 2;

						app.m_spawner.Add( n );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Path\" \"" + m_name + "\"" );
		}


		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Pause()
		{
			m_timer.Pause();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Resume()
		{
			m_timer.Resume();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override void Find_Refs()
		{
			App app = App.app;

			// Convert index back from a pointer to an id number
			if( m_delayed_by_id > 0 )
			{
				m_delayed_by = app.m_objects.Find( m_delayed_by_id );

				if( m_delayed_by != null )
					m_delayed_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + (int)m_delayed_by_id );
			}


			// Convert index back from a pointer to an id number
			if( m_disabled_by_id > 0 )
			{
				m_disabled_by = app.m_objects.Find( m_disabled_by_id );

				if( m_disabled_by != null )
					m_disabled_by.Inform_Add( this );
				else
					App.Error( true, "failed to find object id " + (int)m_disabled_by_id );
			}
		}
	}
}
