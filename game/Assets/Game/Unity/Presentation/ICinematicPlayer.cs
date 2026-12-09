using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>État d'un lecteur de cinématique.</summary>
    public enum CinematicState
    {
        Idle,
        Preparing,
        Ready,
        Playing,
        Finished,
        Failed,
    }

    /// <summary>
    /// Lecteur de cinématique vidéo (adaptateur : <see cref="VideoCinematicPlayer"/> dans le jeu, faux lecteur dans les tests,
    /// car le décodage vidéo n'est pas garanti en mode batch).
    /// </summary>
    public interface ICinematicPlayer
    {
        CinematicState State { get; }
        /// <summary>Image courante de la vidéo (null tant qu'il n'y en a pas).</summary>
        Texture Texture { get; }
        /// <summary>Position de lecture, en secondes.</summary>
        double Time { get; }
        /// <summary>Message de l'erreur qui a fait passer en <see cref="CinematicState.Failed"/>.</summary>
        string Error { get; }

        /// <summary>Commence le chargement de <paramref name="url"/> (chemin local ou URL).</summary>
        void Prepare(string url);
        /// <summary>Lance la lecture si le lecteur est prêt.</summary>
        void Play();
        /// <summary>Arrête la lecture et libère tout (RenderTexture, VideoPlayer). Sans effet si déjà fait.</summary>
        void Release();
    }
}
