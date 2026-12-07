using System;
using System.Collections;
using System.Collections.Generic;
using Game.Application;
using Game.Domain;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Boucle d'un round à l'écran : lit les entrées, transmet les appuis au cas d'usage
    /// et met à jour la piste, l'interface et les footballeurs. Ne décide d'aucune règle.
    /// </summary>
    public sealed class RoundController : MonoBehaviour
    {
        readonly List<Lane> pressedLanes = new List<Lane>();
        readonly KeyboardRoundInput keyboard = new KeyboardRoundInput();

        PlayRoundUseCase useCase;
        StageView stage;
        NoteTrackView track;
        HudView hud;
        SfxPlayer sfx;
        RoundSoundAssets sounds;
        AutoPlayMode autoPlay;
        double secondsPerBeat;
        double firstNoteTime;
        int autoPlayNextNote;
        int lastCountdown = int.MaxValue;
        float playerPunch;
        bool endingStarted;

        public PlayRoundUseCase UseCase => useCase;
        public HudView Hud => hud;
        public StageView Stage => stage;
        public AutoPlayMode AutoPlay => autoPlay;
        /// <summary>Vrai quand l'animation de but est terminée et le bouton Rejouer affiché.</summary>
        public bool IsSequenceComplete { get; private set; }

        public void Initialize(PlayRoundUseCase useCase, StageView stage, NoteTrackView track, HudView hud,
            SfxPlayer sfx, RoundSoundAssets sounds, AutoPlayMode autoPlay, double secondsPerBeat, double firstNoteTime)
        {
            this.useCase = useCase ?? throw new ArgumentNullException(nameof(useCase));
            this.stage = stage;
            this.track = track;
            this.hud = hud;
            this.sfx = sfx;
            this.sounds = sounds;
            this.autoPlay = autoPlay;
            this.secondsPerBeat = secondsPerBeat;
            this.firstNoteTime = firstNoteTime;
            hud.SetTarget(useCase.Round.CpuScore);
            hud.SetScoreboard(useCase.Scoreboard.PlayerGoals, useCase.Scoreboard.CpuGoals, false);
        }

        void Update()
        {
            if (useCase == null) return;
            float deltaTime = Time.deltaTime;
            double now = useCase.Now;

            foreach (int noteIndex in useCase.Update())
            {
                track.OnJudged(noteIndex, Judgement.Miss);
                hud.ShowJudgement(Judgement.Miss);
                sfx.Play(sounds.miss, 0.6f);
            }

            RapRound round = useCase.Round;
            if (round.Phase == RoundPhase.Rhythm)
            {
                UpdateCountdown(now);
                CollectPresses(now);
                foreach (Lane lane in pressedLanes) HandlePress(lane);
            }
            else if (round.Phase == RoundPhase.Qte)
            {
                track.SetVisible(false);
                hud.ShowQte((float)((round.Rules.QteEnd - now) / round.Rules.QteDuration));
                bool qtePressed = keyboard.QtePressed() || autoPlay == AutoPlayMode.PerfectPlayer;
                if (qtePressed && useCase.PressQte())
                {
                    hud.ShowBonus($"QTE réussi : +{round.Rules.Scoring.QteBonus} points !", new Color(1f, 0.85f, 0.2f));
                    sfx.Play(sounds.qteSuccess);
                }
            }

            if (round.Phase == RoundPhase.Finished && !endingStarted)
            {
                endingStarted = true;
                hud.HideQte();
                track.SetVisible(false);
                stage.Player.ResetPose();
                stage.Cpu.ResetPose();
                if (!round.QteSucceeded) hud.ShowBonus("QTE raté", new Color(0.8f, 0.8f, 0.8f));
                StartCoroutine(PlayEnding());
            }

            hud.SetPlayerPoints(round.PlayerScore);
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

            IReadOnlyList<Note> notes = useCase.Round.Notes;
            while (autoPlayNextNote < notes.Count && now >= notes[autoPlayNextNote].Time)
            {
                pressedLanes.Add(notes[autoPlayNextNote].Lane);
                autoPlayNextNote++;
            }
        }

        void HandlePress(Lane lane)
        {
            PressResult? press = useCase.Press(lane);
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
            var color = Color.white;
            if (beatsLeft > 3) hud.ShowCenterMessage("Prêt ?", color, (float)secondsPerBeat);
            else if (beatsLeft > 0) hud.ShowCenterMessage(beatsLeft.ToString(), color, (float)secondsPerBeat);
            else hud.ShowCenterMessage("Rappe !", new Color(1f, 0.85f, 0.2f), (float)secondsPerBeat);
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
            RoundResult result = useCase.Round.Result;
            bool playerWins = result.Outcome == RoundOutcome.PlayerWins;
            hud.ShowBanner(playerWins ? "Tu gagnes le round !" : "L'ordi gagne le round…",
                playerWins ? new Color(0.45f, 1f, 0.45f) : new Color(1f, 0.45f, 0.45f));
            yield return new WaitForSeconds(1.2f);
            hud.HideBanner();

            yield return GoalSequence.Play(stage, playerWins, sfx, sounds, hud,
                () => hud.SetScoreboard(useCase.Scoreboard.PlayerGoals, useCase.Scoreboard.CpuGoals, true));

            hud.ShowBanner($"{result.PlayerScore} points contre {result.CpuScore}", Color.white);
            hud.SetReplayVisible(true);
            IsSequenceComplete = true;
        }
    }
}
