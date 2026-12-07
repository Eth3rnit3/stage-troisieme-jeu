using System;
using System.Collections;
using System.Collections.Generic;
using Game.Application;
using Game.Domain;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Déroulé d'un match à l'écran : enchaîne les rounds, lit les entrées, transmet les appuis
    /// au round en cours et met à jour la piste, l'interface et les footballeurs. Ne décide d'aucune règle.
    /// </summary>
    public sealed class RoundController : MonoBehaviour
    {
        const double RoundStartDelaySeconds = 0.3;
        const float PauseBetweenRoundsSeconds = 1.5f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.2f);
        static readonly Color Win = new Color(0.45f, 1f, 0.45f);
        static readonly Color Lose = new Color(1f, 0.45f, 0.45f);

        readonly List<Lane> pressedLanes = new List<Lane>();
        readonly KeyboardRoundInput keyboard = new KeyboardRoundInput();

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
        bool endingStarted;

        public PlayMatchUseCase Match => match;
        /// <summary>Round en cours (ou dernier round joué).</summary>
        public PlayRoundUseCase UseCase => round;
        public HudView Hud => hud;
        public StageView Stage => stage;
        public AutoPlayMode AutoPlay => autoPlay;
        /// <summary>Nombre de rounds dont l'animation de but est terminée.</summary>
        public int RoundsCompleted { get; private set; }
        /// <summary>Vrai quand le match est terminé et le bouton Rejouer affiché.</summary>
        public bool IsMatchComplete { get; private set; }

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
            hud.SetScoreboard(match.Match.Scoreboard.PlayerGoals, match.Match.Scoreboard.CpuGoals, false);
            BeginRound();
        }

        /// <summary>Change le joueur automatique ; s'applique dès le round en cours (utilisé par les tests).</summary>
        public void SetAutoPlay(AutoPlayMode mode) => autoPlay = mode;

        void BeginRound()
        {
            track?.Destroy();
            round = match.StartNextRound(RoundStartDelaySeconds);
            track = new NoteTrackView(trackParent, round.Round.Notes);
            autoPlayNextNote = 0;
            lastCountdown = int.MaxValue;
            playerPunch = 0f;
            endingStarted = false;

            stage.ResetForRound();
            hud.HideQte();
            hud.HideBanner();
            hud.SetReplayVisible(false);
            hud.SetTarget(round.Round.CpuScore);
            hud.SetPlayerPoints(0);
        }

        void Update()
        {
            if (round == null) return;
            float deltaTime = Time.deltaTime;
            double now = round.Now;

            foreach (int noteIndex in round.Update())
            {
                track.OnJudged(noteIndex, Judgement.Miss);
                hud.ShowJudgement(Judgement.Miss);
                sfx.Play(sounds.miss, 0.6f);
            }

            RapRound rapRound = round.Round;
            if (rapRound.Phase == RoundPhase.Rhythm)
            {
                UpdateCountdown(now);
                CollectPresses(now);
                foreach (Lane lane in pressedLanes) HandlePress(lane);
            }
            else if (rapRound.Phase == RoundPhase.Qte)
            {
                track.SetVisible(false);
                hud.ShowQte((float)((rapRound.Rules.QteEnd - now) / rapRound.Rules.QteDuration));
                bool qtePressed = keyboard.QtePressed() || autoPlay == AutoPlayMode.PerfectPlayer;
                if (qtePressed && round.PressQte())
                {
                    hud.ShowBonus($"QTE réussi : +{rapRound.Rules.Scoring.QteBonus} points !", Gold);
                    sfx.Play(sounds.qteSuccess);
                }
            }

            if (rapRound.Phase == RoundPhase.Finished && !endingStarted)
            {
                endingStarted = true;
                hud.HideQte();
                track.SetVisible(false);
                stage.Player.ResetPose();
                stage.Cpu.ResetPose();
                if (!rapRound.QteSucceeded) hud.ShowBonus("QTE raté", new Color(0.8f, 0.8f, 0.8f));
                StartCoroutine(PlayEnding());
            }

            hud.SetPlayerPoints(rapRound.PlayerScore);
            if (!endingStarted)
            {
                track.Render(now, deltaTime);
                PulseActors(now, deltaTime);
            }
            hud.Tick(deltaTime);
        }

        void CollectPresses(double now)
        {
            pressedLanes.Clear();
            keyboard.CollectLanePresses(pressedLanes);
            if (autoPlay != AutoPlayMode.PerfectPlayer) return;

            IReadOnlyList<Note> notes = round.Round.Notes;
            while (autoPlayNextNote < notes.Count && now >= notes[autoPlayNextNote].Time)
            {
                pressedLanes.Add(notes[autoPlayNextNote].Lane);
                autoPlayNextNote++;
            }
        }

        void HandlePress(Lane lane)
        {
            PressResult? press = round.Press(lane);
            if (!press.HasValue) return;
            PressResult result = press.Value;

            if (result.ConsumedNote) track.OnJudged(result.NoteIndex, result.Judgement);
            track.Flash(lane, result.Judgement);
            hud.ShowJudgement(result.Judgement);
            switch (result.Judgement)
            {
                case Judgement.Perfect: sfx.Play(sounds.perfect, 0.7f); playerPunch = 1f; break;
                case Judgement.Ok: sfx.Play(sounds.ok, 0.6f); playerPunch = 0.6f; break;
                default: sfx.Play(sounds.miss, 0.6f); break;
            }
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
            else hud.ShowCenterMessage("Rappe !", Gold, duration);
        }

        string RoundLabel()
        {
            var state = match.Match;
            bool decider = state.Scoreboard.PlayerGoals == state.GoalsToWin - 1 && state.Scoreboard.CpuGoals == state.GoalsToWin - 1;
            return decider ? $"Round {round.RoundNumber} : décisif !" : $"Round {round.RoundNumber}";
        }

        /// <summary>Les deux rappeurs bougent la tête sur le beat ; le joueur « punch » quand il touche une note.</summary>
        void PulseActors(double now, float deltaTime)
        {
            if (double.IsInfinity(now) || secondsPerBeat <= 0) return;
            double beats = now / secondsPerBeat;
            float phase = (float)(beats - Math.Floor(beats));
            float beatPulse = now >= 0 ? (1f - phase) * (1f - phase) * 0.05f : 0f;
            playerPunch = Mathf.Max(0f, playerPunch - deltaTime * 5f);
            ApplyPulse(stage.Player, beatPulse + playerPunch * 0.08f);
            ApplyPulse(stage.Cpu, beatPulse);
        }

        static void ApplyPulse(ActorRig actor, float amount) =>
            actor.Visual.localScale = new Vector3(actor.Facing * (1f - amount * 0.5f), 1f + amount, 1f);

        IEnumerator PlayEnding()
        {
            RoundResult result = round.Round.Result;
            bool playerWins = result.Outcome == RoundOutcome.PlayerWins;
            hud.ShowBanner(playerWins ? "Tu gagnes le round !" : "L'ordi gagne le round…", playerWins ? Win : Lose);
            yield return new WaitForSeconds(1.2f);
            hud.HideBanner();

            Scoreboard scoreboard = match.Match.Scoreboard;
            yield return GoalSequence.Play(stage, playerWins, sfx, sounds, hud,
                () => hud.SetScoreboard(scoreboard.PlayerGoals, scoreboard.CpuGoals, true));
            RoundsCompleted++;

            if (match.Match.IsOver)
            {
                bool playerWinsMatch = match.Match.Winner == RoundOutcome.PlayerWins;
                string score = $"{scoreboard.PlayerGoals} – {scoreboard.CpuGoals}";
                hud.ShowBanner(playerWinsMatch ? $"Tu gagnes le match {score} !" : $"L'ordi gagne le match {score}…",
                    playerWinsMatch ? Win : Lose);
                hud.SetReplayVisible(true);
                IsMatchComplete = true;
                yield break;
            }

            hud.ShowBanner($"{result.PlayerScore} points contre {result.CpuScore}", Color.white);
            yield return new WaitForSeconds(PauseBetweenRoundsSeconds);
            BeginRound();
        }
    }
}
