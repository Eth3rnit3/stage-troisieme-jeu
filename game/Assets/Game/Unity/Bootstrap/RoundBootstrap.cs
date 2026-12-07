using Game.Application;
using Game.Domain;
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
    /// et relie règles, horloge audio, visuels et interface. Le bouton Rejouer reconstruit tout.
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

        [Header("Points")]
        [SerializeField, Min(0)] int perfectPoints = 100;
        [SerializeField, Min(0)] int okPoints = 50;
        [Tooltip("Bonus accordé si Espace est pressé pendant le QTE.")]
        [SerializeField, Min(0)] int qteBonus = 300;
        [SerializeField, Min(0.2f)] float qteDurationSeconds = 1.2f;
        [Tooltip("Score fixe de l'ordinateur. Le joueur doit faire strictement plus pour gagner.")]
        [SerializeField, Min(0)] int cpuScore = 1100;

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

        /// <summary>Recommence un round avec un tableau à 0–0 (bouton Rejouer).</summary>
        public void Restart()
        {
            if (runtimeRoot != null)
            {
                runtimeRoot.SetActive(false);
                Destroy(runtimeRoot);
            }
            Build();
        }

        /// <summary>Recommence un round avec un autre mode de jeu automatique (utilisé par les tests).</summary>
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
                CpuScore = cpuScore,
            };
            RoundRules rules = RoundRulesFactory.Create(settings);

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
            var track = new NoteTrackView(runtimeRoot.transform, rules.Notes);
            var hud = new HudView(runtimeRoot.transform, visuals.uiFont);
            var useCase = new PlayRoundUseCase(rules, clock, new Scoreboard());

            Controller = runtimeRoot.AddComponent<RoundController>();
            Controller.Initialize(useCase, stage, track, hud, new SfxPlayer(sfxSource), ResolveSounds(),
                autoPlay, settings.SecondsPerBeat, settings.FirstNoteTime);
            hud.ReplayButton.onClick.AddListener(Restart);

            clock.StartAfter(0.3);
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
            if (camera.GetComponent<CameraFitter>() == null) camera.gameObject.AddComponent<CameraFitter>();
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
