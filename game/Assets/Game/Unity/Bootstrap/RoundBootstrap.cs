using Game.Application;
using Game.Unity.Infrastructure;
using Game.Unity.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Game.Unity.Bootstrap
{
    /// <summary>
    /// Point d'entrée de la scène Round : lit les réglages de l'Inspecteur, crée les objets
    /// et relie match, horloge audio, visuels et interface. Le bouton Rejouer reconstruit tout (nouveau match à 0–0).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoundBootstrap : MonoBehaviour
    {
        [Header("Rythme")]
        [Tooltip("Tempo du beat (BPM). À changer si tu remplaces le beat.")]
        [SerializeField, Min(30f)] float bpm = 100f;
        [Tooltip("Instant (en secondes) du premier temps dans le fichier audio du beat.")]
        [SerializeField, Min(0f)] float beatOffsetSeconds = 0f;
        [Tooltip("Temps de décompte avant la première flèche.")]
        [SerializeField, Min(1)] int introBeats = 4;
        [Tooltip("Écart maximal (s) pour un « Parfait ».")]
        [SerializeField, Min(0.01f)] float perfectWindowSeconds = 0.07f;
        [Tooltip("Écart maximal (s) pour un « OK ». Au-delà : « Raté ».")]
        [SerializeField, Min(0.01f)] float okWindowSeconds = 0.15f;

        [Header("Match")]
        [Tooltip("Nombre de rounds gagnés (= buts) pour remporter le match.")]
        [SerializeField, Min(1)] int goalsToWin = 2;

        [Header("Points")]
        [SerializeField, Min(0)] int perfectPoints = 100;
        [SerializeField, Min(0)] int okPoints = 50;
        [Tooltip("Bonus accordé si Espace est pressé pendant le QTE.")]
        [SerializeField, Min(0)] int qteBonus = 300;
        [SerializeField, Min(0.2f)] float qteDurationSeconds = 1.2f;

        [Header("Ordinateur")]
        [Tooltip("Part des notes que l'ordi joue en « Parfait ».")]
        [SerializeField, Range(0f, 1f)] float cpuPerfectChance = 0.55f;
        [Tooltip("Part des notes que l'ordi joue en « OK ». Le reste (1 - Parfait - OK) est raté.")]
        [SerializeField, Range(0f, 1f)] float cpuOkChance = 0.30f;
        [Tooltip("Probabilité que l'ordi réussisse son QTE.")]
        [SerializeField, Range(0f, 1f)] float cpuQteChance = 0.70f;
        [Tooltip("Pause entre la fin de ton tour et le départ du beat de l'ordi.")]
        [SerializeField, Min(0f)] float pauseBetweenTurnsSeconds = 1.5f;
        [Tooltip("Graine du jeu de l'ordi. 0 = différent à chaque match ; autre valeur = match reproductible.")]
        [SerializeField] int cpuSeed = 0;

        [Header("Audio")]
        [Tooltip("Beat du round (joué en boucle). Vide = beat provisoire synthétisé à 100 BPM.")]
        [SerializeField] AudioClip beatClip;
        [SerializeField, Range(0f, 1f)] float beatVolume = 0.8f;
        [Tooltip("Bruitages. Un champ vide = son provisoire.")]
        [SerializeField] RoundSoundAssets sounds = new RoundSoundAssets();

        [Header("Visuels")]
        [Tooltip("Prefabs et couleurs. Un champ vide = forme simple provisoire.")]
        [SerializeField] RoundVisualAssets visuals = new RoundVisualAssets();

        [Header("Test")]
        [Tooltip("Joue tout seul : PerfectPlayer fait gagner le joueur, MissEverything fait gagner l'ordinateur.")]
        [SerializeField] AutoPlayMode autoPlay = AutoPlayMode.Off;

        GameObject runtimeRoot;
        AudioClip placeholderBeat;
        float placeholderBeatBpm;
        RoundSoundAssets placeholderSounds;

        public RoundController Controller { get; private set; }

        void Start()
        {
            if (runtimeRoot == null) Build();
        }

        /// <summary>Recommence un match à 0–0 (bouton Rejouer).</summary>
        public void Restart()
        {
            if (runtimeRoot != null)
            {
                runtimeRoot.SetActive(false);
                Destroy(runtimeRoot);
            }
            Build();
        }

        /// <summary>Recommence un match avec un autre mode de jeu automatique (utilisé par les tests).</summary>
        public void Restart(AutoPlayMode mode)
        {
            autoPlay = mode;
            Restart();
        }

        void Build()
        {
            var settings = new RoundSettings
            {
                Bpm = bpm,
                BeatOffsetSeconds = beatOffsetSeconds,
                IntroBeats = introBeats,
                PerfectWindowSeconds = perfectWindowSeconds,
                OkWindowSeconds = Mathf.Max(okWindowSeconds, perfectWindowSeconds),
                PerfectPoints = perfectPoints,
                OkPoints = okPoints,
                QteBonus = qteBonus,
                QteDurationSeconds = qteDurationSeconds,
                CpuPerfectChance = cpuPerfectChance,
                CpuOkChance = Mathf.Min(cpuOkChance, 1f - cpuPerfectChance),
                CpuQteChance = cpuQteChance,
                PauseBetweenTurnsSeconds = pauseBetweenTurnsSeconds,
                GoalsToWin = goalsToWin,
            };
            // Valide les réglages tout de suite (exception claire dans la Console si l'Inspecteur est incohérent).
            RoundRulesFactory.Create(settings);
            _ = settings.CpuSkill;

            EnsureCamera();
            EnsureEventSystem();

            runtimeRoot = new GameObject("Round (exécution)");
            runtimeRoot.transform.SetParent(transform, false);

            var musicSource = runtimeRoot.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = beatVolume;
            musicSource.clip = beatClip != null ? beatClip : GetPlaceholderBeat();
            var sfxSource = runtimeRoot.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            var clock = new AudioMusicClock(musicSource);
            var stage = StageView.Build(runtimeRoot.transform, visuals);
            var hud = new HudView(runtimeRoot.transform, visuals.uiFont);
            var random = cpuSeed != 0 ? new System.Random(cpuSeed) : new System.Random();
            var matchUseCase = new PlayMatchUseCase(settings, clock, random);

            Controller = runtimeRoot.AddComponent<RoundController>();
            hud.ReplayButton.onClick.AddListener(Restart);
            Controller.Initialize(matchUseCase, stage, runtimeRoot.transform, hud, new SfxPlayer(sfxSource), ResolveSounds(),
                autoPlay, settings.SecondsPerBeat, settings.FirstNoteTime);
        }

        AudioClip GetPlaceholderBeat()
        {
            if (placeholderBeat == null || !Mathf.Approximately(placeholderBeatBpm, bpm))
            {
                placeholderBeat = PlaceholderAudioFactory.CreateBeatLoop(bpm, 4);
                placeholderBeatBpm = bpm;
            }
            return placeholderBeat;
        }

        RoundSoundAssets ResolveSounds()
        {
            if (placeholderSounds == null)
            {
                placeholderSounds = new RoundSoundAssets
                {
                    perfect = PlaceholderAudioFactory.CreateTone("Parfait", 1320f, 0.12f, 0.35f),
                    ok = PlaceholderAudioFactory.CreateTone("OK", 880f, 0.1f, 0.3f),
                    miss = PlaceholderAudioFactory.CreateMissBuzz(),
                    qteSuccess = PlaceholderAudioFactory.CreateTone("QTE", 1760f, 0.3f, 0.4f),
                    ballKick = PlaceholderAudioFactory.CreateBallKick(),
                    goal = PlaceholderAudioFactory.CreateGoalCheer(),
                };
            }

            return new RoundSoundAssets
            {
                perfect = Pick(sounds.perfect, placeholderSounds.perfect),
                ok = Pick(sounds.ok, placeholderSounds.ok),
                miss = Pick(sounds.miss, placeholderSounds.miss),
                qteSuccess = Pick(sounds.qteSuccess, placeholderSounds.qteSuccess),
                ballKick = Pick(sounds.ballKick, placeholderSounds.ballKick),
                goal = Pick(sounds.goal, placeholderSounds.goal),
            };
        }

        static AudioClip Pick(AudioClip custom, AudioClip placeholder) => custom != null ? custom : placeholder;

        static void EnsureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.2f);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var fitter = camera.GetComponent<CameraFitter>();
            if (fitter == null) fitter = camera.gameObject.AddComponent<CameraFitter>();
            // Rejouer pendant le but final : la caméra reprend le cadrage normal.
            fitter.ClearFocus();
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
