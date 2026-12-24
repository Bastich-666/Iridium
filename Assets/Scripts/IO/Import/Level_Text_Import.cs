// --------------------------------------------------------------------------------------------------------------
// The level and enemy table text parsing only the importers use, from Level.cpp and NME.cpp (refactor Phase 8).
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using static Iridium.CRT;
using System;

namespace Iridium
{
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

	public partial class Level_Task
	{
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
	}

	public partial class Level_Object
	{
		public void Load( CFile f )
		{
			f.Get_u32( out m_index );
			f.Get_v3d( ref m_pos   );
			f.Get_v2d( ref m_size  );
		}
	}

	public partial class Level_Overrides
	{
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
	// Globals from NME.cpp
	// ==============================================================================================================
	public static class NMEUtil
	{
		// ----------------------------------------------------------------------------------------------------------
		public static uint Get_Line( CFile f, out string buf, uint size )
		{
			uint l;

			do
			{
				l = f.Get_Line( out buf, size );
			}
			while( (l > 0) && (buf.Length >= 2) && (buf[0] == '/') && (buf[1] == '/') );

			return( l );
		}

		// ----------------------------------------------------------------------------------------------------------
		public static uint Count_CSV_Records( CFile f )
		{
			string line;
			uint   cnt = 0;

			// Skip header line
			f.Set_Position( 0 );
			f.Get_Line( out line, 256 );

			// Count number of elelemts
			cnt = 0;

			while( f.Get_Line( out line, 256 ) != 0 )
			{
				if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
					continue;

				if( line.Length < 40 )
					continue;

				cnt++;
			}

			return( cnt );
		}
	}
}

#endif
