// --------------------------------------------------------------------------------------------------------------
// Iridium > Import Sprite Sheets (refactor Phase 2)
//
// Runs the original .spr parser (Sprite.Parse, Scripts/Render/Import/SpriteParse.cs) on every .spr file in the
// original game's data/textures folder (read only) and writes the result to Assets/Data/Sprites/<name>.asset,
// registered in GameData. After the first import the assets are the master copy: importing again replaces them.
//
// Textures are looked up as the game does (Texture_Manager through the DataIndex), so cell pixel sizes use the
// same texture sizes as the run time parse did.
//
// Batch: -executeMethod Iridium.EditorTools.ImportSpriteSheets.Import
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class ImportSpriteSheets
	{
		public const string SHEET_FOLDER = "Assets/Data/Sprites";

		// ----------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Import Sprite Sheets" )]
		public static void Import_Menu()
		{
			if( AssetDatabase.IsValidFolder( SHEET_FOLDER ) )
			{
				if( !EditorUtility.DisplayDialog( "Import Sprite Sheets",
				                                  "The sprite sheet assets are the master copy. Importing again replaces them with the original .spr files and loses any edits made in Unity.\n\nImport anyway?",
				                                  "Import", "Cancel" ) )
					return;
			}

			Import();
		}

		// Names of the original .spr files, relative to data/textures without the extension ("resource/shadow")
		public static List<string> Original_Names()
		{
			string        root  = ImportDataTables.ORIGINAL_ROOT + JEng.Get_Texture_Path();
			List<string>  names = new List<string>();

			foreach( string file in Directory.GetFiles( root, "*.spr", SearchOption.AllDirectories ) )
			{
				string rel = Path.GetRelativePath( root, file ).Replace( '\\', '/' );

				// JEng tool / backup folders are not game data
				if( rel.StartsWith( "_bin/" ) || rel.StartsWith( "_backup/" ) || rel.Contains( "/_bin/" ) || rel.Contains( "/_backup/" ) )
					continue;

				names.Add( rel.Substring( 0, rel.Length - 4 ) );
			}

			names.Sort( StringComparer.OrdinalIgnoreCase );

			return( names );
		}

		// Parses one original .spr into a fresh sprite. null if the file is missing.
		public static Sprite Parse( string name, List<string> errors )
		{
			JEng.Load_Index();
			JEng.s_import_root = ImportDataTables.ORIGINAL_ROOT;

			try
			{
				Sprite spr = new Sprite( null );

				return( spr.Parse( name, errors ) ? spr : null );
			}
			finally
			{
				JEng.s_import_root = null;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		public static void Import()
		{
			List<string>      names  = Original_Names();
			List<SpriteSheet> sheets = new List<SpriteSheet>();
			int               logged = 0;

			try
			{
				for( int i=0; i<names.Count; i++ )
				{
					string name = names[ i ];

					EditorUtility.DisplayProgressBar( "Importing sprite sheets", name, (float)i / names.Count );

					List<string> errors = new List<string>();
					Sprite       spr    = Parse( name, errors );

					if( spr == null )
					{
						Debug.LogError( "IMPORT: unable to read " + name + ".spr" );
						continue;
					}

					SpriteSheet parsed = ScriptableObject.CreateInstance<SpriteSheet>();
					spr.Store_Sheet( parsed, JEng.Get_Texture_Path() + name + ".spr", errors );

					if( errors.Count > 0 )
						logged++;

					sheets.Add( Save( parsed, name ) );
				}
			}
			finally
			{
				EditorUtility.ClearProgressBar();
			}

			GameData gd = AssetDatabase.LoadAssetAtPath<GameData>( ImportDataTables.GAMEDATA_PATH );

			if( gd == null )
			{
				Debug.LogError( "IMPORT: " + ImportDataTables.GAMEDATA_PATH + " not found (run Iridium > Import Data Tables first)" );
				return;
			}

			gd.m_sprite_sheets = sheets.ToArray();
			gd.Reset_Lookup();

			EditorUtility.SetDirty( gd );
			AssetDatabase.SaveAssets();

			Debug.Log( "IMPORT: " + sheets.Count + " sprite sheets written to " + SHEET_FOLDER + " (" + logged + " with parse messages)" );
		}

		// Copies the parsed sheet into the existing asset (keeping its GUID and references) or creates it
		static SpriteSheet Save( SpriteSheet parsed, string name )
		{
			string path = SHEET_FOLDER + "/" + name + ".asset";

			Make_Folder( Path.GetDirectoryName( path ).Replace( '\\', '/' ) );

			SpriteSheet asset = AssetDatabase.LoadAssetAtPath<SpriteSheet>( path );
			string      leaf  = Path.GetFileName( name );

			if( asset == null )
			{
				parsed.name = leaf;
				AssetDatabase.CreateAsset( parsed, path );
				return( parsed );
			}

			EditorUtility.CopySerialized( parsed, asset );
			asset.name = leaf;
			EditorUtility.SetDirty( asset );

			UnityEngine.Object.DestroyImmediate( parsed );

			return( asset );
		}

		static void Make_Folder( string folder )
		{
			if( AssetDatabase.IsValidFolder( folder ) )
				return;

			string parent = Path.GetDirectoryName( folder ).Replace( '\\', '/' );

			Make_Folder( parent );

			AssetDatabase.CreateFolder( parent, Path.GetFileName( folder ) );
		}
	}
}
