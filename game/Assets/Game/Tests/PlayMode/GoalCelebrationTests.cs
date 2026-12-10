using System;
using System.Collections;
using System.Collections.Generic;
using Game.Domain;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Séquence du but (story #6) dans de vrais rounds joués par le joueur automatique : préparation du tir, ballon en courbe,
    /// une seule gerbe aux couleurs du buteur, +1 but exactement, célébration du gagnant, nettoyage au round suivant et au Rejouer.
    /// </summary>
    public class GoalCelebrationTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float TimeoutSeconds = 120f;
        /// <summary>Marge pour la cadence d'affichage.</summary>
        const float FrameTolerance = 0.15f;

        [SetUp]
        public void ResetTime()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator PlayerWinsRound_FullSequence_OneBurst_OneGoal_ThenCleanNextRound()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            var observation = new GoalObservation();
            yield return Observe(controller, observation);
            AssertSequence(controller, observation, playerWins: true);
            Assert.AreEqual(1, controller.Match.Match.Scoreboard.PlayerGoals, "Un but pour le joueur, compté par le Match.");
            Assert.AreEqual(0, controller.Match.Match.Scoreboard.CpuGoals);
            Assert.AreEqual(1, controller.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, controller.Hud.DisplayedCpuGoals);
            StringAssert.Contains("1 - 0", controller.Hud.ScoreboardText);

            yield return AssertCleanNextRound(controller, 1);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator CpuWinsRound_FullSequence_OneBurst_OneGoal_ThenCleanNextRound()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.MissEverything);
            RoundController controller = bootstrap.Controller;

            var observation = new GoalObservation();
            yield return Observe(controller, observation);
            AssertSequence(controller, observation, playerWins: false);
            Assert.AreEqual(0, controller.Match.Match.Scoreboard.PlayerGoals);
            Assert.AreEqual(1, controller.Match.Match.Scoreboard.CpuGoals, "Un but pour l'ordi, compté par le Match.");
            Assert.AreEqual(0, controller.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(1, controller.Hud.DisplayedCpuGoals);
            StringAssert.Contains("0 - 1", controller.Hud.ScoreboardText);

            yield return AssertCleanNextRound(controller, 1);
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator FinalGoal_KeepsFlashAndBigText_AddsOneBurst_ThenReplayResetsEverything()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            // L'ordi est Neymar (tenue sans cinématique de but final) : effet habituel du but décisif.
            bootstrap.Restart(AutoPlayMode.MissEverything, bootstrap.Catalog.CreateSetup("ronaldo", "neymar"));
            RoundController previous = bootstrap.Controller;

            yield return WaitUntil(() => previous.RoundsCompleted >= 1, "round 1");
            var observation = new GoalObservation();
            yield return Observe(previous, observation);
            AssertSequence(previous, observation, playerWins: false);
            Assert.IsTrue(observation.SawBigGoalText, "Le gros « BUT ! » du but final est conservé.");
            Assert.IsTrue(observation.SawScreenFlash, "Le flash du but final est conservé.");
            Assert.AreEqual(2, previous.Stage.GoalEffect.PlayCount, "Une gerbe par but : deux buts, deux gerbes.");
            yield return WaitUntil(() => previous.IsMatchComplete, "fin du match");
            StringAssert.Contains("0 - 2", previous.Hud.ScoreboardText);
            Assert.AreEqual(RoundOutcome.CpuWins, previous.Match.Match.Winner, "Le premier à 2 buts gagne.");
            var oldEffect = (GoalParticles)previous.Stage.GoalEffect;

            previous.Hud.ReplayButton.onClick.Invoke();
            yield return null;
            yield return null;

            RoundController current = bootstrap.Controller;
            Assert.AreNotSame(previous, current);
            Assert.IsTrue(oldEffect == null, "L'effet du match précédent est détruit avec lui.");
            Assert.AreEqual(0, current.Match.Match.Scoreboard.PlayerGoals);
            Assert.AreEqual(0, current.Match.Match.Scoreboard.CpuGoals);
            Assert.AreEqual(0, current.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, current.Hud.DisplayedCpuGoals);
            StringAssert.Contains("0 - 0", current.Hud.ScoreboardText);
            AssertNoEffect(current, 0, "après Rejouer");
            AssertBasePoses(current, "après Rejouer");
        }

        /// <summary>Ce que l'on relève à chaque frame, du début de la séquence du but à la fin du round.</summary>
        sealed class GoalObservation
        {
            public readonly List<GoalPhase> Phases = new List<GoalPhase>();
            public int GoalsBefore;
            public int DisplayedBefore;
            public int PlayCountBefore;
            public int PlayCountAfter;
            public GoalPhase PhaseWhenEffectPlayed = GoalPhase.None;
            public int MaxDisplayedGoals;
            public bool DisplayChangedBeforeCelebration;
            public bool TrackShownDuringSequence;
            public bool ScoreboardHidden;
            public float WindUpSeconds;
            public float WinnerXBeforeWindUp = float.NaN;
            public float WinnerXAfterWindUp = float.NaN;
            public float MaxLeanBackDegrees;
            public Vector3 ShotStart;
            public Vector3 ShotEnd;
            /// <summary>Position du ballon à la première frame de la célébration (il vient d'entrer).</summary>
            public Vector3 BallAtGoal = new Vector3(float.NaN, 0f, 0f);
            public float ShotMaxHeightAboveLine;
            public bool WinnerCelebrated;
            public bool LoserLeftBasePoseDuringCelebration;
            public bool WinnerJumped;
            public float EffectStart = -1f;
            public float EffectGoneAfter = -1f;
            public bool SawBigGoalText;
            public bool SawScreenFlash;
        }

        static IEnumerator Observe(RoundController controller, GoalObservation o)
        {
            int roundsBefore = controller.RoundsCompleted;
            yield return WaitUntil(() => controller.GoalPhase != GoalPhase.None, "début de la séquence du but");

            bool playerWins = controller.UseCase.Battle.Result.Outcome == RoundOutcome.PlayerWins;
            ActorRig winner = playerWins ? controller.Stage.Player : controller.Stage.Cpu;
            ActorRig loser = playerWins ? controller.Stage.Cpu : controller.Stage.Player;
            IGoalEffect effect = controller.Stage.GoalEffect;
            Scoreboard scoreboard = controller.Match.Match.Scoreboard;
            o.GoalsBefore = (playerWins ? scoreboard.PlayerGoals : scoreboard.CpuGoals) - 1;
            o.DisplayedBefore = playerWins ? controller.Hud.DisplayedPlayerGoals : controller.Hud.DisplayedCpuGoals;
            o.MaxDisplayedGoals = o.DisplayedBefore;
            o.PlayCountBefore = effect.PlayCount;
            float groundY = winner.Root.position.y;
            float windUpStart = -1f;
            var shot = new List<Vector3>();

            float start = Time.realtimeSinceStartup;
            while (controller.RoundsCompleted == roundsBefore)
            {
                if (Time.realtimeSinceStartup - start > TimeoutSeconds) Assert.Fail("Délai dépassé : séquence du but.");
                GoalPhase phase = controller.GoalPhase;
                if (phase != GoalPhase.None && (o.Phases.Count == 0 || o.Phases[o.Phases.Count - 1] != phase))
                {
                    if (phase == GoalPhase.WindUp)
                    {
                        windUpStart = Time.time;
                        o.WinnerXBeforeWindUp = winner.Root.position.x;
                    }
                    if (phase == GoalPhase.Shot && windUpStart >= 0f) o.WindUpSeconds = Time.time - windUpStart;
                    if (phase == GoalPhase.Celebration) o.BallAtGoal = controller.Stage.Ball.position;
                    o.Phases.Add(phase);
                }

                int displayed = playerWins ? controller.Hud.DisplayedPlayerGoals : controller.Hud.DisplayedCpuGoals;
                o.MaxDisplayedGoals = Mathf.Max(o.MaxDisplayedGoals, displayed);
                if (phase != GoalPhase.None && phase != GoalPhase.Celebration && displayed != o.DisplayedBefore)
                    o.DisplayChangedBeforeCelebration = true;
                if (phase != GoalPhase.None && controller.TrackVisible) o.TrackShownDuringSequence = true;
                if (!controller.Hud.ScoreboardRect.gameObject.activeInHierarchy) o.ScoreboardHidden = true;

                if (phase == GoalPhase.WindUp)
                {
                    // Buste penché en arrière : rotation dans le sens du regard (voir GoalSequence).
                    float lean = Mathf.DeltaAngle(0f, winner.Visual.localEulerAngles.z) * winner.Facing;
                    o.MaxLeanBackDegrees = Mathf.Max(o.MaxLeanBackDegrees, lean);
                    o.WinnerXAfterWindUp = winner.Root.position.x;
                }
                if (phase == GoalPhase.Shot) shot.Add(controller.Stage.Ball.position);
                if (phase == GoalPhase.Celebration)
                {
                    if (winner.Poses == null || winner.Poses.IsCelebrating) o.WinnerCelebrated = true;
                    if (loser.Poses != null && !loser.Poses.IsShowingBasePose) o.LoserLeftBasePoseDuringCelebration = true;
                    if (winner.Root.position.y > groundY + 0.2f) o.WinnerJumped = true;
                    if (controller.Hud.BigGoalText == "BUT !") o.SawBigGoalText = true;
                    if (controller.Hud.ScreenFlashAlpha > 0.3f) o.SawScreenFlash = true;
                }

                if (effect.PlayCount != o.PlayCountBefore && o.EffectStart < 0f)
                {
                    o.EffectStart = Time.realtimeSinceStartup;
                    o.PhaseWhenEffectPlayed = phase;
                }
                if (o.EffectStart >= 0f && o.EffectGoneAfter < 0f && !effect.IsVisible && Time.realtimeSinceStartup > o.EffectStart)
                    o.EffectGoneAfter = Time.realtimeSinceStartup - o.EffectStart;
                yield return null;
            }
            o.PlayCountAfter = effect.PlayCount;

            if (shot.Count >= 2)
            {
                o.ShotStart = shot[0];
                o.ShotEnd = shot[shot.Count - 1];
                foreach (Vector3 p in shot)
                {
                    float along = Mathf.InverseLerp(o.ShotStart.x, o.ShotEnd.x, p.x);
                    float lineY = Mathf.Lerp(o.ShotStart.y, o.ShotEnd.y, along);
                    o.ShotMaxHeightAboveLine = Mathf.Max(o.ShotMaxHeightAboveLine, p.y - lineY);
                }
            }
        }

        static void AssertSequence(RoundController controller, GoalObservation o, bool playerWins)
        {
            Assert.AreEqual(playerWins ? RoundOutcome.PlayerWins : RoundOutcome.CpuWins, controller.UseCase.Battle.Result.Outcome);
            CollectionAssert.AreEqual(new[]
            {
                GoalPhase.Approach, GoalPhase.Dribble, GoalPhase.Hook, GoalPhase.WindUp, GoalPhase.Shot, GoalPhase.Celebration,
            }, o.Phases, "Phases de la séquence dans l'ordre : " + string.Join(", ", o.Phases));

            // Préparation du tir visible : recul, buste en arrière, pause.
            Assert.GreaterOrEqual(o.WindUpSeconds, GoalSequence.WindUpSeconds + GoalSequence.WindUpHoldSeconds - FrameTolerance,
                "La préparation du tir dure assez pour être lue.");
            ActorRig winner = playerWins ? controller.Stage.Player : controller.Stage.Cpu;
            float backward = (o.WinnerXBeforeWindUp - o.WinnerXAfterWindUp) * winner.Facing;
            Assert.Greater(backward, 0.2f, "Le tireur recule d'un pas pour prendre son élan.");
            Assert.Greater(o.MaxLeanBackDegrees, 10f, "Le tireur arme sa jambe (buste penché en arrière).");

            // Trajet du ballon en courbe jusqu'à la cage du perdant.
            GoalView goal = playerWins ? controller.Stage.CpuGoal : controller.Stage.PlayerGoal;
            Assert.Greater(o.ShotMaxHeightAboveLine, GoalSequence.ShotArcHeight * 0.7f, "Le ballon suit une courbe, pas une ligne droite.");
            Assert.Less(Vector3.Distance(o.BallAtGoal, goal.Target.position), 0.3f, "Le tir finit dans la cage du perdant.");

            // Une seule gerbe, au moment où le ballon entre, aux couleurs du buteur, et brève.
            Assert.AreEqual(o.PlayCountBefore + 1, o.PlayCountAfter, "Une seule émission par but.");
            Assert.AreEqual(GoalPhase.Celebration, o.PhaseWhenEffectPlayed, "L'effet part quand le ballon entre dans la cage.");
            var particles = (GoalParticles)controller.Stage.GoalEffect;
            Color expected = playerWins ? GoalSequence.PlayerScorerColor : GoalSequence.CpuScorerColor;
            Assert.AreEqual(expected, particles.LastColor, "Couleur du buteur (cyan joueur, orange ordi).");
            Assert.Less(Vector3.Distance(particles.LastPosition, goal.Target.position), 0.01f, "Gerbe centrée dans la cage.");
            Assert.AreEqual(particles.Settings.burstCount, particles.LastBurstCount);
            Assert.Greater(o.EffectGoneAfter, 0f, "La gerbe a disparu avant la fin du round.");
            Assert.LessOrEqual(o.EffectGoneAfter, particles.Settings.effectDuration + FrameTolerance, "La gerbe reste brève.");

            // +1 but exactement, affiché au moment du but ; score et flèches.
            Assert.AreEqual(o.GoalsBefore + 1, o.MaxDisplayedGoals, "Le score affiché augmente d'un seul but.");
            Assert.AreEqual(o.DisplayedBefore, o.GoalsBefore, "Avant le but, l'affichage était au score précédent.");
            Assert.IsFalse(o.DisplayChangedBeforeCelebration, "Le tableau change au but, pas avant.");
            Assert.IsFalse(o.TrackShownDuringSequence, "Flèches cachées pendant la séquence.");
            Assert.IsFalse(o.ScoreboardHidden, "Le tableau des buts reste affiché.");

            // Célébration du gagnant ; le perdant reste en pose de base.
            Assert.IsTrue(o.WinnerCelebrated, "Le gagnant prend sa pose de célébration.");
            Assert.IsTrue(o.WinnerJumped, "Le gagnant saute pendant la célébration.");
            Assert.IsFalse(o.LoserLeftBasePoseDuringCelebration, "Le perdant reste en pose de base.");
        }

        /// <summary>Au début du round suivant : plus de particule, poses de base, ballon et rappeurs replacés.</summary>
        static IEnumerator AssertCleanNextRound(RoundController controller, int expectedPlayCount)
        {
            yield return WaitUntil(() => controller.UseCase.RoundNumber == 2, "début du round 2");
            AssertNoEffect(controller, expectedPlayCount, "au round suivant");
            AssertBasePoses(controller, "au round suivant");
            Assert.AreEqual(new Vector3(0f, StageView.BallRestY, 0f), controller.Stage.Ball.position, "Ballon au centre.");
            Assert.Less(controller.Stage.Player.Root.position.x, 0f);
            Assert.Greater(controller.Stage.Cpu.Root.position.x, 0f);
            Assert.AreEqual(Quaternion.identity, controller.Stage.Player.Visual.localRotation);
            Assert.AreEqual(Quaternion.identity, controller.Stage.Cpu.Visual.localRotation);
            Assert.AreEqual(GoalPhase.None, controller.GoalPhase);
        }

        static void AssertNoEffect(RoundController controller, int expectedPlayCount, string when)
        {
            var particles = (GoalParticles)controller.Stage.GoalEffect;
            Assert.IsFalse(particles.IsVisible, "Effet de but invisible " + when + ".");
            Assert.AreEqual(0, particles.AliveParticles, "Aucune particule vivante " + when + ".");
            Assert.AreEqual(expectedPlayCount, particles.PlayCount, "Nombre de gerbes " + when + ".");
        }

        static void AssertBasePoses(RoundController controller, string when)
        {
            foreach (ActorRig actor in new[] { controller.Stage.Player, controller.Stage.Cpu })
            {
                PoseSwitcher poses = actor.Poses;
                Assert.IsNotNull(poses, "Les prefabs Ronaldo et Messi portent un PoseSwitcher.");
                Assert.IsFalse(poses.IsCelebrating, "Plus de célébration " + when + ".");
                Assert.IsTrue(poses.IsShowingBasePose, "Pose de base " + when + ".");
                Assert.AreEqual(poses.BasePose, poses.CurrentSprite, "Sprite de base " + when + ".");
                Assert.AreEqual(Vector3.zero, actor.Visual.localPosition, "Pieds au sol " + when + ".");
            }
        }

        static IEnumerator LoadRound(Action<RoundBootstrap> found)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap, "RoundBootstrap introuvable dans " + ScenePath);
            found(bootstrap);
        }

        static IEnumerator WaitUntil(Func<bool> condition, string step)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > TimeoutSeconds)
                    Assert.Fail($"Délai dépassé ({TimeoutSeconds} s) en attendant : {step}.");
                yield return null;
            }
        }
    }
}
