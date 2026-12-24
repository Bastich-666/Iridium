// --------------------------------------------------------------------------------------------------------------
// Port of JEng5 TMX.cpp / TMX.h (TMX (Tiled) map loader and base class)
//
// The C++ works on fixed size char buffers (BSZ1 4096, BSZ2 256). Strings here are Latin-1 C# strings
// and the C buffer helpers read 0 past the end of a string, as the terminator.
//
// Get_Property() is not ported (not referenced by Iridium).
//
// Refactor Phase 3f: editor only (the level importers and checks read the original .tmx files with it). The
// PType and TMX_Types enums are in Assets/Scripts/Level/Map_Types.cs, as the level prefabs store them.
//
// Original: Iridium (c) J.S.Roberts 2016 - 2022
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.MiscMath;

namespace Iridium
{
	// ==============================================================================================================
	public static class TMX
	{
		// Allocation control flags
		public const uint TMX_Poly          = 0x1;
		public const uint TMX_Poly_Relative = 0x2;
		public const uint TMX_Textures      = 0x4;

		// Tile data masks
		public const uint TMX_Flip_Horizontally = 0x80000000;
		public const uint TMX_Flip_Vertically   = 0x40000000;
		public const uint TMX_Flip_Diagonally   = 0x20000000;
		public const uint TMX_Flip_Mask         = (TMX_Flip_Horizontally|TMX_Flip_Vertically|TMX_Flip_Diagonally);

		public static uint TMX_flags = TMX_Poly|TMX_Poly_Relative|TMX_Textures;

		public const uint BSZ1 = 4096;
		public const uint BSZ2 = 256;

		// Tokens
		public const uint TMX_map             = 0;
		public const uint TMX_version         = 1;
		public const uint TMX_orientation     = 2;
		public const uint TMX_renderorder     = 3;
		public const uint TMX_width           = 4;
		public const uint TMX_height          = 5;
		public const uint TMX_rotation        = 6;
		public const uint TMX_tilewidth       = 7;
		public const uint TMX_tileheight      = 8;
		public const uint TMX_tilecount       = 9;
		public const uint TMX_columns         = 10;
		public const uint TMX_image           = 11;
		public const uint TMX_tileset         = 12;
		public const uint TMX_firstgid        = 13;
		public const uint TMX_source          = 14;
		public const uint TMX_layer           = 15;
		public const uint TMX_name            = 16;
		public const uint TMX_visible         = 17;
		public const uint TMX_property        = 18;
		public const uint TMX_value           = 19;
		public const uint TMX_data            = 20;
		public const uint TMX_opacity         = 21;
		public const uint TMX_offsetx         = 22;
		public const uint TMX_offsety         = 23;
		public const uint TMX_tintcolor       = 24;
		public const uint TMX_objectgroup     = 25;
		public const uint TMX_end_objectgroup = 26;
		public const uint TMX_tile            = 27;
		public const uint TMX_properties      = 28;
		public const uint TMX_end_properties  = 29;
		public const uint TMX_object          = 30;
		public const uint TMX_polygon         = 31;
		public const uint TMX_polyline        = 32;
		public const uint TMX_id              = 33;
		public const uint TMX_type            = 34;
		public const uint TMX_class           = 35;
		public const uint TMX_x               = 36;
		public const uint TMX_y               = 37;

		public static readonly IOToken tmx_tokens = IOToken.Build(
			( "map",          TMX_map             ),
			( "version",      TMX_version         ),
			( "orientation",  TMX_orientation     ),
			( "renderorder",  TMX_renderorder     ),
			( "width",        TMX_width           ),
			( "height",       TMX_height          ),
			( "rotation",     TMX_rotation        ),
			( "tilewidth",    TMX_tilewidth       ),
			( "tileheight",   TMX_tileheight      ),
			( "tilecount",    TMX_tilecount       ),
			( "columns",      TMX_columns         ),
			( "image",        TMX_image           ),
			( "tileset",      TMX_tileset         ),
			( "firstgid",     TMX_firstgid        ),
			( "source",       TMX_source          ),
			( "layer",        TMX_layer           ),
			( "name",         TMX_name            ),
			( "visible",      TMX_visible         ),
			( "property",     TMX_property        ),
			( "value",        TMX_value           ),
			( "data",         TMX_data            ),
			( "opacity",      TMX_opacity         ),
			( "offsetx",      TMX_offsetx         ),
			( "offsety",      TMX_offsety         ),
			( "tintcolor",    TMX_tintcolor       ),
			( "objectgroup",  TMX_objectgroup     ),
			( "/objectgroup", TMX_end_objectgroup ),
			( "tile",         TMX_tile            ),
			( "properties",   TMX_properties      ),
			( "/properties",  TMX_end_properties  ),
			( "object",       TMX_object          ),
			( "polygon",      TMX_polygon         ),
			( "polyline",     TMX_polyline        ),
			( "id",           TMX_id              ),
			( "type",         TMX_type            ),
			( "class",        TMX_class           ),
			( "x",            TMX_x               ),
			( "y",            TMX_y               ) );

		// --------------------------------------------------------------------------------------------------------------
		// C string helpers
		static char C( string s, int i )
		{
			return( ((i >= 0) && (i < s.Length)) ? s[ i ] : '\0' );
		}

		static string Sub( string s, int start, int len )
		{
			if( start >= s.Length )
				return( "" );

			if( start + len > s.Length )
				len = s.Length - start;

			return( s.Substring( start, len ) );
		}

		// CFile::Get_Str on a C string
		public static bool Str( string src, uint length, int index, out string tag, uint size, bool use_quotes = true )
		{
			return( CFile.Get_Str( CFile.s_enc.GetBytes( src ), 0, length, index, out tag, size, use_quotes ) != 0 );
		}

