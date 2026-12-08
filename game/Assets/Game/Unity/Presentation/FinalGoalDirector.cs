using System.Collections.Generic;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Mise en scène du but qui termine le match : ralenti et zoom qui suit le ballon pendant le tir,
    /// puis retour en vitesse normale, secousse, flash, gros « BUT ! », confettis et dézoom.
    /// Purement visuel. Tout est animé en temps non mis à l'échelle (le ralenti ne ralentit pas ses propres effets).
    /// <see cref="Restore"/> remet toujours Time.timeScale, Time.fixedDeltaTime et la caméra à la normale.
    /// </summary>
    public sealed class FinalGoalDirector
    {
        public const float SlowTimeScale = 0.25f;
        const float ZoomSize = 3f;
        const float TimeRampPerSecond = 3f;
        const float ZoomInSeconds = 0.35f;
        const float HoldAfterGoalSeconds = 0.7f;
        const float ZoomOutSeconds = 1.1f;
        const float ShakeSeconds = 0.4f;
        const float ShakeAmplitude = 0.35f;
        const float FollowSharpness = 8f;
        const int ConfettiCount = 90;
        const float ConfettiLifetime = 2.6f;

        static readonly Color[] ConfettiColors =
        {
            new Color(1f, 0.85f, 0.2f), new Color(0.12f, 0.85f, 1f), new Color(1f, 0.4f, 0.13f),
            new Color(0.45f, 1f, 0.45f), new Color(1f, 0.35f, 0.75f), Color.white,
        };

        enum Phase { Idle, Shot, Celebration, Done }

        readonly Transform effectsParent;
        readonly HudView hud;
        readonly float normalFixedDeltaTime;
        readonly List<Confetto> confetti = new List<Confetto>();

        CameraFitter fitter;
        Phase phase = Phase.Idle;
        Transform ball;
        Vector2 cameraCenter;
        float zoomWeight;
        float phaseTime;
        float shakeTime;
        bool timeTouched;

        struct Confetto
        {
            public Transform Transform;
            public Vector2 Velocity;
            public float Spin;
            public float Age;
        }

        public FinalGoalDirector(Transform effectsParent, HudView hud, float normalFixedDeltaTime)
        {
            this.effectsParent = effectsParent;
            this.hud = hud;
            this.normalFixedDeltaTime = normalFixedDeltaTime;
        }

        /// <summary>Vrai quand la séquence est finie et la caméra revenue au cadrage normal.</summary>
        public bool Finished => phase == Phase.Idle || phase == Phase.Done;

        /// <summary>Vrai pendant le ralenti (de la frappe à l'entrée dans le but).</summary>
        public bool InSlowMotion => phase == Phase.Shot;

        /// <summary>Au moment de la frappe : bandeau, début du ralenti et du zoom.</summary>
        public void BeginShot(Transform ball)
        {
            this.ball = ball;
            fitter = Camera.main != null ? Camera.main.GetComponent<CameraFitter>() : null;
            cameraCenter = ClampCenter(ball.position);
            zoomWeight = 0f;
            phaseTime = 0f;
            phase = Phase.Shot;
            timeTouched = true;
            hud.ShowBanner("BALLE DE MATCH !", new Color(1f, 0.85f, 0.2f));
        }

        /// <summary>Le ballon franchit la ligne : vitesse normale, secousse, flash, « BUT ! », confettis.</summary>
        public void OnGoal(Vector3 goalPosition, Color color)
        {
            RestoreTime();
            phase = Phase.Celebration;
            phaseTime = 0f;
            shakeTime = ShakeSeconds;
            hud.HideBanner();
            hud.FlashScreen();
            hud.ShowBigGoal("BUT !", color, 1.6f);
            SpawnConfetti(goalPosition);
        }

        /// <summary>À appeler à chaque frame avec Time.unscaledDeltaTime.</summary>
        public void Tick(float dt)
        {
            UpdateConfetti(dt);
            if (Finished) return;
            phaseTime += dt;

            if (phase == Phase.Shot)
            {
                Time.timeScale = Mathf.MoveTowards(Time.timeScale, SlowTimeScale, TimeRampPerSecond * dt);
                Time.fixedDeltaTime = normalFixedDeltaTime * Time.timeScale;
                zoomWeight = Mathf.MoveTowards(zoomWeight, 1f, dt / ZoomInSeconds);
                if (ball != null) Follow(ball.position, dt);
            }
            else
            {
                if (ball != null && phaseTime < HoldAfterGoalSeconds) Follow(ball.position, dt);
                if (phaseTime >= HoldAfterGoalSeconds) zoomWeight = Mathf.MoveTowards(zoomWeight, 0f, dt / ZoomOutSeconds);
                shakeTime = Mathf.Max(0f, shakeTime - dt);
                if (zoomWeight <= 0f && shakeTime <= 0f)
                {
                    phase = Phase.Done;
                    if (fitter != null) fitter.ClearFocus();
                    return;
                }
            }

            if (fitter == null) return;
            Vector2 shake = Vector2.zero;
            if (shakeTime > 0f)
            {
                float strength = ShakeAmplitude * (shakeTime / ShakeSeconds);
                shake = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * strength;
            }
            float eased = zoomWeight * zoomWeight * (3f - 2f * zoomWeight);
            fitter.SetFocus(cameraCenter, ZoomSize, eased, shake);
        }

        /// <summary>Remet temps et caméra à la normale ; sans effet si la séquence n'a rien modifié.</summary>
        public void Restore()
        {
            RestoreTime();
            if (fitter != null) fitter.ClearFocus();
            if (phase != Phase.Idle) phase = Phase.Done;
            // Les confettis restants finissent leur chute ; ils sont détruits avec la racine du round au Rejouer.
        }

        void RestoreTime()
        {
            if (!timeTouched) return;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = normalFixedDeltaTime;
            timeTouched = false;
        }

        void Follow(Vector3 target, float dt)
        {
            Vector2 wanted = ClampCenter(target);
            cameraCenter = Vector2.Lerp(cameraCenter, wanted, 1f - Mathf.Exp(-FollowSharpness * dt));
        }

        /// <summary>Garde le cadre zoomé à l'intérieur du cadrage normal, sol visible en bas.</summary>
        Vector2 ClampCenter(Vector3 target)
        {
            if (fitter == null) return target;
            float normal = fitter.NormalSize;
            float aspect = fitter.Aspect;
            float maxX = Mathf.Max(0f, (normal - ZoomSize) * aspect);
            float maxY = Mathf.Max(0f, normal - ZoomSize);
            float x = Mathf.Clamp(target.x, -maxX, maxX);
            float y = Mathf.Clamp(target.y + 0.5f, -maxY, maxY);
            return new Vector2(x, y);
        }

        void SpawnConfetti(Vector3 origin)
        {
            for (int i = 0; i < ConfettiCount; i++)
            {
                Color color = ConfettiColors[i % ConfettiColors.Length];
                Vector2 size = new Vector2(Random.Range(0.08f, 0.16f), Random.Range(0.14f, 0.26f));
                Sprite sprite = i % 3 == 0 ? ShapeFactory.Circle : ShapeFactory.Square;
                SpriteRenderer renderer = ShapeFactory.Add(effectsParent, "Confetti", sprite, color, size,
                    Vector2.zero, 60, Random.Range(0f, 360f));
                renderer.transform.position = origin + (Vector3)(Random.insideUnitCircle * 0.3f);
                float angle = Random.Range(40f, 140f) * Mathf.Deg2Rad;
                float speed = Random.Range(4f, 9f);
                confetti.Add(new Confetto
                {
                    Transform = renderer.transform,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                    Spin = Random.Range(-720f, 720f),
                    Age = Random.Range(-0.15f, 0f),
                });
            }
        }

        void UpdateConfetti(float dt)
        {
            for (int i = confetti.Count - 1; i >= 0; i--)
            {
                Confetto c = confetti[i];
                if (c.Transform == null) { confetti.RemoveAt(i); continue; }
                c.Age += dt;
                if (c.Age >= ConfettiLifetime)
                {
                    Object.Destroy(c.Transform.gameObject);
                    confetti.RemoveAt(i);
                    continue;
                }
                if (c.Age > 0f)
                {
                    c.Velocity += Vector2.down * 9f * dt;
                    c.Velocity *= Mathf.Exp(-1.8f * dt);
                    c.Transform.position += (Vector3)(c.Velocity * dt) + Vector3.right * Mathf.Sin(c.Age * 7f + i) * 0.6f * dt;
                    c.Transform.Rotate(0f, 0f, c.Spin * dt);
                }
                confetti[i] = c;
            }
        }
    }
}
