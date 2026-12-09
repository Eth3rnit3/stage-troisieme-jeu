using System.Collections;
using Game.Application;
using Game.Domain;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Tests.PlayMode.PlayModeSupport;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Combinaisons de personnages (Ronaldo / Messi des deux côtés, miroirs compris ; Benzema et Neymar de chaque côté,
    /// en miroir et contre les premiers personnages), sur un round réel :
    /// à chaque frame, chacun regarde son adversaire (pose de base, poses de « Parfait », pose de réussite, préparation du tir,
    /// célébration) ; la caméra cadre le bon rappeur ; le gagnant conduit le ballon devant lui, tire dans la bonne cage,
    /// une seule gerbe part et le tableau prend +1 but. Le joueur gagne dans la moitié des cas, l'ordi dans l'autre,
    /// pour vérifier les deux sens de tir. Environ 40 s par combinaison.
    /// </summary>
    public class MatchupOrientationTests
    {
        [SetUp]
        public void ResetTime()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RonaldoVsMessi_PlayerScoresRight() => PlayRound("ronaldo", "messi", AutoPlayMode.PerfectPlayer);

        [UnityTest, Timeout(180000)]
        public IEnumerator MessiVsRonaldo_CpuScoresLeft() => PlayRound("messi", "ronaldo", AutoPlayMode.MissEverything);

        [UnityTest, Timeout(180000)]
        public IEnumerator RonaldoVsRonaldo_CpuScoresLeft() => PlayRound("ronaldo", "ronaldo", AutoPlayMode.MissEverything);

        [UnityTest, Timeout(180000)]
        public IEnumerator MessiVsMessi_PlayerScoresRight() => PlayRound("messi", "messi", AutoPlayMode.PerfectPlayer);

        // Benzema et Neymar : chacun marque une fois côté joueur (vers la droite) et une fois côté ordi (vers la gauche),
        // plus un miroir de chacun et un duel mixte avec les premiers personnages.

        [UnityTest, Timeout(180000)]
        public IEnumerator BenzemaVsNeymar_PlayerScoresRight() => PlayRound("benzema", "neymar", AutoPlayMode.PerfectPlayer);

        [UnityTest, Timeout(180000)]
        public IEnumerator NeymarVsBenzema_CpuScoresLeft() => PlayRound("neymar", "benzema", AutoPlayMode.MissEverything);

        [UnityTest, Timeout(180000)]
        public IEnumerator NeymarVsNeymar_PlayerScoresRight() => PlayRound("neymar", "neymar", AutoPlayMode.PerfectPlayer);

        [UnityTest, Timeout(180000)]
        public IEnumerator BenzemaVsBenzema_CpuScoresLeft() => PlayRound("benzema", "benzema", AutoPlayMode.MissEverything);

        [UnityTest, Timeout(180000)]
        public IEnumerator MessiVsNeymar_CpuScoresLeft() => PlayRound("messi", "neymar", AutoPlayMode.MissEverything);

        [UnityTest, Timeout(180000)]
        public IEnumerator BenzemaVsRonaldo_PlayerScoresRight() => PlayRound("benzema", "ronaldo", AutoPlayMode.PerfectPlayer);

        /// <summary>Chaque tenue du catalogue : sprite de base, aucune pose vide, poses de réussite, micro dessiné (MainMicro inactif), Pied.</summary>
        [UnityTest]
        public IEnumerator EveryOutfit_HasCompletePoses_AndASingleMicro()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            CollectionAssert.AreEqual(new[] { "ronaldo", "messi", "benzema", "neymar" },
                System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(bootstrap.Characters, c => c.ToDefinition().Id)));
            foreach (CharacterAsset character in bootstrap.Characters)
            foreach (OutfitAsset outfit in character.outfits)
            {
                string what = $"{character.displayName} / {outfit.label}";
                Assert.IsNotNull(outfit.prefab, what);
                SpriteRenderer sprite = outfit.prefab.GetComponentInChildren<SpriteRenderer>(true);
                Assert.IsNotNull(sprite.sprite, what + " : sprite de base.");
                PoseSwitcher poses = outfit.prefab.GetComponentInChildren<PoseSwitcher>(true);
                Assert.IsNotNull(poses, what + " : PoseSwitcher.");
                Assert.Greater(poses.PoseCount, 0, what + " : poses de « Parfait ».");
                for (int i = 0; i < poses.PoseCount; i++) Assert.IsNotNull(poses.PoseSprite(i), $"{what} : pose {i + 1} vide.");
                Assert.IsNotNull(poses.SuccessPoseSprite(0), what + " : pose de réussite A.");
                Assert.IsNotNull(poses.SuccessPoseSprite(1), what + " : pose de réussite B.");
                Transform mic = outfit.prefab.transform.Find("MainMicro");
                Assert.IsNotNull(mic, what + " : MainMicro.");
                Assert.IsFalse(mic.gameObject.activeSelf, what + " : le micro est dessiné, MainMicro reste inactif.");
                Assert.IsNotNull(outfit.prefab.transform.Find("Pied"), what + " : Pied.");
            }
        }

        static IEnumerator PlayRound(string playerId, string cpuId, AutoPlayMode mode)
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MatchSetup setup = bootstrap.Catalog.CreateSetup(playerId, cpuId);
            bootstrap.Restart(mode, setup);
            yield return null;

            RoundController controller = bootstrap.Controller;
            StageView stage = controller.Stage;
            Assert.AreEqual(playerId, bootstrap.CurrentSetup.Player.Character.Id);
            Assert.AreEqual(cpuId, bootstrap.CurrentSetup.Cpu.Character.Id);
            StringAssert.StartsWith(Capitalized(playerId), MenuFlowTests.PrefabName(stage.Player), "Bon personnage à gauche.");
            StringAssert.StartsWith(Capitalized(cpuId), MenuFlowTests.PrefabName(stage.Cpu), "Bon personnage à droite.");
            Assert.AreEqual(1, stage.Player.Facing);
            Assert.AreEqual(-1, stage.Cpu.Facing);
            Assert.Less(stage.Player.Root.position.x, stage.Cpu.Root.position.x, "Joueur à gauche, ordi à droite.");
            foreach (ActorRig actor in new[] { stage.Player, stage.Cpu })
            {
                Assert.IsTrue(actor.MicAnchor.IsChildOf(actor.Visual), "MainMicro suit le retournement du personnage.");
                Assert.IsTrue(actor.FootAnchor.IsChildOf(actor.Visual), "Pied suit le retournement du personnage.");
                Assert.AreEqual(actor.Facing, System.Math.Sign(actor.FootAnchor.position.x - actor.Root.position.x),
                    "Le pied d'appui est devant le personnage, côté adversaire.");
            }

            bool playerWins = mode == AutoPlayMode.PerfectPlayer;
            ActorRig winner = playerWins ? stage.Player : stage.Cpu;
            string winnerId = playerWins ? playerId : cpuId;
            GoalView goal = playerWins ? stage.CpuGoal : stage.PlayerGoal;
            Camera camera = Camera.main;
            float minCameraXOnPlayerTurn = 0f, maxCameraXOnCpuTurn = 0f;
            bool sawRandomPose = false, sawSuccessPose = false, sawCelebration = false, sawDribble = false, sawShot = false;
            float shotStartX = 0f;

            float start = Time.realtimeSinceStartup;
            while (controller.RoundsCompleted < 1)
            {
                if (Time.realtimeSinceStartup - start > 150f) Assert.Fail("Délai dépassé : premier round");
                string moment = $"{controller.UseCase.Phase} / {controller.GoalPhase}";
                AssertFacesOpponent(stage.Player, playerId, moment);
                AssertFacesOpponent(stage.Cpu, cpuId, moment);

                if (stage.Player.Poses.CurrentPoseIndex >= 0 || stage.Cpu.Poses.CurrentPoseIndex >= 0) sawRandomPose = true;
                if (winner.Poses.IsShowingSuccessPose) sawSuccessPose = true;
                if (winner.Poses.IsCelebrating) sawCelebration = true;

                if (controller.GoalPhase == GoalPhase.None && controller.UseCase.Phase == BattlePhase.PlayerTurn)
                    minCameraXOnPlayerTurn = Mathf.Min(minCameraXOnPlayerTurn, camera.transform.position.x);
                if (controller.GoalPhase == GoalPhase.None && controller.UseCase.Phase == BattlePhase.CpuTurn)
                    maxCameraXOnCpuTurn = Mathf.Max(maxCameraXOnCpuTurn, camera.transform.position.x);

                if (controller.GoalPhase == GoalPhase.Dribble)
                {
                    sawDribble = true;
                    float ahead = stage.Ball.position.x - winner.Root.position.x;
                    if (Mathf.Abs(ahead) > 0.05f)
                        Assert.AreEqual(winner.Facing, System.Math.Sign(ahead), "Le ballon est conduit devant le gagnant.");
                }
                if (controller.GoalPhase == GoalPhase.Shot && !sawShot)
                {
                    sawShot = true;
                    shotStartX = stage.Ball.position.x;
                }
                yield return null;
            }

            Assert.Less(minCameraXOnPlayerTurn, -0.5f, "Pendant ton tour, la caméra cadre le joueur à gauche.");
            Assert.Greater(maxCameraXOnCpuTurn, 0.5f, "Pendant le tour de l'ordi, la caméra cadre l'ordi à droite.");
            Assert.IsTrue(sawRandomPose, "Des poses de « Parfait » ont été affichées.");
            if (playerWins) Assert.IsTrue(sawSuccessPose, "Pose de réussite du QTE vue.");
            Assert.IsTrue(sawCelebration, "Pose de célébration vue.");
            Assert.IsTrue(sawDribble && sawShot, "Séquence du but jouée.");

            // Tir vers la bonne cage : le ballon part dans le sens du gagnant et finit dans la cage adverse.
            Assert.AreEqual(winner.Facing, System.Math.Sign(goal.Target.position.x - shotStartX), "Tir vers la cage adverse.");
            Assert.AreEqual(goal.Target.position.x, stage.Ball.position.x, 0.6f, "Le ballon est dans la bonne cage.");
            Assert.AreEqual(1, stage.GoalEffect.PlayCount, "Une seule gerbe.");
            Assert.AreEqual(playerWins ? 1 : 0, controller.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(playerWins ? 0 : 1, controller.Hud.DisplayedCpuGoals);
            Assert.AreEqual(winnerId, playerWins ? bootstrap.CurrentSetup.Player.Character.Id : bootstrap.CurrentSetup.Cpu.Character.Id);
        }

        /// <summary>
        /// Sens réellement affiché du sprite : signe de l'échelle monde × Flip X × sens du PNG importé.
        /// Il doit être celui du côté (joueur vers la droite, ordi vers la gauche).
        /// </summary>
        static void AssertFacesOpponent(ActorRig actor, string characterId, string moment)
        {
            SpriteRenderer sprite = actor.Visual.GetComponentInChildren<SpriteRenderer>();
            int rendered = System.Math.Sign(sprite.transform.lossyScale.x) * (sprite.flipX ? -1 : 1)
                * MenuFlowTests.NativeRawDirection(characterId);
            if (rendered != actor.Facing)
                Assert.Fail($"{actor.Root.name} ({characterId}) regarde du mauvais côté ({moment}, sprite {sprite.sprite.name}).");
        }

        static string Capitalized(string id) => char.ToUpperInvariant(id[0]) + id.Substring(1);
    }
}