		public static bool CSV( string src, uint length, int index, out string tag, uint size )
		{
			return( CFile.Get_CSV( CFile.s_enc.GetBytes( src ), 0, length, index, out tag, size ) != 0 );
		}

		// --------------------------------------------------------------------------------------------------------------
		public static void Get_Tag_Name( string source, out string destination, uint size )
		{
			int s = 0;
			while( (C( source, s ) == ' ') || (C( source, s ) == '<') )
				s++;

			int l = 0;
			while( (C( source, s+l ) != ' ') && (C( source, s+l ) != '>') && (s+l < source.Length) )
				l++;

			if( l > size )
				l = (int)size;

			destination = Sub( source, s, l );
		}

		public static void Get_Param_Name( string source, out string destination, uint size )
		{
			int s = 0;
			while( C( source, s ) == ' ' )
				s++;

			int l = 0;
			while( (C( source, s+l ) != '=') && (s+l < source.Length) )
				l++;

			if( l > size )
				l = (int)size;

			destination = Sub( source, s, l );
		}

		public static void Get_Param_String( string source, out string destination, uint size )
		{
			// Find =
			int s = 0;
			while( (C( source, s ) != '=') && (s < source.Length) )
				s++;

			// Skip ="
			s += 2;

			// Find end "
			int l = 0;
			while( (C( source, s+l ) != '\"') && (s+l < source.Length) )
				l++;

			if( l > size )
				l = (int)size;

			destination = Sub( source, s, l );
		}

		public static void Build_Poly( Poly poly, string source_str, v2d world_pos )
		{
			int    i, l;
			uint   c, n;
			string buf, tmp, data;
			v3d    v;

			// Skip until data
			i = 0;
			while( (C( source_str, i ) != '\"') && (i < source_str.Length) )
				i++;

			i++;

			// Copy
			buf = Sub( source_str, i, source_str.Length );

			// Strip ending
			l = buf.Length - 1;

			while( (l >= 0) && (buf[ l ] != '\"') )
				l--;

			buf = (l >= 0) ? buf.Substring( 0, l ) : "";

			l = buf.Length;

			// Count required points
			c = 0;
			for( i=0; i<l; i++ )
				if( buf[i] == ',' )
					c++;

			// Alloc and store
			poly.Setup( c );

			n = 0;
			v = new v3d( 0, 0, 0 );

			while( Str( buf, (uint)l, (int)n, out tmp, BSZ1, false ) )
			{
				CSV( tmp, (uint)tmp.Length, 0, out data, BSZ2 );
				v.x = (float)CRT.atof( data );

				v.y = 0.0f;

				CSV( tmp, (uint)tmp.Length, 1, out data, BSZ2 );
				v.z = (float)CRT.atof( data );

				v.x += world_pos.x;
				v.z += world_pos.y;

				// Store
				poly.Set_Point( n++, v );
			}
		}

		public static uint Hex_String_u32( string str, int start, uint length )
		{
			int  i, s, p, v;
			char c;

			i = (int)length - 1;
			s = 0;
			v = 0;
			p = 0;		// Uninitialised in the C++ (only matters for non hex characters)

			unchecked
			{
				while( i >= 0 )
				{
					c = char.ToUpperInvariant( C( str, start + i ) );

					if( (c >= '0') && (c <= '9') )
						p = c - '0';

					if( (c >= 'A') && (c <= 'F') )
						p = c - 'A' + 10;

					v += (p << s);
					s += 4;

					i--;
				}
			}

			return( (uint)v );
		}

		// _splitpath_s directory part (with trailing separator) and file name part (no extension)
		public static string Split_Dir( string path )
		{
			int i = Math.Max( path.LastIndexOf( '/' ), path.LastIndexOf( '\\' ) );

			return( (i >= 0) ? path.Substring( 0, i + 1 ) : "" );
		}

		public static string Split_Name( string path )
		{
			int i = Math.Max( path.LastIndexOf( '/' ), path.LastIndexOf( '\\' ) );
			string n = (i >= 0) ? path.Substring( i + 1 ) : path;
			int d = n.LastIndexOf( '.' );

			return( (d >= 0) ? n.Substring( 0, d ) : n );
		}
	}

	// ==============================================================================================================
	public class TMX_Property
	{
		public PType  m_type;
		public string m_name;

		// Union in the C++
		protected string m_string;
		protected float  m_float;
		protected int    m_s32;
		protected RGBA   m_colour;
		protected bool   m_bool;

		public TMX_Property()
		{
			m_type   = PType.PT_String;
			m_name   = null;
			m_colour = new RGBA(0,0,0,0);
		}

		public void Set_Name( string name )
		{
			m_name = name;
		}

		// Refactor Phase 3: the whole union as stored in the level prefabs (Map_Property)
		public void Get_Raw( out string s, out float f, out int i, out RGBA c, out bool b )
		{
			s = m_string;
			f = m_float;
			i = m_s32;
			c = m_colour;
			b = m_bool;
		}

		public void Set_Raw( PType type, string name, string s, float f, int i, RGBA c, bool b )
		{
			m_type   = type;
			m_name   = name;
			m_string = s;
			m_float  = f;
			m_s32    = i;
			m_colour = c;
			m_bool   = b;
		}

