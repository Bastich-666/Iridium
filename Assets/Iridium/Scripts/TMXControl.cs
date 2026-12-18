// --------------------------------------------------------------------------------------------------------------
// Port of TMX Control.h / TMX Control.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: TMX (Tiled) map loader and setup controller
//
// Refactor Phase 3d: the game plays with Level_Tiles (the tile layers from the level prefab); this is what the
// parser (the level importer and checks) and the setup code that reads the map objects still use, until 3e.
//
// NOTE: the C++ class "TMX" is named TMX_Map here, as the static class Iridium.TMX already holds the
// JEng TMX parser constants and flags (TMX_flags, TMX_Textures, ...).
// --------------------------------------------------------------------------------------------------------------

using System;

namespace Iridium
{
	// ==============================================================================================================
	public class TMX_TLayer_Ex : TMX_TLayer
	{
		public float    m_scale;
		public bool     m_add;
		public bool     m_glow;
		public v2d      m_freq1, m_freq2;
		// m_offset hides TMX_Layer::m_offset (v2d) exactly as in the C++
		public new float m_offset;
		public float    m_distort, m_amp1, m_amp2, m_speed1, m_speed2;

		public TMX_TLayer_Ex()
		{
			m_scale          = 1.0f;
			m_add            = false;
			m_glow           = false;
			m_distort        = 0.0f;
			m_freq1          = new v2d(0.1f, 0.4f);
			m_freq2          = new v2d(0.0f, 0.0f);
			m_amp1           = 1.0f;
			m_amp2           = 1.0f;
			m_speed1         = 10.0f;
			m_speed2         = 10.0f;
			m_offset         = 0.0f;
		}
	}

	// ==============================================================================================================
	public class TMX_Object_Ex : TMX_Object
	{
		public float m_scale;
		public RGBA  m_colour;
		public uint  m_drop_credits;

