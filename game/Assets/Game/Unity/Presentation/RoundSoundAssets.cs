using System;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Bruitages remplaçables depuis l'Inspecteur. Un champ vide = son provisoire synthétisé.</summary>
    [Serializable]
    public sealed class RoundSoundAssets
    {
        public AudioClip perfect;
        public AudioClip ok;
        public AudioClip miss;
        public AudioClip qteSuccess;
        public AudioClip ballKick;
        public AudioClip goal;
    }
}
