// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original enemy table loaders, moved here from NME::Init (NME.cs) and
// NME_Structure::Init (NMEStructure.cs) unchanged. The tables they fill are static fields with the
// original member names, and the lookups the parsers need (Find_Craft, Find_Rocket) are exact copies
// of the NME versions, searching these tables.
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.CRT;

namespace Iridium
{
	public static class NMEImport
	{
		public static uint                  m_num_nme_craft_types;
		public static NME_Craft_Types[]     m_craft_types;

		public static uint                  m_num_turret_types;
		public static NME_Turret_Types[]    m_turret_types;

		public static uint                  m_num_launcher_types;
		public static NME_Launcher_Types[]  m_launcher_types;

		public static uint                  m_num_mine_types;
		public static NME_Mine_Types[]      m_mine_types;

		public static uint                  m_num_greeble_types;
		public static float[]               m_greeble_health;

		public static uint                  m_num_rocket_types;
		public static NME_Rocket_Types[]    m_rocket_types;

		public static uint                  num_structure_types;
		public static NME_Structure_Types[] structure_types;

		static char P0( string s )
		{
			return( string.IsNullOrEmpty( s ) ? '\0' : s[0] );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// NME::Find_Craft
		public static NME_Craft_Types Find_Craft( string name )
		{
			uint            i;
			NME_Craft_Types t;

			for( i=0; i<m_num_nme_craft_types; i++ )
			{
				t = m_craft_types[ i ];

				if( (t != null) && (_strcmpi( name, t.m_name ) == 0) )
				{
					return( t );
				}
			}

			App.Log( "Invalid Craft Type: " + name );

			return( null );
		}

		public static int Craft_Index( NME_Craft_Types t )
		{
			return( (t != null) ? Array.IndexOf( m_craft_types, t ) : -1 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// NME::Find_Rocket / Find_Rocket_Index
		public static NME_Rocket_Types Find_Rocket( string name )
		{
			uint fnd = Find_Rocket_Index( name );

			if( fnd != 0xffffffff )
			{
				return( m_rocket_types[ fnd ] );
			}

			return( null );
		}

		public static uint Find_Rocket_Index( string name )
		{
			uint             i;
			NME_Rocket_Types r;

			for( i=0; i<m_num_rocket_types; i++ )
			{
				r = m_rocket_types[ i ];

				if( (r != null) && (_strcmpi( name, r.m_name ) == 0) )
				{
					return( i );
				}
			}

			App.Error( false, "Invalid Rocket Type: " + name );

			return( 0xffffffff );
		}

		// Rocket split types are references while loading: store them as table indexes
		public static void Resolve_Rocket_Splits()
		{
			for( uint i=0; i<m_num_rocket_types; i++ )
			{
				NME_Rocket_Types r = m_rocket_types[ i ];

				r.m_split_index = (r.m_split_type != null) ? Array.IndexOf( m_rocket_types, r.m_split_type ) : -1;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// NME::Init (the formations, m_formation.Load(), are imported separately)
		public static void Load_Tables()
		{
			CFile  f = new CFile();
			string line;
			uint   i;

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/Craft.csv" ) )
			{
				// Allocate required number
				m_num_nme_craft_types = NMEUtil.Count_CSV_Records( f );
				m_craft_types         = new NME_Craft_Types[ m_num_nme_craft_types ];
				for( i=0; i<m_num_nme_craft_types; i++ )
					m_craft_types[ i ] = new NME_Craft_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_nme_craft_types )
					{
						if( !m_craft_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load craft type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/turrets.csv" ) )
			{
				// Allocate required number
				m_num_turret_types = NMEUtil.Count_CSV_Records( f );
				m_turret_types = new NME_Turret_Types[ m_num_turret_types ];
				for( i=0; i<m_num_turret_types; i++ )
					m_turret_types[ i ] = new NME_Turret_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_turret_types )
					{
						if( !m_turret_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load turret type " + i + "\n" );

						i++;
					}
				}
			}


			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/launchers.csv" ) )
			{
				// Allocate required number
				m_num_launcher_types = NMEUtil.Count_CSV_Records( f );
				m_launcher_types     = new NME_Launcher_Types[ m_num_launcher_types ];
				for( i=0; i<m_num_launcher_types; i++ )
					m_launcher_types[ i ] = new NME_Launcher_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_launcher_types )
					{
						if( !m_launcher_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load launcher type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/mines.csv" ) )
			{
				// Allocate required number
				m_num_mine_types = NMEUtil.Count_CSV_Records( f );
				m_mine_types     = new NME_Mine_Types[ m_num_mine_types ];
				for( i=0; i<m_num_mine_types; i++ )
					m_mine_types[ i ] = new NME_Mine_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_mine_types )
					{
						if( !m_mine_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load mine type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/rockets.csv" ) )
			{
				// Allocate required number
				m_num_rocket_types = NMEUtil.Count_CSV_Records( f );
				m_rocket_types     = new NME_Rocket_Types[ m_num_rocket_types ];
				for( i=0; i<m_num_rocket_types; i++ )
					m_rocket_types[ i ] = new NME_Rocket_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( line.Length < 40 )
						continue;

					if(i < m_num_rocket_types )
					{
						if( !m_rocket_types[i].Load_Type( line ) )
							App.Error( false, "Unable to load rocket type " + i + "\n" );

						i++;
					}
				}
			}

			//    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -    -
			if( f.Load( "data/greeble.txt") )
			{
				string param = "";
				uint   l, pl = 0;

				// ORIGINAL BUG: none of these loops break once a valid value is found, so they read to the end of
				// the file and every value comes from the last line. Also (param[0] == '/') is tested twice.
				// With the shipped greeble.txt the last line is only tabs, so param is empty, atoi gives 0 and there are
				// no greeble types (every greeble keeps its constructor health of 0.5).
				while( f.Get_Line( out line, 256 ) != 0 )
				{
					l  = (uint)line.Length;
					pl = CFile.Get_String( line, l, 0, out param, 128, CF_Mode.CFM_Standard );

					if( pl == 0 )
						continue;

					if( pl > 2 )
					{
						if( (P0( param ) == '/') && (P0( param ) == '/') )
							continue;
					}
				}

				if( pl == 0 )
					App.Error( true, "Failed to find greeble count\n" );

				m_num_greeble_types = (uint)atoi( param );
				m_greeble_health    = new float [ m_num_greeble_types  ];

				for( i=0; i<m_num_greeble_types; i++ )
				{
					// default value
					m_greeble_health[ i ] = 0.5f;

					// Find valid string
					while( f.Get_Line( out line, 256 ) != 0 )
					{
						l  = (uint)line.Length;
						pl = CFile.Get_String( line, l, 0, out param, 128, CF_Mode.CFM_Standard );

						if( pl == 0 )
							continue;

						if( pl > 2 )
						{
							if( (P0( param ) == '/') && (P0( param ) == '/') )
								continue;
						}
					}

					if( pl == 0 )
						App.Error( true, "Failed to find greeble count\n" );

					// Read health
					m_greeble_health[ i ] = (float)atof( param );
				}
			}

		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// NME_Structure::Init
		public static void Load_Structures()
		{
			CFile  f = new CFile();
			string line;
			uint   i;

			if( f.Load( "data/structures.csv" ) )
			{
				// Allocate required number
				num_structure_types = NMEUtil.Count_CSV_Records( f );
				structure_types     = new NME_Structure_Types[ num_structure_types ];
				for( i=0; i<num_structure_types; i++ )
					structure_types[ i ] = new NME_Structure_Types();

				// Goto beggining of file and skip header line
				f.Set_Position( 0 );
				f.Get_Line( out line, 256 );

				// Load
				i = 0;

				while( f.Get_Line( out line, 256 ) != 0 )
				{
					if( (line.Length >= 2) && (line[0]=='/') && (line[1]=='/') )
						continue;

					if( (uint)line.Length < 40 )
						continue;

					if(i < num_structure_types )
					{
						if( !structure_types[i].Load_Type( line ) )
						{
							App.Error( false, "Unable to load structure type " + i + "\n" );
						}

						i++;
					}
				}
			}
		}
	}
}

#endif
