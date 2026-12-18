// --------------------------------------------------------------------------------------------------------------
// Port of Coll.h / Coll.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Poly collision and response
// --------------------------------------------------------------------------------------------------------------

using System;

namespace Iridium
{
	public class Coll_Handler
	{
		public const int MAX_Poly = 256;

		public Poly[] m_poly = new Poly[ MAX_Poly ];

		public Coll_Handler()
		{
			Clear();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup()
		{
			App     app = App.app;
			TMX_Map tmx;
			uint    l, i;
			Poly    p;

			Free();

			tmx = app.m_level.m_tmx;

			// Refactor Phase 3e: the collision polygons placed in the level prefab
			if( !Level.s_from_tmx )
			{
				Level_Map map = app.m_level.m_tiles.m_map;
				float     tw  = app.m_level.m_tile_width;

				foreach( Level_Coll c in map.GetComponentsInChildren<Level_Coll>( true ) )
				{
					Poly src = c.Make_Poly();

					p = src.Clone( 0, src.m_count+1 );
					p.m_bounds.Reset();

					// Convert pixel location into a % screen size
					for( i=0; i<p.m_count-1; i++ )
					{
						// Tile index
						p.m_points[ i ] /= (float)map.m_tile_width;

						// Tile position
						p.m_points[ i ] *= tw;

						p.m_bounds.Expand( p.m_points[ i ] );
					}
					p.m_points[ i ] = p.m_points[ 0 ];

					// Make 1 tile bigger all around (2 on x & y)
					p.m_bounds.m_xyz1 -= new v3d(tw, tw, 0.0f );
					p.m_bounds.m_xyz2 += new v3d(tw, tw, 0.0f );
					p.m_bounds.Update();

					Add( p );
				}
			}

			else if( tmx.m_num_olayers > 0 )
			{
				TMX_Object obj;
				float      tw;

				for( l=0; l<app.m_level.m_tmx.m_num_olayers; l++ )
				{
					obj = tmx.m_olayers[ l ].m_objects;
					tw  = app.m_level.m_tile_width;

					while( obj != null )
					{
						if( (obj.m_name != null) && string.Equals( obj.m_name, "Coll", StringComparison.OrdinalIgnoreCase ) )
						{
							p = obj.m_poly.Clone( 0, obj.m_poly.m_count+1 );
							p.m_bounds.Reset();

							// Convert pixel location into a % screen size
							for( i=0; i<p.m_count-1; i++ )
							{
								// Tile index
								p.m_points[ i ] /= (float)tmx.m_tile_width;

								// Tile position
								p.m_points[ i ] *= tw;

								p.m_bounds.Expand( p.m_points[ i ] );
							}
							p.m_points[ i ] = p.m_points[ 0 ];

							// Make 1 tile bigger all around (2 on x & y)
							p.m_bounds.m_xyz1 -= new v3d(tw, tw, 0.0f );
							p.m_bounds.m_xyz2 += new v3d(tw, tw, 0.0f );
							p.m_bounds.Update();

							Add( p );
						}

						obj = obj.m_next;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Add_Clone( Poly nme )
		{
			App   app = App.app;
			Poly  p;
			float tw;
			uint  i;

			p  = nme.Clone();
			tw = app.m_level.m_tile_width;

			p.m_bounds.Reset();

			// Convert pixel location into a % screen size
			for( i=0; i<p.m_count; i++ )
			{
				// Tile index
				p.m_points[ i ] /= (float)app.m_level.m_tile_pixel_width;

				// Tile position
				p.m_points[ i ] *= tw;

				p.m_bounds.Expand( p.m_points[ i ] );
			}

			// Make 1 tile bigger all around axis (size on y if 0 otherwise)
			p.m_bounds.m_xyz1 -= new v3d(tw, tw, tw );
			p.m_bounds.m_xyz2 += new v3d(tw, tw, tw );
			p.m_bounds.Update();

			p.m_damage = nme.m_damage;

			return( Add( p ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Add( Poly poly )
		{
			for( uint i=0; i<MAX_Poly; i++ )
			{
				if( m_poly[ i ] == null )
				{
					m_poly[ i ] = poly;
					return( i );
				}
			}

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Remove( Poly poly )
		{
			for( uint i=0; i<MAX_Poly; i++ )
			{
				if( m_poly[ i ] == poly )
				{
					m_poly[ i ] = null;
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Remove( uint id )
		{
			if( id < MAX_Poly )
			{
				m_poly[ id ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Clear()
		{
			for( uint i=0; i<MAX_Poly; i++ )
			{
				m_poly[ i ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Free()
		{
			for( uint i=0; i<MAX_Poly; i++ )
			{
				m_poly[ i ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Intersection( v3d pos, v3d vec, ref v3d hit, ref v3d normal )
		{
			float range = 0.0f;

			for( uint i=0; i<MAX_Poly; i++ )
			{
				if( m_poly[ i ] != null )
				{
					if( m_poly[ i ].m_bounds.Inside( pos ) )
					{
						// Out to In
						if( m_poly[ i ].Intersection( pos, vec, ref hit, ref normal, ref range, false ) )
						{
							return( true );
						}
					}
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Inside( v3d pos )
		{
			for( uint i=0; i<MAX_Poly; i++ )
			{
				if( m_poly[ i ] != null )
				{
					if( m_poly[ i ].Inside( pos ) )
					{
						return( true );
					}
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Collide( ref v2d pos, ref v2d vec, ref float damage, bool reflect )
		{
			uint  i;
			v3d   p, ov, v, hit, normal;
			Poly  pol;
			float ascl, sscl, range;
			bool  intersected;

			p      = new v3d( pos.x, 0.0f, pos.y );
			ov = v = new v3d( vec.x, 0.0f, vec.y );

			hit    = new v3d(0,0,0);
			normal = new v3d(0,0,0);
			range  = 0.0f;

			for( i=0; i<MAX_Poly; i++ )
			{
				pol = m_poly[ i ];

				if( pol != null )
				{
					intersected = pol.Intersection( p, v, ref hit, ref normal, ref range, false );

					if( !intersected )
						intersected = pol.Intersection( p, v, ref hit, ref normal, ref range, true );

					if( intersected )
					{
						pos = new v2d(hit.x, hit.z);

						// Move away from the edge alittle bit
						normal.Normalise();
						pos += new v2d( normal.x, normal.z ) * 0.001f;

						if( reflect )
						{
							v = v.Reflect( normal );
							vec.x = v.x;
							vec.y = v.z;
						}

						if( pol.m_damage > 0.0f )
						{
							sscl = ov.Magnitude();

							if( sscl > 0.005f)
								sscl = 1.0f;
							else
								sscl /= 0.005f;

							ov.Normalise();
							v.Normalise();

							ascl   = Math.Abs( ov.DotProduct( v ) );
							damage = pol.m_damage * sscl * ascl;
						}
						else
						{
							damage = 0.0f;
						}

						return( true );
					}
				}
			}

			return( false );
		}
	}
}
