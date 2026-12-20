// --------------------------------------------------------------------------------------------------------------
// Iridium > Import Data Tables
//
// Reads the original data files (read only, from the original game folder) with the original parsers
// (Scripts/Data/Import) and writes the data table assets (Tables) plus the GameData registry
// (Resources/GameData.asset). After the first import the assets are the master copy: re-running this
// overwrites any edits made in the inspector, so it asks first.
//
// Parse_All is also used by DataTableCheck to compare the assets and the running game with a fresh parse.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Iridium.UTypes;

namespace Iridium.EditorTools
{
	public static class ImportDataTables
	{
		// The original game folder (read only): the first of these that exists (James's machines keep it on C: or D:)
		static readonly string[] ORIGINAL_ROOTS = { "C:/Dev/Code/Games/Iridium/", "D:/Code/Games/Iridium/" };

		public static readonly string ORIGINAL_ROOT = Find_Original_Root();

		static string Find_Original_Root()
		{
			foreach( string r in ORIGINAL_ROOTS )
			{
				if( Directory.Exists( r + "data" ) )
					return( r );
			}

			return( ORIGINAL_ROOTS[ 0 ] );
		}

		public const string TABLE_FOLDER  = "Assets/Tables";
		public const string GAMEDATA_PATH = "Assets/Resources/GameData.asset";

		// Upgrades::Init load order
		struct Upgrade_File
		{
			public UTypes m_type;
			public string m_file;

			public Upgrade_File( UTypes type, string file )  { m_type = type; m_file = file; }
		}

		static readonly Upgrade_File[] s_upgrade_files =
		{
				new Upgrade_File( UT_Speed_Up, "data/upgrades/speed_up.txt" ),
				new Upgrade_File( UT_Rear_Fire, "data/upgrades/rear_fire.txt" ),
				new Upgrade_File( UT_Angled_Fire, "data/upgrades/angled_fire.txt" ),
				new Upgrade_File( UT_Forward_Fire, "data/upgrades/blaster.txt" ),
				new Upgrade_File( UT_Rockets, "data/upgrades/rockets.txt" ),
				new Upgrade_File( UT_Extra_Shield, "data/upgrades/extra_shield.txt" ),
				new Upgrade_File( UT_Plasma, "data/upgrades/plasma.txt" ),
				new Upgrade_File( UT_Missiles, "data/upgrades/missiles.txt" ),
				new Upgrade_File( UT_Lasers, "data/upgrades/lasers.txt" ),
				new Upgrade_File( UT_Orb, "data/upgrades/orb.txt" ),
				new Upgrade_File( UT_Pod_Rockets, "data/upgrades/pod_rockets.txt" ),
				new Upgrade_File( UT_Pod_Missiles, "data/upgrades/pod_missiles.txt" ),
				new Upgrade_File( UT_Pod_Beam, "data/upgrades/pod_beam.txt" ),
		};

		// Freshly parsed tables (not saved)
		public class Parsed
		{
			public NMETypeTables  m_nme_types;
			public NME_Mine_Types[] m_mines;			// written as variants (TypeVariants, Phase 5 step 4a)
			public NME_Launcher_Types[] m_launchers;
			public NME_Rocket_Types[] m_rockets;
			public NME_Turret_Types[] m_turrets;
			public NME_Craft_Types[] m_craft;
			public NME_Structure_Types[] m_structures;
			public FormationTable m_formations;
			public UpgradeTable   m_upgrades;
			public SampleTable    m_samples;
			public VoiceTable     m_voices;
			public MusicTable     m_music;
		}

		// ----------------------------------------------------------------------------------------------------------
		public static Parsed Parse_All()
		{
			if( !Directory.Exists( ORIGINAL_ROOT + "data" ) )
				throw new DirectoryNotFoundException( "Original data folder not found: " + ORIGINAL_ROOT + "data" );

			Parsed p = new Parsed();

			JEng.Load_Index();

			JEng.s_import_root = ORIGINAL_ROOT;

			try
			{
				// Enemy types (NME::Init order), then structures
				NMEImport.Load_Tables();
				NMEImport.Resolve_Rocket_Splits();
				NMEImport.Load_Structures();

				p.m_nme_types = ScriptableObject.CreateInstance<NMETypeTables>();
				p.m_craft                      = NMEImport.m_craft_types    ?? new NME_Craft_Types[ 0 ];
				p.m_turrets                    = NMEImport.m_turret_types   ?? new NME_Turret_Types[ 0 ];
				p.m_launchers                  = NMEImport.m_launcher_types ?? new NME_Launcher_Types[ 0 ];
				p.m_mines                      = NMEImport.m_mine_types     ?? new NME_Mine_Types[ 0 ];
				p.m_rockets                    = NMEImport.m_rocket_types   ?? new NME_Rocket_Types[ 0 ];
				p.m_nme_types.m_greeble_health = NMEImport.m_greeble_health ?? new float[ 0 ];

				p.m_structures = NMEImport.structure_types ?? new NME_Structure_Types[ 0 ];

				// Formations (craft types must be loaded first)
				NME_Formations formations = new NME_Formations();
				formations.Load_Text();

				p.m_formations = ScriptableObject.CreateInstance<FormationTable>();
				p.m_formations.m_formations = formations.m_data ?? new NME_Formation[ 0 ];

				// Upgrades
				List<Upgrade> upgrades = new List<Upgrade>();

				foreach( Upgrade_File uf in s_upgrade_files )
				{
					Upgrade u = new Upgrade();
					u.Load( uf.m_type, uf.m_file );
					upgrades.Add( u );
				}

				p.m_upgrades = ScriptableObject.CreateInstance<UpgradeTable>();
				p.m_upgrades.m_upgrades = upgrades.ToArray();

				// Audio
				p.m_samples = ScriptableObject.CreateInstance<SampleTable>();
				AudioImport.Load_Samples( p.m_samples );

				p.m_voices = ScriptableObject.CreateInstance<VoiceTable>();
				AudioImport.Load_Voices( p.m_voices );

				p.m_music = ScriptableObject.CreateInstance<MusicTable>();
				AudioImport.Load_Music( p.m_music );
			}
			finally
			{
				JEng.s_import_root = null;
			}

			return( p );
		}

