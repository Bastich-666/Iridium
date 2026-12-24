// --------------------------------------------------------------------------------------------------------------
// Port of State.h / State.cpp: player save game states
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
//
// "slot N.dat" files are the packed (#pragma pack 1) SData struct, byte for byte. Encrypt_States is not defined
// in the original, so the files are plain apart from the CRC.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.IO;
using static Iridium.AppDefs;

namespace Iridium
{
	// ==============================================================================================================
	public struct SUpgrade
	{
		public byte   type;
		public byte   level;
		public byte   max;
		public ushort ammo;

		public const int SIZE = 5;
	}

	// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
	// SData (and SData_v1, which only differs in the size of level). Read and written field by field in the
	// packed layout of the C++ struct.
	public class SData
	{
		public uint       crc;

		public byte       flags;
		public uint       level;
		public uint       score;
		public uint       cash;
		public byte       lives;
		public uint       credits;
		public v2d        speed;
		public v2d        limit;
		public byte       weapon_type;
		public float      firerate;
		public float      firerate_rear;
		public float      firerate_angled;
		public byte       orbs;
		public SUpgrade[] upgrade = new SUpgrade[ Upgrades.MAX_UOptions ];
		public byte[]     outrig  = new byte    [ OutRiggers.MAX_OutRig ];

		// sizeof(SData) / sizeof(SData_v1)
		public const int SIZE    = 4 + 1 + 4 + 4 + 4 + 1 + 4 + 8 + 8 + 1 + 4 + 4 + 4 + 1 + (SUpgrade.SIZE * Upgrades.MAX_UOptions) + OutRiggers.MAX_OutRig;
		public const int SIZE_V1 = SIZE - 3;

		// Offset of flags (the CRC covers sizeof(SData)-8 bytes from here)
		public const int FLAGS_OFFSET = 4;

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public byte[] To_Bytes()
		{
			byte[] d = new byte[ SIZE ];
			int    p = 0;

			Put_U32( d, ref p, crc );
			d[ p++ ] = flags;
			Put_U32( d, ref p, level );
			Put_U32( d, ref p, score );
			Put_U32( d, ref p, cash );
			d[ p++ ] = lives;
			Put_U32( d, ref p, credits );
			Put_F32( d, ref p, speed.x );
			Put_F32( d, ref p, speed.y );
			Put_F32( d, ref p, limit.x );
			Put_F32( d, ref p, limit.y );
			d[ p++ ] = weapon_type;
			Put_F32( d, ref p, firerate );
			Put_F32( d, ref p, firerate_rear );
			Put_F32( d, ref p, firerate_angled );
			d[ p++ ] = orbs;

			for( int i=0; i<Upgrades.MAX_UOptions; i++ )
			{
				d[ p++ ] = upgrade[ i ].type;
				d[ p++ ] = upgrade[ i ].level;
				d[ p++ ] = upgrade[ i ].max;
				BitConverter.GetBytes( upgrade[ i ].ammo ).CopyTo( d, p );
				p += 2;
			}

			for( int i=0; i<OutRiggers.MAX_OutRig; i++ )
				d[ p++ ] = outrig[ i ];

			return( d );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static SData From_Bytes( byte[] d, bool v1 )
		{
			SData s = new SData();
			int   p = 0;

			s.crc             = Get_U32( d, ref p );
			s.flags           = d[ p++ ];
			s.level           = v1 ? d[ p++ ] : Get_U32( d, ref p );
			s.score           = Get_U32( d, ref p );
			s.cash            = Get_U32( d, ref p );
			s.lives           = d[ p++ ];
			s.credits         = Get_U32( d, ref p );
			s.speed.x         = Get_F32( d, ref p );
			s.speed.y         = Get_F32( d, ref p );
			s.limit.x         = Get_F32( d, ref p );
			s.limit.y         = Get_F32( d, ref p );
			s.weapon_type     = d[ p++ ];
			s.firerate        = Get_F32( d, ref p );
			s.firerate_rear   = Get_F32( d, ref p );
			s.firerate_angled = Get_F32( d, ref p );
			s.orbs            = d[ p++ ];

			for( int i=0; i<Upgrades.MAX_UOptions; i++ )
			{
				s.upgrade[ i ].type  = d[ p++ ];
				s.upgrade[ i ].level = d[ p++ ];
				s.upgrade[ i ].max   = d[ p++ ];
				s.upgrade[ i ].ammo  = BitConverter.ToUInt16( d, p );
				p += 2;
			}

			for( int i=0; i<OutRiggers.MAX_OutRig; i++ )
				s.outrig[ i ] = d[ p++ ];

			return( s );
		}

		static void   Put_U32( byte[] d, ref int p, uint v )  { BitConverter.GetBytes( v ).CopyTo( d, p ); p += 4; }
		static void   Put_F32( byte[] d, ref int p, float v ) { BitConverter.GetBytes( v ).CopyTo( d, p ); p += 4; }
		static uint   Get_U32( byte[] d, ref int p )          { uint  v = BitConverter.ToUInt32( d, p ); p += 4; return( v ); }
		static float  Get_F32( byte[] d, ref int p )          { float v = BitConverter.ToSingle( d, p ); p += 4; return( v ); }
	}

