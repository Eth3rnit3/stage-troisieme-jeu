using System;
using System.Collections;
using Game.Application;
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
    /// Pose de réussite du QTE (PoseSwitcher) dans de vrais rounds joués par le joueur automatique :
    /// affichage, alternance A / B, retour à la pose de base, aucun effet sur un QTE raté ni sur le score.
    /// </summary>
    public class SuccessPoseTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float TimeoutSeconds = 120f;
        /// <summary>Marge pour la cadence d'affichage (une ou deux frames).</summary>
        const float FrameTolerance = 0.1f;

        [SetUp]
        public void ResetTime()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator SuccessfulQtes_AlternatePoses_ThenBasePose_AndScoreUnchanged()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;
            PoseSwitcher player = controller.Stage.Player.Poses;
            PoseSwitcher cpu = controller.Stage.Cpu.Poses;
            Assert.IsNotNull(player, "Le prefab du joueur (Ronaldo) porte un PoseSwitcher.");
            Assert.IsNotNull(cpu, "Le prefab de l'ordi (Messi) porte un PoseSwitcher.");
            Sprite poseA = player.SuccessPoseSprite(0);
            Sprite poseB = player.SuccessPoseSprite(1);
            Assert.IsNotNull(poseA, "Pose de réussite A assignée sur Ronaldo.prefab.");
            Assert.IsNotNull(poseB, "Pose de réussite B assignée sur Ronaldo.prefab.");
            Assert.AreNotEqual(poseA, poseB);
            SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
            Vector3 baseScale = player.transform.localScale;

            // Round 1 : le QTE réussi termine le tour du joueur et affiche la pose A, avec un « punch ».
            yield return WaitUntil(() => controller.UseCase.Phase != BattlePhase.PlayerTurn, "QTE du joueur, round 1");
            Assert.IsTrue(controller.UseCase.Battle.PlayerTurn.QteSucceeded, "Le joueur parfait réussit son QTE.");
            Assert.IsTrue(player.IsShowingSuccessPose, "Pose de réussite après le QTE réussi.");
            Assert.AreEqual(poseA, renderer.sprite, "Premier QTE réussi : pose A.");
            Assert.Greater(player.transform.localScale.y, baseScale.y, "Petit grossissement à l'apparition.");
            float shownAt = Time.unscaledTime;
            float duration = player.SuccessPoseDuration;

            yield return new WaitForSecondsRealtime(duration * 0.5f);
            Assert.IsTrue(player.IsShowingSuccessPose, "La pose de réussite tient pendant sa durée.");
            Assert.AreEqual(poseA, renderer.sprite);

            yield return WaitUntil(() => !player.IsShowingSuccessPose, "retour à la pose de base");
            float shownFor = Time.unscaledTime - shownAt;
            Assert.GreaterOrEqual(shownFor, duration - FrameTolerance, "Retour à la pose de base pas avant la durée.");
            Assert.LessOrEqual(shownFor, duration + FrameTolerance, "Retour à la pose de base juste après la durée.");
            AssertBasePose(player, "après la réaction");
            Assert.AreEqual(baseScale, player.transform.localScale, "Taille normale après le « punch ».");

            // Fin du round 1 : scores identiques à ceux des règles seules (sans aucune réaction à l'écran).
            yield return WaitUntil(() => controller.UseCase.Phase == BattlePhase.Finished, "fin du tour de l'ordi, round 1");
            AssertScoresUnchanged(controller.UseCase);
            Assert.AreEqual(controller.UseCase.Battle.CpuTurn.QteSucceeded, cpu.IsShowingSuccessPose,
                "L'ordi prend sa pose de réussite seulement s'il réussit son QTE.");

            // Changement de round : les deux rappeurs repartent en pose de base.
            yield return WaitUntil(() => controller.UseCase.RoundNumber == 2, "début du round 2");
            AssertBasePose(player, "au début du round 2 (joueur)");
            AssertBasePose(cpu, "au début du round 2 (ordi)");

            // Round 2 : le QTE réussi suivant affiche l'autre pose.
            yield return WaitUntil(() => controller.UseCase.Phase != BattlePhase.PlayerTurn, "QTE du joueur, round 2");
            Assert.IsTrue(player.IsShowingSuccessPose);
            Assert.AreEqual(poseB, renderer.sprite, "Deuxième QTE réussi : pose B.");
            Assert.AreNotEqual(poseA, renderer.sprite, "Deux QTE réussis successifs : deux poses différentes.");

            yield return WaitUntil(() => controller.UseCase.Phase == BattlePhase.Finished, "fin du tour de l'ordi, round 2");
            AssertScoresUnchanged(controller.UseCase);

            // Rejouer : nouveau match, pose de base.
            yield return WaitUntil(() => controller.IsMatchComplete, "fin du match");
            controller.Hud.ReplayButton.onClick.Invoke();
            yield return null;
            RoundController current = bootstrap.Controller;
            Assert.AreNotSame(controller, current);
            AssertBasePose(current.Stage.Player.Poses, "après Rejouer (joueur)");
            AssertBasePose(current.Stage.Cpu.Poses, "après Rejouer (ordi)");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FailedQte_ShowsNoSuccessPose()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.MissEverything);
            RoundController controller = bootstrap.Controller;
            PoseSwitcher player = controller.Stage.Player.Poses;
            PoseSwitcher cpu = controller.Stage.Cpu.Poses;
            Assert.IsNotNull(player);
            Assert.IsTrue(player.HasSuccessPoses, "Des poses de réussite sont assignées : seul le QTE raté les empêche.");

            float start = Time.realtimeSinceStartup;
            while (controller.UseCase.Phase == BattlePhase.PlayerTurn)
            {
                Assert.IsFalse(player.IsShowingSuccessPose, "Aucune pose de réussite pendant le tour du joueur.");
                if (Time.realtimeSinceStartup - start > TimeoutSeconds) Assert.Fail("Délai dépassé : tour du joueur.");
                yield return null;
            }
            Assert.IsFalse(controller.UseCase.Battle.PlayerTurn.QteSucceeded, "Le QTE est raté.");

            // Pendant plus que la durée d'une réaction, le joueur reste en pose de base.
            start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < player.SuccessPoseDuration + 0.5f)
            {
                Assert.IsFalse(player.IsShowingSuccessPose, "QTE raté : pas de pose de réussite.");
                AssertBasePose(player, "après un QTE raté");
                yield return null;
            }

            yield return WaitUntil(() => controller.UseCase.Phase == BattlePhase.Finished, "fin du tour de l'ordi");
            Assert.AreEqual(0, controller.UseCase.Battle.PlayerTurn.Score);
            AssertScoresUnchanged(controller.UseCase);
            Assert.AreEqual(controller.UseCase.Battle.CpuTurn.QteSucceeded, cpu.IsShowingSuccessPose,
                "L'ordi prend sa pose de réussite seulement s'il réussit son QTE.");
        }

        /// <summary>
        /// Les points affichés sont ceux des règles seules : tour du joueur rejoué par le joueur automatique
        /// (score maximal ou zéro) et tour de l'ordi rejoué hors scène à partir de son plan.
        /// </summary>
        static void AssertScoresUnchanged(PlayRoundUseCase round)
        {
            RapTurn playerTurn = round.Battle.PlayerTurn;
            if (playerTurn.QteSucceeded)
                Assert.AreEqual(round.Rules.MaxScore, playerTurn.Score, "Joueur parfait : score maximal, ni plus ni moins.");
            Assert.AreEqual(ReplayCpuScore(round), round.Battle.CpuTurn.Score, "Score de l'ordi identique sans la réaction.");
            Assert.AreEqual(playerTurn.Score, round.Battle.Result.PlayerScore);
        }

        static int ReplayCpuScore(PlayRoundUseCase round)
        {
            var turn = new RapTurn(round.Rules);
            foreach (CpuPress press in round.CpuPlan.Presses) turn.Press(press.Lane, press.Time);
            if (round.CpuPlan.QtePressTime.HasValue)
            {
                double time = round.CpuPlan.QtePressTime.Value;
                turn.Advance(time);
                turn.PressQte(time);
            }
            return turn.Score;
        }

        static void AssertBasePose(PoseSwitcher poses, string when)
        {
            Assert.IsFalse(poses.IsShowingSuccessPose, "Pas de pose de réussite " + when + ".");
            Assert.IsTrue(poses.IsShowingBasePose, "Pose de base " + when + ".");
            Assert.AreEqual(poses.BasePose, poses.CurrentSprite, "Sprite de base " + when + ".");
            Assert.AreEqual(Vector3.zero, poses.transform.localPosition, "Pieds au sol " + when + ".");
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
