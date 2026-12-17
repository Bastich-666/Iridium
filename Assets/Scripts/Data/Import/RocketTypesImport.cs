// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original text parser for NME_Rocket_Types, moved here from NMERocket.cs unchanged apart from
// the noted lines. Used by Iridium > Import Data Tables and the data table check.
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System;
using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.GMode;

namespace Iridium
{
	public partial class NME_Rocket_Types
	{
		public bool Load_Type( string line )
		{
			string buf;
			uint   l;
			int    p;

			l = (uint)line.Length;
			p = 0;

			// Name
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_name = buf;

			// Sprite index
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_spr_index = (uint)atoi( buf );

			// Size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_size = (float)atof( buf );

			// Collision vs shots
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_csize = (float)atof( buf );

			// Detection range
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_detection_range = (float)atof( buf );

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shield = (float)atof( buf );

			// Thrust
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_thrust = (float)atof( buf );

			// Max Speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_max_speed = (float)atof( buf );

			// Turn Rate
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_turn_rate = (float)atof( buf ) * Deg2Rad;

			// Split Type
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			if( _strcmpi( buf, "none" ) != 0 )
				m_split_type = NMEImport.Find_Rocket( buf );		// IMPORT: searches the table being imported (was App.app.m_nme.Find_Rocket)

			// Split count
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_split_count = (uint)atoi( buf );

			// Split arc
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_split_arc = (float)atof( buf ) * Deg2Rad;

			// AI Delay
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_ai_delay = (float)atof( buf );

			// Damage
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_damage = (float)atof( buf );

			// Value
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_value = (uint)atoi( buf );

			// Points
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_score = (uint)atoi( buf );

			return( true );
		}
	}
}

#endif
