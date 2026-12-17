// --------------------------------------------------------------------------------------------------------------
// Registry of the game's data tables (Resources/GameData.asset).
//
// The tables were imported once from the original text files (Iridium > Import Data Tables) and are now the
// master copy: edit them in the inspector. Re-running the import overwrites any edits.
// --------------------------------------------------------------------------------------------------------------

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

		static GameData s_data;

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
	}
}
