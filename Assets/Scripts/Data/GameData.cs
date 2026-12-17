// --------------------------------------------------------------------------------------------------------------
// Registry of the game's data tables and sprite sheets (Resources/GameData.asset).
//
// The tables were imported once from the original text files (Iridium > Import Data Tables) and are now the
// master copy: edit them in the inspector. Re-running the import overwrites any edits.
// The sprite sheets come from the .spr files (Iridium > Import Sprite Sheets) and are found by their path: plain
// ones as SpriteSets here, the rest as SpriteSheet assets.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public class GameData : ScriptableObject
	{
		public NMETypeTables  m_nme_types;
		public StructureTable m_structures;
		public FormationTable m_formations;
		public UpgradeTable   m_upgrades;
		public SampleTable    m_samples;
		public VoiceTable     m_voices;
		public MusicTable     m_music;

		public SpriteSheet[]  m_sprite_sheets;        // sheets that need more than their Unity sprites
		public SpriteSet[]    m_sprite_sets;          // plain sheets

		public LevelTable     m_levels;               // levels.txt and the level prefabs

		static GameData s_data;
		Dictionary<string, SpriteSheet> m_sheet_lookup;
		Dictionary<string, SpriteSet>   m_set_lookup;

		public static GameData Get()
		{
			if( s_data == null )
			{
				s_data = Resources.Load<GameData>( "GameData" );

				if( s_data == null )
					App.Error( true, "GameData asset not found (run Iridium > Import Data Tables)\n" );
			}

			return( s_data );
		}

		// path: "data/textures/<name>.spr" (any case or slashes)
		public SpriteSheet Find_Sprite_Sheet( string path )
		{
			if( m_sheet_lookup == null )
			{
				m_sheet_lookup = new Dictionary<string, SpriteSheet>();

				if( m_sprite_sheets != null )
				{
					foreach( SpriteSheet s in m_sprite_sheets )
					{
						if( s != null )
							m_sheet_lookup[ s.m_path ] = s;
					}
				}
			}

			m_sheet_lookup.TryGetValue( JEng.Normalise( path ), out SpriteSheet sheet );

			return( sheet );
		}

		// path: "data/textures/<name>.spr" (any case or slashes)
		public SpriteSet Find_Sprite_Set( string path )
		{
			if( m_set_lookup == null )
			{
				m_set_lookup = new Dictionary<string, SpriteSet>();

				if( m_sprite_sets != null )
				{
					foreach( SpriteSet s in m_sprite_sets )
						m_set_lookup[ s.m_path ] = s;
				}
			}

			m_set_lookup.TryGetValue( JEng.Normalise( path ), out SpriteSet set );

			return( set );
		}

		// Forget the lookup (the import replaced the list)
		public void Reset_Lookup()
		{
			m_sheet_lookup = null;
			m_set_lookup   = null;
		}
	}
}
