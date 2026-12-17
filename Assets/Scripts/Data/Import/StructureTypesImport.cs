// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original text parser for NME_Structure_Types, moved here from NMEStructure.cs unchanged apart from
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
using static Iridium.ST_Mode;

namespace Iridium
{
	public partial class NME_Structure_Types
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

			// Sprite textures
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			// (the game loads it twice with App.Safe_GFX_Loader, see NME_Structure.Init)
			m_gfx_name = buf;

			// Animation mode
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			if( _strcmpi( buf, "loop"   ) == 0 )    m_mode = SM_Loop;
			if( _strcmpi( buf, "bounce" ) == 0 )    m_mode = SM_Bounce;
			if( _strcmpi( buf, "track"  ) == 0 )    m_mode = SM_Track;
			if( _strcmpi( buf, "static" ) == 0 )    m_mode = SM_Static;

			// FPS
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_fps = 1.0f / (float)atof( buf );

			// Collision size scale from visible size (TMX dependant)
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_col_scale = (float)atof( buf );

			// Health
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_health = (float)atof( buf );

			// Shields
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_shield = (float)atof( buf );

			// Number of destroyed frames
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_destroyed_frames = (uint)atoi( buf );

			// Number of glow frames
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_glow_frames = (uint)atoi( buf );

			// extra explosions after death
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_extra_explosions = (_strcmpi( buf, "true" ) == 0) ? true : false;

			// Use health as a measure of power generation
			CFile.Get_String( line, l, p++, out buf, 256, CF_Mode.CFM_CSV );
			m_power_source = (_strcmpi( buf, "true" ) == 0) ? true : false;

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
