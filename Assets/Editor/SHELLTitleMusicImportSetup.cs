// SHELL title music importer: Unity 6.3 compatible.
using UnityEditor;
using UnityEngine;

internal sealed class SHELLTitleMusicImportSetup : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (assetPath != "Assets/Resources/SHELL_TitleMusic/MagicPuzzle_InGame1.ogg")
            return;
        var importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.8f;
        settings.preloadAudioData = false;
        importer.defaultSampleSettings = settings;
    }
}
