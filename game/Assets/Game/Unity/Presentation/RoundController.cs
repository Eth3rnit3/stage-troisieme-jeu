using System;
using System.Collections;
using System.Collections.Generic;
using Game.Application;
using Game.Domain;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Déroulé d'un match à l'écran, en tour par tour : dans chaque round le joueur rappe, puis l'ordinateur
    /// rappe le même motif (ses appuis prévus sont rejoués en temps réel). Lit les entrées pendant le tour
    /// du joueur, cadre le rappeur actif et met à jour la piste, l'interface et les footballeurs.
    /// Ne décide d'aucune règle.
    /// </summary>
    public sealed class RoundController : MonoBehaviour
    {
        const double RoundStartDelaySeconds = 0.3;
        const float PauseBetweenRoundsSeconds = 1.5f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.2f);
        static readonly Color Win = new Color(0.45f, 1f, 0.45f);
        static readonly Color Lose = new Color(1f, 0.45f, 0.45f);
        static readonly Color CpuColor = new Color(1f, 0.55f, 0.3f);

        readonly List<Lane> pressedLanes = new List<Lane>();
        /// <summary>
        /// Délai (temps réel) avant que l'écran de fin accepte Rejouer / Menu au clavier ou à la manette : l'appui qui a
        /// passé la cinématique, ou une Croix martelée pendant le but, ne relance pas le match par accident.
        /// </summary>
        public const float ResultInputDelaySeconds = 0.5f;

        PlayMatchUseCase match;
        PlayRoundUseCase round;
        StageView stage;
        NoteTrackView track;
        Transform trackParent;
        HudView hud;
        SfxPlayer sfx;
        RoundSoundAssets sounds;
        AutoPlayMode autoPlay;
        double secondsPerBeat;
        double firstNoteTime;
        int autoPlayNextNote;
        int lastCountdown;
        float playerPunch;
        float cpuPunch;
        bool endingStarted;
        bool turnBannerVisible;
        Side shownSide;
        FinalGoalDirector finalGoal;
        TurnCamera turnCamera;
        Camera worldCamera;
        string playerCinematicFile;
        string cpuCinematicFile;
        Vector2 playerCinematicSounds = new Vector2((float)FinalGoalCinematic.KickSeconds, (float)FinalGoalCinematic.ImpactSeconds);
        Vector2 cpuCinematicSounds = new Vector2((float)FinalGoalCinematic.KickSeconds, (float)FinalGoalCinematic.ImpactSeconds);
        AudioSource music;
        Func<Transform, ICinematicPlayer> cinematicPlayerFactory;
        FinalGoalCinematic finalCinematic;

        public PlayMatchUseCase Match => match;
        /// <summary>Round en cours (ou dernier round joué).</summary>
        public PlayRoundUseCase UseCase => round;
        public HudView Hud => hud;
        public StageView Stage => stage;
        /// <summary>Piste de notes du tour en cours.</summary>
        public NoteTrackView Track => track;
        public AutoPlayMode AutoPlay => autoPlay;
        /// <summary>Rappeur dont c'est le tour dans le round en cours.</summary>
        public Side ActiveSide => round != null ? round.ActiveSide : Side.Player;
        /// <summary>Nombre de rounds dont l'animation de but est terminée.</summary>
        public int RoundsCompleted { get; private set; }
        /// <summary>Vrai quand le match est terminé et le bouton Rejouer affiché.</summary>
        public bool IsMatchComplete { get; private set; }
        float resultShownAt;
        /// <summary>Vrai pendant le ralenti du but décisif.</summary>
        public bool InFinalSlowMotion => finalGoal != null && finalGoal.InSlowMotion;
        /// <summary>Phase de la séquence du but en cours (None hors séquence).</summary>
        public GoalPhase GoalPhase { get; private set; }
        /// <summary>Cinématique du but final en cours ou jouée (null si le buteur n'en a pas).</summary>
        public FinalGoalCinematic FinalCinematic => finalCinematic;
        /// <summary>Piste de notes du tour en cours affichée (false pendant la séquence du but).</summary>
        public bool TrackVisible => track != null && track.Visible;

        public void Initialize(PlayMatchUseCase match, StageView stage, Transform trackParent, HudView hud,
            SfxPlayer sfx, RoundSoundAssets sounds, AutoPlayMode autoPlay, double secondsPerBeat, double firstNoteTime)
        {
            this.match = match ?? throw new ArgumentNullException(nameof(match));
            this.stage = stage;
            this.trackParent = trackParent;
            this.hud = hud;
            this.sfx = sfx;
            this.sounds = sounds;
            this.autoPlay = autoPlay;
            this.secondsPerBeat = secondsPerBeat;
            this.firstNoteTime = firstNoteTime;
            // Time.fixedDeltaTime est lu ici, quand le temps est encore normal (la séquence précédente l'a remis).
            finalGoal = new FinalGoalDirector(trackParent, hud, Time.fixedDeltaTime);
            worldCamera = Camera.main;
            turnCamera = new TurnCamera(worldCamera != null ? worldCamera.GetComponent<CameraFitter>() : null)
            {
                TrackHalfWidth = NoteTrackView.HalfWidth(match.Difficulty),
            };
            hud.SetScoreboard(match.Match.Scoreboard.PlayerGoals, match.Match.Scoreboard.CpuGoals, false);
            BeginRound();
        }

        /// <summary>
        /// Cinématiques de but final des tenues (fichiers de StreamingAssets, null = aucune), musique à baisser pendant la lecture
        /// et fabrique du lecteur (null = <see cref="VideoCinematicPlayer"/> ; les tests injectent un faux lecteur).
        /// <paramref name="playerSounds"/> et <paramref name="cpuSounds"/> : instants (s) de la frappe (x) et du filet (y)
        /// dans chaque vidéo, pour les bruitages (null = ceux de CR7 2017).
        /// </summary>
        public void ConfigureFinalCinematics(string playerFile, string cpuFile, AudioSource music,
            Func<Transform, ICinematicPlayer> playerFactory = null, Vector2? playerSounds = null, Vector2? cpuSounds = null)
        {
            playerCinematicFile = string.IsNullOrWhiteSpace(playerFile) ? null : playerFile;
            cpuCinematicFile = string.IsNullOrWhiteSpace(cpuFile) ? null : cpuFile;
            this.music = music;
            cinematicPlayerFactory = playerFactory;
            if (playerSounds.HasValue) playerCinematicSounds = playerSounds.Value;
            if (cpuSounds.HasValue) cpuCinematicSounds = cpuSounds.Value;
        }

        /// <summary>Change le joueur automatique ; s'applique dès le round en cours (utilisé par les tests).</summary>
        public void SetAutoPlay(AutoPlayMode mode) => autoPlay = mode;

        void BeginRound()
        {
            round = match.StartNextRound(RoundStartDelaySeconds);
            endingStarted = false;
            stage.ResetForRound();
            hud.HideMatchResult();
            hud.SetPlayerPoints(0);
            hud.SetCpuPoints(0);
            BeginTurn(Side.Player);
        }

        /// <summary>Piste neuve, décompte et cadrage pour le rappeur <paramref name="side"/>.</summary>
        void BeginTurn(Side side)
        {
            shownSide = side;
            track?.Destroy();
            track = new NoteTrackView(trackParent, round.Notes,
                side == Side.Player ? NoteTrackView.PlayerNoteColor : NoteTrackView.CpuNoteColor, match.Difficulty, hud.Font);
            autoPlayNextNote = 0;
            lastCountdown = int.MaxValue;
            playerPunch = cpuPunch = 0f;
            stage.Player.ResetPose();
            stage.Cpu.ResetPose();
            hud.HideQte();
            hud.SetActiveSide(side == Side.Player);
            // Sur deux lignes pour l'ordi : le bandeau tient entre la piste et le bord droit, même pendant le recadrage.
            hud.ShowTurnBanner(side == Side.Player ? "À toi !" : "Au tour\nde l'ordi", side == Side.Player ? Gold : CpuColor,
                side == Side.Player);
            turnBannerVisible = true;
            turnCamera.Focus(ActorOf(side).Root, false);
            track.SetX(turnCamera.TrackX);
            PlaceTurnBanner();
        }

        /// <summary>Le bandeau de tour se place à côté de la piste telle qu'elle est à l'écran.</summary>
        void PlaceTurnBanner()
        {
            if (turnBannerVisible && worldCamera != null) hud.PlaceTurnBanner(track.ScreenRect(worldCamera));
        }

        ActorRig ActorOf(Side side) => side == Side.Player ? stage.Player : stage.Cpu;

        void Update()
        {
            if (round == null) return;
            float deltaTime = Time.deltaTime;

            // Appuis de l'ordinateur à l'instant prévu par son plan, avant d'avancer le tour.
            foreach (PressResult result in round.PlayDueCpuPresses())
                if (result.ConsumedNote) ShowPress(round.Notes[result.NoteIndex].Lane, result, Side.Cpu);

            foreach (int noteIndex in round.Update())
            {
                track.OnJudged(noteIndex, Judgement.Miss);
                hud.ShowJudgement(Judgement.Miss);
                sfx.Play(sounds.miss, 0.6f);
            }

            // Rappeur qui vient de réussir son QTE : sa pose de réussite est affichée en fin de frame,
            // après les remises à la pose de base du changement de tour et de la fin du round.
            Side? qteSucceededBy = null;
            if (round.PlayDueCpuQte())
            {
                qteSucceededBy = Side.Cpu;
                hud.ShowBonus($"QTE de l'ordi réussi : +{round.Rules.Scoring.QteBonus} points", CpuColor);
                sfx.Play(sounds.qteSuccess);
            }

            double now = round.Now;
            RapTurn turn = round.CurrentTurn;
            bool playerTurn = round.Phase == BattlePhase.PlayerTurn;
            if (turn.Phase == TurnPhase.Rhythm)
            {
                UpdateCountdown(now);
                if (turnBannerVisible && now >= firstNoteTime)
                {
                    hud.HideBanner();
                    turnBannerVisible = false;
                }
                if (playerTurn)
                {
                    CollectPresses(now);
                    foreach (Lane lane in pressedLanes) HandlePress(lane);
                }
            }
            else if (turn.Phase == TurnPhase.Qte)
            {
                track.SetVisible(false);
                hud.ShowQte((float)((round.Rules.QteEnd - now) / round.Rules.QteDuration));
                // Espace ou Croix (GameControls) : le même cas d'usage PressQte, donc le même bonus, quel que soit le périphérique.
                // Lu seulement pendant la phase QTE : en Difficile, la même Croix sert de Passe pendant la phase de rythme.
                bool qtePressed = playerTurn && (GameControls.Pressed(GameAction.Qte) || autoPlay == AutoPlayMode.PerfectPlayer);
                if (qtePressed && round.PressQte())
                {
                    qteSucceededBy = Side.Player;
                    hud.ShowBonus($"QTE réussi : +{round.Rules.Scoring.QteBonus} points !", Gold);
                    sfx.Play(sounds.qteSuccess);
                }
            }

            // Fin du tour du joueur : la main passe à l'ordinateur.
            if (round.ActiveSide != shownSide)
            {
                if (!round.Battle.PlayerTurn.QteSucceeded) hud.ShowBonus("QTE raté", new Color(0.8f, 0.8f, 0.8f));
                BeginTurn(round.ActiveSide);
            }

            if (round.Phase == BattlePhase.Finished && !endingStarted)
            {
                endingStarted = true;
                hud.HideQte();
                track.SetVisible(false);
                stage.Player.ResetPose();
                stage.Cpu.ResetPose();
                if (!round.Battle.CpuTurn.QteSucceeded) hud.ShowBonus("QTE de l'ordi raté", new Color(0.8f, 0.8f, 0.8f));
                turnCamera.Release();
                StartCoroutine(PlayEnding());
            }

            if (qteSucceededBy.HasValue) ShowSuccessPose(qteSucceededBy.Value);

            hud.SetPlayerPoints(round.Battle.PlayerTurn.Score);
            hud.SetCpuPoints(round.Battle.CpuTurn.Score);
            if (!endingStarted)
            {
                track.Render(round.Now, deltaTime);
                PulseActors(round.Now, deltaTime);
            }
            // Temps réel : l'interface et les mouvements de caméra ne subissent pas le ralenti.
            float unscaledDeltaTime = Time.unscaledDeltaTime;
            turnCamera.Tick(unscaledDeltaTime);
            if (!endingStarted) track.SetX(turnCamera.TrackX);
            // Après le cadrage de la frame : le bandeau de tour suit la piste à l'écran.
            PlaceTurnBanner();
            finalGoal.Tick(unscaledDeltaTime);
            hud.Tick(unscaledDeltaTime);
            // En dernier : Rejouer ou Menu reconstruisent la scène.
            if (IsMatchComplete) ReadResultScreenInput();
        }

        /// <summary>
        /// Écran de fin : Rejouer (Entrée / Croix) ou Menu (Échap / Rond), par le même chemin qu'un clic sur le bouton.
        /// Rien n'est lu pendant <see cref="ResultInputDelaySeconds"/> après l'apparition de l'écran (ni à sa frame d'apparition).
        /// </summary>
        void ReadResultScreenInput()
        {
            if (!hud.ReplayVisible || Time.unscaledTime - resultShownAt < ResultInputDelaySeconds) return;
            if (GameControls.Pressed(GameAction.Replay)) hud.ReplayButton.onClick.Invoke();
            else if (GameControls.Pressed(GameAction.ToMenu)) hud.MenuButton.onClick.Invoke();
        }

        /// <summary>Rejouer, changement de scène ou sortie du mode Play : le temps et la caméra redeviennent normaux.</summary>
        void OnDisable()
        {
            turnCamera?.Restore();
            finalGoal?.Restore();
            finalCinematic?.Dispose();
        }

        void CollectPresses(double now)
        {
            pressedLanes.Clear();
            // Flèches ou croix directionnelle, et en Difficile A/E ou Croix/Rond (GameControls) → action logique (Lane)
            // → PlayRoundUseCase.Press : même jugement pour tous les périphériques et les six actions.
            // Appelé seulement pendant la phase de rythme : Croix y est Passe, pendant la phase QTE elle est le QTE.
            GameControls.CollectLanePresses(pressedLanes, match.Difficulty);
            if (autoPlay != AutoPlayMode.PerfectPlayer) return;

            IReadOnlyList<Note> notes = round.Notes;
            while (autoPlayNextNote < notes.Count && now >= notes[autoPlayNextNote].Time)
            {
                pressedLanes.Add(notes[autoPlayNextNote].Lane);
                autoPlayNextNote++;
            }
        }

        void HandlePress(Lane lane)
        {
            PressResult? press = round.Press(lane);
            if (press.HasValue) ShowPress(lane, press.Value, Side.Player);
        }

        void ShowPress(Lane lane, PressResult result, Side side)
        {
            if (result.ConsumedNote) track.OnJudged(result.NoteIndex, result.Judgement);
            track.Flash(lane, result.Judgement);
            hud.ShowJudgement(result.Judgement);
            float punch = 0f;
            switch (result.Judgement)
            {
                case Judgement.Perfect:
                    sfx.Play(sounds.perfect, 0.7f);
                    punch = 1f;
                    // Nouvelle pose au hasard pour le rappeur dont c'est le tour ; ResetPose remet la pose de base.
                    PoseSwitcher poses = ActorOf(side).Poses;
                    if (poses != null) poses.ShowRandomPose();
                    break;
                case Judgement.Ok: sfx.Play(sounds.ok, 0.6f); punch = 0.6f; break;
                default: sfx.Play(sounds.miss, 0.6f); break;
            }
            if (side == Side.Player) playerPunch = Mathf.Max(playerPunch, punch);
            else cpuPunch = Mathf.Max(cpuPunch, punch);
        }

        /// <summary>
        /// Pose de réussite du rappeur qui a réussi son QTE (pur affichage : points et résultat sont déjà décidés).
        /// Elle se termine seule ; le tour suivant, la séquence du but et Rejouer remettent la pose de base.
        /// </summary>
        void ShowSuccessPose(Side side)
        {
            PoseSwitcher poses = ActorOf(side).Poses;
            if (poses != null) poses.ShowSuccessPose();
        }

        void UpdateCountdown(double now)
        {
            if (double.IsInfinity(now) || now >= firstNoteTime + secondsPerBeat) return;
            int beatsLeft = now >= firstNoteTime ? 0 : (int)Math.Ceiling((firstNoteTime - now) / secondsPerBeat);
            if (beatsLeft == lastCountdown) return;
            lastCountdown = beatsLeft;
            float duration = (float)secondsPerBeat;
            if (beatsLeft > 3) hud.ShowCenterMessage(RoundLabel(), Gold, duration);
            else if (beatsLeft > 0) hud.ShowCenterMessage(beatsLeft.ToString(), Color.white, duration);
            else hud.ShowCenterMessage(round.ActiveSide == Side.Player ? "Rappe !" : "L'ordi rappe !", Gold, duration);
        }

        string RoundLabel()
        {
            var state = match.Match;
            bool decider = state.Scoreboard.PlayerGoals == state.GoalsToWin - 1 && state.Scoreboard.CpuGoals == state.GoalsToWin - 1;
            return decider ? $"Round {round.RoundNumber} : décisif !" : $"Round {round.RoundNumber}";
        }

        /// <summary>Les deux rappeurs bougent la tête sur le beat ; celui dont c'est le tour « punch » sur ses appuis.</summary>
        void PulseActors(double now, float deltaTime)
        {
            if (double.IsInfinity(now) || secondsPerBeat <= 0) return;
            // Phase mesurée depuis la première flèche (toujours sur un temps) : tient compte du décalage du morceau.
            double beats = (now - firstNoteTime) / secondsPerBeat;
            float phase = (float)(beats - Math.Floor(beats));
            float beatPulse = now >= 0 ? (1f - phase) * (1f - phase) * 0.05f : 0f;
            playerPunch = Mathf.Max(0f, playerPunch - deltaTime * 5f);
            cpuPunch = Mathf.Max(0f, cpuPunch - deltaTime * 5f);
            ApplyPulse(stage.Player, beatPulse + playerPunch * 0.08f);
            ApplyPulse(stage.Cpu, beatPulse + cpuPunch * 0.08f);
        }

        static void ApplyPulse(ActorRig actor, float amount) =>
            actor.Visual.localScale = new Vector3(actor.VisualScaleX * (1f - amount * 0.5f), 1f + amount, 1f);

        IEnumerator PlayEnding()
        {
            RoundResult result = round.Battle.Result;
            bool playerWins = result.Outcome == RoundOutcome.PlayerWins;
            // But décisif d'une tenue qui a une cinématique : chargement dès maintenant, pendant le bandeau et l'approche.
            string cinematicFile = playerWins ? playerCinematicFile : cpuCinematicFile;
            if (match.Match.IsOver && cinematicFile != null)
            {
                finalCinematic?.Dispose();
                ICinematicPlayer player = cinematicPlayerFactory != null
                    ? cinematicPlayerFactory(trackParent)
                    : VideoCinematicPlayer.Create(trackParent);
                Vector2 soundTimes = playerWins ? playerCinematicSounds : cpuCinematicSounds;
                finalCinematic = new FinalGoalCinematic(trackParent, player, music, soundTimes.x, soundTimes.y);
                finalCinematic.Prepare(FinalGoalCinematic.UrlFor(cinematicFile));
            }
            hud.ShowBanner(playerWins ? "Tu gagnes le round !" : "L'ordi gagne le round…", playerWins ? Win : Lose);
            yield return new WaitForSeconds(1.2f);
            hud.HideBanner();
            // Le cadrage du tour rend la main avant le crochet, le tir et le but.
            while (!turnCamera.Released) yield return null;

            Scoreboard scoreboard = match.Match.Scoreboard;
            bool decisive = match.Match.IsOver;
            try
            {
                yield return GoalSequence.Play(stage, playerWins, sfx, sounds, hud, () =>
                {
                    hud.SetScoreboard(scoreboard.PlayerGoals, scoreboard.CpuGoals, true);
                    if (decisive) hud.FlashScoreboard(playerWins);
                }, decisive ? finalGoal : null, phase => GoalPhase = phase, decisive ? finalCinematic : null);
                // Laisse le dézoom se terminer avant d'afficher le résultat du match.
                while (decisive && !finalGoal.Finished) yield return null;
            }
            finally
            {
                GoalPhase = GoalPhase.None;
                if (decisive) finalGoal.Restore();
                // Lecteur et RenderTexture libérés tout de suite (la cinématique reste consultable par les tests).
                finalCinematic?.Dispose();
            }
            RoundsCompleted++;

            if (decisive)
            {
                bool playerWinsMatch = match.Match.Winner == RoundOutcome.PlayerWins;
                hud.ShowMatchResult(playerWinsMatch, scoreboard.PlayerGoals, scoreboard.CpuGoals);
                resultShownAt = Time.unscaledTime;
                IsMatchComplete = true;
                yield break;
            }

            hud.ShowBanner($"Toi {result.PlayerScore} points – Ordi {result.CpuScore} points", Color.white);
            yield return new WaitForSeconds(PauseBetweenRoundsSeconds);
            BeginRound();
        }
    }
}
