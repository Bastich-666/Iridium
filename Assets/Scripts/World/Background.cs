// --------------------------------------------------------------------------------------------------------------
// Port of Background.h / Background.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Background control
// --------------------------------------------------------------------------------------------------------------

using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.GFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public class BKG_Objects
	{
		public const int MAX_Objects = 8;

		public uint m_index;
		public v3d  m_pos;
		public v2d  m_size;

		public BKG_Objects()
		{
			m_index = 0;
			m_pos   = new v3d(0,0,0);
			m_size  = new v2d(0,0);
		}

		public void Setup( uint sprite_index, v3d location, v2d size )
		{
			m_index = sprite_index;
			m_pos   = location;
			m_size  = size;
		}

		// place: its place among the objects, later ones over earlier (their order in the draw order: so far back the
		// depth cannot tell them apart)
		public void Render( int place )
		{
			App    app = App.app;
			Sprite b;
			v2d    p;

			if( m_index != 0xffffffff )
			{
				b = app.m_gfx[ GFX_Background_Objects ];
				p = new v2d( m_pos.x, m_pos.y );
				p = app.Rel( p ) * m_pos.z;

				p.y /= app.m_window.Get_Aspect();
				p += new v2d(0.5f,0.5f);

				if( !App.Clip_Screen( p, m_size ) )
				{
					Effect_Looks.Frame( Effect_Set.Background, b, (int)m_index, p, new v2d(m_size.x,-1), 0.0f, RGBA.WHITE, S_Centre,
					                    S_Alpha|S_Filter|S_Clear, Background.Scale(), place );
				}
			}
		}

		public void Update( v2d vec, float tscale )
		{
		}
	}

	// ==============================================================================================================
	public class Blob
	{
		public const int MAX_BLOBS = 32;

		public RGBA m_colour;
		public v3d  m_pos;
		public v2d  m_size;

		public Blob()
		{
			m_colour = RGBA.WHITE;
			m_pos    = new v3d(0,0,0);
			m_size   = new v2d(0,0);
		}

		public void Setup( RGBA colour, v3d location, v2d size )
		{
			m_colour = colour;
			m_pos    = location;
			m_size   = size;
		}

		public void Render()
		{
			App    app = App.app;
			Sprite b;
			v2d    p;

			if( m_size.x != 0.0f )
			{
				b = app.m_gfx[ GFX_Background_Blob ];
				p = new v2d( m_pos.x, m_pos.y );
				p = app.Rel( p ) * m_pos.z;

				p.y /= app.m_window.Get_Aspect();
				p += new v2d(0.5f,0.5f);

				if( !App.Clip_Screen( p, m_size ) )
				{
					Effect_Looks.Frame( Effect_Set.Background, b, 0, p, new v2d(m_size.x,-1), 0.0f, m_colour, S_Centre,
					                    S_Addition|S_Filter|S_Clear, Background.Scale() );
				}
			}
		}

		public void Update( v2d vec, float tscale )
		{
		}
	}

	// ==============================================================================================================
	public class Star_Layer
	{
		public const int Max_SLayers = 6;
		public const int Max_Stars   = 128;

		public Sprite m_layer;		// its sheet, and its mark in the draw order
		public float  m_scale;
		public v2d    m_pos;

		v2d[] m_stars;				// the stars' places (0-1 of the screen)
		int   m_cell;

		const float STAR_SIZE = 0.0166f;

		public Star_Layer()
		{
			m_layer = null;
			m_scale = 1.0f;
			m_pos   = new v2d(0,0);
		}

		// Generate star prallax layer
		// Shown over a screen area of 2x2 for effective scrolling (Star_Field)
		public void Init( int id )
		{
			int    i;
			float  lmin, ldepth;
			Sprite spr;

			lmin   = 0.01f;
			ldepth = (1.0f - lmin) / (float)Max_SLayers;

			spr = m_layer = new Sprite( App.app.m_window );
			spr.Load( "Background Stars" );

			m_scale = lmin + ((float)(id+1) * ldepth);
			m_cell  = (int)(m_scale * 2.0f);
			m_stars = new v2d[ Max_Stars ];

			for( i=0; i<Max_Stars; i++ )
			{
				m_stars[ i ] = new v2d( frand(0,1), frand(0,1) );
			}
		}

		public void Update( v2d vec )
		{
			vec   *= m_scale;
			m_pos += vec;

			if( m_pos.x <  0.0f )  m_pos.x += 1.0f;
			if( m_pos.x >= 1.0f )  m_pos.x -= 1.0f;
			if( m_pos.y <  0.0f )  m_pos.y += 1.0f;
			if( m_pos.y >= 1.0f )  m_pos.y -= 1.0f;
		}

		public void Render( int id )
		{
			Render_Backend.Mark( m_layer, false );
			Effect_Looks.Stars( id, m_layer, m_stars, m_cell, STAR_SIZE, -m_pos );
		}
	}

	// ==============================================================================================================
	public class Background
	{
		public v2d           m_bkg_uv;
		public uint          m_num_blobs;
		public Blob[]        m_blobs   = new Blob[ Blob.MAX_BLOBS ];
		public float         m_spd;
		public Star_Layer[]  m_layer   = new Star_Layer[ Star_Layer.Max_SLayers ];
		public BKG_Objects[] m_objects = new BKG_Objects[ BKG_Objects.MAX_Objects ];

		public Background()
		{
			m_bkg_uv    = new v2d(0,0);
			m_spd       = 0.0f;
			m_num_blobs = Blob.MAX_BLOBS;

			for( int i=0; i<Blob.MAX_BLOBS; i++ )
				m_blobs[ i ] = new Blob();

			for( int i=0; i<BKG_Objects.MAX_Objects; i++ )
				m_objects[ i ] = new BKG_Objects();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			Setup( 4375 );

			for( uint i=0; i<Star_Layer.Max_SLayers; i++ )
			{
				m_layer[ i ] = new Star_Layer();
				m_layer[ i ].Init( (int)i );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Reset()
		{
			m_bkg_uv = new v2d(0,0);

			for( uint i=0; i<Star_Layer.Max_SLayers; i++ )
			{
				m_layer[ i ].m_pos = new v2d(0,0);
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( int seed )
		{
			App          app = App.app;
			uint         i;
			v3d          v;
			v2d          sz;
			RGBA         c;
			RGBA[]       clrs = { RGBA.RED, RGBA.CYAN, RGBA.BLUE, RGBA.MAGENTA, RGBA.GREEN, RGBA.YELLOW };
			Level_Data   ldat;
			Level_Object ob;
			float        d, rng, mid;

			if( seed > 0 )
			{
				if( app.m_level.m_current != null )
					ldat = app.m_level.m_current;
				else
					return;

				// Set seed
				srand( ldat.m_seed );

				// Objects
				for( i=0; i<ldat.m_num_objects; i++ )
				{
					ob  = ldat.m_objects[ i ];
					v   = ob.m_pos;
					v.x *= app.m_right_edge;
					v.y *= app.m_bottom_edge;

					m_objects[ i ].Setup( ob.m_index, v, ob.m_size );
				}

				while( i < BKG_Objects.MAX_Objects )
				{
					m_objects[ i++ ].m_index = 0xffffffff;
				}

				// Colour addition nebula effect
				d   = 0.15f;
				rng = 2.0f / (float)ldat.m_blobs;
				mid = rng * 0.5f;

				v = new v3d(0,0,0);

				for( i=0; i<ldat.m_blobs; i++ )
				{
					v.x = (rng * (float)i) - 0.5f;
					v.y = frand(app.m_top_edge, app.m_bottom_edge);
					v.z = d;

					v.x *= app.m_right_edge;
					v.y *= app.m_bottom_edge;

					c    = clrs[ rand()%6 ];
					c.w  = frand(0.125f, 0.5f);
					sz.x = sz.y = frand(1.25f, 0.75f);

					m_blobs[i].Setup( c, v, sz );
				}

				while( i < Blob.MAX_BLOBS )
				{
					m_blobs[ i++ ].m_size.x = 0.0f;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( v2d vec, float tscale )
		{
			Level_Data ldat = App.app.m_level.m_current;

			if( (ldat == null) || (ldat.m_stars == false) )
				return;

			uint i;
			v2d  v, svec;
			bool stars;

			v       = vec * tscale;
			svec    = vec;
			stars   = ldat.m_stars;
			svec.x += ldat.m_stars_spd;

			// Background uv scroll
			m_bkg_uv += (svec * 0.025f);

			// Colour addition nebula effect
			for( i=0; i<Blob.MAX_BLOBS; i++ )
			{
				m_blobs[ i ].Update( v, tscale );
			}

			// Objects
			for( i=0; i<BKG_Objects.MAX_Objects; i++ )
			{
				m_objects[ i ].Update( v, tscale );
			}

			// Update stars
			if( stars )
			{
				v = svec * tscale;

				for( i=0; i<Star_Layer.Max_SLayers; i++ )
				{
					m_layer[ i ].Update( v );
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The depth game scale that puts a frame at the back of the world
		public static float Scale()
		{
			return( Game_World.BACKGROUND_K - App.app.m_level.m_bottom_offset );
		}

		// In a level only (App.Render_Game): the nebula, blobs, background objects and star layers, each marked in the
		// draw order, then shown by their renderers (Effect_Looks)
		public void Render()
		{
			App        app  = App.app;
			Level_Data ldat = app.m_level.m_current;

			if( (ldat == null) || (ldat.m_stars == false) )
				return;

			Sprite g;
			int    i;
			bool   stars;


			if( app.m_level.m_current != null )
			{
				stars = ldat.m_stars;
			}
			else
			{
				stars = true;
			}

			// Background
			if( stars )
			{
				g = app.m_gfx[ GFX_Background_Nebula ];

				g.Set_Cell( 0, m_bkg_uv, new v2d(1,1) );

				Render_Backend.Mark( g, false );
				Effect_Looks.Scrolled( Effect_Set.Background, g, 0, new v2d(0.5f, 0.5f), new v2d(1.0f, 1.0f), 0.0f, RGBA.WHITE, S_Centre,
				                       S_Alpha|S_Filter|S_Clear, Scale() );
			}

			// Colour addition nebula effect
			Render_Backend.Mark( app.m_gfx[ GFX_Background_Blob ], false );

			for( i=0; i<Blob.MAX_BLOBS; i++ )
			{
				m_blobs[ i ].Render();
			}

			// Objects
			Render_Backend.Mark( app.m_gfx[ GFX_Background_Objects ], false );

			for( i=0; i<BKG_Objects.MAX_Objects; i++ )
			{
				m_objects[ i ].Render( i );
			}

			// Stars
			if( stars )
			{
				for( i=0; i<Star_Layer.Max_SLayers; i++ )
				{
					m_layer[ i ].Render( i );
				}
			}
		}
	}
}
