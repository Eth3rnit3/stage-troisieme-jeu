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
    /// Chaque round (tour du joueur puis tour de l'ordinateur) dure environ 35 s : le beat est joué en temps réel.
    /// </summary>
    public class RoundOutcomeTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float RoundTimeoutSeconds = 120f;
        const float NormalFixedDeltaTime = 0.02f;

        [SetUp]
        public void ResetTime()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = NormalFixedDeltaTime;
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator PerfectPlayer_WinsMatchTwoZero()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.RoundsCompleted >= 1, "round 1");
            Assert.AreEqual(1, controller.Hud.DisplayedPlayerGoals);
            StringAssert.Contains("1 - 0", controller.Hud.ScoreboardText);
            Assert.IsFalse(controller.Hud.ReplayVisible, "Le match continue après 1 – 0.");

            yield return WaitUntil(() => controller.IsMatchComplete, "fin du match");
            Assert.AreEqual(RoundOutcome.PlayerWins, controller.Match.Match.Winner);
            Assert.AreEqual(2, controller.RoundsCompleted);
            Assert.IsTrue(controller.UseCase.Battle.PlayerTurn.QteSucceeded, "Le QTE aurait dû être réussi.");
            Assert.AreEqual(2, controller.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, controller.Hud.DisplayedCpuGoals);
            StringAssert.Contains("2 - 0", controller.Hud.ScoreboardText);
            Assert.IsTrue(controller.Hud.ReplayVisible, "Le bouton Rejouer doit être affiché.");
            AssertBallInGoal(controller.Stage.Ball, controller.Stage.CpuGoal);
            AssertNormalTimeAndCamera();
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator PlayerMissingEverything_LosesMatchZeroTwo()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.MissEverything);
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.IsMatchComplete, "fin du match");
            Assert.AreEqual(RoundOutcome.CpuWins, controller.Match.Match.Winner);
            Assert.AreEqual(2, controller.RoundsCompleted);
            Assert.AreEqual(0, controller.UseCase.Battle.PlayerTurn.Score);
            StringAssert.Contains("0 - 2", controller.Hud.ScoreboardText);
            Assert.IsTrue(controller.Hud.ReplayVisible, "Le bouton Rejouer doit être affiché.");
            AssertBallInGoal(controller.Stage.Ball, controller.Stage.PlayerGoal);
            AssertNormalTimeAndCamera();
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator OneAll_DecidingRoundWonByPlayer_TwoOne()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.RoundsCompleted >= 1, "round 1");
            controller.SetAutoPlay(AutoPlayMode.MissEverything);
            yield return WaitUntil(() => controller.RoundsCompleted >= 2, "round 2");
            StringAssert.Contains("1 - 1", controller.Hud.ScoreboardText);
            Assert.IsFalse(controller.Match.Match.IsOver, "À 1 – 1, un round décisif doit être joué.");

            controller.SetAutoPlay(AutoPlayMode.PerfectPlayer);
            yield return WaitUntil(() => controller.IsMatchComplete, "round 3");
            Assert.AreEqual(3, controller.RoundsCompleted);
            Assert.AreEqual(3, controller.UseCase.RoundNumber);
            Assert.AreEqual(RoundOutcome.PlayerWins, controller.Match.Match.Winner);
            StringAssert.Contains("2 - 1", controller.Hud.ScoreboardText);
            AssertNormalTimeAndCamera();
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator Turns_CameraFramesActiveRapper_AndCpuPlaysItsNotes()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;
            Camera camera = Camera.main;
            CameraFitter fitter = camera.GetComponent<CameraFitter>();

            // Tour du joueur : cadrage sur le joueur (à gauche).
            yield return WaitUntil(() => controller.UseCase.Battle.PlayerTurn.Score > 0, "premier appui du joueur");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(Side.Player, controller.ActiveSide);
            Assert.IsTrue(fitter.HasFocus, "La caméra cadre le rappeur actif.");
            Assert.Less(camera.transform.position.x, 0f, "Cadrage sur le joueur.");
            Assert.Less(camera.orthographicSize, fitter.NormalSize, "Zoom léger pendant le tour.");
            Assert.AreEqual(0, controller.UseCase.Battle.CpuTurn.Score);

            // Tour de l'ordinateur : ses notes sont jugées en temps réel, cadrage sur lui (à droite).
            yield return WaitUntil(() => controller.UseCase.Phase == BattlePhase.CpuTurn
                && controller.UseCase.Battle.CpuTurn.Score > 0, "premier appui réussi de l'ordi");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(Side.Cpu, controller.ActiveSide);
            Assert.IsTrue(fitter.HasFocus);
            Assert.Greater(camera.transform.position.x, 0f, "Cadrage sur l'ordi.");
            Assert.IsNull(controller.UseCase.Press(Lane.Left), "Le clavier est ignoré pendant le tour de l'ordi.");
            RapTurn cpuTurn = controller.UseCase.Battle.CpuTurn;
            int judged = 0;
            for (int i = 0; i < controller.UseCase.Notes.Count; i++)
                if (cpuTurn.JudgementOf(i) == Judgement.Perfect || cpuTurn.JudgementOf(i) == Judgement.Ok) judged++;
            Assert.Greater(judged, 0, "L'ordi a joué au moins une note en Parfait ou OK.");
            StringAssert.Contains(cpuTurn.Score.ToString(), controller.Hud.CpuPointsText);

            // Fin du round : le joueur parfait l'emporte et la caméra revient au cadrage normal.
            yield return WaitUntil(() => controller.RoundsCompleted >= 1, "fin du round 1");
            Assert.AreEqual(1, controller.Hud.DisplayedPlayerGoals);
            Assert.Less(controller.UseCase.Battle.Result.CpuScore, controller.UseCase.Battle.Result.PlayerScore);
            Assert.IsFalse(fitter.HasFocus);
            Assert.AreEqual(new Vector3(0f, 0f, -10f), camera.transform.position);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator PerfectPresses_ChangePose_ThenBasePoseForNextTurnAndGoal()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;
            PoseSwitcher playerPoses = controller.Stage.Player.Poses;
            PoseSwitcher cpuPoses = controller.Stage.Cpu.Poses;
            Assert.IsNotNull(playerPoses, "Le prefab du joueur (Ronaldo) porte un PoseSwitcher.");
            Assert.IsNotNull(cpuPoses, "Le prefab de l'ordi (Messi) porte un PoseSwitcher.");
            Assert.AreEqual(8, playerPoses.PoseCount);
            SpriteRenderer playerRenderer = playerPoses.GetComponent<SpriteRenderer>();
            SpriteRenderer cpuRenderer = cpuPoses.GetComponent<SpriteRenderer>();
            bool cpuFlipX = cpuRenderer.flipX;
            Assert.AreEqual(playerPoses.BasePose, playerRenderer.sprite, "Pose de base au début du tour.");

            // Tour du joueur : chaque « Parfait » affiche une des poses, jamais un autre sprite.
            int changes = 0;
            Sprite last = playerRenderer.sprite;
            while (controller.UseCase.Phase == BattlePhase.PlayerTurn)
            {
                Sprite shown = playerRenderer.sprite;
                if (shown != last)
                {
                    changes++;
                    last = shown;
                }
                if (shown != playerPoses.BasePose) AssertIsPose(playerPoses, shown);
                yield return null;
            }
            Assert.Greater(changes, 0, "Le sprite du joueur a changé sur ses « Parfait ».");

            // Début du tour de l'ordi : le joueur quitte ses poses de « Parfait » (pose de réussite du QTE, puis
            // pose de base, voir SuccessPoseTests) ; l'ordi garde son Flip X.
            Assert.AreEqual(Side.Cpu, controller.ActiveSide);
            Assert.AreEqual(-1, playerPoses.CurrentPoseIndex, "Plus de pose de « Parfait » au tour suivant.");
            while (controller.UseCase.Phase == BattlePhase.CpuTurn)
            {
                if (cpuRenderer.sprite != cpuPoses.BasePose) AssertIsPose(cpuPoses, cpuRenderer.sprite);
                Assert.AreEqual(cpuFlipX, cpuRenderer.flipX, "Le Flip X de Messi est conservé.");
                if (!playerPoses.IsShowingSuccessPose)
                {
                    Assert.AreEqual(playerPoses.BasePose, playerRenderer.sprite, "Le joueur ne change pas de pose pendant le tour de l'ordi.");
                    Assert.AreEqual(Vector3.zero, playerPoses.transform.localPosition, "Pieds au sol en pose de base.");
                }
                yield return null;
            }

            // Crochet, tir et but : pose de base pour les deux (après une éventuelle pose de réussite du QTE de l'ordi),
            // sauf la pose de célébration du gagnant (le joueur parfait) pendant la célébration du but (story #6).
            while (controller.RoundsCompleted < 1)
            {
                if (!playerPoses.IsShowingSuccessPose && !playerPoses.IsCelebrating)
                    Assert.AreEqual(playerPoses.BasePose, playerRenderer.sprite, "Pose de base pendant la séquence du but (joueur).");
                if (playerPoses.IsCelebrating)
                    Assert.AreEqual(GoalPhase.Celebration, controller.GoalPhase, "Célébration seulement après l'entrée du ballon.");
                Assert.IsFalse(cpuPoses.IsCelebrating, "Le perdant ne célèbre pas.");
                if (!cpuPoses.IsShowingSuccessPose)
                    Assert.AreEqual(cpuPoses.BasePose, cpuRenderer.sprite, "Pose de base pendant la séquence du but (ordi).");
                yield return null;
            }
        }

        static void AssertIsPose(PoseSwitcher poses, Sprite sprite)
        {
            for (int i = 0; i < poses.PoseCount; i++)
                if (poses.PoseSprite(i) == sprite) return;
            Assert.Fail($"Sprite inattendu : {(sprite != null ? sprite.name : "aucun")}.");
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator ReplayDuringFinalSlowMotion_RestoresTimeAndCamera()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            // L'ordi est Neymar (sans cinématique de but final) : le but décisif garde son ralenti.
            bootstrap.Restart(AutoPlayMode.MissEverything, bootstrap.Catalog.CreateSetup("ronaldo", "neymar"));
            RoundController previous = bootstrap.Controller;

            yield return WaitUntil(() => previous.RoundsCompleted >= 1, "round 1");
            Assert.AreEqual(1f, Time.timeScale, "Un but normal ne déclenche pas de ralenti.");
            yield return WaitUntil(() => previous.InFinalSlowMotion && Time.timeScale < 0.9f, "ralenti du but final");
            Assert.Less(Time.fixedDeltaTime, NormalFixedDeltaTime, "Le pas physique suit le ralenti.");

            previous.Hud.ReplayButton.onClick.Invoke();
            yield return null;

            RoundController current = bootstrap.Controller;
            Assert.AreNotSame(previous, current);
            Assert.AreEqual(1, current.UseCase.RoundNumber);
            AssertNormalTime();

            // Le nouveau match commence par ton tour : la caméra quitte le zoom du but final pour cadrer le joueur.
            yield return new WaitForSecondsRealtime(1f);
            AssertNormalTime();
            Camera camera = Camera.main;
            Assert.AreEqual(Side.Player, current.ActiveSide);
            Assert.Less(camera.transform.position.x, 0f, "Cadrage sur le joueur.");
            Assert.AreEqual(TurnCamera.ZoomSize, camera.orthographicSize, 1e-3f, "Zoom du tour, pas celui du but final.");
        }

        [UnityTest, Timeout(360000)]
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
            Assert.AreEqual(BattlePhase.PlayerTurn, current.UseCase.Phase);
            Assert.AreEqual(0, current.UseCase.Battle.PlayerTurn.Score);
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

        /// <summary>Après le but final (ou un Rejouer), plus de ralenti et cadrage normal exact.</summary>
        static void AssertNormalTime()
        {
            Assert.AreEqual(1f, Time.timeScale, "Time.timeScale doit revenir à 1.");
            Assert.AreEqual(NormalFixedDeltaTime, Time.fixedDeltaTime, 1e-6f, "Time.fixedDeltaTime doit revenir à la normale.");
        }

        static void AssertNormalTimeAndCamera()
        {
            AssertNormalTime();
            Camera camera = Camera.main;
            Assert.IsNotNull(camera);
            CameraFitter fitter = camera.GetComponent<CameraFitter>();
            Assert.IsNotNull(fitter);
            Assert.IsFalse(fitter.HasFocus, "La caméra ne doit plus être pilotée par la séquence.");
            Assert.AreEqual(new Vector3(0f, 0f, -10f), camera.transform.position);
            Assert.AreEqual(fitter.NormalSize, camera.orthographicSize, 1e-4f);
        }

        static void AssertBallInGoal(Transform ball, GoalView goal)
        {
            float distance = Mathf.Abs(ball.position.x - goal.Target.position.x);
            Assert.Less(distance, 0.5f, "Le ballon devrait finir dans le but du perdant.");
        }
    }
}