		public void Set_Date( PType type, string data )
		{
			m_type = type;

			switch( m_type )
			{
				case PType.PT_String:
					m_string = data;
					break;

				case PType.PT_File:
					m_string = data;
					break;

				case PType.PT_Float:
					m_float = (float)CRT.atof( data );
					break;

				case PType.PT_Int:
					m_s32 = CRT.atoi( data );
					break;

				case PType.PT_Colour:
					m_colour.w = TMX.Hex_String_u32( data, 1, 2 );
					m_colour.x = TMX.Hex_String_u32( data, 3, 2 );
					m_colour.y = TMX.Hex_String_u32( data, 5, 2 );
					m_colour.z = TMX.Hex_String_u32( data, 7, 2 );

					m_colour.Fix_Byte();
					break;

				case PType.PT_Bool:
					if( string.Equals( data, "true", StringComparison.OrdinalIgnoreCase ) )
						m_bool = true;
					else
						m_bool = false;
					break;
			}
		}

		public string Get_String()
		{
			if( m_type != PType.PT_String )
				App.Error( true, "TMX Property is not of type string!" );

			return( m_string );
		}

		public string Get_Filename()
		{
			if( m_type != PType.PT_File )
				App.Error( true, "TMX Property is not of type filename!" );

			return( m_string );
		}

		public float Get_Float()
		{
			if( m_type == PType.PT_Float )
				return( m_float );

			if( m_type == PType.PT_Int )
				return( (float)m_s32 );

			if( m_type == PType.PT_String )
				return( (float)CRT.atof( m_string ) );

			App.Error( true, "TMX Property is not of type float!" );

			return( 0.0f );
		}

		public int Get_s32()
		{
			if( m_type == PType.PT_Int )
				return( m_s32 );

			if( m_type == PType.PT_Float )
				return( (int)m_float );

			if( m_type == PType.PT_String )
				return( CRT.atoi( m_string ) );

			App.Error( true, "TMX Property is not of type int!" );

			return( 0 );
		}

		public RGBA Get_Colour()
		{
			if( m_type == PType.PT_Colour )
				return( m_colour );

			if( m_type == PType.PT_String )
			{
				uint   l;
				string tmp;
				RGBA   clr = new RGBA( 0, 0, 0, 0 );

				l = (uint)m_string.Length;

				if( TMX.Str( m_string, l, 0, out tmp, 32 ) )
					clr.w = (float)CRT.atof( tmp );
				else
					clr.w = 1.0f;

				TMX.Str( m_string, l, 1, out tmp, 32 );
				clr.x = (float)CRT.atof( tmp );

				TMX.Str( m_string, l, 2, out tmp, 32 );
				clr.y = (float)CRT.atof( tmp );

				TMX.Str( m_string, l, 3, out tmp, 32 );
				clr.z = (float)CRT.atof( tmp );

				return( clr );
			}

			App.Error( true, "TMX Property is not of type colour!" );

			return( RGBA.BLACK );
		}

		public bool Get_Bool()
		{
			if( m_type == PType.PT_Bool )
				return( m_bool );

			if( m_type == PType.PT_String )
			{
				if( string.Equals( m_string, "true", StringComparison.OrdinalIgnoreCase ) )
					return( true );

				if( string.Equals( m_string, "1", StringComparison.OrdinalIgnoreCase ) )
					return( true );

				if( string.Equals( m_string, "yes", StringComparison.OrdinalIgnoreCase ) )
					return( true );

				return( false );
			}

			App.Error( true, "TMX Property is not of type bool!" );

			return( false );
		}
	}

	// ==============================================================================================================
	public class TMX_Properties
	{
		public uint           m_num_properties;
		public TMX_Property[] m_properties;

		public TMX_Properties()
		{
			m_num_properties = 0;
			m_properties     = null;
		}

		public void Allocate_Properties( uint count )
		{
			m_num_properties = count;
			m_properties     = new TMX_Property[ m_num_properties ];

			for( uint i=0; i<m_num_properties; i++ )
				m_properties[ i ] = new TMX_Property();
		}

		public void Setup_Property( uint index, string source )
		{
			if( index < m_num_properties )
			{
				TMX_Property prop = m_properties[ index ];
				PType        type = PType.PT_String;

				// Find where params start
				// Find first = and take start from last found space
				int    i, s;
				uint   l, token;
				string src, param, data, tag;

				i = s = 0;
				while( (i < source.Length) && (source[i] != '=') )
				{
					if( source[i] == ' ' )
						s = i + 1;

					i++;
				}

				// Clean parameter start point
				src = source.Substring( Math.Min( s, source.Length ) );
				l   = (uint)src.Length;
				i   = 0;

				while( TMX.Str( src, l, i, out tag, TMX.BSZ2, false ) )
				{
					TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
					TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

					token = TMX.tmx_tokens.Match( param );

					switch( token )
					{
						case TMX.TMX_name:
							prop.Set_Name( data );
							break;

						case TMX.TMX_type:
						case TMX.TMX_class:
							     if( string.Equals( data, "string", StringComparison.OrdinalIgnoreCase ) ) type = PType.PT_String;
							else if( string.Equals( data, "file",   StringComparison.OrdinalIgnoreCase ) ) type = PType.PT_File;
							else if( string.Equals( data, "float",  StringComparison.OrdinalIgnoreCase ) ) type = PType.PT_Float;
							else if( string.Equals( data, "int",    StringComparison.OrdinalIgnoreCase ) ) type = PType.PT_Int;
							else if( string.Equals( data, "color",  StringComparison.OrdinalIgnoreCase ) ) type = PType.PT_Colour;
							else if( string.Equals( data, "bool",   StringComparison.OrdinalIgnoreCase ) ) type = PType.PT_Bool;
							break;

						case TMX.TMX_value:
							prop.Set_Date( type, data );
							break;
					}

					i++;
				}
			}
		}

		public TMX_Property Find_Property( string name )
		{
			uint         i;
			TMX_Property p;

			for( i=0; i<m_num_properties; i++ )
			{
				p = m_properties[ i ];

				if( (p.m_name != null) && string.Equals( name, p.m_name, StringComparison.OrdinalIgnoreCase ) )
					return( p );
			}

			return( null );
		}
	}

