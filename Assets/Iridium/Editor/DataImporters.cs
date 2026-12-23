// --------------------------------------------------------------------------------------------------------------
// Import settings for the original data copied under Assets/Iridium/Data.
//
// The raw text importer for .tmx / .tsx / .ass is gone: the levels (refactor Phase 3f) and assemblies (Phase 4b)
// are not copied any more, their importers read the original files.
//
// Textures under Assets/Iridium/Data get uncompressed, full size import settings so the pixels match the
// original DDS / PNG data (Android is compressed, to save memory and size). The JEng sprite shader uses its own samplers, so wrap / filter settings here only
// affect the editor preview.
// --------------------------------------------------------------------------------------------------------------

using System;
using UnityEditor;
using UnityEngine;

namespace Iridium.EditorTools
{
	// ==============================================================================================================
	public class DataTexturePostprocessor : AssetPostprocessor
	{
		// Raised when these settings change, so textures already imported are imported again
		public override uint GetVersion()
		{
			return( 1 );
		}

		void OnPreprocessTexture()
		{
			if( !assetPath.StartsWith( ImportOriginalData.Dest_Root + "/", StringComparison.OrdinalIgnoreCase ) )
				return;

			TextureImporter ti = (TextureImporter)assetImporter;

			// Textures sliced into Unity sprites (Iridium > Import Sprite Sheets, refactor Phase 2) are Sprite textures
			// (Multiple, full rect meshes, 120 pixels per unit so 1920 pixels span the 16 unit screen); the rest of the
			// settings are the same for both, so the pixels the game samples do not change.
			if( ti.spriteImportMode == SpriteImportMode.Multiple )
			{
				TextureImporterSettings s = new TextureImporterSettings();
				ti.ReadTextureSettings( s );

				s.textureType     = TextureImporterType.Sprite;
				s.spriteMode      = (int)SpriteImportMode.Multiple;
				s.spriteMeshType  = SpriteMeshType.FullRect;
				s.spriteExtrude   = 0;
				s.spritePixelsPerUnit = 120.0f;
				ti.SetTextureSettings( s );
			}
			else
			{
				ti.textureType = TextureImporterType.Default;
			}

			ti.npotScale           = TextureImporterNPOTScale.None;
			ti.mipmapEnabled       = true;
			ti.sRGBTexture         = true;
			ti.alphaSource         = TextureImporterAlphaSource.FromInput;
			ti.alphaIsTransparency = false;
			ti.isReadable          = false;
			ti.wrapMode            = TextureWrapMode.Repeat;
			ti.filterMode          = FilterMode.Trilinear;
			ti.maxTextureSize      = 8192;
			ti.textureCompression  = TextureImporterCompression.Uncompressed;

			// Android only: ASTC, a quarter of the size (the whole set is loaded at start up). Other platforms keep
			// the settings above
			TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings( "Android" );

			android.overridden     = true;
			android.maxTextureSize = 8192;
			android.format         = TextureImporterFormat.ASTC_4x4;

			ti.SetPlatformTextureSettings( android );
		}
	}

	// ==============================================================================================================
	// Audio under Assets/Iridium/Data: sound effects and voices are decompressed on load (FMOD createSound),
	// music is streamed (FMOD createStream). The game sets base frequencies itself, so the sample rate is kept.
	// ==============================================================================================================
	public class DataAudioPostprocessor : AssetPostprocessor
	{
		void OnPreprocessAudio()
		{
			if( !assetPath.StartsWith( ImportOriginalData.Dest_Root + "/", StringComparison.OrdinalIgnoreCase ) )
				return;

			AudioImporter ai     = (AudioImporter)assetImporter;
			bool          stream = assetPath.StartsWith( ImportOriginalData.Dest_Root + "/music/", StringComparison.OrdinalIgnoreCase );

			AudioImporterSampleSettings s = ai.defaultSampleSettings;

			s.loadType            = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
			s.compressionFormat   = stream ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
			s.quality             = 1.0f;
			s.sampleRateSetting   = AudioSampleRateSetting.PreserveSampleRate;
			s.preloadAudioData    = !stream;

			ai.defaultSampleSettings = s;
			ai.forceToMono           = false;
			ai.loadInBackground      = false;
		}
	}
}
