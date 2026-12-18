// --------------------------------------------------------------------------------------------------------------
// Importers for the original data formats Unity doesn't know.
//
//   .ass  - TextAsset holding the original bytes (parsed at runtime by the Assembly port). The .tmx / .tsx levels
//           are not copied any more (refactor Phase 3f): the level importers read the original files.
//
// Textures under Assets/Iridium/Data get uncompressed, full size import settings so the pixels match the
// original DDS / PNG data. The JEng sprite shader uses its own samplers, so wrap / filter settings here only
// affect the editor preview.
// --------------------------------------------------------------------------------------------------------------

using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Iridium.EditorTools
{
	// ==============================================================================================================
	[ScriptedImporter( 1, new[] { "ass" } )]
	public class RawTextImporter : ScriptedImporter
	{
		public override void OnImportAsset( AssetImportContext ctx )
		{
			byte[]    data = File.ReadAllBytes( ctx.assetPath );
			TextAsset ta   = new TextAsset( new ReadOnlySpan<byte>( data ) );

			ctx.AddObjectToAsset( "text", ta );
			ctx.SetMainObject( ta );
		}
	}

	// ==============================================================================================================
	public class DataTexturePostprocessor : AssetPostprocessor
	{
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