	// ==============================================================================================================
	public class TMX_Layer : TMX_Properties
	{
		public string     m_name;
		public RGBA       m_colour;
		public v2d        m_offset;
		public TMX_Types  m_type;
		public TMX_Layer  m_next;
		public TMX_Base   m_parent;

		public TMX_Layer()
		{
			m_name   = null;
			m_colour = RGBA.WHITE;
			m_offset = new v2d(0.0f, 0.0f);
			m_type   = TMX_Types.TMX_Unknown;
			m_next   = null;
			m_parent = null;
		}

		public void Set_Name( string name )
		{
			m_name = null;

			if( name != null )
			{
				if( name.Length > 0 )
					m_name = name;
			}
		}
	}

	// ==============================================================================================================
	public class TMX_TLayer : TMX_Layer
	{
		public bool   m_visible;
		public uint   m_width, m_height, m_sz;
		public uint[] m_data;

		public TMX_TLayer()
		{
			m_visible       = true;
			m_width         =
			m_height        =
			m_sz            = 0;
			m_data          = null;
		}

		public uint Count_Quads()
		{
			uint i, c;

			for( i=0, c=0; i<m_sz; i++ )
			{
				if( m_data[ i ] > 0 )
				{
					c++;
				}
			}

			return( c );
		}

		public uint Count_Quads( uint x1, uint y1, uint x2, uint y2 )
		{
			uint x, y, o, c;

			if( x2 >= m_width  ) x2 = m_width;
			if( y2 >= m_height ) y2 = m_height;

			if( x1 >= m_width  ) return( 0 );
			if( y1 >= m_height ) return( 0 );

			if( x1 >= x2 ) return( 0 );
			if( y1 >= y2 ) return( 0 );

			c = 0;

			for( y=y1; y<y2; y++ )
			{
				for( x=x1; x<x2; x++ )
				{
					o = (y * m_width) + x;

					if( m_data[ o ] > 0 )
					{
						c++;
					}
				}
			}

			return( c );
		}

		public uint Get_Tile( uint x, uint y, bool filter = false )
		{
			if( m_data != null )
				if( x < m_width )
					if( y < m_height )
					{
						uint o = y * m_width + x;
						uint d = m_data[ o ];

						// Strip TMX tile rotation infomation
						if( filter )
						{
							uint mask = ~TMX.TMX_Flip_Mask;

							d &= mask;
							unchecked { d -= 1; }
						}

						return( d );
					}

			return( 0 );
		}
	}

	// ==============================================================================================================
	public class TMX_Object : TMX_Properties
	{
		public uint       m_id;
		public string     m_name;
		public string     m_type;
		public v2d        m_pos, m_size;
		public float      m_rot;
		public Poly       m_poly = new Poly();
		public TMX_Object m_next;
		public TMX_Layer  m_parent;

		public TMX_Object()
		{
			m_id     = 0xffffffff;
			m_name   = null;
			m_type   = null;
			m_pos    =
			m_size   = new v2d( 0,0 );
			m_rot    = 0.0f;

			m_next   = null;
			m_parent = null;
		}

		public virtual v2d Get_Position()
		{
			v2d p;

			p  = m_pos;
			p /= (float)m_parent.m_parent.m_tile_width;

			return( p );
		}

		public virtual v2d Get_Centre()
		{
			float tw  = (float)m_parent.m_parent.m_tile_width;
			v2d   pos = new v2d(0,0);

			if( m_poly.m_count > 0 )
			{
				uint i;
				v3d  d;

				for( i=0, pos=new v2d(0,0); i<m_poly.m_count; i++ )
				{
					d    = m_poly.Get_Point( i );
					pos += new v2d( d.x, d.z );
				}

				pos /= m_poly.m_count;
				pos /= tw;
			}
			else
			{
				pos  = Get_Position();
				pos += (m_size * 0.5f) / tw;
			}

			return( pos );
		}

		public virtual v2d Get_Size()
		{
			v3d   s3;
			v2d   s2;
			float tw;

			tw = (float)m_parent.m_parent.m_tile_width;

			if( m_poly.m_bounds.m_valid )
			{
				s3  = m_poly.m_bounds.Abs();
				s2  = new v2d( s3.x, s3.z );
				s2 /= tw;
			}
			else
			{
				s2 = m_size / tw;
			}

			return( s2 );
		}

		public virtual uint Get_Poly_Count()
		{
			return( m_poly.m_count );
		}

		public virtual v2d Get_Poly_Point( uint index )
		{
			if( index >= m_poly.m_count )
				App.Error( true, "Invalid poly vertex index!!!\n" );

			float tw  = (float)m_parent.m_parent.m_tile_width;
			v3d   p3  = m_poly.m_points[ index ];
			v2d   p2  = new v2d( p3.x, p3.z ) / tw;

			return( p2 );
		}
	}

	// ==============================================================================================================
	public class TMX_OLayer : TMX_Layer
	{
		public TMX_Object m_objects;

		public TMX_OLayer()
		{
			m_objects = null;
		}

		public void Sort()
		{
			uint       s, i;
			TMX_Object h;

			// Count
			s = 0;
			h = m_objects;

			while( h != null )
			{
				s++;
				h = h.m_next;
			}

			if( s == 0 )
				return;

			// Flat list of pointers
			TMX_Object[] flat = new TMX_Object[ s ];

			i = 0;
			h = m_objects;

			while( h != null )
			{
				flat[ i++ ] = h;
				h = h.m_next;
			}

			// Sort pointer list (qsort is not stable; ids are unique in Tiled maps)
			Array.Sort( flat, (o1, o2) => o1.m_id.CompareTo( o2.m_id ) );

			// Refresh link list
			m_objects = flat[ 0 ];

			for( i=0; i<s-1; i++ )
			{
				flat[ i ].m_next = flat[ i+1 ];
			}

			flat[ i ].m_next = null;
		}
	}

