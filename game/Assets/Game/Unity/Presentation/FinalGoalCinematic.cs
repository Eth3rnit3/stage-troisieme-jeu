using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Cinématique du but final d'une tenue (vidéo de StreamingAssets, par exemple Ronaldo « Real Madrid 2017 »).
    /// Elle remplace le ralenti, le flash, le gros « BUT ! » et les confettis de <see cref="FinalGoalDirector"/> :
    /// plein écran (RawImage sur un canevas au-dessus du HUD), musique du jeu baissée, passable avec Entrée, Espace ou clic.
    /// Purement visuel : le score et la victoire sont déjà décidés par le cœur du jeu.
    /// Si la vidéo ne se charge pas (erreur du lecteur, fichier absent, plus de <see cref="LoadTimeoutSeconds"/> s),
    /// <see cref="Failed"/> devient vrai et la séquence du but garde l'effet habituel.
    /// <see cref="Dispose"/> libère lecteur, RenderTexture et canevas et remet le volume de la musique.
    /// </summary>
    public sealed class FinalGoalCinematic : IDisposable
    {
        public const float LoadTimeoutSeconds = 3f;
        /// <summary>Sécurité : la cinématique se ferme au-delà de cette durée, même si la vidéo n'a pas signalé sa fin.</summary>
        public const float MaxPlaySeconds = 20f;
        /// <summary>Les appuis tout juste après le départ (Espace du QTE, etc.) ne passent pas la cinématique.</summary>
        public const float SkipGuardSeconds = 0.3f;
        public const float MusicDuckFactor = 0.25f;
        const float FadeOutSeconds = 0.35f;
        const int SortingOrder = 50;

        /// <summary>
        /// Instants par défaut de la vidéo (s) où sont joués les bruitages existants : frappe puis filet. Ce sont ceux de
        /// CR7 2017 (images 70 et 100 à 30 i/s, voir art/Cinematiques/CR7_ButFinal/README.md) ; une tenue peut en donner
        /// d'autres (<see cref="OutfitAsset.finalGoalKickSeconds"/>, <see cref="OutfitAsset.finalGoalImpactSeconds"/>).
        /// </summary>
        public const double KickSeconds = 2.3;
        public const double ImpactSeconds = 3.3;

        readonly Transform parent;
        readonly ICinematicPlayer player;
        readonly AudioSource music;
        GameObject overlay;
        RawImage image;
        float requestedAt = -1f;
        float musicVolume = -1f;
        bool disposed;

        public FinalGoalCinematic(Transform parent, ICinematicPlayer player, AudioSource music,
            double kickSeconds = KickSeconds, double impactSeconds = ImpactSeconds)
        {
            this.parent = parent;
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            this.music = music;
            KickAt = kickSeconds;
            ImpactAt = impactSeconds;
        }

        /// <summary>Instant de la vidéo (s) du bruitage de frappe.</summary>
        public double KickAt { get; }
        /// <summary>Instant de la vidéo (s) du bruitage du filet.</summary>
        public double ImpactAt { get; }

        /// <summary>Chemin (Windows, éditeur) ou URL (Web) d'un fichier de StreamingAssets.</summary>
        public static string UrlFor(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            string name = fileName.Trim().Replace('\\', '/');
            if (name.Contains("://")) return name;
            return UnityEngine.Application.streamingAssetsPath.TrimEnd('/') + "/" + name.TrimStart('/');
        }

        public ICinematicPlayer Player => player;
        /// <summary>Vidéo chargée et prête à être lue.</summary>
        public bool Ready => !disposed && player.State == CinematicState.Ready;
        /// <summary>Chargement raté ou trop long : repli sur l'effet habituel.</summary>
        public bool Failed => disposed || player.State == CinematicState.Failed ||
            (player.State == CinematicState.Preparing && requestedAt >= 0f && Time.unscaledTime - requestedAt > LoadTimeoutSeconds);
        /// <summary>Vrai pendant que la cinématique est à l'écran.</summary>
        public bool IsPlaying { get; private set; }
        /// <summary>Vrai dès que la lecture a commencé.</summary>
        public bool Started { get; private set; }
        /// <summary>Vrai une fois la cinématique terminée ou passée, canevas retiré.</summary>
        public bool Completed { get; private set; }
        /// <summary>Vrai si le joueur l'a passée.</summary>
        public bool Skipped { get; private set; }
        /// <summary>Canevas plein écran (null hors lecture).</summary>
        public GameObject Overlay => overlay;

        public void Prepare(string url)
        {
            requestedAt = Time.unscaledTime;
            player.Prepare(url);
        }

        /// <summary>Attend que la vidéo soit prête ou que le chargement échoue (au plus <see cref="LoadTimeoutSeconds"/> s après Prepare).</summary>
        public IEnumerator WaitForLoad()
        {
            while (!Ready && !Failed) yield return null;
        }

        /// <summary>Lit la cinématique jusqu'à sa fin ou jusqu'à Entrée / Espace / clic, puis retire le canevas en fondu.</summary>
        public IEnumerator Play(Action onKick = null, Action onImpact = null)
        {
            if (!Ready) yield break;
            BuildOverlay();
            DuckMusic();
            player.Play();
            Started = true;
            IsPlaying = true;
            float start = Time.unscaledTime;
            bool kicked = false, hit = false;
            while (!disposed)
            {
                if (image != null && image.texture != player.Texture) image.texture = player.Texture;
                double t = player.Time;
                if (!kicked && t >= KickAt) { kicked = true; onKick?.Invoke(); }
                if (!hit && t >= ImpactAt) { hit = true; onImpact?.Invoke(); }
                if (player.State == CinematicState.Finished || player.State == CinematicState.Failed) break;
                float elapsed = Time.unscaledTime - start;
                if (elapsed >= SkipGuardSeconds && GameControls.Pressed(GameAction.Skip)) { Skipped = true; break; }
                if (elapsed >= MaxPlaySeconds) break;
                yield return null;
            }
            if (disposed) yield break;

            // La vidéo finit sur du blanc : l'écran blanc s'efface sur la scène du jeu.
            player.Release();
            IsPlaying = false;
            if (image != null)
            {
                image.texture = null;
                for (float f = 0f; f < FadeOutSeconds && !disposed; f += Time.unscaledDeltaTime)
                {
                    if (image != null) image.color = new Color(1f, 1f, 1f, 1f - f / FadeOutSeconds);
                    yield return null;
                }
            }
            if (disposed) yield break;
            DestroyOverlay();
            RestoreMusic();
            Completed = true;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            IsPlaying = false;
            player.Release();
            DestroyOverlay();
            RestoreMusic();
        }

        void BuildOverlay()
        {
            overlay = new GameObject("Cinématique (écran)", typeof(RectTransform));
            overlay.transform.SetParent(parent, false);
            var canvas = overlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            overlay.AddComponent<CanvasScaler>();
            // Bloque les clics vers le HUD : un clic passe la cinématique.
            overlay.AddComponent<GraphicRaycaster>();

            var background = new GameObject("Fond", typeof(RectTransform));
            background.transform.SetParent(overlay.transform, false);
            Stretch((RectTransform)background.transform);
            background.AddComponent<Image>().color = Color.black;

            var video = new GameObject("Vidéo", typeof(RectTransform));
            video.transform.SetParent(overlay.transform, false);
            Stretch((RectTransform)video.transform);
            image = video.AddComponent<RawImage>();
            image.texture = player.Texture;
            // Garde le 16:9 de la vidéo quelle que soit la fenêtre (bandes noires si besoin).
            var fitter = video.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;
            background.GetComponent<Image>().raycastTarget = true;
        }

        void DestroyOverlay()
        {
            if (image != null) image.texture = null;
            image = null;
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null;
        }

        void DuckMusic()
        {
            if (music == null || musicVolume >= 0f) return;
            musicVolume = music.volume;
            music.volume = musicVolume * MusicDuckFactor;
        }

        void RestoreMusic()
        {
            if (musicVolume < 0f) return;
            if (music != null) music.volume = musicVolume;
            musicVolume = -1f;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