		// ----------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Import Data Tables" )]
		public static void Import_Menu()
		{
			if( File.Exists( GAMEDATA_PATH ) )
			{
				if( !EditorUtility.DisplayDialog( "Import Data Tables",
				                                  "The data table assets are the master copy. Importing again replaces them with the original text files and loses any edits made in Unity.\n\nImport anyway?",
				                                  "Import", "Cancel" ) )
					return;
			}

			Import();
		}

		// Batch mode: -executeMethod Iridium.EditorTools.ImportDataTables.Import
		public static void Import()
		{
			Parsed p = Parse_All();

			if( !AssetDatabase.IsValidFolder( TABLE_FOLDER ) )
				AssetDatabase.CreateFolder( "Assets", "Tables" );

			GameData gd = Get_Or_Create<GameData>( GAMEDATA_PATH );

			gd.m_nme_types  = Save( p.m_nme_types,  "NMETypeTables"  );

			// Refactor Phase 5 step 4a: the families moved to prefab variants
			gd.m_mine_variants     = TypeVariants.Write_Mines( p.m_mines );
			gd.m_launcher_variants = TypeVariants.Write_Launchers( p.m_launchers );
			gd.m_rocket_variants   = TypeVariants.Write_Rockets( p.m_rockets );
			gd.m_turret_variants   = TypeVariants.Write_Turrets( p.m_turrets );
			gd.m_structure_variants = TypeVariants.Write_Structures( p.m_structures );
			gd.m_craft_variants    = TypeVariants.Write_Craft( p.m_craft );

			gd.m_formations = Save( p.m_formations, "FormationTable" );
			gd.m_upgrades   = Save( p.m_upgrades,   "UpgradeTable"   );
			gd.m_samples    = Save( p.m_samples,    "SampleTable"    );
			gd.m_voices     = Save( p.m_voices,     "VoiceTable"     );
			gd.m_music      = Save( p.m_music,      "MusicTable"     );

			EditorUtility.SetDirty( gd );
			AssetDatabase.SaveAssets();

			Debug.Log( "IMPORT: data tables written to " + TABLE_FOLDER + " (" + p.m_craft.Length + " craft, " +
			           p.m_turrets.Length + " turrets, " + p.m_launchers.Length + " launchers, " +
			           p.m_mines.Length + " mines, " + p.m_rockets.Length + " rockets, " +
			           p.m_nme_types.m_greeble_health.Length + " greebles, " + p.m_structures.Length + " structures, " +
			           p.m_formations.m_formations.Length + " formations, " + p.m_upgrades.m_upgrades.Length + " upgrades, " +
			           p.m_samples.m_samples.Length + " samples, " + p.m_voices.m_banks.Length + " voice banks, " +
			           p.m_music.m_tracks.Length + " music tracks)" );
		}

		// Copies the parsed table into the existing asset (keeping its GUID and references) or creates it
		static T Save<T>( T parsed, string name ) where T : ScriptableObject
		{
			string path  = TABLE_FOLDER + "/" + name + ".asset";
			T      asset = AssetDatabase.LoadAssetAtPath<T>( path );

			if( asset == null )
			{
				parsed.name = name;
				AssetDatabase.CreateAsset( parsed, path );
				return( parsed );
			}

			EditorUtility.CopySerialized( parsed, asset );
			asset.name = name;
			EditorUtility.SetDirty( asset );

			return( asset );
		}

		static T Get_Or_Create<T>( string path ) where T : ScriptableObject
		{
			T asset = AssetDatabase.LoadAssetAtPath<T>( path );

			if( asset == null )
			{
				asset = ScriptableObject.CreateInstance<T>();
				AssetDatabase.CreateAsset( asset, path );
			}

			return( asset );
		}
	}
}
