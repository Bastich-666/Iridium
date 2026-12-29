// --------------------------------------------------------------------------------------------------------------
// Registry of the game's data tables and sprite sheets (Resources/GameData.asset).
//
// The tables were imported once from the original text files (Iridium > Import Data Tables) and are now the
// master copy: edit them in the inspector. Re-running the import overwrites any edits. The enemy type tables are
// prefab variants, one per row (Enemy_Type, refactor Phase 5 step 4a), listed here in table order.
// The sprite sheets come from the .spr files (Iridium > Import Sprite Sheets) and are found by their path: plain
// ones as SpriteSets here, the rest as SpriteSheet assets. The assembly prefabs (Iridium > Import Assemblies) are
// found by their file name, the enemy prefabs (Iridium > Make Enemy Prefabs) by their component class.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

namespace Iridium
{
	public class GameData : ScriptableObject
	{
		public NMETypeTables  m_nme_types;            // the greeble health (the type rows are the variants below)

		// Refactor Phase 5 step 4a: the type variants, in the original table order (Enemy_Type)
		public Mine_Type[]    m_mine_variants;
		public Launcher_Type[] m_launcher_variants;
		public Rocket_Type[]  m_rocket_variants;
		public Turret_Type[]  m_turret_variants;
		public Structure_Type[] m_structure_variants;
		public Craft_Type[]   m_craft_variants;
		public FormationTable m_formations;
		public UpgradeTable   m_upgrades;
		public SampleTable    m_samples;
		public VoiceTable     m_voices;
		public MusicTable     m_music;

		public SpriteSheet[]  m_sprite_sheets;        // sheets that need more than their Unity sprites
		public SpriteSet[]    m_sprite_sets;          // plain sheets

		public LevelTable     m_levels;               // levels.txt and the level prefabs
		public Asm_Def[]      m_assemblies;           // the assembly prefabs (Iridium > Import Assemblies)
		public Object[]       m_enemies;              // the object prefabs (enemies and the player), one per class (Iridium > Make Enemy Prefabs)

		// Effects upgrade: the particle burst each explosion shows (from Thrusters 2)
		public GameObject     m_explosion_burst;
		public Material       m_smoke_puff;          // a 5 x 5 flipbook the smoke particles are drawn with
		public Material       m_ripple;              // the screen ripple over each shockwave (Iridium/Shock Ripple)
		public Object_Picture m_effect_picture;      // copied for each kind of effect (Effect_Looks)
		public Material       m_stars;               // the background's star layers (Iridium/Stars)
		public Material       m_tile;                // the levels' tile layers (Iridium/Tile)
		public Material       m_tile_add;            // and the additive ones
		public Material       m_tile_glow;           // the warning glow of a tile layer (Iridium/Tile Glow)
		public Material       m_tile_glow_bake;      // makes that glow's halo when a level is set up
		public Material       m_screen;              // the front end's pictures (Iridium/Screen, Screen_Pictures)
		public Material       m_screen_add;          // and the additive ones
		public UnityEngine.Rendering.VolumeProfile m_bloom;   // the bloom over the game world
		public UnityEngine.InputSystem.InputActionAsset m_input_actions;   // the game and menu controls (Game_Input)
		public UnityEngine.Audio.AudioMixer m_mixer;  // Music, Effects and Voice groups under Master (Game_Audio)

		// The original files the game still reads, as assets (Iridium > Link Data Files)
		public TextAsset[]                    m_text_files;        // Assets/Text/*.txt, read as "data/<name>.txt"
		public UnityEngine.Video.VideoClip    m_attract_video;     // data/demo.mp4
		public UnityEngine.Video.VideoClip    m_completion_video;  // data/end.mp4

		public UnityEngine.UIElements.PanelSettings m_ui_panel;   // the front end and HUD (UI_Screen)
		public UnityEngine.UIElements.VisualTreeAsset m_hud_layout;   // Assets/UI/Screens/HUD.uxml (View_HUD)
		public UnityEngine.UIElements.VisualTreeAsset m_menu_layout;  // Assets/UI/Screens/Menu.uxml (View_Menu)
		public UnityEngine.UIElements.VisualTreeAsset m_front_layout; // Assets/UI/Screens/Front.uxml (View_Front)
		public UnityEngine.UIElements.VisualTreeAsset m_shop_layout;  // Assets/UI/Screens/Shop.uxml (View_Shop)
		public UnityEngine.UIElements.VisualTreeAsset m_hiscores_layout;   // Assets/UI/Screens/Hiscores.uxml (View_Hiscores)
		public UnityEngine.UIElements.VisualTreeAsset m_name_entry_layout; // Assets/UI/Screens/NameEntry.uxml (View_Name_Entry)
		public UnityEngine.UIElements.VisualTreeAsset m_level_intro_layout; // Assets/UI/Screens/LevelIntro.uxml (View_Level_Intro)
		public UnityEngine.UIElements.VisualTreeAsset m_scroll_layout;     // Assets/UI/Screens/ScrollPage.uxml (View_Scroll)

		static GameData s_data;
		Dictionary<string, SpriteSheet> m_sheet_lookup;
		Dictionary<string, SpriteSet>   m_set_lookup;
		Dictionary<string, Asm_Def>     m_asm_lookup;
		Dictionary<System.Type, Object> m_enemy_lookup;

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

		// path: "data/<name>.txt", normalised
		public TextAsset Find_Text( string path )
		{
			if( m_text_files != null )
			{
				foreach( TextAsset t in m_text_files )
				{
					if( (t != null) && (path == "data/" + t.name.ToLowerInvariant() + ".txt") )
						return( t );
				}
			}

			return( null );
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

			m_sheet_lookup.TryGetValue( Game_Files.Normalise( path ), out SpriteSheet sheet );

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

			m_set_lookup.TryGetValue( Game_Files.Normalise( path ), out SpriteSet set );

			return( set );
		}

		// file: the assembly's file name without .ass, as the levels give it (any case: the game ran on Windows)
		public Asm_Def Find_Assembly( string file )
		{
			if( m_asm_lookup == null )
			{
				m_asm_lookup = new Dictionary<string, Asm_Def>( System.StringComparer.OrdinalIgnoreCase );

				if( m_assemblies != null )
				{
					foreach( Asm_Def a in m_assemblies )
					{
						if( a != null )
							m_asm_lookup[ a.m_file ] = a;
					}
				}
			}

			if( file == null )
				return( null );

			m_asm_lookup.TryGetValue( file, out Asm_Def def );

			return( def );
		}

		// The object prefab (enemy or player) whose component is of this class (null: the class has no prefab yet)
		public Object Find_Enemy( System.Type type )
		{
			if( m_enemy_lookup == null )
			{
				m_enemy_lookup = new Dictionary<System.Type, Object>();

				if( m_enemies != null )
				{
					foreach( Object e in m_enemies )
					{
						if( !ReferenceEquals( e, null ) && ((UnityEngine.Object)e != null) )
							m_enemy_lookup[ e.GetType() ] = e;
					}
				}
			}

			m_enemy_lookup.TryGetValue( type, out Object prefab );

			return( prefab );
		}

		// Forget the lookups (an import replaced a list)
		public void Reset_Lookup()
		{
			m_sheet_lookup = null;
			m_set_lookup   = null;
			m_asm_lookup   = null;
			m_enemy_lookup = null;
		}
	}
}
