using System;
using System.Collections.Generic;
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
    /// <summary>Configuration par défaut d'un match, en index des listes de l'Inspecteur (mode automatique et tests).</summary>
    [Serializable]
    public sealed class DefaultMatchSetup
    {
        [Tooltip("Personnage du joueur (index dans Personnages, 0 = premier).")]
        [Min(0)] public int playerCharacter = 0;
        [Min(0)] public int playerOutfit = 0;
        [Tooltip("Personnage de l'ordi (index dans Personnages).")]
        [Min(0)] public int cpuCharacter = 1;
        [Min(0)] public int cpuOutfit = 0;
        [Tooltip("Map (index dans Maps).")]
        [Min(0)] public int map = 0;
        [Tooltip("Morceau (index dans Morceaux).")]
        [Min(0)] public int song = 0;
    }

    /// <summary>
    /// Point d'entrée de la scène Round : affiche les menus (titre, mode, personnages et tenues, map, morceau, « VS »),
    /// puis lit les réglages de l'Inspecteur, applique la configuration choisie (combattants, map, clip, tempo, décalage),
    /// crée les objets et relie match, horloge audio, visuels et interface. Rejouer reconstruit tout (nouveau match à 0–0)
    /// avec la même configuration ; Menu ramène à l'écran titre.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoundBootstrap : MonoBehaviour
    {
        [Header("Menus")]
        [Tooltip("Nom du jeu, en grand sur l'écran titre.")]
        [SerializeField] string gameTitle = "FOOT RAP BATTLE";
        [Tooltip("Ligne sous le nom du jeu.")]
        [SerializeField] string gameSubtitle = "Battle de rap au rythme · premier à 2 buts";
        [Tooltip("Écran « VS » entre le choix du morceau et le match (passable avec Entrée).")]
        [SerializeField] bool showVersusScreen = true;
        [SerializeField, Range(0.3f, 5f)] float versusSeconds = 1.5f;

        [Header("Personnages")]
        [Tooltip("Personnages proposés, chacun avec ses tenues (prefab + libellé + sens natif). N'importe lequel peut jouer des deux côtés. " +
                 "Liste vide = Player Prefab et Cpu Prefab de la rubrique Visuels.")]
        [SerializeField] List<CharacterAsset> characters = new List<CharacterAsset>();

        [Header("Maps")]
        [Tooltip("Terrains proposés : nom, vignette et décor. Liste vide = Pitch Prefab de la rubrique Visuels.")]
        [SerializeField] List<MapAsset> maps = new List<MapAsset>();

        [Header("Morceaux")]
        [Tooltip("Morceaux proposés avant le match : fichier audio, nom affiché, tempo et instant du premier temps. Liste vide = beat provisoire à 100 BPM.")]
        [SerializeField] List<SongAsset> songs = new List<SongAsset>();

        [Header("Rythme")]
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
        [SerializeField, Range(0f, 1f)] float beatVolume = 0.8f;
        [Tooltip("Bruitages. Un champ vide = son provisoire.")]
        [SerializeField] RoundSoundAssets sounds = new RoundSoundAssets();

        [Header("Visuels")]
        [Tooltip("Prefabs et couleurs. Un champ vide = forme simple provisoire.")]
        [SerializeField] RoundVisualAssets visuals = new RoundVisualAssets();

        [Header("Test")]
        [Tooltip("Joue tout seul : PerfectPlayer fait gagner le joueur, MissEverything fait gagner l'ordinateur. Hors Off, les menus sont sautés " +
                 "et le match utilise la configuration par défaut ci-dessous.")]
        [SerializeField] AutoPlayMode autoPlay = AutoPlayMode.Off;
        [Tooltip("Configuration jouée sans passer par les menus (mode automatique, tests) : Ronaldo vs Messi, City Night, Bitume.")]
        [SerializeField] DefaultMatchSetup defaultSetup = new DefaultMatchSetup();

        static readonly SongAsset PlaceholderSong = new SongAsset();

        GameObject runtimeRoot;
        GameObject menuRoot;
        AudioClip placeholderBeat;
        float placeholderBeatBpm;
        RoundSoundAssets placeholderSounds;
        IVolumeStore volumeStore;
        GameCatalog catalog;
        List<CharacterAsset> resolvedCharacters;
        List<MapAsset> resolvedMaps;

        public RoundController Controller { get; private set; }
        /// <summary>
        /// Fabrique du lecteur des cinématiques de but final, appliquée au match suivant. Null = VideoPlayer (jeu) ;
        /// les tests y mettent un faux lecteur, le décodage vidéo n'étant pas garanti en batch.
        /// </summary>
        public Func<Transform, ICinematicPlayer> CinematicPlayerFactory { get; set; }
        /// <summary>Menus (titre → « VS »), null pendant un match.</summary>
        public MenuView Menu { get; private set; }
        /// <summary>Carte de choix du morceau, quand les menus sont sur l'écran Morceau (null sinon).</summary>
        public SongSelectView SongMenu => Menu != null ? Menu.SongMenu : null;
        /// <summary>Configuration du match en cours (null avant le premier match). Rejouer la réutilise.</summary>
        public MatchSetup CurrentSetup { get; private set; }
        /// <summary>Index du morceau du match en cours (-1 avant le premier match).</summary>
        public int SelectedSongIndex => CurrentSetup != null ? CurrentSetup.SongIndex : -1;
        /// <summary>Morceau du match en cours (null avant le premier choix).</summary>
        public SongDefinition CurrentSong { get; private set; }
        /// <summary>Clip joué par le match en cours.</summary>
        public AudioClip CurrentClip { get; private set; }
        /// <summary>Réglage du volume (bouton en bas à droite), présent sur l'écran de choix, en jeu et en fin de match.</summary>
        public VolumeView Volume { get; private set; }
        /// <summary>Messages de branchement / débranchement de la manette, créés une fois et gardés d'un match à l'autre.</summary>
        public GamepadStatusView GamepadStatus { get; private set; }

        /// <summary>Morceaux proposés (le beat provisoire si la liste de l'Inspecteur est vide).</summary>
        public IReadOnlyList<SongDefinition> SongDefinitions
        {
            get
            {
                var list = new List<SongDefinition>();
                foreach (SongAsset song in Songs) list.Add(song.ToDefinition());
                return list;
            }
        }

        IReadOnlyList<SongAsset> Songs => songs != null && songs.Count > 0 ? songs : new[] { PlaceholderSong };

        /// <summary>Personnages proposés (deux personnages tirés de la rubrique Visuels si la liste est vide).</summary>
        public IReadOnlyList<CharacterAsset> Characters
        {
            get
            {
                if (resolvedCharacters != null) return resolvedCharacters;
                resolvedCharacters = new List<CharacterAsset>();
                if (characters != null)
                    foreach (CharacterAsset character in characters)
                        if (character != null && character.outfits != null && character.outfits.Count > 0) resolvedCharacters.Add(character);
                if (resolvedCharacters.Count == 0)
                {
                    resolvedCharacters.Add(Fallback("joueur", "Joueur", visuals.playerPrefab));
                    resolvedCharacters.Add(Fallback("ordi", "Ordi", visuals.cpuPrefab));
                }
                return resolvedCharacters;
            }
        }

        /// <summary>Maps proposées (le terrain de la rubrique Visuels si la liste est vide).</summary>
        public IReadOnlyList<MapAsset> Maps
        {
            get
            {
                if (resolvedMaps != null) return resolvedMaps;
                resolvedMaps = new List<MapAsset>();
                if (maps != null)
                    foreach (MapAsset map in maps)
                        if (map != null) resolvedMaps.Add(map);
                if (resolvedMaps.Count == 0)
                    resolvedMaps.Add(new MapAsset { id = "terrain", displayName = "Terrain", decorPrefab = visuals.pitchPrefab, goalPrefab = visuals.goalPrefab });
                return resolvedMaps;
            }
        }

        /// <summary>Catalogue (Application) des personnages, tenues, maps et morceaux de l'Inspecteur, dans l'ordre des menus.</summary>
        public GameCatalog Catalog
        {
            get
            {
                if (catalog != null) return catalog;
                var characterDefinitions = new List<CharacterDefinition>();
                foreach (CharacterAsset character in Characters) characterDefinitions.Add(character.ToDefinition());
                var mapDefinitions = new List<MapDefinition>();
                foreach (MapAsset map in Maps) mapDefinitions.Add(map.ToDefinition());
                catalog = new GameCatalog(characterDefinitions, mapDefinitions, SongDefinitions);
                return catalog;
            }
        }

        /// <summary>Configuration jouée sans menus (mode automatique, tests) : rubrique Test, index bornés aux listes.</summary>
        public MatchSetup DefaultSetup
        {
            get
            {
                GameCatalog c = Catalog;
                int pc = Mathf.Clamp(defaultSetup.playerCharacter, 0, c.Characters.Count - 1);
                int cc = Mathf.Clamp(defaultSetup.cpuCharacter, 0, c.Characters.Count - 1);
                return c.CreateSetup(
                    pc, Mathf.Clamp(defaultSetup.playerOutfit, 0, c.Characters[pc].Outfits.Count - 1),
                    cc, Mathf.Clamp(defaultSetup.cpuOutfit, 0, c.Characters[cc].Outfits.Count - 1),
                    Mathf.Clamp(defaultSetup.map, 0, c.Maps.Count - 1),
                    Mathf.Clamp(defaultSetup.song, 0, c.Songs.Count - 1));
            }
        }

        static CharacterAsset Fallback(string id, string name, GameObject prefab) => new CharacterAsset
        {
            id = id,
            displayName = name,
            outfits = new List<OutfitAsset> { new OutfitAsset { id = "base", label = "Tenue de base", prefab = prefab } },
        };

        void Start()
        {
            if (runtimeRoot != null || menuRoot != null) return;
            if (autoPlay != AutoPlayMode.Off) StartMatch(DefaultSetup);
            else ShowMenu();
        }

        /// <summary>Affiche les menus à l'écran titre ; le match est construit une fois la configuration choisie.</summary>
        public void ShowMenu()
        {
            DestroyRuntime();
            DestroyMenu();
            EnsureCamera();
            EnsureEventSystem();
            var labels = new List<string>();
            foreach (SongDefinition definition in Catalog.Songs) labels.Add(definition.Label);

            menuRoot = new GameObject("Menus (exécution)");
            menuRoot.transform.SetParent(transform, false);
            var content = new MenuView.Content
            {
                Title = gameTitle,
                Subtitle = gameSubtitle,
                Characters = Characters,
                Maps = Maps,
                SongLabels = labels,
                VersusSeconds = versusSeconds,
            };
            // Les curseurs repartent des choix du dernier match (retour au menu).
            var flow = new MatchSetupFlow(Catalog, showVersusScreen, CurrentSetup);
            Menu = MenuView.Create(menuRoot.transform, menuRoot.transform, flow, content, visuals.uiFont, StartMatch);
            EnsureVolume();
            EnsureGamepadStatus().SetMenusShown(true);
        }

        /// <summary>Ancien nom de <see cref="ShowMenu"/>.</summary>
        public void ShowSongMenu() => ShowMenu();

        /// <summary>
        /// Lance un match avec le morceau <paramref name="index"/> et les choix déjà faits dans les menus
        /// (sinon la configuration par défaut). Raccourci des tests.
        /// </summary>
        public void ChooseSong(int index)
        {
            if (index < 0 || index >= Catalog.Songs.Count)
                throw new ArgumentOutOfRangeException(nameof(index), $"Aucun morceau d'index {index} (il y en a {Catalog.Songs.Count}).");
            MatchSetup setup = Menu != null ? Menu.Flow.SetupWithSong(index)
                : Catalog.CreateSetup(DefaultSetup.Player.CharacterIndex, DefaultSetup.Player.OutfitIndex,
                    DefaultSetup.Cpu.CharacterIndex, DefaultSetup.Cpu.OutfitIndex, DefaultSetup.MapIndex, index);
            StartMatch(setup);
        }

        /// <summary>Retient la configuration <paramref name="setup"/>, puis construit et lance un match à 0–0.</summary>
        public void StartMatch(MatchSetup setup)
        {
            CurrentSetup = setup ?? throw new ArgumentNullException(nameof(setup));
            DestroyMenu();
            DestroyRuntime();
            Build(setup);
        }

        /// <summary>Recommence un match à 0–0 avec la même configuration (bouton Rejouer).</summary>
        public void Restart() => StartMatch(CurrentSetup ?? DefaultSetup);

        /// <summary>Recommence un match avec un autre mode de jeu automatique (utilisé par les tests). Sans match précédent, prend la configuration par défaut.</summary>
        public void Restart(AutoPlayMode mode)
        {
            autoPlay = mode;
            Restart();
        }

        /// <summary>Lance un match <paramref name="setup"/> avec le mode automatique <paramref name="mode"/> (tests).</summary>
        public void Restart(AutoPlayMode mode, MatchSetup setup)
        {
            autoPlay = mode;
            StartMatch(setup);
        }

        /// <summary>Retour à l'écran titre (bouton Menu de fin de match).</summary>
        public void ReturnToMenu() => ShowMenu();

        void DestroyMenu()
        {
            Menu = null;
            if (menuRoot == null) return;
            // Désactivé tout de suite : Destroy n'agit qu'en fin de frame.
            menuRoot.SetActive(false);
            Destroy(menuRoot);
            menuRoot = null;
        }

        void DestroyRuntime()
        {
            Controller = null;
            if (runtimeRoot == null) return;
            runtimeRoot.SetActive(false);
            Destroy(runtimeRoot);
            runtimeRoot = null;
        }

        void Build(MatchSetup setup)
        {
            SongAsset song = Songs[setup.SongIndex];
            SongDefinition definition = setup.Song;
            var settings = new RoundSettings
            {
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
            // Le clip, le tempo et le décalage du morceau sont appliqués ensemble, avant de construire le match.
            definition.ApplyTo(settings);
            AudioClip clip = song.clip != null ? song.clip : GetPlaceholderBeat(song.bpm);
            CurrentSong = definition;
            CurrentClip = clip;

            // Valide les réglages tout de suite (exception claire dans la Console si l'Inspecteur est incohérent).
            RoundRules firstRules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(0));
            _ = settings.CpuSkill;
            if (song.clip != null && song.clip.length + 0.001f < firstRules.QteEnd)
                Debug.LogWarning($"[RoundBootstrap] « {definition.DisplayName} » dure {song.clip.length:0.###} s : " +
                    $"le clip repart en boucle avant la fin du QTE ({firstRules.QteEnd:0.###} s).", this);

            EnsureCamera();
            EnsureEventSystem();

            runtimeRoot = new GameObject("Round (exécution)");
            runtimeRoot.transform.SetParent(transform, false);

            var musicSource = runtimeRoot.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = beatVolume;
            musicSource.clip = clip;
            var sfxSource = runtimeRoot.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            var clock = new AudioMusicClock(musicSource);
            CharacterAsset playerCharacter = Characters[setup.Player.CharacterIndex];
            CharacterAsset cpuCharacter = Characters[setup.Cpu.CharacterIndex];
            StageCast cast = StageCast.For(playerCharacter.Outfit(setup.Player.OutfitIndex), playerCharacter.Id,
                cpuCharacter.Outfit(setup.Cpu.OutfitIndex), cpuCharacter.Id, Maps[setup.MapIndex], visuals);
            var stage = StageView.Build(runtimeRoot.transform, visuals, cast);
            var hud = new HudView(runtimeRoot.transform, visuals.uiFont);
            var random = cpuSeed != 0 ? new System.Random(cpuSeed) : new System.Random();
            var matchUseCase = new PlayMatchUseCase(settings, clock, random, setup.Difficulty);

            Controller = runtimeRoot.AddComponent<RoundController>();
            hud.ReplayButton.onClick.AddListener(Restart);
            hud.MenuButton.onClick.AddListener(ReturnToMenu);
            Controller.Initialize(matchUseCase, stage, runtimeRoot.transform, hud, new SfxPlayer(sfxSource), ResolveSounds(),
                autoPlay, settings.SecondsPerBeat, settings.FirstNoteTime);
            Controller.ConfigureFinalCinematics(cast.PlayerFinalGoalCinematic, cast.CpuFinalGoalCinematic, musicSource,
                CinematicPlayerFactory, cast.PlayerFinalGoalSoundTimes, cast.CpuFinalGoalSoundTimes);
            EnsureVolume();
            EnsureGamepadStatus().SetMenusShown(false);
            // Aucun élément d'interface ne garde le focus en jeu : les flèches et Espace vont au gameplay.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// Crée le réglage du volume au premier écran, puis le relit à chaque match (Rejouer). Il reste le dernier enfant :
        /// le canevas du HUD ou de l'écran de choix est trouvé en premier par GetComponentInChildren.
        /// </summary>
        void EnsureVolume()
        {
            if (Volume == null)
            {
                volumeStore ??= new PlayerPrefsVolumeStore();
                Volume = VolumeView.Create(transform, volumeStore, visuals.uiFont);
            }
            else
            {
                Volume.Reload();
            }
            Volume.transform.SetAsLastSibling();
        }

        GamepadStatusView EnsureGamepadStatus()
        {
            if (GamepadStatus == null) GamepadStatus = GamepadStatusView.Create(transform, visuals.uiFont);
            GamepadStatus.transform.SetAsLastSibling();
            return GamepadStatus;
        }

        AudioClip GetPlaceholderBeat(float bpm)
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
