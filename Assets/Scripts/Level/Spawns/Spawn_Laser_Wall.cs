// --------------------------------------------------------------------------------------------------------------
// A "Laser_Wall" map object (refactor Phase 3e): a polygon (the wall).
//
// Settings (NME_Laser_Wall::Setup): none for a permanent wall, else "<count> <id> <id> ...", the objects that
// keep it up (count clamped to MAX_LDendancies).
//
// Refactor Phase 5 step 4b (James, 2026-12-20): placed as an instance of LaserWall.prefab, with one child handle per
// point (Level_Point, in order): drag them in the Scene view to move the wall's ends. The wall and its collision
// polygon read their points from the handles when the level is set up (Make_Poly), so beam and collision stay
// together. With no handles, the points are m_points (a marker).
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using static Iridium.CRT;

namespace Iridium
{
	public class Spawn_Laser_Wall : Level_Spawn
	{
		public bool   m_permanent = true;	// no settings
		public uint[] m_children;			// ids of the objects keeping it up

#if UNITY_EDITOR
		// ----------------------------------------------------------------------------------------------------------
		public override bool Parse( string type, out string error )
		{
			error = null;

			if( type == null )
			{
				m_permanent = true;
				m_children  = new uint[ 0 ];
				return( true );
			}

			// ORIGINAL BUG: buf is 16 chars but Get_String is told it is 256 (harmless here)
			string buf;
			uint   i, n;

			Token( type, 0, 256, out buf );
			n = (uint)atoi( buf );

			if( n > NME_Laser_Wall.MAX_LDendancies )
				n = NME_Laser_Wall.MAX_LDendancies;

			m_children = new uint[ n ];

			for( i=0; i<n; i++ )
			{
				Token( type, (int)(i+1), 256, out buf );
				m_children[ i ] = (uint)atoi( buf );
			}

			m_permanent = false;

			return( true );
		}
#endif

		// ----------------------------------------------------------------------------------------------------------
		// The points: the handles (children with Level_Point, in sibling order), else m_points
		List<Level_Point> Handles()
		{
			List<Level_Point> list = new List<Level_Point>();

			foreach( Transform c in transform )
			{
				Level_Point h = c.GetComponent<Level_Point>();

				if( h != null )
					list.Add( h );
			}

			return( list );
		}

		public override int Point_Count()
		{
			List<Level_Point> h = Handles();

			return( (h.Count > 0) ? h.Count : base.Point_Count() );
		}

		public override Vector2 Point( int i )
		{
			List<Level_Point> h = Handles();

			return( (h.Count > 0) ? h[ i ].Offset() : base.Point( i ) );
		}

		// The importer: a handle per point, in place of m_points
		public void Make_Handles()
		{
			if( (m_points == null) || (Handles().Count > 0) )
				return;

			for( int i=0; i<m_points.Length; i++ )
			{
				GameObject  go = new GameObject( "Point " + i );
				Level_Point h  = go.AddComponent<Level_Point>();

				go.transform.SetParent( transform, false );
				h.Set_Offset( m_points[ i ] );
			}

			m_points = null;
		}

		// ----------------------------------------------------------------------------------------------------------
		public override void Spawn( Enemy_Spawner spawner, v2d p, v2d sz, UnityEngine.GameObject on )
		{
			NME_Laser_Wall wall = Objects.Make<NME_Laser_Wall>( on );

			if( wall.Setup( this ) )
				spawner.Add( wall );
		}
	}
}