		public TMX_Object_Ex()
		{
			m_scale        = 1.0f;
			m_colour       = RGBA.WHITE;
			m_drop_credits = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override v2d Get_Centre()
		{
			if( m_poly.m_count > 0 )
			{
				uint i;
				v2d  c;
				v3d  d;

				for( i=0, c=new v2d(0,0); i<m_poly.m_count; i++ )
				{
					d  = m_poly.Get_Point( i );
					c += new v2d( d.x, d.z );
				}

				c /= (float)m_poly.m_count;

				return( c );
			}

			return( m_pos );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Poly Make_Poly()
		{
			Poly poly;
			uint i;

			poly = m_poly.Clone();
			poly.m_bounds.Reset();

			// Convert poly pixel location into a % screen size
			for( i=0; i<poly.m_count; i++ )
			{
				poly.m_points[ i ] /= (float)App.app.m_level.m_pos_h;
				poly.m_bounds.Expand( poly.m_points[ i ] );
			}

			poly.m_bounds.m_xyz1 -= new v3d(0, 1, 0 );
			poly.m_bounds.m_xyz2 += new v3d(0, 1, 0 );
			poly.m_bounds.Update();

			return( poly );
		}
	}

	// ==============================================================================================================
	// C++ class TMX
	public class TMX_Map : TMX_Base
	{
		public TMX_TLayer_Ex m_coll_player;	// Worth checking shortcut
		public TMX_TLayer_Ex m_coll_nme;	// Worth checking shortcut

		public float         m_bottom_offset;

		public TMX_Map()
		{
			m_coll_player   = null;
			m_coll_nme      = null;
			m_bottom_offset = 0.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual bool Load( JEng_Window jwin, string filename, uint max_tlayers, uint max_olayers )
		{
			if( base.Load( jwin, filename, max_tlayers, max_olayers, 0 ) )
			{
				Finish_Load();

				return( true );
			}

			return( false );
		}

		// After the layers are in (from the file, or from a level prefab: Level_Map.Build_TMX)
		public void Finish_Load()
		{
			uint          i;
			TMX_TLayer_Ex bottom;

			// Find paths layer if any
			for( i=0; i<m_num_tlayers; i++ )
			{
				if( (m_tlayers[i] != null) && string.Equals( m_tlayers[i].m_name, "Coll_Player", StringComparison.OrdinalIgnoreCase ) )
					m_coll_player = (TMX_TLayer_Ex)m_tlayers[i];

				if( (m_tlayers[i] != null) && string.Equals( m_tlayers[i].m_name, "Coll_NME", StringComparison.OrdinalIgnoreCase ) )
					m_coll_nme = (TMX_TLayer_Ex)m_tlayers[i];
			}

			// Bottom offset
			bottom          = (TMX_TLayer_Ex)m_tlayers[0];
			m_bottom_offset = 1.01f - bottom.m_scale;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override TMX_Object Alloc_Object()
		{
			return( new TMX_Object_Ex() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public override TMX_TLayer Alloc_TLayer()
		{
			return( new TMX_TLayer_Ex() );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		protected override void Callback_Object_Properties( TMX_Object obj_in )
		{
			TMX_Object_Ex obj;
			TMX_Property  p;

			obj = (TMX_Object_Ex)obj_in;

			p = obj_in.Find_Property( "scale" );
			if( p != null )
				obj.m_scale = p.Get_Float();

			p = obj_in.Find_Property( "rgb" );
			if( p != null )
				obj.m_colour = p.Get_Colour();

			p = obj_in.Find_Property( "rgba" );
			if( p != null )
				obj.m_colour = p.Get_Colour();

			p = obj_in.Find_Property( "credits" );
			if( p != null )
				obj.m_drop_credits = (uint)p.Get_s32();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		const uint Tmp_Buffer_Sz = 64;

		static string Get_Str( string s, uint l, int index )
		{
			CFile.Get_Str( CFile.s_enc.GetBytes( s ), 0, l, index, out string tmp, Tmp_Buffer_Sz );
			return( tmp ?? "" );
		}

		protected override void Callback_Tile_Layer_Properties( TMX_TLayer layer )
		{
			TMX_TLayer_Ex lay;
			TMX_Property  p;
			uint          l;
			string        s;

			lay = (TMX_TLayer_Ex)layer;

			p = layer.Find_Property( "scale" );
			if( p != null )
				lay.m_scale = p.Get_Float();

			p = layer.Find_Property( "add" );
			if( p != null )
				lay.m_add = true;

			p = layer.Find_Property( "glow" );
			if( p != null )
				lay.m_glow = true;

			p = layer.Find_Property( "rgb" );
			if( p != null )
				lay.m_colour = p.Get_Colour();

			p = layer.Find_Property( "rgba" );
			if( p != null )
				lay.m_colour = p.Get_Colour();

			p = layer.Find_Property( "red" );
			if( p != null )
				lay.m_colour.x = p.Get_Float();

			p = layer.Find_Property( "green" );
			if( p != null )
				lay.m_colour.y = p.Get_Float();

			p = layer.Find_Property( "blue" );
			if( p != null )
				lay.m_colour.z = p.Get_Float();

			p = layer.Find_Property( "alpha" );
			if( p != null )
				lay.m_colour.w = p.Get_Float();

			// C++ assigns "true" to the float m_distort, so it becomes 1.0
			p = layer.Find_Property( "distort" );
			if( p != null )
				lay.m_distort = 1.0f;

			p = layer.Find_Property( "freq" );
			if( p != null )
			{
				s = p.Get_String();
				l = (uint)s.Length;

				lay.m_freq1.x = (float)CRT.atof( Get_Str( s, l, 0 ) );
				lay.m_freq1.y = (float)CRT.atof( Get_Str( s, l, 1 ) );
				lay.m_freq2.x = (float)CRT.atof( Get_Str( s, l, 2 ) );
				lay.m_freq2.y = (float)CRT.atof( Get_Str( s, l, 3 ) );
			}

			p = layer.Find_Property( "amp" );
			if( p != null )
			{
				s = p.Get_String();
				l = (uint)s.Length;

				lay.m_amp1 = (float)CRT.atof( Get_Str( s, l, 0 ) );
				lay.m_amp2 = (float)CRT.atof( Get_Str( s, l, 1 ) );
			}

			p = layer.Find_Property( "speed" );
			if( p != null )
			{
				s = p.Get_String();
				l = (uint)s.Length;

				lay.m_speed1 = (float)CRT.atof( Get_Str( s, l, 0 ) );
				lay.m_speed2 = (float)CRT.atof( Get_Str( s, l, 1 ) );
			}

			p = layer.Find_Property( "offset" );
			if( p != null )
				lay.m_offset = p.Get_Float();
		}
	}
}
