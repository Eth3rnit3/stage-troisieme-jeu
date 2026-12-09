using System;
using Game.Application;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Un morceau réglé dans l'Inspecteur : son fichier audio, avec le tempo et le décalage qui vont avec.</summary>
    [Serializable]
    public sealed class SongAsset
    {
        [Tooltip("Nom affiché sur l'écran de choix (le tempo est ajouté automatiquement).")]
        public string displayName = "Beat provisoire";
        [Tooltip("Beat joué en boucle. Vide = beat provisoire synthétisé au tempo indiqué.")]
        public AudioClip clip;
        [Tooltip("Tempo du fichier audio (BPM).")]
        [Min(30f)] public float bpm = 100f;
        [Tooltip("Instant (en secondes) du premier temps dans le fichier audio.")]
        [Min(0f)] public float beatOffsetSeconds;

        public SongDefinition ToDefinition() => new SongDefinition(displayName, bpm, beatOffsetSeconds);
    }
}
