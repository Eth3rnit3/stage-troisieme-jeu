using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Effet de but par défaut : une gerbe brève de confettis et d'étincelles qui jaillit de la cage, aux couleurs du buteur
    /// (cyan pour le joueur, orange pour l'ordi). Un seul <see cref="Play"/> = une seule émission (burst).
    /// ParticleSystem construit au lancement, sans asset externe ; animé en temps réel (le ralenti du but final ne l'allonge pas).
    /// Réglages : <see cref="GoalEffectSettings"/> (Inspecteur du RoundBootstrap, Visuels &gt; Goal Effect), lus à chaque but.
    /// </summary>
    public sealed class GoalParticles : MonoBehaviour, IGoalEffect
    {
        /// <summary>Au-dessus des cages, du ballon et des rappeurs ; l'interface (Canvas) reste devant.</summary>
        const int SortingOrder = 55;
        const int MaxParticles = 2000;
        /// <summary>Part des particules en petites étincelles blanches ; le reste en confettis à la couleur du buteur.</summary>
        const float SparkShare = 0.25f;
        /// <summary>Inclinaison de l'éventail vers le centre du terrain, et demi-ouverture, en degrés.</summary>
        const float FanTiltDegrees = 35f;
        const float FanHalfAngleDegrees = 55f;

        GoalEffectSettings settings;
        ParticleSystem particles;
        Material material;

        /// <summary>Nombre de gerbes émises depuis la création (une par but).</summary>
        public int PlayCount { get; private set; }
        public bool IsVisible => particles != null && particles.particleCount > 0;
        /// <summary>Particules encore vivantes.</summary>
        public int AliveParticles => particles != null ? particles.particleCount : 0;
        /// <summary>Couleur du buteur passée à la dernière gerbe.</summary>
        public Color LastColor { get; private set; }
        /// <summary>Centre de la dernière gerbe (point visé dans la cage).</summary>
        public Vector3 LastPosition { get; private set; }
        /// <summary>Nombre de particules émises par la dernière gerbe.</summary>
        public int LastBurstCount { get; private set; }
        public GoalEffectSettings Settings => settings;

        /// <param name="settings">Réglages partagés avec l'Inspecteur : une modification en Play s'applique au but suivant.</param>
        public static GoalParticles Create(Transform parent, GoalEffectSettings settings)
        {
            var go = new GameObject("EffetDeBut");
            // Inactif pendant la configuration : le ParticleSystem ne démarre pas tout seul.
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var effect = go.AddComponent<GoalParticles>();
            effect.settings = settings ?? new GoalEffectSettings();
            effect.Build();
            go.SetActive(true);
            return effect;
        }

        void Build()
        {
            particles = gameObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = MaxParticles;
            main.gravityModifier = 1f;
            main.startSize3D = true;

            // Aucune émission continue : seules les gerbes de Play émettent.
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            // Les confettis tournoient, rapetissent un peu et s'effacent sur la fin de leur vie.
            ParticleSystem.RotationOverLifetimeModule rotation = particles.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-12f, 12f);
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.5f));
            ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            material = CreateSpriteMaterial();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = SortingOrder;
        }

        /// <summary>
        /// Gerbe unique : <see cref="GoalEffectSettings.burstCount"/> particules projetées en éventail vers le haut et le centre du terrain depuis
        /// <paramref name="position"/>, retombant sous la gravité, toutes mortes après <see cref="GoalEffectSettings.effectDuration"/>.
        /// </summary>
        public void Play(Vector3 position, Color scorerColor)
        {
            if (particles == null) return;
            int count = Mathf.Max(1, settings.burstCount);
            float scale = Mathf.Max(0.1f, settings.effectSize);
            float lifetime = Mathf.Max(0.05f, settings.effectDuration);

            PlayCount++;
            LastColor = scorerColor;
            LastPosition = position;
            LastBurstCount = count;
            particles.Play();

            // Les cages sont au bord de l'écran : l'éventail penche vers le centre du terrain pour rester visible.
            float centerAngle = 90f + FanTiltDegrees * (position.x > 0f ? 1f : -1f);
            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                bool spark = Random.value < SparkShare;
                float angle = (centerAngle + Random.Range(-FanHalfAngleDegrees, FanHalfAngleDegrees)) * Mathf.Deg2Rad;
                float speed = Random.Range(3f, 7.5f) * scale;
                emit.position = position + (Vector3)(Random.insideUnitCircle * 0.25f * scale);
                emit.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed;
                emit.startLifetime = lifetime * Random.Range(0.6f, 1f);
                emit.startSize3D = (spark
                    ? new Vector3(0.09f, 0.09f, 1f)
                    : new Vector3(Random.Range(0.12f, 0.2f), Random.Range(0.2f, 0.32f), 1f)) * scale;
                emit.rotation = Random.Range(0f, 360f);
                emit.startColor = spark ? Color.white : Color.Lerp(scorerColor, Color.white, Random.Range(0f, 0.3f));
                particles.Emit(emit, 1);
            }
        }

        public void Clear()
        {
            if (particles == null) return;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Clear(true);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        /// <summary>Matériau des sprites (celui d'un SpriteRenderer par défaut), texturé par le carré blanc de <see cref="ShapeFactory"/>.</summary>
        static Material CreateSpriteMaterial()
        {
            var probe = new GameObject("SondeMateriau");
            Material spriteMaterial = probe.AddComponent<SpriteRenderer>().sharedMaterial;
            Destroy(probe);
            var result = spriteMaterial != null ? new Material(spriteMaterial) : new Material(Shader.Find("Sprites/Default"));
            result.name = "EffetDeBut (exécution)";
            result.mainTexture = ShapeFactory.Square.texture;
            return result;
        }
    }
}
