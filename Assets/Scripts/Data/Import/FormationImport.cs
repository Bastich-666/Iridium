// --------------------------------------------------------------------------------------------------------------
// Import only (editor): the original formations.txt parser, moved here from NMEPathWalker.cs. NME_Form now
// also stores the craft table index (m_type_index), since a reference cannot be saved in the asset.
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
	public partial class NME_Form
	{
		public void Load( CFile f, NME_Formation parent )
		{
			string buf, tmp;
			uint   i;
			int    p;

			p = 0;

			// ORIGINAL BUG: p is not reset when a line is skipped, so a comment line shifts the column read
			while( f.Get_Line( out buf, 256 ) != 0 )
			{
				i = (uint)buf.Length;

				if( CFile.Get_Str( buf, i, p++, out tmp, 256, false ) == 0 )
					continue;

				if( (tmp.Length >= 2) && (tmp[0] == '/') && (tmp[1] == '/') )
					continue;

				m_type = NMEImport.Find_Craft( tmp );				// IMPORT: searches the table being imported (was App.app.m_nme.Find_Craft)
				m_type_index = NMEImport.Craft_Index( m_type );	// IMPORT: stored so the game can resolve m_type
				if( m_type == null )
					App.Error( true, "Unable to find craft type \"" + tmp + "\" in formation \"" + parent.m_name + "\"\n" );

				CFile.Get_Str( buf, i, p++, out tmp, 256, false );
				m_offset_s = (float)atof( tmp );

				CFile.Get_Str( buf, i, p++, out tmp, 256, false );
				m_offset_xz.x = (float)atof( tmp );

				CFile.Get_Str( buf, i, p++, out tmp, 256, false );
				m_offset_xz.y = (float)atof( tmp );

				break;
			}
		}
	}

	// ==============================================================================================================
	public partial class NME_Formation
	{
		public void Load( CFile f )
		{
			string buf, tmp;
			uint   i;

			while( f.Get_Line( out buf, 256 ) != 0 )
			{
				i = (uint)buf.Length;

				if( CFile.Get_Str( buf, i, 0, out tmp, 256, false ) == 0 )
					continue;

				if( (tmp.Length >= 2) && (tmp[0] == '/') && (tmp[1] == '/') )
					continue;

				m_name = tmp;

				CFile.Get_Str( buf, i, 1, out tmp, 256, false );
				m_size = (uint)atoi( tmp );
				m_data = new NME_Form [ m_size ];
				for( uint j=0; j<m_size; j++ )
					m_data[ j ] = new NME_Form();
				break;
			}

			if( m_data != null )
				for( i=0; i<m_size; i++ )
					m_data[i].Load( f, this );
		}
	}

	// ==============================================================================================================
	public partial class NME_Formations
	{
		public void Load_Text()
		{
			CFile f = new CFile();

			if( !f.Load( "data/formations.txt" ) )
				App.Error( true, "Unable to load the formations database!!!\n");

			string buf, tmp;
			uint   i;

			while( f.Get_Line( out buf, 256 ) != 0 )
			{
				i = (uint)buf.Length;

				if( CFile.Get_Str( buf, i, 0, out tmp, 256, false ) == 0 )
					continue;

				if( (tmp.Length >= 2) && (tmp[0] == '/') && (tmp[1] == '/') )
					continue;

				m_total = (uint)atoi( tmp );
				m_data  = new NME_Formation [ m_total ];
				for( uint j=0; j<m_total; j++ )
					m_data[ j ] = new NME_Formation();
				break;
			}

			if( m_data != null )
				for( i=0; i<m_total; i++ )
					m_data[i].Load( f );
		}
	}
}

#endif
