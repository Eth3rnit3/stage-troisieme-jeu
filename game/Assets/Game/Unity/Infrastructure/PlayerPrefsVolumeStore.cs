using Game.Application;
using UnityEngine;

namespace Game.Unity.Infrastructure
{
    /// <summary>
    /// Enregistre le volume dans les PlayerPrefs (registre Windows dans l'éditeur, IndexedDB du navigateur en Web) :
    /// clé « volume » = pourcentage 0–100, clé « muted » = 1 si le son est coupé.
    /// </summary>
    public sealed class PlayerPrefsVolumeStore : IVolumeStore
    {
        public const string VolumeKey = "volume";
        public const string MutedKey = "muted";

        public VolumeSetting Load()
        {
            int percent = PlayerPrefs.HasKey(VolumeKey) ? PlayerPrefs.GetInt(VolumeKey) : VolumeSetting.DefaultPercent;
            bool muted = PlayerPrefs.GetInt(MutedKey, 0) != 0;
            return new VolumeSetting(percent, muted);
        }

        public void Save(VolumeSetting setting)
        {
            PlayerPrefs.SetInt(VolumeKey, setting.Percent);
            PlayerPrefs.SetInt(MutedKey, setting.Muted ? 1 : 0);
            // En Web, Save() écrit tout de suite dans le stockage du navigateur.
            PlayerPrefs.Save();
        }
    }
}
