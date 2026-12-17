// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original text parser for NME_Turret_Types, moved here from NMETurret.cs unchanged apart from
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
using static Iridium.TType;

namespace Iridium
{
	public partial class NME_Turret_Types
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

			// Type
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			if( _strcmpi( buf, "Pulse"    ) == 0 )    m_type = TT_Pulse;
			if( _strcmpi( buf, "Gattling" ) == 0 )    m_type = TT_Gatling;
			if( _strcmpi( buf, "Double"   ) == 0 )    m_type = TT_Double;
			if( _strcmpi( buf, "Triple"   ) == 0 )    m_type = TT_Triple;
			if( _strcmpi( buf, "Up"       ) == 0 )    m_type = TT_Up;
			if( _strcmpi( buf, "Down"     ) == 0 )    m_type = TT_Down;
			if( _strcmpi( buf, "Left"     ) == 0 )    m_type = TT_Left;
			if( _strcmpi( buf, "Right"    ) == 0 )    m_type = TT_Right;

			if( m_type == TT_Max )
			{
				return( false );
			}

			// Visual size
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

			// Rotation speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_speed = D1 * (float)atof( buf );

			// Number of simultaneous shots
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_sim = (uint)atoi( buf );

			// Turret specific parameter 1
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_custom.x = (float)atof( buf );

			// Turret specific parameter 2
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_custom.y = (float)atof( buf );

			// Shot spread
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_spread = (float)atof( buf ) * Deg2Rad;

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

			// Shot damage
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_damge = (float)atof( buf );

			// Shot duration
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_duration = (float)atof( buf );

			// Shot speed
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_speed = (float)atof( buf );

			// Shot size
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shot_size = (float)atof( buf );

			return( true );
		}
	}
}

#endif
