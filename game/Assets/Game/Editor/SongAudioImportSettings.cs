using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Réglages d'import imposés aux morceaux de Assets/Game/Audio/ : décompressés au chargement, en PCM
    /// (aucun décodeur qui décale le début du clip), préchargés et chargés tout de suite, fréquence d'origine.
    /// Le timing des flèches repose sur ces réglages ; ils sont réappliqués à chaque import.
    /// </summary>
    public sealed class SongAudioImportSettings : AssetPostprocessor
    {
        public const string Folder = "Assets/Game/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = false;
            importer.ambisonic = false;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            foreach (string platform in new[] { "Standalone", "WebGL", "Android", "iOS" })
                importer.ClearSampleSettingOverride(platform);
        }
    }
}
