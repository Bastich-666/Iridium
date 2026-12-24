// --------------------------------------------------------------------------------------------------------------
// Iridium > Import Sprite Sheets (refactor Phase 2)
//
// Runs the original .spr parser (Sprite.Parse, Scripts/Render/Import/SpriteParse.cs) on every .spr file in the
// original game's data/textures folder (read only). The cells are sliced into Unity sprites on each sheet's first
// texture (named "<sheet> <cell>", editable in the Sprite Editor), with the rectangles closest to the original UVs.
// A plain sheet (one texture, every cell a sprite, nothing mirrored, no font metrics) becomes a SpriteSet in
// GameData; any other sheet is saved to Assets/Sprites/<name>.asset with what the sprites cannot hold. After the
// first import the sprites and sheets are the master copy: importing again replaces them.
//
// Textures are looked up as the game does (Texture_Manager, by file name in the editor), so cell pixel sizes use the
// same texture sizes as the run time parse did.
//
// Batch: -executeMethod Iridium.EditorTools.ImportSpriteSheets.Import
// --------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Iridium.EditorTools
{
	public static class ImportSpriteSheets
	{
		public const string SHEET_FOLDER = "Assets/Sprites";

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
			string        root  = ImportDataTables.ORIGINAL_ROOT + Game_Files.Get_Texture_Path();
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
			Game_Files.s_import_root = ImportDataTables.ORIGINAL_ROOT;

			try
			{
				Sprite spr = new Sprite( null );

				return( spr.Parse( name, errors ) ? spr : null );
			}
			finally
			{
				Game_Files.s_import_root = null;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// A cell to slice: its sheet, cell index, sprite name and rectangle on the sheet's first texture
		class Slice
		{
			public SpriteSheet sheet;
			public int         cell;
			public string      name;
			public Rect        rect;
		}

		public static void Import()
		{
			s_why = new int[ 3 ];

			List<string>                     names    = Original_Names();
			List<SpriteSheet>                sheets   = new List<SpriteSheet>();
			Dictionary<string, List<Slice>>  slices   = new Dictionary<string, List<Slice>>();
			int                              logged   = 0;
			int                              free     = 0;
			HashSet<SpriteSheet>             plain    = new HashSet<SpriteSheet>();

			// 1. Parse every .spr and write its sheet, with every cell as UVs for now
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
					spr.Store_Sheet( parsed, Game_Files.Get_Texture_Path() + name + ".spr", errors );

					if( errors.Count > 0 )
						logged++;

					SpriteSheet sheet = Save( parsed, name );

					sheets.Add( sheet );

					if( Plain_Metrics( sheet, spr ) )
						plain.Add( sheet );

					// Cells that can be Unity sprites on texture 0
					Texture2D tex = (sheet.m_texture_count > 0) ? sheet.m_texture_assets[ 0 ] : null;

					for( int c=0; c<sheet.m_cells.Length; c++ )
					{
						SpriteSheet.Cell cell = sheet.m_cells[ c ];

						if( !cell.m_set )
							continue;

						if( tex == null )
							s_why[ 2 ]++;

						if( (tex == null) || !Find_Rect( cell.m_pos, cell.m_size, tex.width, tex.height, out Rect rect ) )
						{
							free++;
							continue;
						}

						string path = AssetDatabase.GetAssetPath( tex );

						if( !slices.TryGetValue( path, out List<Slice> list ) )
						{
							list = new List<Slice>();
							slices.Add( path, list );
						}

						list.Add( new Slice { sheet = sheet, cell = c, name = name.Replace( '/', ' ' ) + " " + c, rect = rect } );
					}
				}
			}
			finally
			{
				EditorUtility.ClearProgressBar();
			}

			// 2. Slice the textures (imported together at the end)
			Dictionary<string, Hash128> before = new Dictionary<string, Hash128>();

			foreach( string path in slices.Keys )
				before[ path ] = AssetDatabase.LoadAssetAtPath<Texture2D>( path ).imageContentsHash;

			SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
			factories.Init();

			try
			{
				AssetDatabase.StartAssetEditing();

				foreach( KeyValuePair<string, List<Slice>> kv in slices )
					Slice_Texture( factories, kv.Key, kv.Value );
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
			}

			// 3. Point the cells at their sprites and drop their UVs
			int sliced = 0, changed = 0, missing = 0;

			foreach( KeyValuePair<string, List<Slice>> kv in slices )
			{
				Dictionary<string, UnityEngine.Sprite> made = new Dictionary<string, UnityEngine.Sprite>();

				foreach( UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath( kv.Key ) )
				{
					if( o is UnityEngine.Sprite s )
						made[ s.name ] = s;
				}

				foreach( Slice s in kv.Value )
				{
					if( !made.TryGetValue( s.name, out UnityEngine.Sprite us ) )
					{
						Debug.LogError( "IMPORT: sprite " + s.name + " was not made on " + kv.Key );
						missing++;
						continue;
					}

					s.sheet.m_sprites[ s.cell ] = us;
					s.sheet.m_cells[ s.cell ].m_pos  = Vector2.zero;
					s.sheet.m_cells[ s.cell ].m_size = Vector2.zero;

					sliced++;
				}

				if( AssetDatabase.LoadAssetAtPath<Texture2D>( kv.Key ).imageContentsHash != before[ kv.Key ] )
				{
					Debug.LogError( "IMPORT: texture pixels changed by slicing: " + kv.Key );
					changed++;
				}
			}

			// 4. Plain sheets (one texture, every cell a sprite, nothing mirrored, the default metrics) become SpriteSets
			// in GameData and their assets go; the rest stay assets
			List<SpriteSheet> kept = new List<SpriteSheet>();
			List<SpriteSet>   sets = new List<SpriteSet>();

			foreach( SpriteSheet sheet in sheets )
			{
				if( plain.Contains( sheet ) && All_Sprites( sheet ) )
				{
					sets.Add( new SpriteSet
					{
						m_path    = sheet.m_path,
						m_texture = sheet.m_textures[ 0 ],
						m_frames  = sheet.m_frames,
						m_sprites = (UnityEngine.Sprite[])sheet.m_sprites.Clone(),
					} );

					AssetDatabase.DeleteAsset( AssetDatabase.GetAssetPath( sheet ) );
				}
				else
				{
					kept.Add( sheet );
					EditorUtility.SetDirty( sheet );
				}
			}

			// 5. Register the sheets
			GameData gd = AssetDatabase.LoadAssetAtPath<GameData>( ImportDataTables.GAMEDATA_PATH );

			if( gd == null )
			{
				Debug.LogError( "IMPORT: " + ImportDataTables.GAMEDATA_PATH + " not found (run Iridium > Import Data Tables first)" );
				return;
			}

			gd.m_sprite_sheets = kept.ToArray();
			gd.m_sprite_sets   = sets.ToArray();
			gd.Reset_Lookup();

			EditorUtility.SetDirty( gd );
			AssetDatabase.SaveAssets();

			Debug.Log( "IMPORT: " + sheets.Count + " sprite sheets (" + logged + " with parse messages): " + sets.Count + " plain (GameData), " + kept.Count + " assets in " + SHEET_FOLDER + "; " +
			           sliced + " cells sliced into Unity sprites on " + slices.Count + " textures, " + free + " cells kept as UVs only (" + s_why[ 0 ] + " no size, " + s_why[ 1 ] + " outside the texture, " + s_why[ 2 ] + " no texture), " +
			           missing + " sprites missing, " + changed + " textures with changed pixels" );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Whether a parsed sheet has nothing beyond its cells: no messages, one texture, no instancing, no fixed width
		// or top line, and the bottom, base and centre lines the parse gives a sheet that sets none (SpriteSheetLoad
		// Load_Set gives them back)
		static bool Plain_Metrics( SpriteSheet s, Sprite spr )
		{
			if( (s.m_errors != null) && (s.m_errors.Length > 0) )
				return( false );

			if( (s.m_texture_count != 1) || string.IsNullOrEmpty( s.m_textures[ 0 ] ) || (s.m_texture_assets[ 0 ] == null) )
				return( false );

			if( (s.m_cell_count < 1) || (s.m_cb_max != 0) || (s.m_fixed_width != -1.0f) || (s.m_top_line != 0.0f) )
				return( false );

			float bottom = spr.Get_Cell( 0 ).psize.y;

			return( (s.m_bottom_line == bottom) && (s.m_base_line == bottom) && (s.m_centre_line == (0.0f + bottom) * 0.5f) );
		}

		// Whether every cell of a sheet is a Unity sprite with no mirroring
		static bool All_Sprites( SpriteSheet s )
		{
			for( int i=0; i<s.m_cells.Length; i++ )
			{
				SpriteSheet.Cell c = s.m_cells[ i ];

				if( !c.m_set || c.m_mirror_u || c.m_mirror_v || (s.m_sprites[ i ] == null) )
					return( false );
			}

			return( true );
		}

		// ----------------------------------------------------------------------------------------------------------
		// Writes a texture's slices (Sprite Mode Multiple). Sprites keep their IDs across imports by name, so anything
		// that references them stays linked. The texture's other settings are kept (DataTexturePostprocessor).
		static void Slice_Texture( SpriteDataProviderFactories factories, string path, List<Slice> list )
		{
			TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath( path );

			ti.textureType      = TextureImporterType.Sprite;
			ti.spriteImportMode = SpriteImportMode.Multiple;

			ISpriteEditorDataProvider dp = factories.GetSpriteEditorDataProviderFromObject( ti );
			dp.InitSpriteEditorDataProvider();

			Dictionary<string, GUID> ids  = new Dictionary<string, GUID>();
			List<SpriteRect>         keep = new List<SpriteRect>();

			// The level import's tile slices on tileset textures stay (ImportLevels)
			foreach( SpriteRect r in dp.GetSpriteRects() )
			{
				ids[ r.name ] = r.spriteID;

				if( r.name.StartsWith( ImportLevels.TILE_PREFIX, StringComparison.Ordinal ) )
					keep.Add( r );
			}

			SpriteRect[]               rects = new SpriteRect[ list.Count ];
			List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();

			for( int i=0; i<list.Count; i++ )
			{
				Slice s = list[ i ];

				rects[ i ] = new SpriteRect
				{
					name      = s.name,
					rect      = s.rect,
					alignment = SpriteAlignment.Center,
					pivot     = new Vector2( 0.5f, 0.5f ),
					spriteID  = ids.TryGetValue( s.name, out GUID id ) ? id : GUID.Generate(),
				};

				pairs.Add( new SpriteNameFileIdPair( rects[ i ].name, rects[ i ].spriteID ) );
			}

			foreach( SpriteRect r in keep )
				pairs.Add( new SpriteNameFileIdPair( r.name, r.spriteID ) );

			keep.InsertRange( 0, rects );

			dp.SetSpriteRects( keep.ToArray() );
			dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs( pairs );
			dp.Apply();

			ti.SaveAndReimport();
		}

		// ----------------------------------------------------------------------------------------------------------
		// The sprite rectangle (pixels, bottom left origin) for a cell: the one that gives back exactly these UVs
		// through SpriteSheet.Rect_To_UV (the conversion the game uses) if there is one, otherwise the nearest, with
		// edges within a thousandth of a pixel of the texture's edges snapped to them. false if the cell has no size or
		// does not fit inside the texture (it tiles it or reaches past its edge).
		static int[] s_why = new int[ 3 ];		// cells kept as UVs only: no size, outside the texture, no texture

		static bool Find_Rect( Vector2 pos, Vector2 size, int tw, int th, out Rect rect )
		{
			rect = new Rect();

			if( (size.x <= 0.0f) || (size.y <= 0.0f) )
			{
				s_why[ 0 ]++;
				return( false );
			}

			const float SNAP = 0.001f;		// float noise; a cell 0.004 of a pixel past the edge (player x360) stays UVs

			float fw = tw, fh = th;

			float w = Solve( (float)( size.x * fw ), v => Uv( new Rect( 0, 0, v, 1 ), fw, fh ).z == size.x );
			float h = Solve( (float)( size.y * fh ), v => Uv( new Rect( 0, 0, 1, v ), fw, fh ).w == size.y );

			if( float.IsNaN( w ) )  w = (float)( size.x * fw );
			if( float.IsNaN( h ) )  h = (float)( size.y * fh );

			float x = Solve( (float)( pos.x * fw ), v => Uv( new Rect( v, 0, w, h ), fw, fh ).x == pos.x );

			if( float.IsNaN( x ) )  x = (float)( pos.x * fw );

			float y0 = (float)( (float)( fh - (float)( pos.y * fh ) ) - h );
			float y  = Solve( y0, v => Uv( new Rect( x, v, w, h ), fw, fh ).y == pos.y );

			if( float.IsNaN( y ) )  y = y0;

			// Snap near edges to the texture
			if( (x < 0.0f) && (x > -SNAP) )                    x = 0.0f;
			if( (y < 0.0f) && (y > -SNAP) )                    y = 0.0f;
			if( (x + w > fw) && (x + w < fw + SNAP) )          w = fw - x;
			if( (y + h > fh) && (y + h < fh + SNAP) )          h = fh - y;

			if( (x < 0.0f) || (y < 0.0f) || (x + w > fw) || (y + h > fh) )
			{
				s_why[ 1 ]++;
				return( false );
			}

			rect = new Rect( x, y, w, h );

			return( true );
		}

		static Vector4 Uv( Rect r, float tw, float th )
		{
			SpriteSheet.Rect_To_UV( r, tw, th, out Vector2 pos, out Vector2 size );

			return( new Vector4( pos.x, pos.y, size.x, size.y ) );
		}

		// The float nearest start (within 64 steps either way) that passes the test, NaN if none does
		static float Solve( float start, Func<float, bool> ok )
		{
			if( ok( start ) )
				return( start );

			for( int k=1; k<=64; k++ )
			{
				float up   = Step( start,  k );
				float down = Step( start, -k );

				if( ok( up ) )    return( up );
				if( ok( down ) )  return( down );
			}

			return( float.NaN );
		}

		static float Step( float f, int n )
		{
			if( f == 0.0f )
				f = 0.0f;		// -0 to +0

			int bits = BitConverter.SingleToInt32Bits( f );

			// Positive floats order as their bit patterns; negative ones the other way round
			bits += (f >= 0.0f) ? n : -n;

			return( BitConverter.Int32BitsToSingle( bits ) );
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
