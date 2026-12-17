// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original text parser for NME_Launcher_Types, moved here from NMELauncher.cs unchanged apart from
// the noted lines. Used by Iridium > Import Data Tables and the data table check.
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System;
using static Iridium.MiscMath;
using static Iridium.CRT;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.BType;
using static Iridium.GFX_Types;
using static Iridium.SFX_Types;
using static Iridium.GMode;
using static Iridium.ZMode;
using static Iridium.ZType;

namespace Iridium
{
	public partial class NME_Launcher_Types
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

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shield = (float)atof( buf );

			// Fire rate
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_fire_rate = (float)atof( buf );

			// Detection range
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_detection_range = (float)atof( buf );

			// Value
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_value = (uint)atoi( buf );

			// Points
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_score = (uint)atoi( buf );

			// Damage
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_damge = (float)atof( buf );

			// Duration
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_duration = (float)atof( buf );

			// Dampening
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_damp = (float)atof( buf );

			// Speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_speed = (float)atof( buf );

			// Size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_size = (float)atof( buf );

			return( true );
		}
	}
}

#endif
