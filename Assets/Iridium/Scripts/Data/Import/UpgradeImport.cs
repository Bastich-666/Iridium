// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original text parser for Upgrade, moved here from Upgrades.cs unchanged apart from
// the noted lines. Used by Iridium > Import Data Tables and the data table check.
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.GFX_Types;
using static Iridium.VFX_Types;
using static Iridium.UTypes;
using static Iridium.WType;
using static Iridium.ZType;
using static Iridium.ORType;

namespace Iridium
{
	public partial class Upgrade
	{
		public void Load( UTypes type, string filename )
		{
			CFile  f = new CFile();
			string buf;
			uint   i;

			// ORIGINAL BUG: called as Error( "Unable to load config file: %s\n", filename ), the only Error is
			// Error( bool faital, fmt, ... ) so the literal becomes faital = true and the filename the message
			if( !f.Load( filename ) )
				App.Error( true, filename );

			m_type = type;

			f.Get_String( out buf, 256 );
			m_name = buf;

			f.Get_u32( out m_desc_count );
			m_desc = new string[ m_desc_count ];
			for( i=0; i<m_desc_count; i++ )
			{
				f.Get_String( out buf, 256 );
				m_desc[i] = buf;
			}

			f.Get_u32( out m_cost );
			f.Get_u32( out m_max );

			m_price = new uint[ m_max ];
			for( i=0; i<m_max; i++ )
				f.Get_u32( out m_price[ i ] );

			m_level = new uint[ m_max ];
			for( i=0; i<m_max; i++ )
				f.Get_u32( out m_level[ i ] );

			f.Get_u32( out m_max_ammo );
			f.Get_Float( out m_recharge_rate );
		}
	}
}

#endif
