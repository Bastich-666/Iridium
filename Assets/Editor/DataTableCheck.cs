// --------------------------------------------------------------------------------------------------------------
// Data table check: compares a fresh parse of the original text files (ImportDataTables.Parse_All) with
//   - the data table assets (Check_Assets), and
//   - the tables the running game loaded from them (Check_Runtime).
//
// Fields are compared exactly (floats bit for bit) by reflection over the saved fields. A null string or array
// counts as equal to an empty one, because that is how Unity saves them (and every reader in the game treats
// them alike). References between rows are compared by table index.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class DataTableCheck
	{
		const int MAX_REPORT = 20;

		static int s_compared;			// Values compared since the last report

		// ----------------------------------------------------------------------------------------------------------
		// Assets against a fresh parse. Returns the number of differences.
		public static int Check_Assets()
		{
			ImportDataTables.Parsed p  = ImportDataTables.Parse_All();
			GameData                gd = Resources.Load<GameData>( "GameData" );
			List<string>            d  = new List<string>();

			if( gd == null )
			{
				Debug.LogError( "CHECK: GameData asset not found" );
				return( 1 );
			}

			Compare( p.m_nme_types.m_craft,          gd.m_nme_types.m_craft,          "craft",     d );
			Compare( p.m_nme_types.m_turrets,        gd.m_nme_types.m_turrets,        "turrets",   d );
			Compare( p.m_nme_types.m_launchers,      gd.m_nme_types.m_launchers,      "launchers", d );
			Compare( p.m_mines,                      Rows( gd.m_mine_variants ),      "mines",     d );
			Compare( p.m_nme_types.m_rockets,        gd.m_nme_types.m_rockets,        "rockets",   d );
			Compare( p.m_nme_types.m_greeble_health, gd.m_nme_types.m_greeble_health, "greebles",  d );
			Compare( p.m_structures.m_types,         gd.m_structures.m_types,         "structures", d );
			Compare( p.m_formations.m_formations,    gd.m_formations.m_formations,    "formations", d );
			Compare( p.m_upgrades.m_upgrades,        gd.m_upgrades.m_upgrades,        "upgrades",  d );
			Compare( p.m_samples.m_title_music,      gd.m_samples.m_title_music,      "samples.m_title_music",      d );
			Compare( p.m_samples.m_name_entry_music, gd.m_samples.m_name_entry_music, "samples.m_name_entry_music", d );
			Compare( p.m_samples.m_completion_music, gd.m_samples.m_completion_music, "samples.m_completion_music", d );
			Compare( p.m_samples.m_samples,          gd.m_samples.m_samples,          "samples",   d );
			Compare( p.m_voices.m_banks,             gd.m_voices.m_banks,             "voices",    d );
			Compare( p.m_music.m_tracks,             gd.m_music.m_tracks,             "music",     d );

			Report( "assets", p, d );

			return( d.Count );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The running game's tables against a fresh parse (call after App has initialised)
		public static int Check_Runtime( App app )
		{
			ImportDataTables.Parsed p = ImportDataTables.Parse_All();
			List<string>            d = new List<string>();
			NME_Handler             n = app.m_nme;

			Compare( p.m_nme_types.m_craft,          n.m_craft_types,    "craft",     d );
			Compare( p.m_nme_types.m_turrets,        n.m_turret_types,   "turrets",   d );
			Compare( p.m_nme_types.m_launchers,      n.m_launcher_types, "launchers", d );
			Compare( p.m_mines,                      n.m_mine_types,     "mines",     d );
			Compare( p.m_nme_types.m_rockets,        n.m_rocket_types,   "rockets",   d );
			Compare( p.m_nme_types.m_greeble_health, n.m_greeble_health, "greebles",  d );

			// Rocket split references
			for( int i=0; i<n.m_rocket_types.Length; i++ )
			{
				NME_Rocket_Types pr = p.m_nme_types.m_rockets[ i ];
				NME_Rocket_Types gr = n.m_rocket_types[ i ];

				int pi = (pr.m_split_type != null) ? Array.IndexOf( p.m_nme_types.m_rockets, pr.m_split_type ) : -1;
				int gi = (gr.m_split_type != null) ? Array.IndexOf( n.m_rocket_types,        gr.m_split_type ) : -1;

				if( pi != gi )
					d.Add( "rockets[" + i + "].m_split_type: parsed " + pi + ", game " + gi );
			}

			Compare( p.m_structures.m_types, NME_Structure.structure_types, "structures", d );

			for( int i=0; i<NME_Structure.structure_types.Length; i++ )
			{
				Sprite[] g = NME_Structure.structure_types[ i ].m_gfx;

				if( !string.IsNullOrEmpty( NME_Structure.structure_types[ i ].m_gfx_name ) && ((g[0] == null) || (g[1] == null)) )
					d.Add( "structures[" + i + "].m_gfx: sprite not loaded" );
			}

			// Formations, with craft references by index
			NME_Formation[] pf = p.m_formations.m_formations;
			NME_Formation[] gf = n.m_formation.m_data;

			Compare( pf, gf, "formations", d );

			if( (pf != null) && (gf != null) && (pf.Length == gf.Length) )
			{
				for( int i=0; i<pf.Length; i++ )
				{
					for( int j=0; (pf[i].m_data != null) && (j < pf[i].m_data.Length); j++ )
					{
						int pi = (pf[i].m_data[j].m_type != null) ? Array.IndexOf( p.m_nme_types.m_craft, pf[i].m_data[j].m_type ) : -1;
						int gi = (gf[i].m_data[j].m_type != null) ? Array.IndexOf( n.m_craft_types,       gf[i].m_data[j].m_type ) : -1;

						if( pi != gi )
							d.Add( "formations[" + i + "].m_data[" + j + "].m_type: parsed " + pi + ", game " + gi );
					}
				}
			}

			// Upgrades (each fills its UTypes slot)
			foreach( Upgrade u in p.m_upgrades.m_upgrades )
				Compare( u, app.m_player.m_upgrades.m_upgrade[ (int)u.m_type ], "upgrades[" + u.m_type + "]", d );

			// Samples
			Compare( p.m_samples.m_title_music,      app.m_sounds.m_title_music,      "samples.m_title_music",      d );
			Compare( p.m_samples.m_name_entry_music, app.m_sounds.m_name_entry_music, "samples.m_name_entry_music", d );
			Compare( p.m_samples.m_completion_music, app.m_sounds.m_completion_music, "samples.m_completion_music", d );

			foreach( SampleTable.Entry e in p.m_samples.m_samples )
			{
				SFX s = app.m_sounds.m_sfx[ (int)e.m_type ];

				if( s.m_base_volume != e.m_volume )
					d.Add( "samples[" + e.m_type + "] volume: parsed " + e.m_volume + ", game " + s.m_base_volume );

				if( (s.m_sound == null) || (s.m_sound.m_sound != e.m_clip) )
					d.Add( "samples[" + e.m_type + "] clip differs" );
			}

			// Voices
			if( app.m_voice.m_num_banks != p.m_voices.m_banks.Length )
				d.Add( "voices: parsed " + p.m_voices.m_banks.Length + " banks, game " + app.m_voice.m_num_banks );
			else
			{
				for( int b=0; b<p.m_voices.m_banks.Length; b++ )
				{
					VoiceTable.Bank pb = p.m_voices.m_banks[ b ];
					Voice_Bank      gb = app.m_voice.m_banks[ b ];

					Compare( pb.m_name, gb.m_name, "voices[" + b + "].m_name", d );

					for( int i=0; i<gb.m_speach.Length; i++ )
					{
						AudioClip pc = pb.m_clips[ i ];
						AudioClip gc = (gb.m_speach[ i ] != null) ? gb.m_speach[ i ].m_sound : null;

						if( pc != gc )
							d.Add( "voices[" + b + "][" + (VFX_Types)i + "] clip differs" );
					}
				}
			}

			// Music (the first MId_User tracks)
			for( int i=0; i<p.m_music.m_tracks.Length; i++ )
			{
				Audio_Track t = app.m_music.m_tracks[ i ];

				if( (t == null) || (t.m_title != p.m_music.m_tracks[ i ].m_title) || (t.m_clip != p.m_music.m_tracks[ i ].m_clip) )
					d.Add( "music[" + i + "] differs" );
			}

			Report( "game", p, d );

			return( d.Count );
		}

		// ----------------------------------------------------------------------------------------------------------
		static void Report( string what, ImportDataTables.Parsed p, List<string> d )
		{
			for( int i=0; (i < d.Count) && (i < MAX_REPORT); i++ )
				Debug.Log( "CHECK: " + what + " differs: " + d[ i ] );

			Debug.Log( "CHECK: " + what + " vs original text files: " + d.Count + " differences in " + s_compared + " values (" +
			           p.m_nme_types.m_craft.Length + " craft, " + p.m_nme_types.m_turrets.Length + " turrets, " +
			           p.m_nme_types.m_launchers.Length + " launchers, " + p.m_mines.Length + " mines, " +
			           p.m_nme_types.m_rockets.Length + " rockets, " + p.m_nme_types.m_greeble_health.Length + " greebles, " +
			           p.m_structures.m_types.Length + " structures, " + p.m_formations.m_formations.Length + " formations, " +
			           p.m_upgrades.m_upgrades.Length + " upgrades, " + p.m_samples.m_samples.Length + " samples, " +
			           p.m_voices.m_banks.Length + " voice banks, " + p.m_music.m_tracks.Length + " tracks)" );

			s_compared = 0;
		}

		// ----------------------------------------------------------------------------------------------------------
		// Exact compare of saved fields
		// The rows on a family's type variants, in table order (Phase 5 step 4a); a missing variant reads as null
		static TR[] Rows<TR>( Enemy_Type<TR>[] variants ) where TR : class
		{
			if( variants == null )
				return( null );

			TR[] rows = new TR[ variants.Length ];

			for( int i=0; i<variants.Length; i++ )
				rows[ i ] = (variants[ i ] != null) ? variants[ i ].m_type : null;

			return( rows );
		}

		static void Compare( object a, object b, string path, List<string> d )
		{
			if( Is_Empty( a ) && Is_Empty( b ) )
				return;

			if( (a == null) || (b == null) )
			{
				d.Add( path + ": " + Show( a ) + " vs " + Show( b ) );
				return;
			}

			Type t = a.GetType();

			if( t != b.GetType() )
			{
				d.Add( path + ": type " + t.Name + " vs " + b.GetType().Name );
				return;
			}

			if( a is UnityEngine.Object )
			{
				s_compared++;

				if( !ReferenceEquals( a, b ) )
					d.Add( path + ": " + Show( a ) + " vs " + Show( b ) );
				return;
			}

			if( a is float fa )
			{
				s_compared++;

				if( BitConverter.SingleToInt32Bits( fa ) != BitConverter.SingleToInt32Bits( (float)b ) )
					d.Add( path + ": " + fa.ToString( "R" ) + " vs " + ((float)b).ToString( "R" ) );
				return;
			}

			if( t.IsPrimitive || t.IsEnum || (a is string) )
			{
				s_compared++;

				if( !a.Equals( b ) )
					d.Add( path + ": " + Show( a ) + " vs " + Show( b ) );
				return;
			}

			if( a is IList la )
			{
				IList lb = (IList)b;

				if( la.Count != lb.Count )
				{
					d.Add( path + ": length " + la.Count + " vs " + lb.Count );
					return;
				}

				for( int i=0; i<la.Count; i++ )
					Compare( la[ i ], lb[ i ], path + "[" + i + "]", d );

				return;
			}

			foreach( FieldInfo f in t.GetFields( BindingFlags.Public | BindingFlags.Instance ) )
			{
				if( f.IsNotSerialized )
					continue;

				Compare( f.GetValue( a ), f.GetValue( b ), path + "." + f.Name, d );
			}
		}

		static bool Is_Empty( object o )
		{
			if( o == null )
				return( true );

			if( o is string s )
				return( s.Length == 0 );

			if( (o is IList l) && !(o is UnityEngine.Object) )
				return( l.Count == 0 );

			return( false );
		}

		static string Show( object o )
		{
			if( o == null )
				return( "null" );

			if( o is string s )
				return( "\"" + s + "\"" );

			return( o.ToString() );
		}
	}
}