	// ==============================================================================================================
	public class TMX_Tile : TMX_Properties
	{
		public Poly   m_poly;
		public string m_type;

		public TMX_Tile()
		{
			m_poly  = null;
			m_type  = null;
		}

		// The world_pos when setting up a TSX poly is actually its start point!
		public virtual void Setup_Poly( string source, v2d world_pos )
		{
			m_poly = new Poly();

			TMX.Build_Poly( m_poly, source, world_pos );
		}

		public virtual void Setup_Params()
		{
		}
	}

	// ==============================================================================================================
	public class TMX_Tileset
	{
		public uint       m_base_index;
		public string     m_name;
		public uint       m_tile_width, m_tile_height, m_total, m_columns;
		public string     m_filename;
		public uint       m_image_width, m_image_height;
		public TMX_Tile[] m_tile;
		public Sprite     m_gfx;

		public TMX_Tileset()
		{
			m_base_index   = 0;
			m_name         = null;
			m_tile_width   =
			m_tile_height  =
			m_total        =
			m_columns      = 0;

			m_filename     = null;
			m_image_width  =
			m_image_height = 0;

			m_tile         = null;
			m_gfx          = null;
		}

		public void Allocate_Tiles( uint count )
		{
			m_total = count;
			m_tile  = new TMX_Tile[ m_total ];
		}

		public void Load( TMX_Base base_tmx, string filename )
		{
			CFile f = new CFile();

			if( !f.Load( filename, CF_Mode.CFM_XML ) )
				return;

			string   buf, tag, param, data;
			uint     bl, token, tile_ox, tile_oy, o;
			int      i;
			TMX_Tile tile;

			tile      = null;
			tile_ox   = 0;
			tile_oy   = 0;

			while( f.Get_String( out buf, TMX.BSZ1 ) != 0 )
			{
				bl = (uint)buf.Length;

				// Get the tag name
				TMX.Str( buf, bl, 0, out tag, TMX.BSZ1 );

				// Match tag token
				token = TMX.tmx_tokens.Match( tag );

				i = 1;

				switch( token )
				{
					case TMX.TMX_tileset:
						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							switch( token )
							{
								case TMX.TMX_name:
									m_name = data;
									break;

								case TMX.TMX_tilewidth:
									m_tile_width = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_tileheight:
									m_tile_height = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_tilecount:
									Allocate_Tiles( (uint)CRT.atoi( data ) );
									break;

								case TMX.TMX_columns:
									m_columns = (uint)CRT.atoi( data );
									break;
							}

							i++;
						}
						break;

					case TMX.TMX_image:
						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							switch( token )
							{
								case TMX.TMX_source:
									m_filename = data;
									break;

								case TMX.TMX_width:
									m_image_width = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_height:
									m_image_height = (uint)CRT.atoi( data );
									break;
							}

							i++;
						}
						break;

					case TMX.TMX_tile:
						tile = null;

						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							// Data structure is only allocate for tiles with extra info
							switch( token )
							{
								case TMX.TMX_id:
									tile = m_tile[ CRT.atoi( data ) ] = base_tmx.Alloc_Tile();
									break;

								case TMX.TMX_type:
								case TMX.TMX_class:
									if( tile != null )
										tile.m_type = data;
									break;
							}

							i++;
						}
						break;

					case TMX.TMX_properties:
						// Skip remainder of current line
						f.Get_Line( out buf, TMX.BSZ1 );

						// Count required number of properties
						o     = f.Get_Position();
						i     = 0;
						token = 0xffffffff;

						while( (token != TMX.TMX_end_properties) && (f.Get_Line( out buf, TMX.BSZ1 ) > 0) )
						{
							TMX.Get_Tag_Name( buf, out tag, TMX.BSZ1 );

							// Match tag token
							token = TMX.tmx_tokens.Match( tag );

							if( token == TMX.TMX_property )
								i++;
						}

						// Allocate and load all properties
						tile.Allocate_Properties( (uint)i );

						f.Set_Position( o );
						i     = 0;
						token = 0xffffffff;

						while( (token != TMX.TMX_end_properties) && (f.Get_Line( out buf, TMX.BSZ1 ) > 0) )
						{
							TMX.Get_Tag_Name( buf, out tag, TMX.BSZ1 );

							// Match tag token
							token = TMX.tmx_tokens.Match( tag );

							if( token == TMX.TMX_property )
								tile.Setup_Property( (uint)i++, buf );
						}
						break;

					case TMX.TMX_object:
						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							switch( token )
							{
								case TMX.TMX_x:
									tile_ox = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_y:
									tile_oy = (uint)CRT.atoi( data );
									break;
							}

							i++;
						}
						break;

