// --------------------------------------------------------------------------------------------------------------
// The game's files and config (from JEng5 JEng.cpp; refactor Phase 8d).
//
// The original 7z resource file is replaced by the imported project data: the game holds direct references in
// GameData and the tables; the editor importers look files up by their original path (Get_Asset).
// Disk paths (save data) live in Application.persistentDataPath (the original used
// "Saved Games/Nebula-Design/Iridium").
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using UnityEngine;

namespace Iridium
{
	public static class Game_Files
	{
		static string    s_path_data = null;
		static string    s_path_texture = "data/textures/";

		// Global config (JEng.cpp: Config config)
		public static Config config = new Config();

		// --------------------------------------------------------------------------------------------------------------
		public static void Initialize( string config_to_use )
		{
			Game_Window.Get_Seconds_Active();

			// Load system config file
			string config_with_path;

			Data_Path( out config_with_path, config_to_use, true );

			config.Load( config_with_path );

			// Multi-Sample Anti-Aliasing (only stored and written back to config.txt; Unity owns the swap chain)
			Param p = config.Find( "MSAA" );
			if( p != null )
				m_msaa = p.m_bool;
		}

		static bool m_msaa = true;

		public static bool Get_MSAA()
		{
			return( m_msaa );
		}

		// --------------------------------------------------------------------------------------------------------------
		public static void Setup_Data_Path( string category, string application )
		{
			// Unity user data folder stands in for "Saved Games/<category>/<application>/"
			s_path_data = Application.persistentDataPath.Replace( '\\', '/' ) + "/";

			try
			{
				Directory.CreateDirectory( s_path_data );
			}
			catch( Exception )
			{
			}
		}

		public static void Data_Path( out string buf, string filename, bool test )
		{
			if( s_path_data == null )
				Setup_Data_Path( "Nebula-Design", "Iridium" );

			buf = s_path_data + filename;

			if( test )
			{
				if( CFile.Size( buf ) == 0 )
					buf = "data\\" + filename;
			}
		}

		public static string Get_Texture_Path()
		{
			return( s_path_texture );
		}

		public static void Set_Texture_Path( string path )
		{
			s_path_texture = path;
		}

		// --------------------------------------------------------------------------------------------------------------
		// Resource file access (stands in for the 7z resource)
		// --------------------------------------------------------------------------------------------------------------
		public static string Normalise( string path )
		{
			if( path == null )
				return( "" );

			string p = path.Replace( '\\', '/' ).ToLowerInvariant();

			// Collapse "./" and "dir/../"
			string[] parts = p.Split( '/' );
			System.Collections.Generic.List<string> outp = new System.Collections.Generic.List<string>();

			foreach( string s in parts )
			{
				if( (s == ".") || (s.Length == 0) )
					continue;

				if( (s == "..") && (outp.Count > 0) && (outp[ outp.Count-1 ] != "..") )
				{
					outp.RemoveAt( outp.Count-1 );
					continue;
				}

				outp.Add( s );
			}

			return( string.Join( "/", outp ) );
		}

#if UNITY_EDITOR
		// Editor only: the imported original files by their original path ("data/..."), as the importers look them up.
		// This table says where each kind is kept in the project; the names below it are unchanged (a .dds is stored
		// as .dds.png). The game itself does not use this: it holds references.
		public static readonly (string original, string project)[] DATA_FOLDERS =
		{
			( "data/textures/", "Assets/Textures" ),
			( "data/sounds/",   "Assets/Audio/Sounds" ),
			( "data/music/",    "Assets/Audio/Music" ),
			( "data/levels/",   "Assets/Levels/Pictures" ),
			( "data/",          "Assets/Text" ),
			( "data/",          "Assets/Video" ),			// the videos were in data too
		};

		static System.Collections.Generic.Dictionary<string,string> s_files;

		public static void Forget_Assets()
		{
			s_files = null;
		}

		public static UnityEngine.Object Get_Asset( string filename )
		{
			if( s_files == null )
			{
				s_files = new System.Collections.Generic.Dictionary<string,string>();

				foreach( (string original, string root) in DATA_FOLDERS )
				{
					if( !UnityEditor.AssetDatabase.IsValidFolder( root ) )
						continue;

					foreach( string guid in UnityEditor.AssetDatabase.FindAssets( "", new[] { root } ) )
					{
						string path = UnityEditor.AssetDatabase.GUIDToAssetPath( guid );

						if( UnityEditor.AssetDatabase.IsValidFolder( path ) )
							continue;

						string rel = path.Substring( root.Length + 1 );

						if( rel.EndsWith( ".dds.png", StringComparison.OrdinalIgnoreCase ) )
							rel = rel.Substring( 0, rel.Length - 4 );

						s_files[ Normalise( original + rel ) ] = path;
					}
				}
			}

			return( s_files.TryGetValue( Normalise( filename ), out string found ) ?
			        UnityEditor.AssetDatabase.LoadMainAssetAtPath( found ) : null );
		}

		// Editor data import (Iridium > Import Data Tables): when set, "data/..." files are read from this folder on
		// disk (the original game folder, read only) instead of the project data
		public static string s_import_root = null;
#endif

		public static byte[] Get_File( string filename )
		{
#if UNITY_EDITOR
			if( s_import_root != null )
			{
				string path = Path.Combine( s_import_root, Normalise( filename ) );

				return( File.Exists( path ) ? File.ReadAllBytes( path ) : null );
			}
#endif

			TextAsset text = GameData.Get().Find_Text( Normalise( filename ) );

			return( (text != null) ? text.bytes : null );
		}

		public static uint Get_File_Size( string filename )
		{
			byte[] d = Get_File( filename );

			return( (d != null) ? (uint)d.Length : 0 );
		}

		// Disk path for a (possibly relative) filename
		public static string Disk_Path( string filename )
		{
			if( string.IsNullOrEmpty( filename ) )
				return( "" );

			if( Path.IsPathRooted( filename ) )
				return( filename );

			if( s_path_data == null )
				Setup_Data_Path( "Nebula-Design", "Iridium" );

			return( s_path_data + filename.Replace( '\\', '/' ) );
		}
	}
}
