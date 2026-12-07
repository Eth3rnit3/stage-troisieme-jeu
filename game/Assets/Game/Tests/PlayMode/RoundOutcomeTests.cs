using System;
using System.Collections;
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
    /// Joue de vrais matchs dans la scène Round, avec le joueur automatique, et vérifie les issues possibles.
    /// Chaque round dure environ 20 s (le beat est joué en temps réel).
    /// </summary>
    public class RoundOutcomeTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float RoundTimeoutSeconds = 60f;

        [UnityTest, Timeout(180000)]
        public IEnumerator PerfectPlayer_WinsMatchTwoZero()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.RoundsCompleted >= 1, "round 1");
            Assert.AreEqual(1, controller.Hud.DisplayedPlayerGoals);
            StringAssert.Contains("1 – 0", controller.Hud.ScoreboardText);
            Assert.IsFalse(controller.Hud.ReplayVisible, "Le match continue après 1 – 0.");

            yield return WaitUntil(() => controller.IsMatchComplete, "fin du match");
            Assert.AreEqual(RoundOutcome.PlayerWins, controller.Match.Match.Winner);
            Assert.AreEqual(2, controller.RoundsCompleted);
            Assert.IsTrue(controller.UseCase.Round.QteSucceeded, "Le QTE aurait dû être réussi.");
            Assert.AreEqual(2, controller.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, controller.Hud.DisplayedCpuGoals);
            StringAssert.Contains("2 – 0", controller.Hud.ScoreboardText);
            Assert.IsTrue(controller.Hud.ReplayVisible, "Le bouton Rejouer doit être affiché.");
            AssertBallInGoal(controller.Stage.Ball, controller.Stage.CpuGoal);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PlayerMissingEverything_LosesMatchZeroTwo()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.MissEverything);
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.IsMatchComplete, "fin du match");
            Assert.AreEqual(RoundOutcome.CpuWins, controller.Match.Match.Winner);
            Assert.AreEqual(2, controller.RoundsCompleted);
            Assert.AreEqual(0, controller.UseCase.Round.PlayerScore);
            StringAssert.Contains("0 – 2", controller.Hud.ScoreboardText);
            Assert.IsTrue(controller.Hud.ReplayVisible, "Le bouton Rejouer doit être affiché.");
            AssertBallInGoal(controller.Stage.Ball, controller.Stage.PlayerGoal);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator OneAll_DecidingRoundWonByPlayer_TwoOne()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.RoundsCompleted >= 1, "round 1");
            controller.SetAutoPlay(AutoPlayMode.MissEverything);
            yield return WaitUntil(() => controller.RoundsCompleted >= 2, "round 2");
            StringAssert.Contains("1 – 1", controller.Hud.ScoreboardText);
            Assert.IsFalse(controller.Match.Match.IsOver, "À 1 – 1, un round décisif doit être joué.");

            controller.SetAutoPlay(AutoPlayMode.PerfectPlayer);
            yield return WaitUntil(() => controller.IsMatchComplete, "round 3");
            Assert.AreEqual(3, controller.RoundsCompleted);
            Assert.AreEqual(3, controller.UseCase.RoundNumber);
            Assert.AreEqual(RoundOutcome.PlayerWins, controller.Match.Match.Winner);
            StringAssert.Contains("2 – 1", controller.Hud.ScoreboardText);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ReplayButton_StartsANewMatchAtZeroZero()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.MissEverything);
            RoundController previous = bootstrap.Controller;
            yield return WaitUntil(() => previous.IsMatchComplete, "fin du match");

            previous.Hud.ReplayButton.onClick.Invoke();
            yield return null;

            RoundController current = bootstrap.Controller;
            Assert.AreNotSame(previous, current);
            Assert.AreEqual(1, current.UseCase.RoundNumber);
            Assert.AreEqual(RoundPhase.Rhythm, current.UseCase.Round.Phase);
            Assert.AreEqual(0, current.UseCase.Round.PlayerScore);
            Assert.AreEqual(0, current.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, current.Hud.DisplayedCpuGoals);
            Assert.IsFalse(current.Hud.ReplayVisible);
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

        /// <summary>Attend une condition, avec un délai maximal d'un round complet.</summary>
        static IEnumerator WaitUntil(Func<bool> condition, string step)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > RoundTimeoutSeconds)
                    Assert.Fail($"Délai dépassé ({RoundTimeoutSeconds} s) en attendant : {step}.");
                yield return null;
            }
        }

        static void AssertBallInGoal(Transform ball, GoalView goal)
        {
            float distance = Mathf.Abs(ball.position.x - goal.Target.position.x);
            Assert.Less(distance, 0.5f, "Le ballon devrait finir dans le but du perdant.");
        }
    }
}