					case TMX.TMX_polygon:
					case TMX.TMX_polyline:
						if( (TMX.TMX_flags & TMX.TMX_Poly) != 0 )
							tile.Setup_Poly( buf, new v2d( tile_ox, tile_oy ) );
						break;
				}
			}
		}
	}

	// ==============================================================================================================
	public class TMX_Base
	{
		public const int MAX_TILESET = 8;

		public string        m_filename,
		                     m_version,
		                     m_orientation,
		                     m_render_order;

		public uint          m_width, m_height,
		                     m_tile_width, m_tile_height,
		                     m_pixel_width, m_pixel_height;

		public uint          m_num_tlayers, m_max_tlayers;
		public TMX_TLayer[]  m_tlayers;

		public uint          m_num_olayers, m_max_olayers;
		public TMX_OLayer[]  m_olayers;

		public TMX_Tileset[] m_tileset = new TMX_Tileset[ MAX_TILESET ];

		public TMX_Base()
		{
			m_filename     =
			m_version      =
			m_orientation  =
			m_render_order = null;

			m_width        =
			m_height       =
			m_tile_width   =
			m_tile_height  =
			m_pixel_width  =
			m_pixel_height = 0;

			m_num_tlayers  =
			m_max_tlayers  = 0;
			m_tlayers      = null;

			m_num_olayers  =
			m_max_olayers  = 0;
			m_olayers      = null;

			for( int i=0; i<MAX_TILESET; i++ )
				m_tileset[ i ] = new TMX_Tileset();
		}

		// --------------------------------------------------------------------------------------------------------------
		public virtual bool Load( Game_Window window, string filename, uint max_tlayers, uint max_olayers, uint wrap_x )
		{
			CFile        f = new CFile();
			string       buf, tag, param, data, fname, path;
			uint         token, bl, sz, x, y, ts_idx, dat, dw, aw, o, l, j;
			int          i;
			TMX_TLayer   t_layer;
			TMX_OLayer   o_layer;
			TMX_Object   obj;
			TMX_Tileset  t_set;
			bool         extend;

			if( !f.Load( filename, CF_Mode.CFM_XML ) )
				return( false );

			// Store filename
			m_filename = filename;
			path       = TMX.Split_Dir( m_filename );

			ts_idx  = 0;
			t_layer = null;

			// Allocate pointer buffers
			m_max_tlayers = max_tlayers;
			m_tlayers     = new TMX_TLayer[ m_max_tlayers ];

			m_max_olayers = max_olayers;
			m_olayers     = new TMX_OLayer[ m_max_olayers ];

			// Get each tag
			while( f.Get_String( out buf, TMX.BSZ1 ) != 0 )
			{
				bl = (uint)buf.Length;

				// Get the tag name
				TMX.Str( buf, (uint)buf.Length, 0, out tag, TMX.BSZ1 );

				// Match tag token
				token = TMX.tmx_tokens.Match( tag );

				switch( token )
				{
					case TMX.TMX_map:
						// Process XML Map tag
						i = 1;
						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							switch( token )
							{
								case TMX.TMX_version:
									m_version = data;
									break;

								case TMX.TMX_orientation:
									m_orientation = data;
									break;

								case TMX.TMX_renderorder:
									m_render_order = data;
									break;

								case TMX.TMX_width:
									m_width = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_height:
									m_height = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_tilewidth:
									m_tile_width = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_tileheight:
									m_tile_height = (uint)CRT.atoi( data );
									break;
							}

							i++;
						}
						break;

					case TMX.TMX_tileset:
						extend = false;
						i      = 1;
						t_set  = m_tileset[ ts_idx++ ];

						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							switch( token )
							{
								case TMX.TMX_firstgid:
									t_set.m_base_index = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_source:
									tag = path + data;
									t_set.Load( this, tag );
									break;

								case TMX.TMX_name:
									t_set.m_name = data;
									extend = true;
									break;

								case TMX.TMX_tilewidth:
									t_set.m_tile_width = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_tileheight:
									t_set.m_tile_height = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_tilecount:
									t_set.m_total = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_columns:
									t_set.m_columns = (uint)CRT.atoi( data );
									break;
							}

							i++;
						}

						// Embedded tileset image loading
						if( extend )
						{
							f.Get_String( out buf, TMX.BSZ1 );

							// ORIGINAL BUG: bl and i are not reset for the new tag, and i is never incremented
							// in this loop. With the tileset tag's parameter count as the start index the
							// image tag has no parameter there, so nothing is read and the embedded
							// tileset never gets a filename (or graphics). The C++ would loop forever if a
							// parameter was found, so this stops after one pass instead.
							uint guard = 0;

							while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) && (guard++ == 0) )
							{
								TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
								TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

								token = TMX.tmx_tokens.Match( param );

								switch( token )
								{
									case TMX.TMX_source:
										t_set.m_filename = data;
										break;

									case TMX.TMX_width:
										t_set.m_image_width = (uint)CRT.atoi( data );
										break;

									case TMX.TMX_height:
										// ORIGINAL BUG: height is stored in the width
										t_set.m_image_width = (uint)CRT.atoi( data );
										break;
								}
							}
						}

						// Load sprite
						if( (TMX.TMX_flags & TMX.TMX_Textures) != 0 )
						{
							if( t_set.m_filename != null )
							{
								fname = TMX.Split_Name( t_set.m_filename );

								t_set.m_gfx = new Sprite( window );
								if( !t_set.m_gfx.Load( fname ) )
									App.Error( false, "Unable to load texture \"" + fname + "\"\n" );
							}
						}
						break;

					case TMX.TMX_layer:
						// Allocate layer structure
						t_layer = m_tlayers[ m_num_tlayers++ ] = Alloc_TLayer();

						t_layer.m_parent = this;

						// Process XML Layer tag
						i = 1;
						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							switch( token )
							{
								case TMX.TMX_name:
									t_layer.m_name = data;
									break;

								case TMX.TMX_width:
									t_layer.m_width = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_height:
									t_layer.m_height = (uint)CRT.atoi( data );
									break;

								case TMX.TMX_opacity:
									t_layer.m_colour.w = (float)CRT.atof( data );
									break;

								case TMX.TMX_offsetx:
									// ORIGINAL BUG: x offset is stored in y
									t_layer.m_offset.y = (float)CRT.atof( data );
									break;

								case TMX.TMX_offsety:
									t_layer.m_offset.y = (float)CRT.atof( data );
									break;

								case TMX.TMX_visible:
									t_layer.m_visible = (data.Length > 0 && data[0] == '0') ? false : true;
									break;

								case TMX.TMX_tintcolor:
									l = (uint)data.Length;

									if( l > 7 )
									{
										t_layer.m_colour.w = TMX.Hex_String_u32( data, 1, 2 );
										t_layer.m_colour.x = TMX.Hex_String_u32( data, 3, 2 );
										t_layer.m_colour.y = TMX.Hex_String_u32( data, 5, 2 );
										t_layer.m_colour.z = TMX.Hex_String_u32( data, 7, 2 );
									}
									else
									{
										t_layer.m_colour.x = TMX.Hex_String_u32( data, 1, 2 );
										t_layer.m_colour.y = TMX.Hex_String_u32( data, 3, 2 );
										t_layer.m_colour.z = TMX.Hex_String_u32( data, 5, 2 );
									}

									t_layer.m_colour.Fix_Byte();
									break;
							}

							i++;
						}
						break;

					case TMX.TMX_properties:
						// Skip remainder of current line
						f.Get_Line( out buf, TMX.BSZ1 );

						// Count required number of properties
						o     = f.Get_Position();
						i     = 0;
						token = 0xffffffff;

						while( (token != TMX.TMX_end_properties) && (f.Get_Line( out buf, TMX.BSZ1 ) > 0) )
						{
							TMX.Get_Tag_Name( buf, out tag, TMX.BSZ1 );

							// Match tag token
							token = TMX.tmx_tokens.Match( tag );

							if( token == TMX.TMX_property )
								i++;
						}

						// Allocate and load all properties
						t_layer.Allocate_Properties( (uint)i );

						f.Set_Position( o );
						i     = 0;
						token = 0xffffffff;

						while( (token != TMX.TMX_end_properties) && (f.Get_Line( out buf, TMX.BSZ1 ) > 0) )
						{
							TMX.Get_Tag_Name( buf, out tag, TMX.BSZ1 );

							// Match tag token
							token = TMX.tmx_tokens.Match( tag );

							if( token == TMX.TMX_property )
								t_layer.Setup_Property( (uint)i++, buf );
						}

						Callback_Tile_Layer_Properties( t_layer );
						break;

					case TMX.TMX_data:
						f.Skip_White_Space( true );

						// Allocate layer structure
						dw = t_layer.m_width;
						aw = dw + wrap_x;
						sz = t_layer.m_sz = aw * t_layer.m_height;

						t_layer.m_data = new uint[ sz ];

						// read layer tile data
						f.m_mode = CF_Mode.CFM_CSV;

						for( y=0; y<t_layer.m_height; y++ )
						{
							for( x=0; x<dw; x++ )
							{
								f.Get_u32( out dat );

								o = (y * aw) + x;
								t_layer.m_data[ o ] = dat;
							}

							if( wrap_x > 0 )
							{
								for( x=0; x<wrap_x; x++ )
								{
									o = (y * aw) + x;
									j = (y * aw) + (x + dw);

									t_layer.m_data[ j ] = t_layer.m_data[ o ];
								}
							}

							f.Skip_White_Space( true );
						}

						m_width = t_layer.m_width = aw;

						f.m_mode = CF_Mode.CFM_XML;
						break;

					case TMX.TMX_objectgroup:
						// Allocate layer structure
						o_layer = m_olayers[ m_num_olayers++ ] = new TMX_OLayer();

						o_layer.m_parent = this;

						// Process XML objectgroup tag
						i = 1;
						while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
						{
							TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
							TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

							token = TMX.tmx_tokens.Match( param );

							switch( token )
							{
								case TMX.TMX_name:
									o_layer.m_name = data;
									break;
							}

							i++;
						}

						// Process remaining XML object tags
						obj = null;

						do
						{
							// Get the tag name
							if( f.Get_String( out buf, TMX.BSZ1 ) == 0 )
							{
								break;
							}

							bl = (uint)buf.Length;

							TMX.Str( buf, (uint)buf.Length, 0, out tag, TMX.BSZ1 );

							// Match tag token
							token = TMX.tmx_tokens.Match( tag );

							switch( token )
							{
								case TMX.TMX_object:
									// Allocate
									if( obj != null )
									{
										obj.m_next = Alloc_Object();
										obj        = obj.m_next;
									}
									else
									{
										o_layer.m_objects = obj = Alloc_Object();
									}

									obj.m_parent = o_layer;

									// Process XML Object tag
									i = 1;
									while( TMX.Str( buf, bl, i, out tag, TMX.BSZ1, false ) )
									{
										TMX.Get_Param_Name   ( tag, out param, TMX.BSZ2 );
										TMX.Get_Param_String ( tag, out data,  TMX.BSZ2 );

										token = TMX.tmx_tokens.Match( param );

										switch( token )
										{
											case TMX.TMX_id:
												obj.m_id = (uint)CRT.atoi( data );
												break;

											case TMX.TMX_name:
												obj.m_name = data;
												break;

											case TMX.TMX_type:
											case TMX.TMX_class:
												obj.m_type = data;
												break;

											case TMX.TMX_x:
												obj.m_pos.x = (float)CRT.atof( data );
												break;

											case TMX.TMX_y:
												obj.m_pos.y = (float)CRT.atof( data );
												break;

											case TMX.TMX_width:
												obj.m_size.x = (float)CRT.atof( data );
												break;

											case TMX.TMX_height:
												obj.m_size.y = (float)CRT.atof( data );
												break;

											case TMX.TMX_rotation:
												obj.m_rot = Wrap_Angle( (float)CRT.atof( data ) * -Deg2Rad );
												break;

											default:
												App.Error( false, "Unknown parameter \"" + data + "\" in object id " + (int)obj.m_id + ", file \"" + f.Get_Filename() + "\"\n" );
												break;
										}

										i++;
									}
									break;

								case TMX.TMX_properties:
									// Skip remainder of current line
									f.Get_Line( out buf, TMX.BSZ1 );

									// Count required number of properties
									o     = f.Get_Position();
									i     = 0;
									token = 0xffffffff;

									while( (token != TMX.TMX_end_properties) && (f.Get_Line( out buf, TMX.BSZ1 ) > 0) )
									{
										TMX.Get_Tag_Name( buf, out tag, TMX.BSZ1 );

										// Match tag token
										token = TMX.tmx_tokens.Match( tag );

										if( token == TMX.TMX_property )
											i++;
									}

									// Allocate and load all properties
									if( obj != null )
										obj.Allocate_Properties( (uint)i );
									else
										o_layer.Allocate_Properties( (uint)i );

									f.Set_Position( o );
									i     = 0;
									token = 0xffffffff;

									while( (token != TMX.TMX_end_properties) && (f.Get_Line( out buf, TMX.BSZ1 ) > 0) )
									{
										TMX.Get_Tag_Name( buf, out tag, TMX.BSZ1 );

										// Match tag token
										token = TMX.tmx_tokens.Match( tag );

										if( token == TMX.TMX_property )
										{
											if( obj != null )
												obj.Setup_Property( (uint)i++, buf );
											else
												o_layer.Setup_Property( (uint)i++, buf );
										}
									}

									if( obj != null )
										Callback_Object_Properties( obj );
									else
										Callback_Object_Layer_Properties( o_layer );
									break;

								case TMX.TMX_polygon:
								case TMX.TMX_polyline:
									if( obj != null )
									{
										// Unline TSX polys TMX object ones are relative to start with *facepalm* nothing like consistancy!!!
										if( (TMX.TMX_flags & TMX.TMX_Poly_Relative) != 0 )
											TMX.Build_Poly( obj.m_poly, buf, new v2d(0,0) );
										else
											TMX.Build_Poly( obj.m_poly, buf, obj.m_pos );
									}
									break;

								default:
									break;
							}
						}
						while( token != TMX.TMX_end_objectgroup );

						o_layer.Sort();
						break;

					default:
						break;
				}
			}

			m_pixel_width  = m_width  * m_tile_width;
			m_pixel_height = m_height * m_tile_height;

			// Store some lookup (quick access) tile paramaters such as flags etc from the TMX Tileset propperties (slow access)
			uint        t;
			TMX_Tileset tileset;
			TMX_Tile    tile;

			for( i = 0; i < MAX_TILESET; i++ )
			{
				tileset = m_tileset[i];

				if( (tileset.m_tile != null) && (tileset.m_total > 0) )
				{
					for( t = 0; t < tileset.m_total; t++ )
					{
						tile = tileset.m_tile[t];

						if( tile != null )
							tile.Setup_Params();
					}
				}
			}

			return( true );
		}

		// --------------------------------------------------------------------------------------------------------------
		public virtual TMX_Object Alloc_Object()
		{
			return( new TMX_Object() );
		}

		public virtual TMX_TLayer Alloc_TLayer()
		{
			return( new TMX_TLayer() );
		}

		public virtual TMX_Tile Alloc_Tile()
		{
			return( new TMX_Tile() );
		}

		public TMX_Object Find_Object_Name( string name, uint start = 0 )
		{
			uint       o;
			TMX_Object obj;

			for( o=0; o<m_num_olayers; o++ )
			{
				obj = m_olayers[ o ].m_objects;

				while( obj != null )
				{
					if( (obj.m_name != null) && string.Equals( obj.m_name, name, StringComparison.OrdinalIgnoreCase ) )
					{
						if( start == 0 )
							return( obj );
						else
							start--;
					}

					obj = obj.m_next;
				}
			}

			return( null );
		}

		public TMX_Object Find_Object_Type( string type, uint start = 0 )
		{
			uint       o;
			TMX_Object obj;

			for( o=0; o<m_num_olayers; o++ )
			{
				obj = m_olayers[ o ].m_objects;

				while( obj != null )
				{
					if( (obj.m_type != null) && string.Equals( obj.m_type, type, StringComparison.OrdinalIgnoreCase ) )
					{
						if( start == 0 )
							return( obj );
						else
							start--;
					}

					obj = obj.m_next;
				}
			}

			return( null );
		}

		public TMX_Object Find_Object_ID( uint id )
		{
			uint       o;
			TMX_Object obj;

			for( o=0; o<m_num_olayers; o++ )
			{
				obj = m_olayers[ o ].m_objects;

				while( obj != null )
				{
					if( obj.m_id == id )
						return( obj );

					obj = obj.m_next;
				}
			}

			return( null );
		}

		public TMX_TLayer Find_Layer( string name )
		{
			if( m_tlayers != null )
				for( uint i=0; i<m_num_tlayers; i++ )
					if( string.Equals( m_tlayers[i].m_name, name, StringComparison.OrdinalIgnoreCase ) )
						return( m_tlayers[i] );

			return( null );
		}

		// All data/parameters/customs can be extracted without the use of these LEGACY callbacks
		protected virtual void Callback_Object_Properties( TMX_Object obj )
		{
		}

		protected virtual void Callback_Object_Layer_Properties( TMX_OLayer layer )
		{
		}

		protected virtual void Callback_Tile_Layer_Properties( TMX_TLayer layer )
		{
		}

		public v2d Get_Total_Pixel_Size()
		{
			v2d sz = new v2d( (float)m_pixel_width, (float)m_pixel_height );

			return( sz );
		}

		public v2d Get_Tile_Count()
		{
			v2d sz = new v2d( (float)m_width, (float)m_height );

			return( sz );
		}
	}
}
