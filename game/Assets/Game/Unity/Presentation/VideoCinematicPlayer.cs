using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Lecteur de cinématique basé sur <see cref="VideoPlayer"/>, en source URL : c'est le seul mode lu par la version Web
    /// (un VideoClip importé n'y est pas lisible). La vidéo est dessinée dans une RenderTexture, sans son.
    /// <see cref="Release"/> (ou la destruction de l'objet) libère la RenderTexture et le VideoPlayer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VideoCinematicPlayer : MonoBehaviour, ICinematicPlayer
    {
        public const int Width = 1920;
        public const int Height = 1080;

        VideoPlayer video;
        RenderTexture target;

        public CinematicState State { get; private set; } = CinematicState.Idle;
        public Texture Texture => target;
        public double Time => video != null ? video.time : 0d;
        public string Error { get; private set; }

        public static VideoCinematicPlayer Create(Transform parent)
        {
            var go = new GameObject("Cinématique (VideoPlayer)");
            go.transform.SetParent(parent, false);
            return go.AddComponent<VideoCinematicPlayer>();
        }

        public void Prepare(string url)
        {
            if (State != CinematicState.Idle) return;
            // Fichier local absent : échec immédiat (pas d'attente du délai). Sur le Web, l'URL est vérifiée par le lecteur.
            if (!url.Contains("://") && !File.Exists(url))
            {
                Fail("Fichier de cinématique introuvable : " + url);
                return;
            }

            target = new RenderTexture(Width, Height, 0) { name = "Cinématique" };
            target.Create();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = previous;

            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.isLooping = false;
            video.waitForFirstFrame = true;
            video.skipOnDrop = true;
            video.source = VideoSource.Url;
            video.url = url;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = target;
            video.audioOutputMode = VideoAudioOutputMode.None;
            // Le jeu peut être au ralenti ou en pause : la vidéo suit le temps réel.
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            video.errorReceived += (_, message) => Fail(message);
            video.prepareCompleted += _ => { if (State == CinematicState.Preparing) State = CinematicState.Ready; };
            video.loopPointReached += _ => { if (State == CinematicState.Playing) State = CinematicState.Finished; };
            State = CinematicState.Preparing;
            video.Prepare();
        }

        public void Play()
        {
            if (State != CinematicState.Ready) return;
            State = CinematicState.Playing;
            video.Play();
        }

        public void Release()
        {
            if (State != CinematicState.Failed) State = CinematicState.Finished;
            if (video != null) video.Stop();
            if (this != null && gameObject != null) Destroy(gameObject);
            FreeTexture();
        }

        void Fail(string message)
        {
            Error = message;
            State = CinematicState.Failed;
            Debug.LogWarning("[Cinématique] " + message);
        }

        void FreeTexture()
        {
            if (target == null) return;
            if (video != null) video.targetTexture = null;
            target.Release();
            Destroy(target);
            target = null;
        }

        void OnDestroy() => FreeTexture();
    }
}
