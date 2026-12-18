// --------------------------------------------------------------------------------------------------------------
// Port of Level.h / Level.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: Level controller
// --------------------------------------------------------------------------------------------------------------

using System;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.MId;
using static Iridium.VFX_Types;

namespace Iridium
{
	// ==============================================================================================================
	public static class LevelUtil
	{
		public static bool Get_Line( CFile f, out string buf, uint size )
		{
			while( f.Get_Line( out buf, size ) != 0 )
			{
				if( (buf.Length >= 2) && (buf[0]=='/') && (buf[1]=='/') )
				{
					continue;
				}

				return( true );
			}

			buf = "";
			return( false );
		}

		public static string Get_String( string src, uint l, int index, out uint result )
		{
			result = CFile.Get_String( src, l, index, out string tmp, 256, CF_Mode.CFM_Standard );
			return( tmp ?? "" );
		}
	}

	// ==============================================================================================================
	public class Custom_Layer
	{
		public Sprite m_gfx;
		public v2d    m_pos;
		public float  m_scale, m_tile;
		public RGBA   m_clr;
		public float  m_duration;
		public Timer  m_timer = new Timer();

		public Custom_Layer()
		{
			m_gfx      = null;
			m_pos      = new v2d(0,0);
			m_scale    = 1.0f;
			m_tile     = 1.0f;
			m_clr      = RGBA.WHITE;
			m_duration = 0.0f;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( CFile f )
		{
			string filename;
			float  scale, tile, duration;
			RGBA   clr = RGBA.WHITE;

			f.Get_String( out filename, 260 );
			f.Get_Float( out scale );
			f.Get_Float( out tile );
			f.Get_ColourA( ref clr );
			f.Get_Float( out duration );

			Init( filename, scale, tile, clr, duration );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init( string filename, float scale, float tile, RGBA clr, float duration )
		{
			m_gfx      = App.Safe_GFX_Loader( filename );
			m_scale    = scale;
			m_tile     = tile;
			m_clr      = clr;
			m_duration = duration;

			m_timer.Set_Seconds( m_duration );

			v2d uv = new v2d(1.77778f, 1.0f);

			m_gfx.Set_Cell( 0, new v2d(0,0), uv * tile );
			m_gfx.Add_Frame();
			m_gfx.Set_Frame( 0, 0, new v2d(0,0), new v2d(1,1), 0.0f, m_clr, S_Top_Left );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Update( float tscale )
		{
			m_pos = ((App.app.m_pos + new v2d(0.5f, 0.5f)) * m_scale) - new v2d(0.5f, 0.5f);
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Render()
		{
			if( m_timer.Expired() )
				m_timer.Restart();

			float p    = m_timer.Percent_Elapsed();
			uint  tidx = (uint)( (float)(m_gfx.Get_Num_Textures() - 1) * p );

			m_gfx.Render( new v2d(0,0), new v2d(1,1), 0.0f, tidx, S_Alpha, m_clr, 1.0f, m_pos );
		}
	}

	// ==============================================================================================================
	public class Level_Task
	{
		public string   m_message;
		public bool     m_display;
		public uint     m_count;
		public int[]    m_ids;
		public Object[] m_obs;

		public Level_Task()
		{
			m_message = null;
			m_count   = 0;
			m_ids     = null;
			m_obs     = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( string task )
		{
			string tmp;
			uint   l, i;

			l = (uint)task.Length;

			tmp = LevelUtil.Get_String( task, l, 0, out _ );
			m_message = tmp;

			tmp = LevelUtil.Get_String( task, l, 1, out _ );
			m_display = string.Equals( tmp, "true", StringComparison.OrdinalIgnoreCase ) ? true : false;

			tmp = LevelUtil.Get_String( task, l, 2, out _ );
			m_count = (uint)CRT.atoi( tmp );

			m_ids = new int    [ m_count ];
			m_obs = new Object [ m_count ];

			for( i=0; i<m_count; i++ )
			{
				tmp = LevelUtil.Get_String( task, l, 3+(int)i, out _ );
				m_ids[ i ] = CRT.atoi( tmp );
				m_obs[ i ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3: from the level table (Setup( string ) parsed the levels.txt line into these)
		public void Setup( string message, bool display, int[] ids )
		{
			m_message = message;
			m_display = display;
			m_count   = (uint)ids.Length;

			m_ids = new int    [ m_count ];
			m_obs = new Object [ m_count ];

			for( uint i=0; i<m_count; i++ )
			{
				m_ids[ i ] = ids[ i ];
				m_obs[ i ] = null;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Reset()
		{
			for( uint i=0; i<m_count; i++ )
			{
				if( m_ids[ i ] < 0 )
				{
					m_ids[ i ] = -m_ids[ i ];
				}

				m_obs[ i ] = App.app.Find_Object( (uint)m_ids[ i ] );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Complete()
		{
			uint i;

			for( i=0; i<m_count; i++ )
			{
				if( m_ids[ i ] >= 0 )
				{
					break;
				}
			}

			if( i == m_count )
			{
				return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Check( int id )
		{
			for( uint i=0; i<m_count; i++ )
			{
				if( (m_ids[i] == id) && (m_ids[i] > 0) )
				{
					m_ids[i] = -m_ids[i];
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Using( int id )
		{
			int i, d;

			for( i=0; i<m_count; i++ )
			{
				d = m_ids[i];

				if( d < 0 )
				{
					d = -d;
				}

				if( id == d )
				{
					return( true );
				}
			}

			return( false );
		}
	}

	// ==============================================================================================================
	public class Level_Tasks
	{
		public uint         m_count, m_current;
		public Level_Task[] m_tasks;
		public Poly         m_exit;

		public Level_Tasks()
		{
			m_count   = 0;
			m_current = 0;
			m_tasks   = null;
			m_exit    = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( CFile f, TMX_Map level )
		{
			uint   i;
			string buf;

			if( !LevelUtil.Get_Line( f, out buf, 256 ) )
				return( false );

			m_count = (uint)CRT.atoi( buf );
			m_tasks = new Level_Task [ m_count ];

			for( i=0; i<m_count; i++ )
			{
				m_tasks[i] = new Level_Task();

				if( !LevelUtil.Get_Line( f, out buf, 256 ) )
					return( false );

				m_tasks[i].Setup( buf );
			}

			Set_Exit( level );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Allocate_Tasks( uint count )
		{
			m_current = 0;
			m_count   = count;

			m_tasks = new Level_Task[ m_count ];

			for( uint i=0; i<m_count; i++ )
				m_tasks[i] = new Level_Task();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Task( uint task_index, string task_desc )
		{
			if( (m_tasks != null) && (task_index < m_count) )
				m_tasks[ task_index ].Setup( task_desc );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Set_Exit( TMX_Map level )
		{
			TMX_Object_Ex obj = (TMX_Object_Ex)level.Find_Object_Name( "Exit" );

			if( obj != null )
				m_exit = obj.Make_Poly();
			else
				App.Error( false, "Unable to find exit area!!!" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: the first exit placed in the level prefab
		public void Set_Exit( Level_Map map )
		{
			Level_Exit[] exits = map.GetComponentsInChildren<Level_Exit>( true );

			if( exits.Length > 0 )
				m_exit = exits[ 0 ].Make_Exit_Poly();
			else
				App.Error( false, "Unable to find exit area!!!" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Reset()
		{
			m_current = 0;

			for( uint i=0; i<m_count; i++ )
				m_tasks[ i ].Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Finshed all tasks and in exit area and in the exit poly???
		public bool Exit_Level( v2d pos )
		{
			if( (m_tasks != null) && (m_current == m_count) )
				if( (m_exit != null) && m_exit.Inside( new v3d( pos.x, 0, pos.y ) ) )
					return( true );

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Check( int id )
		{
			// Update status of all task elements incase anything has been done out of order (Spen)
			uint       i;
			Level_Task current;

			for( i=m_current; i< m_count; i++ )
			{
				current = m_tasks[ i ];
				current.Check( id );
			}

			// Is current one complete???
			if( (m_tasks != null) && (m_current < m_count) )
			{
				m_tasks[ m_current ].Check( id );

				while( m_tasks[ m_current ].Complete() )
				{
					m_current++;

					App.app.Refresh_Task_Info( true );

					if( m_current >= m_count )
					{
						App.app.Play_Voice( VFX_Proceed_to_exit );
						break;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Exit_Level()
		{
			if( m_current < m_count )
				return( false );

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		const string exit_message = "Proceed to exit";

		public string Current_Message()
		{
			if( (m_tasks != null) && (m_current < m_count) )
				return( m_tasks[ m_current ].m_message );

			return( exit_message );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public Level_Task Current_Task()
		{
			if( (m_tasks != null) && (m_current < m_count) )
				return( m_tasks[ m_current ] );

			return( null );
		}
	}

	// ==============================================================================================================
	public class Level_Object
	{
		public uint m_index;
		public v3d  m_pos;
		public v2d  m_size;

		public Level_Object()
		{
			m_index = 0xffffffff;
			m_pos   = new v3d(0,0,0);
			m_size  = new v2d(0,0);
		}

		public void Load( CFile f )
		{
			f.Get_u32( out m_index );
			f.Get_v3d( ref m_pos   );
			f.Get_v2d( ref m_size  );
		}
	}

	// ==============================================================================================================
	public class Level_CP
	{
		public v2d    m_pos, m_xz1, m_xz2;
		public uint   m_dynamic_id;
		public Object m_dynamic_obj;

		public Level_CP()
		{
			m_pos =
			m_xz1 =
			m_xz2 = new v2d(0,0);

			m_dynamic_id  = 0xffffffff;
			m_dynamic_obj = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( TMX_Object_Ex obj )
		{
			App    app = App.app;
			v3d    v3;
			string param;
			uint   l, r;

			m_pos = obj.Get_Centre() / (float)app.m_level.m_pos_h;

			v3 = obj.m_poly.m_bounds.m_xyz1 / (float)app.m_level.m_pos_h;
			m_xz1 = new v2d( v3.x, v3.z );

			v3 = obj.m_poly.m_bounds.m_xyz2 / (float)app.m_level.m_pos_h;
			m_xz2 = new v2d( v3.x, v3.z );

			if( obj.m_type != null )
			{
				l = (uint)obj.m_type.Length;

				param = LevelUtil.Get_String( obj.m_type, l, 0, out r );

				if( r > 0 )
				{
					if( string.Equals( param, "dynamic", StringComparison.OrdinalIgnoreCase ) )
					{
						param = LevelUtil.Get_String( obj.m_type, l, 1, out _ );
						m_dynamic_id = (uint)CRT.atoi( param );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3e: from a checkpoint placed in the level prefab
		public void Setup( Level_Checkpoint c )
		{
			App  app  = App.app;
			Poly poly = c.Make_Poly();
			v3d  v3;

			m_pos = Level_Placed.Get_Centre( poly, c.Pixel_Pos() ) / (float)app.m_level.m_pos_h;

			v3 = poly.m_bounds.m_xyz1 / (float)app.m_level.m_pos_h;
			m_xz1 = new v2d( v3.x, v3.z );

			v3 = poly.m_bounds.m_xyz2 / (float)app.m_level.m_pos_h;
			m_xz2 = new v2d( v3.x, v3.z );

			m_dynamic_id = c.m_dynamic_id;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Inside( v2d pos )
		{
			if( pos.x >= m_xz1.x )
				if( pos.y >= m_xz1.y )
					if( pos.x <= m_xz2.x )
						if( pos.y <= m_xz2.y )
							return( true );

			return( false );
		}
	}

	// ==============================================================================================================
	public class Level_Overrides
	{
		public float m_health;
		public float m_shield;
		public float m_detection_range;
		public float m_fire_rate;
		public float m_shot_speed;
		public float m_damage;
		public float m_regeneration;
		public float m_score;

		public Level_Overrides()
		{
			m_health          = 1.0f;
			m_shield          = 1.0f;
			m_detection_range = 1.0f;
			m_fire_rate       = 1.0f;
			// ORIGINAL BUG: m_shot_speed is not initialised in the C++ constructor (C# defaults it to 0)
			m_damage          = 1.0f;
			m_regeneration    = 1.0f;
			m_score           = 1.0f;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( string config )
		{
			// ORIGINAL BUG: buf is 32 chars but a size of 64 is passed to Get_String
			string buf;
			uint   l, r;
			int    i;

			l = (uint)config.Length;
			i = 0;

			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_health          = (float)CRT.atof( buf );
			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_shield          = (float)CRT.atof( buf );
			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_detection_range = (float)CRT.atof( buf );
			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_fire_rate       = (float)CRT.atof( buf );
			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_shot_speed      = (float)CRT.atof( buf );
			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_damage          = (float)CRT.atof( buf );
			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_regeneration    = (float)CRT.atof( buf );
			buf = LevelUtil.Get_String( config, l, i++, out r );  if( r > 0 )  m_score           = (float)CRT.atof( buf );
		}
	}

	// ==============================================================================================================
	public class Level_Data
	{
		public const int MAX_CHECK_POINT = 16;

		public uint            m_desc_lines;
		public string[]        m_desc;
		public Sprite          m_preview;
		public TMX_Map         m_data;			// the map objects, read at setup (refactor Phase 3d: until 3e)
		public Level_Tiles     m_tiles;			// the tile layers (refactor Phase 3d)
		public uint            m_seed;
		public bool            m_stars;
		public float           m_stars_spd;
		public uint            m_blobs;
		public uint            m_num_objects;
		public Level_Object[]  m_objects = new Level_Object[ 16 ];
		public Level_Tasks     m_tasks   = new Level_Tasks();
		public uint            m_num_custom_layers;
		public Custom_Layer[]  m_custom_layers;
		public uint            m_num_check_points;
		public Level_CP[]      m_check_data = new Level_CP[ MAX_CHECK_POINT ];
		public Level_Overrides m_overrides  = new Level_Overrides();

		public Level_Data()
		{
			m_desc_lines        = 0;
			m_desc              = null;
			m_preview           = null;
			m_data              = null;
			m_tiles             = null;
			m_seed              = 0;
			m_stars             = true;
			m_stars_spd         = 0.0f;
			m_blobs             = 0;
			m_num_objects       = 0;
			m_num_check_points  = 0;
			m_num_custom_layers = 0;
			m_custom_layers     = null;

			for( int i=0; i<16; i++ )
				m_objects[ i ] = new Level_Object();

			for( int i=0; i<MAX_CHECK_POINT; i++ )
				m_check_data[ i ] = new Level_CP();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( CFile f )
		{
			App           app = App.app;
			string        buf, tmx;
			uint          i;

			// Level intro text
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_desc_lines = (uint)CRT.atoi( buf );
			m_desc = new string[ m_desc_lines ];

			for( i=0; i<m_desc_lines; i++ )
			{
				if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
				m_desc[ i ] = buf;
			}

			// Load preview sprite
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_preview = App.Safe_GFX_Loader( buf );

			// Load TMX
			if( !LevelUtil.Get_Line( f, out tmx, 256 ) ) return( false );
			m_data = new TMX_Map();
			if( !m_data.Load( app.m_jwin, tmx, 64, 8 ) )
				App.Error( true, "Unable to load: " + tmx );

			// Random number seed
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_seed = (uint)CRT.atoi( buf );

			// Star field
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_stars = string.Equals( buf, "true", StringComparison.OrdinalIgnoreCase ) ? true : false;

			// Stars auto movement speed
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_stars_spd = (float)CRT.atof( buf );

			// Number of blobs
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_blobs = (uint)CRT.atoi( buf );

			// Objects
			f.Get_u32( out m_num_objects );

			if( m_num_objects > 16 )
				App.Error( true, "To many objects background allocated for level \"" + tmx + "\"\n" );

			for( i=0; i<m_num_objects; i++ )
				m_objects[i].Load( f );

			// Overrides
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_overrides.Setup( buf );

			// Tasks
			m_tasks.Load( f, m_data );

			// Custom layers
			if( !LevelUtil.Get_Line( f, out buf, 256 ) ) return( false );
			m_num_custom_layers = (uint)CRT.atoi( buf );

			// ORIGINAL BUG: m_custom_layers is never allocated, so any level with custom layers would crash.
			// Every level in levels.txt has a count of 0.
			for( i=0; i<m_num_custom_layers; i++ )
				m_custom_layers[i].Load( f );

			Setup_Check_Points();

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 3: the level from its LevelTable entry and prefab, in the order Load read levels.txt
		public void Setup( LevelTable.Entry e )
		{
			App app = App.app;

			m_desc_lines = (uint)e.m_desc.Length;
			m_desc       = (string[])e.m_desc.Clone();

			m_preview = App.Safe_GFX_Loader( e.m_preview );

			if( e.m_map == null )
				App.Error( true, "Unable to load: " + e.m_name );

			m_data  = e.m_map.Build_TMX( app.m_jwin );
			m_tiles = new Level_Tiles( e.m_map, e.m_grids, app.m_jwin );

			m_seed      = e.m_seed;
			m_stars     = e.m_stars;
			m_stars_spd = e.m_stars_spd;
			m_blobs     = e.m_blobs;

			m_num_objects = (uint)e.m_objects.Length;

			if( m_num_objects > 16 )
				App.Error( true, "To many objects background allocated for level \"" + e.m_name + "\"\n" );

			for( int i=0; i<m_num_objects; i++ )
			{
				LevelTable.Background_Object o = e.m_objects[ i ];

				m_objects[ i ].m_index = o.m_index;
				m_objects[ i ].m_pos   = new v3d( o.m_pos.x, o.m_pos.y, o.m_pos.z );
				m_objects[ i ].m_size  = new v2d( o.m_size.x, o.m_size.y );
			}

			m_overrides.m_health          = e.m_health;
			m_overrides.m_shield          = e.m_shield;
			m_overrides.m_detection_range = e.m_detection_range;
			m_overrides.m_fire_rate       = e.m_fire_rate;
			m_overrides.m_shot_speed      = e.m_shot_speed;
			m_overrides.m_damage          = e.m_damage;
			m_overrides.m_regeneration    = e.m_regeneration;
			m_overrides.m_score           = e.m_score;

			m_tasks.Allocate_Tasks( (uint)e.m_tasks.Length );

			for( uint i=0; i<m_tasks.m_count; i++ )
				m_tasks.m_tasks[ i ].Setup( e.m_tasks[ i ].m_message, e.m_tasks[ i ].m_display, e.m_tasks[ i ].m_ids ?? new int[ 0 ] );

			// Refactor Phase 3e: the exit and checkpoints placed in the level prefab
			if( !Level.s_from_tmx )
			{
				m_tasks.Set_Exit( e.m_map );

				foreach( Level_Checkpoint c in e.m_map.GetComponentsInChildren<Level_Checkpoint>( true ) )
				{
					if( m_num_check_points < MAX_CHECK_POINT )
					{
						m_check_data[ m_num_check_points ].Setup( c );
						m_num_check_points++;
					}
				}
			}
			else
			{
				m_tasks.Set_Exit( m_data );

				Setup_Check_Points();
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Setup checkpoint info from the loaded TMX
		void Setup_Check_Points()
		{
			uint          i, o;
			TMX_Object_Ex obj;
			Level_CP      cp;

			if( m_data.m_num_olayers > 0 )
			{
				for( i=0, o=0; o<m_data.m_num_olayers; o++ )
				{
					obj = (TMX_Object_Ex)m_data.m_olayers[ o ].m_objects;

					while( obj != null )
					{
						if( (obj.m_name != null) && string.Equals( obj.m_name, "Check", StringComparison.OrdinalIgnoreCase ) )
						{
							if( m_num_check_points < MAX_CHECK_POINT )
							{
								cp = m_check_data[ m_num_check_points ];
								cp.Setup( obj );
								m_num_check_points++;
							}
						}

						obj = (TMX_Object_Ex)obj.m_next;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Cache()
		{
			Level_CP cp;
			uint     i;

			for( i=0; i<m_num_check_points; i++ )
			{
				cp = m_check_data[i];

				if( cp.m_dynamic_id != 0xffffffff )
					cp.m_dynamic_obj = App.app.Find_Object( cp.m_dynamic_id );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll_Player( v2d pos )
		{
			return( m_tiles.Check_Coll_Player( pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll_NME( v2d pos )
		{
			return( m_tiles.Check_Coll_NME( pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Point_Player()
		{
			for( uint i=0; i<m_num_check_points; i++ )
				if( m_check_data[ i ].Inside( App.app.m_player.m_pos ) )
					return( i );

			return( 0xffffffff );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public float Find_Floor_Scale( v2d pos )
		{
			return( m_tiles.Find_Scale( pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Reset()
		{
			m_tasks.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public v2d Get_Checkpoint( uint index )
		{
			if( index >= m_num_check_points )
				return( new v2d(-1,-1) );

			Level_CP cp = m_check_data[ index ];
			NME_Asm  n  = cp.m_dynamic_obj as NME_Asm;

			if( (n != null) && (n.m_type == O_NME_Asm) )
				return( n.Get_Checkpoint() );

			return( m_check_data[ index ].m_pos );
		}
	}

	// ==============================================================================================================
	public class Level
	{
		public uint         m_count, m_tutorials, m_total;
		public Level_Data[] m_data;

		// Rendering parameter
		public uint         m_tos_h, m_tos_v;								// Tiles on screen (Horizontally and Vertiacally)
		public uint         m_pos_h, m_pos_v;								// Pixels on screen (Horizontally and Vertiacally)
		public float        m_tile_width, m_tile_height;					// Size in screen percentages

		// Refactor Phase 3e: set the level up from the TMX map objects instead of what is placed in the level prefab
		// (SpawnCheck compares the two)
		public static bool  s_from_tmx = false;

		// Cached values
		public Level_Data   m_current;										// Current level data
		public TMX_Map      m_tmx;											// Current TMX cached pointer (map objects at setup, until refactor Phase 3e)
		public Level_Tiles  m_tiles;										// Current tile layers (refactor Phase 3d)
		public float        m_bottom_offset;								// m_tiles.m_bottom_offset (the C++ read it on the TMX)
		public uint         m_map_width, m_map_height;						// Number of tiles
		public uint         m_map_pixel_width, m_map_pixel_height;			// Total number of pixels for all tiles
		public uint         m_tile_pixel_width, m_tile_pixel_height;		// True pixel size per tile

		public Level()
		{
			m_count = 0;
			m_data  = null;

			// Tiles On Screen
			m_tos_h = 40;
			m_tos_v = 22;

			m_pos_h = m_tos_h * 64;
			m_pos_v = m_tos_v * 64;

			// Tiles size in screen percentages
			m_tile_width  = 1.0f / (float)m_tos_h;
			m_tile_height = 1.0f / (float)m_tos_v;

			// Cached values
			m_current       = null;
			m_tmx           = null;
			m_tiles         = null;
			m_bottom_offset = 0.0f;

			m_map_width        =
			m_map_height       =
			m_map_pixel_width  =
			m_map_pixel_height = 0;

			m_tile_pixel_width  =
			m_tile_pixel_height = 0;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Init()
		{
			App  app = App.app;
			uint i;

			// Tiles On Screen
			m_tos_h = (uint)( (float)m_tos_v / app.m_jwin.Get_Swap_Chain().Get_Aspect() );
			m_pos_h = m_tos_h * 64;

			// Tiles size in screen percentages
			m_tile_width  = 1.0f / (float)m_tos_h;
			m_tile_height = 1.0f / (float)m_tos_v;

			// Refactor Phase 3: the levels come from the level table and prefabs (GameData), not levels.txt
			LevelTable table = GameData.Get().m_levels;

			if( (table == null) || (table.m_levels == null) )
			{
				App.Error( true, "Unable to load level setup file!!!" );
			}

			m_count     = table.m_count;
			m_tutorials = table.m_tutorials;
			m_total     = m_count + m_tutorials;

			m_data = new Level_Data[ m_total ];

			for( i=0; i<m_total; i++ )
			{
				m_data[i] = new Level_Data();
				m_data[i].Setup( table.m_levels[ i ] );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The original Init's reading of data/levels.txt and the .tmx files (refactor Phase 3: for LevelCheck, which
		// compares the result with Init)
		public void Init_From_File()
		{
			CFile  f = new CFile();
			string line;
			uint   i;

			if( !f.Load( "data/levels.txt" ) )
			{
				App.Error( true, "Unable to load level setup file!!!" );
			}

			m_count = 0;

			while( f.Get_Line( out line, 256 ) != 0 )
			{
				// Skip comments
				if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
					continue;

				// How many game levels
				m_count = (uint)CRT.atoi( line );

				// How may tutorial levels
				f.Get_Line( out line, 256 );
				m_tutorials = (uint)CRT.atoi( line );

				// Total level requirements
				m_total = m_count + m_tutorials;

				m_data = new Level_Data[ m_total ];

				for( i=0; i<m_total; i++ )
				{
					m_data[i] = new Level_Data();
					m_data[i].Load( f );
				}

				break;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Setup( uint level )
		{
			App app = App.app;

			if( !Valid( level ) )
				App.Error( true, "Invalid level index!!!" );

			app.m_background.Reset();

			if( app.m_tutorial )
				m_current = m_data[ m_count + level ];
			else
				m_current = m_data[ level ];

			m_tmx   = m_current.m_data;
			m_tiles = m_current.m_tiles;

			m_bottom_offset = m_tiles.m_bottom_offset;

			m_tiles.Instantiate();

			// Number of tiles
			m_map_width  = m_tiles.m_width;
			m_map_height = m_tiles.m_height;

			// True pixel size per tile
			m_tile_pixel_width  = m_tiles.m_tile_width;
			m_tile_pixel_height = m_tiles.m_tile_height;

			// Total number of pixels for all tiles
			m_map_pixel_width  = m_map_width  * m_tile_pixel_width;
			m_map_pixel_height = m_map_height * m_tile_pixel_height;

			// Music
			uint l,s;

			l = level >> 2;
			s = level % 4;

			if( s == 3 )
				app.m_music.Play( MId_Dreadnought );
			else
				app.m_music.Play( (MId)((uint)MId_Level_1 + l) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Valid( uint level )
		{
			if( App.app.m_tutorial )
			{
				if( level < m_tutorials )
					return( true );
			}
			else
			{
				if( level < m_count )
					return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// ORIGINAL BUG: Check_Coll returns the tile id (0 for an empty tile), never 0xffffffff, so callers that
		// test "!= 0xffffffff" always pass and the sub-step loop always returns after its first sample
		public uint Check_Coll_Player( v2d pos, v2d vec )
		{
			float d, ll;
			uint  i, n, f;
			v2d   v, p;

			// Check zap doesnt move further than a tile at a time
			d  = vec.Magnitude();
			ll = App.app.m_level.m_tile_width;

			if( d > ll )
			{
				// If it does sub section it
				n = (uint)(d / ll) + 1;
				v = vec / (float)n;

				for( i=0; i<n; i++ )
				{
					p = pos + (v * (float)i);
					f = m_current.Check_Coll_Player( p );

					if( f != 0xffffffff )
						return( f );
				}

				return( 0xffffffff );
			}

			// Easy single point to check
			return( m_current.Check_Coll_Player( pos ) );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public uint Check_Coll_NME( v2d pos )
		{
			return( m_current.Check_Coll_NME( pos ) );
		}

		public uint Check_Point_Player()
		{
			return( m_current.Check_Point_Player() );
		}

		public float Find_Floor_Scale( v2d pos )
		{
			return( m_current.Find_Floor_Scale( pos ) );
		}

		public void Exit_ID_Check( int id )
		{
			m_current.m_tasks.Check( id );
		}

		public bool Exit_Level( v2d pos )
		{
			return( m_current.m_tasks.Exit_Level( pos ) );
		}

		public void Render_Background()
		{
			m_tiles.Render_Background();
		}

		public void Render_Middle_First()
		{
			m_tiles.Render_Middle_First();
		}

		public void Render_Middle_Remaining()
		{
			m_tiles.Render_Middle_Remaining();
		}

		public void Render_Foreground()
		{
			m_tiles.Render_Foreground();
		}

		public v2d Get_Checkpoint( uint index )
		{
			if( m_current != null )
				return( m_current.Get_Checkpoint( index ) );

			return( new v2d(-1,-1) );
		}
	}
}
