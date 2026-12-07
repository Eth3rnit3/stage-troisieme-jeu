using System.Collections;
using Game.Domain;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Joue un round complet dans la vraie scène, avec le joueur automatique, et vérifie les deux issues.
    /// Chaque test dure environ 20 s (le beat est joué en temps réel).
    /// </summary>
    public class RoundOutcomeTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float TimeoutSeconds = 60f;

        [UnityTest, Timeout(120000)]
        public IEnumerator PerfectPlayer_WinsRound_AndScoreboardShowsOneZero()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            yield return WaitForEnding(bootstrap.Controller);

            RoundController controller = bootstrap.Controller;
            RoundResult result = controller.UseCase.Round.Result;
            Assert.AreEqual(RoundOutcome.PlayerWins, result.Outcome);
            Assert.IsTrue(controller.UseCase.Round.QteSucceeded, "Le QTE aurait dû être réussi.");
            Assert.Greater(result.PlayerScore, result.CpuScore);
            Assert.AreEqual(1, controller.UseCase.Scoreboard.PlayerGoals);
            Assert.AreEqual(0, controller.UseCase.Scoreboard.CpuGoals);
            Assert.AreEqual(1, controller.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, controller.Hud.DisplayedCpuGoals);
            StringAssert.Contains("1 – 0", controller.Hud.ScoreboardText);
            Assert.IsTrue(controller.Hud.ReplayVisible, "Le bouton Rejouer doit être affiché.");
            AssertBallInGoal(controller.Stage.Ball, controller.Stage.CpuGoal);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PlayerMissingEverything_LosesRound_AndScoreboardShowsZeroOne()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.MissEverything);
            yield return WaitForEnding(bootstrap.Controller);

            RoundController controller = bootstrap.Controller;
            RoundResult result = controller.UseCase.Round.Result;
            Assert.AreEqual(RoundOutcome.CpuWins, result.Outcome);
            Assert.AreEqual(0, result.PlayerScore);
            Assert.IsFalse(controller.UseCase.Round.QteSucceeded);
            Assert.AreEqual(0, controller.UseCase.Scoreboard.PlayerGoals);
            Assert.AreEqual(1, controller.UseCase.Scoreboard.CpuGoals);
            StringAssert.Contains("0 – 1", controller.Hud.ScoreboardText);
            Assert.IsTrue(controller.Hud.ReplayVisible, "Le bouton Rejouer doit être affiché.");
            AssertBallInGoal(controller.Stage.Ball, controller.Stage.PlayerGoal);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ReplayButton_StartsANewRoundAtZeroZero()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.MissEverything);
            yield return WaitForEnding(bootstrap.Controller);
            RoundController previous = bootstrap.Controller;

            previous.Hud.ReplayButton.onClick.Invoke();
            yield return null;

            RoundController current = bootstrap.Controller;
            Assert.AreNotSame(previous, current);
            Assert.AreEqual(RoundPhase.Rhythm, current.UseCase.Round.Phase);
            Assert.AreEqual(0, current.UseCase.Round.PlayerScore);
            Assert.AreEqual(0, current.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, current.Hud.DisplayedCpuGoals);
            Assert.IsFalse(current.Hud.ReplayVisible);
        }

        static IEnumerator LoadRound(System.Action<RoundBootstrap> found)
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

        static IEnumerator WaitForEnding(RoundController controller)
        {
            float start = Time.realtimeSinceStartup;
            while (!controller.IsSequenceComplete)
            {
                if (Time.realtimeSinceStartup - start > TimeoutSeconds)
                    Assert.Fail($"Le round ne s'est pas terminé en {TimeoutSeconds} s (phase : {controller.UseCase.Round.Phase}).");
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