	// ==============================================================================================================
	public class Save_State
	{
		public SData m_data;

		public Save_State()
		{
			m_data = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Load( string filename )
		{
			m_data = null;

			// Load file
			CFile f = new CFile();
			if( !f.Load( filename ) )
				return( false );

			uint sz = f.Get_Size();

			// Original save format
			if( sz == SData.SIZE_V1 )
			{
				m_data = SData.From_Bytes( f.Get_Pointer(), true );

				return( true );
			}

			// Current save format
			if( sz == SData.SIZE )
			{
				if( Validate( f.Get_Pointer() ) )
				{
					m_data = SData.From_Bytes( f.Get_Pointer(), false );

					return( true );
				}
				else
				{
					// Not our memory to keep hold of!
					m_data = null;
				}
			}

			// Should not get here
			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Save( string filename )
		{
			try
			{
				File.WriteAllBytes( filename, m_data.To_Bytes() );
			}
			catch( Exception )
			{
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Encode()
		{
			App app = App.app;

			// memset( m_data, 0, sizeof(SData) )
			m_data = new SData();

			uint    i, m;
			UOption u;

			if( app.m_continue_gid > 0 )
				m = app.m_continue_gid;
			else
				m = app.m_game_count;

			m_data.level           = ((uint)app.m_player.m_level & 0xff) | ((m & 0xffffff) << 8);
			m_data.score           = app.m_player.m_score;
			m_data.flags           = (byte)app.m_gmode;
			m_data.lives           = (byte)app.m_player.m_lives;
			m_data.credits         = (uint)app.m_player.m_upgrades.m_credits;
			m_data.speed           = app.m_player.m_spd;
			m_data.limit           = app.m_player.m_limit;
			m_data.weapon_type     = (byte)app.m_player.m_weapon;
			// NOTE: the three fire rates are stored rotated (Decode rotates them back)
			m_data.firerate        = app.m_player.m_fire_rear_rate;
			m_data.firerate_rear   = app.m_player.m_fire_angled_rate;
			m_data.firerate_angled = app.m_player.m_fire_rate;

			m_data.cash            = app.m_player.Get_Cash();

			for( i=0; i<Upgrades.MAX_UOptions; i++ )
			{
				u = app.m_player.m_upgrades.Get_Option( i );

				if( (u != null) && (u.m_upgrade != null) )
				{
					m_data.upgrade[i].type  = (byte)u.m_upgrade.m_type;
					m_data.upgrade[i].level = (byte)u.m_lvl;
					m_data.upgrade[i].max   = (byte)u.m_max;
					m_data.upgrade[i].ammo  = (ushort)u.m_ammo;
				}
				else
				{
					m_data.upgrade[i].type  = (byte)UTypes.UT_Max;
					m_data.upgrade[i].level = 0;
					m_data.upgrade[i].max   = 0;
					m_data.upgrade[i].ammo  = 0;
				}
			}

			for( i=0; i<OutRiggers.MAX_OutRig; i++ )
				m_data.outrig[i] = (byte)app.m_player.m_outriggers.m_unit[ i ].m_type;

			// ORIGINAL BUG: the CRC covers sizeof(SData)-8 bytes from flags, so the last 4 outrigger bytes are
			// not checked.
			m_data.crc = Misc.CRC32C( 4375, m_data.To_Bytes(), SData.FLAGS_OFFSET, SData.SIZE-8 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		bool Validate( byte[] d )
		{
			uint crc = Misc.CRC32C( 4375, d, SData.FLAGS_OFFSET, SData.SIZE-8 );

			if( crc == BitConverter.ToUInt32( d, 0 ) )
				return( true );

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The check sum for the data as the full format writes it
		public void Reseal()
		{
			m_data.crc = Misc.CRC32C( 4375, m_data.To_Bytes(), SData.FLAGS_OFFSET, SData.SIZE-8 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Decode()
		{
			App      app = App.app;
			uint     i;
			SUpgrade u;

			app.m_continue_gid                = (m_data.level >> 8) & 0xffffff;

			app.m_player.m_level              = (int)(m_data.level & 0xff);
			app.m_player.m_score              = m_data.score;
			app.m_gmode                       = (GMode)m_data.flags;
			app.m_player.m_lives              = m_data.lives;
			app.m_player.m_upgrades.m_credits = (int)m_data.credits;
			app.m_player.m_spd                = m_data.speed;
			app.m_player.m_limit              = m_data.limit;
			app.m_player.m_weapon             = (ZType)m_data.weapon_type;
			app.m_player.m_fire_rear_rate     = m_data.firerate;
			app.m_player.m_fire_angled_rate   = m_data.firerate_rear;
			app.m_player.m_fire_rate          = m_data.firerate_angled;

			app.m_player.Set_Cash( (int)m_data.cash );

			app.m_player.m_upgrades.Clear();
			for( i=0; i<Upgrades.MAX_UOptions; i++ )
			{
				u = m_data.upgrade[i];

				if( u.type != (byte)UTypes.UT_Max )
					app.m_player.m_upgrades.Set_Option( i, (UTypes)u.type, u.level, u.max, u.ammo );
			}

			for( i=0; i<OutRiggers.MAX_OutRig; i++ )
				app.m_player.m_outriggers.m_unit[ i ].m_type = (ORType)m_data.outrig[i];
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Info( out string buf, uint size )
		{
			buf = "";

			if( m_data != null )
			{
				if( m_data.flags == (byte)GMode.GM_Speed )
				{
					buf = "Speed run - Level:" + (((m_data.level & 0xff) >> 2) + 1) +
					      ", Lives:" + m_data.lives +
					      ", Cash:"  + (int)m_data.cash;
				}
				else
				{
					buf = ((m_data.flags == (byte)GMode.GM_Easy) ? "Easy" : (m_data.flags == (byte)GMode.GM_Normal) ? "Normal" : "Hard") +
					      " - Level:" + (((m_data.level & 0xff) >> 2) + 1) +
					      ", Lives:"  + m_data.lives +
					      ", Cash:"   + (int)m_data.cash +
					      ", Score:"  + (int)m_data.score;
				}

				// sprintf_s truncates to the buffer
				if( buf.Length > size - 1 )
					buf = buf.Substring( 0, (int)size - 1 );

				return( true );
			}

			return( false );
		}
	}

	// ==============================================================================================================
	public class Save_Manager
	{
		public Save_State[] m_state = new Save_State[ MAX_Save_States ];

		public Save_Manager()
		{
			for( uint i=0; i<MAX_Save_States; i++ )
			{
				m_state[ i ] = null;
			}

			Load();
		}

		// ~Save_Manager() calls Save( MAX_Save_States ). App calls it from its shutdown (OnApplicationQuit).

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Load()
		{
			uint   i;
			string fname;

			for( i=0; i<MAX_Save_States; i++ )
			{
				Game_Files.Data_Path( out fname, "slot " + i + ".dat", true );

				if( CFile.Exists( fname ) )
				{
					m_state[ i ] = new Save_State();

					if( !m_state[ i ].Load( fname ) )
					{
						m_state[ i ] = null;
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Save( uint slot )
		{
			uint   i;
			string fname;

			if( slot < MAX_Save_States )
			{
				if( m_state[ slot ] == null )
					m_state[ slot ] = new Save_State();

				m_state[ slot ].Encode();

				Game_Files.Data_Path( out fname, "slot " + slot + ".dat", false );

				m_state[ slot ].Save( fname );
			}
			else
			{
				for( i=0; i<MAX_Save_States; i++ )
				{
					if( m_state[ i ] != null )
					{
						Game_Files.Data_Path( out fname, "slot " + i + ".dat", false );

						m_state[ i ].Save( fname );
					}
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 7: the original game's saves in folder, added to these. Each goes in its own slot if that
		// is free, else in the next free one; a save already held is not added again. Returns how many were added.
		// Only reads; the caller saves.
		public int Merge( string folder )
		{
			Save_State[] other = new Save_State[ MAX_Save_States ];
			int          n     = 0;

			for( int i=0; i<MAX_Save_States; i++ )
			{
				string fname = folder + "slot " + i + ".dat";

				if( !CFile.Exists( fname ) )
					continue;

				Save_State s = new Save_State();

				if( !s.Load( fname ) )
					continue;

				// The older, shorter format carries a check sum of its own layout, which the full one would fail
				if( new System.IO.FileInfo( fname ).Length == SData.SIZE_V1 )
					s.Reseal();

				bool held = false;

				foreach( Save_State m in m_state )
					held = held || ((m != null) && m.m_data.To_Bytes().SequenceEqual( s.m_data.To_Bytes() ));

				if( !held )
					other[ i ] = s;
			}

			// Their own slots first, then what is left into the free ones
			for( int pass=0; pass<2; pass++ )
			{
				for( int i=0; i<MAX_Save_States; i++ )
				{
					if( other[ i ] == null )
						continue;

					int to = (pass == 0) ? i : System.Array.IndexOf( m_state, null );

					if( (to >= 0) && (m_state[ to ] == null) )
					{
						m_state[ to ] = other[ i ];
						other[ i ]    = null;
						n++;
					}
				}
			}

			return( n );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Current( uint slot )
		{
			uint i;

			// delete last entry
			m_state[ MAX_Save_States-1 ] = null;

			// Shift existing down a slot
			// NOTE: slot 1 is then shared by slots 1 and 2 (as the original). Not called anywhere in the game.
			for( i=MAX_Save_States-1; i>1; i-- )
				m_state[ i ] = m_state[ i-1 ];

			// Store new  state
			if( m_state[ slot ] == null )
				m_state[ slot ] = new Save_State();

			m_state[ slot ].Encode();

			Save( slot );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Restore( uint slot )
		{
			App app = App.app;

			if( slot < MAX_Save_States )
			{
				if( m_state[ slot ] != null )
				{
					m_state[ slot ].Decode();

					app.m_player.m_upgrades.Sort_Options();
					app.m_level.Setup( (uint)app.m_player.m_level );

					return( true );
				}
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Info( uint slot, out string buf, uint size )
		{
			buf = "";

			if( slot < MAX_Save_States )
				if( m_state[ slot ] != null )
					return( m_state[ slot ].Info( out buf, size ) );

			return( false );
		}
	}
}
