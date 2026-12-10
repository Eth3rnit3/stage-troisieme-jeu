using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Cadrage du tour par tour : zoom léger centré sur le rappeur dont c'est le tour, transitions douces,
    /// et piste de notes au centre entre les deux rappeurs, toujours entièrement dans le cadre.
    /// <see cref="Release"/> rend le cadrage normal (séquence du but) ; la caméra n'est alors plus touchée.
    /// </summary>
    public sealed class TurnCamera
    {
        public const float ZoomSize = 4.4f;
        const float TransitionSeconds = 0.5f;
        const float CenterY = 0.2f;
        const float TrackMargin = 0.25f;
        const float Sharpness = 7f;

        readonly CameraFitter fitter;
        Transform target;
        float weight;
        Vector2 center;
        float trackX;
        bool controlling;

        public TurnCamera(CameraFitter fitter)
        {
            this.fitter = fitter;
        }

        /// <summary>Vrai quand le cadrage normal est rendu (plus aucune prise de contrôle).</summary>
        public bool Released => !controlling;

        /// <summary>Demi-largeur de la piste (plus large en mode Difficile), pour la garder entièrement dans le cadre.</summary>
        public float TrackHalfWidth { get; set; } = 1.8f;

        /// <summary>Abscisse où placer la piste de notes.</summary>
        public float TrackX => trackX;

        /// <summary>Cadre le rappeur <paramref name="actor"/> ; <paramref name="immediate"/> évite la transition.</summary>
        public void Focus(Transform actor, bool immediate)
        {
            target = actor;
            controlling = true;
            if (immediate)
            {
                weight = 1f;
                center = WantedCenter();
                trackX = WantedTrackX(center);
                Apply();
            }
        }

        /// <summary>Retour doux au cadrage normal.</summary>
        public void Release() => target = null;

        public void Tick(float dt)
        {
            if (!controlling) return;
            if (target != null)
            {
                weight = Mathf.MoveTowards(weight, 1f, dt / TransitionSeconds);
                float blend = 1f - Mathf.Exp(-Sharpness * dt);
                center = Vector2.Lerp(center, WantedCenter(), blend);
                trackX = Mathf.Lerp(trackX, WantedTrackX(WantedCenter()), blend);
            }
            else
            {
                weight = Mathf.MoveTowards(weight, 0f, dt / TransitionSeconds);
                trackX = Mathf.Lerp(trackX, 0f, 1f - Mathf.Exp(-Sharpness * dt));
                if (weight <= 0f)
                {
                    Restore();
                    return;
                }
            }
            Apply();
        }

        /// <summary>Rend immédiatement le cadrage normal.</summary>
        public void Restore()
        {
            target = null;
            weight = 0f;
            trackX = 0f;
            if (controlling && fitter != null) fitter.ClearFocus();
            controlling = false;
        }

        void Apply()
        {
            if (fitter == null) return;
            float eased = weight * weight * (3f - 2f * weight);
            fitter.SetFocus(center, ZoomSize, eased, Vector2.zero);
        }

        Vector2 WantedCenter()
        {
            if (target == null) return Vector2.zero;
            float normal = fitter != null ? fitter.NormalSize : ZoomSize;
            float aspect = fitter != null ? fitter.Aspect : 16f / 9f;
            float maxX = Mathf.Max(0f, (normal - ZoomSize) * aspect);
            float maxY = Mathf.Max(0f, normal - ZoomSize);
            return new Vector2(Mathf.Clamp(target.position.x, -maxX, maxX), Mathf.Clamp(CenterY, -maxY, maxY));
        }

        /// <summary>Piste au centre, entre les deux rappeurs, mais toujours entièrement dans le cadre zoomé.</summary>
        float WantedTrackX(Vector2 cameraCenter)
        {
            if (target == null) return 0f;
            float aspect = fitter != null ? fitter.Aspect : 16f / 9f;
            float room = Mathf.Max(0f, ZoomSize * aspect - TrackHalfWidth - TrackMargin);
            return Mathf.Clamp(0f, cameraCenter.x - room, cameraCenter.x + room);
        }
    }
}
