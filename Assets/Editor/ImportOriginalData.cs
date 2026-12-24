// --------------------------------------------------------------------------------------------------------------
// Iridium > Import Original Data
//
// Copies the original game data (read only, never modified) from the original game's data folder into
// the project, by kind (Game_Files.DATA_FOLDERS), keeping the names below, then links what the game reads by name in GameData.
//
// DDS textures (all uncompressed 32 bit RGBA) are converted to PNG on the way in, saved as "<name>.dds.png"
// so they can't clash with a PNG of the same name; the importers look them up under their original .dds path.
//
// Imports text data, sprites, textures, levels, sounds and music.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class ImportOriginalData
	{
		public static readonly string Source_Root = ImportDataTables.ORIGINAL_ROOT + "data";

		// Folders left for later phases (or never used at runtime)
		static readonly string[] s_skip_dirs = { "shaders", "upgrades" };

		// Files now held in the data table assets (Iridium > Import Data Tables reads them from the original folder;
		// levels.txt is the LevelTable, Iridium > Import Levels)
		static readonly HashSet<string> s_table_files = new HashSet<string>( StringComparer.OrdinalIgnoreCase )
		{
			"Craft.csv", "Turrets.csv", "Launchers.csv", "Mines.csv", "Rockets.csv", "Structures.csv",
			"greeble.txt", "formations.txt", "samples.txt", "voices.txt", "music.txt", "levels.txt"
		};

		// Extensions copied as is (.spr files are now SpriteSheet assets: Iridium > Import Sprite Sheets reads them from the
		// original folder; .tmx / .tsx levels are the level prefabs: Iridium > Import Levels reads them from there; .ass
		// assemblies are the assembly prefabs: Iridium > Import Assemblies)
		static readonly HashSet<string> s_copy_ext = new HashSet<string>( StringComparer.OrdinalIgnoreCase )
		{
			".txt", ".csv", ".png", ".jpg", ".wav", ".ogg"
		};

		// --------------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Import Original Data" )]
		public static void Run()
		{
			if( !Directory.Exists( Source_Root ) )
			{
				Debug.LogError( "Original data not found: " + Source_Root );
				return;
			}

			int copied = 0, converted = 0, skipped = 0;

			try
			{
				AssetDatabase.StartAssetEditing();

				string[] files = Directory.GetFiles( Source_Root, "*", SearchOption.AllDirectories );

				for( int i=0; i<files.Length; i++ )
				{
					string src = files[ i ];
					string rel = Path.GetRelativePath( Source_Root, src ).Replace( '\\', '/' );

					if( EditorUtility.DisplayCancelableProgressBar( "Importing original data", rel, (float)i / files.Length ) )
						break;

					string top = rel.Contains( "/" ) ? rel.Substring( 0, rel.IndexOf( '/' ) ) : "";

					if( Array.Exists( s_skip_dirs, d => string.Equals( d, top, StringComparison.OrdinalIgnoreCase ) ) )
					{
						skipped++;
						continue;
					}

					// JEng tool / backup folders are not game data
					if( rel.Contains( "/_bin/" ) || rel.Contains( "/_backup/" ) )
					{
						skipped++;
						continue;
					}

					if( s_table_files.Contains( rel ) )
					{
						skipped++;
						continue;
					}

					string ext = Path.GetExtension( src );

					if( string.Equals( ext, ".dds", StringComparison.OrdinalIgnoreCase ) )
					{
						string dst = Project_Path( rel + ".png" );

						if( Up_To_Date( src, dst ) || Convert_DDS( src, dst ) )
							converted++;

						continue;
					}

					if( !s_copy_ext.Contains( ext ) )
					{
						skipped++;
						continue;
					}

					string dest = Project_Path( rel );

					if( !Up_To_Date( src, dest ) )
					{
						Directory.CreateDirectory( Path.GetDirectoryName( dest ) );
						File.Copy( src, dest, true );
					}

					copied++;
				}
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
				EditorUtility.ClearProgressBar();
			}

			AssetDatabase.Refresh();

			Link_Files();

			Debug.Log( "Iridium import: " + copied + " copied, " + converted + " DDS converted, " + skipped + " skipped" );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Where a file under the original data folder is kept in the project ("" is the text files' folder)
		static string Project_Path( string rel )
		{
			foreach( (string original, string root) in Game_Files.DATA_FOLDERS )
			{
				string prefix = original.Substring( "data/".Length );

				if( rel.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) )
					return( rel.Length == prefix.Length ? root : root + "/" + rel.Substring( prefix.Length ) );
			}

			return( null );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// True for an asset in one of the folders the original data is imported into
		public static bool Is_Imported( string asset_path )
		{
			foreach( (string original, string root) in Game_Files.DATA_FOLDERS )
				if( asset_path.StartsWith( root + "/", StringComparison.OrdinalIgnoreCase ) )
					return( true );

			return( false );
		}

		// --------------------------------------------------------------------------------------------------------------
		static bool Up_To_Date( string src, string dst )
		{
			return( File.Exists( dst ) && (File.GetLastWriteTimeUtc( dst ) >= File.GetLastWriteTimeUtc( src )) );
		}

		// --------------------------------------------------------------------------------------------------------------
		// Uncompressed DDS (DDPF_RGB | DDPF_ALPHAPIXELS, 32 bit) top mip level to PNG
		public static bool Convert_DDS( string src, string dst )
		{
			byte[] d = File.ReadAllBytes( src );

			if( (d.Length < 128) || (BitConverter.ToUInt32( d, 0 ) != 0x20534444) )
			{
				Debug.LogError( "Not a DDS file: " + src );
				return( false );
			}

			int  height = (int)BitConverter.ToUInt32( d, 12 );
			int  width  = (int)BitConverter.ToUInt32( d, 16 );
			uint pflags = BitConverter.ToUInt32( d, 80 );
			uint bits   = BitConverter.ToUInt32( d, 88 );
			uint rmask  = BitConverter.ToUInt32( d, 92 );
			uint gmask  = BitConverter.ToUInt32( d, 96 );
			uint bmask  = BitConverter.ToUInt32( d, 100 );
			uint amask  = BitConverter.ToUInt32( d, 104 );

			if( ((pflags & 0x40) == 0) || (bits != 32) || ((long)128 + (long)width * height * 4 > d.Length) )
			{
				Debug.LogError( "Unsupported DDS format (only uncompressed 32 bit RGB is handled): " + src );
				return( false );
			}

			int rs = Shift( rmask ), gs = Shift( gmask ), bs = Shift( bmask ), @as = Shift( amask );
			bool has_alpha = (pflags & 0x1) != 0 && amask != 0;

			Color32[] px = new Color32[ width * height ];

			for( int y=0; y<height; y++ )
			{
				// DDS rows are top down, Unity textures bottom up
				int row = (height - 1 - y) * width;
				int o   = 128 + (y * width * 4);

				for( int x=0; x<width; x++, o+=4 )
				{
					uint v = BitConverter.ToUInt32( d, o );

					px[ row + x ] = new Color32( (byte)((v & rmask) >> rs),
					                             (byte)((v & gmask) >> gs),
					                             (byte)((v & bmask) >> bs),
					                             has_alpha ? (byte)((v & amask) >> @as) : (byte)255 );
				}
			}

			Texture2D tex = new Texture2D( width, height, TextureFormat.RGBA32, false );
			tex.SetPixels32( px );

			byte[] png = tex.EncodeToPNG();
			UnityEngine.Object.DestroyImmediate( tex );

			Directory.CreateDirectory( Path.GetDirectoryName( dst ) );
			File.WriteAllBytes( dst, png );

			return( true );
		}

		static int Shift( uint mask )
		{
			if( mask == 0 )
				return( 0 );

			int s = 0;

			while( (mask & 1) == 0 )
			{
				mask >>= 1;
				s++;
			}

			return( s );
		}

		// --------------------------------------------------------------------------------------------------------------
		[MenuItem( "Iridium/Link Data Files" )]
		public static void Link_Files()
		{
			Game_Files.Forget_Assets();

			GameData gd = AssetDatabase.LoadAssetAtPath<GameData>( "Assets/Resources/GameData.asset" );

			if( gd == null )
			{
				Debug.LogError( "Iridium: GameData asset not found (run Iridium > Import Data Tables)" );
				return;
			}

			List<TextAsset> texts = new List<TextAsset>();

			foreach( string path in Directory.GetFiles( Project_Path( "" ), "*.txt" ) )
				texts.Add( AssetDatabase.LoadAssetAtPath<TextAsset>( path.Replace( '\\', '/' ) ) );

			texts.Sort( ( a, b ) => string.CompareOrdinal( a.name.ToLowerInvariant(), b.name.ToLowerInvariant() ) );

			gd.m_text_files       = texts.ToArray();
			gd.m_attract_video    = Game_Files.Get_Asset( "data/demo.mp4" ) as UnityEngine.Video.VideoClip;
			gd.m_completion_video = Game_Files.Get_Asset( "data/end.mp4" )  as UnityEngine.Video.VideoClip;

			EditorUtility.SetDirty( gd );
			AssetDatabase.SaveAssets();

			Debug.Log( "Iridium: " + texts.Count + " text files and the videos linked in GameData" );
		}
	}
}
