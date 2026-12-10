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
    /// Captures 1920 × 1080 de Benzema et Neymar dans %TEMP%/RoundCaptures (40_grille_4_persos.png à 49_taille_neymar_vs_messi.png) :
    /// grille des 4 personnages, tenues, match Benzema contre Neymar avec une pose de « Parfait » et une pose de réussite,
    /// puis deux duels avec Ronaldo et Messi pour comparer les tailles. Exclu des lancements habituels ; à lancer par son nom :
    /// -runTests -testPlatform PlayMode -testFilter Game.Tests.PlayMode.NewCharactersCaptureTests
    /// </summary>
    [Explicit("Captures d'écran à la demande, pas un test de règle.")]
    public class NewCharactersCaptureTests
    {
        [UnityTest, Timeout(400000)]
        public IEnumerator CaptureBenzemaAndNeymar()
        {
            Time.timeScale = 1f;
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;

            using (var rig = new CaptureRig())
            {
                rig.RenderCanvases(bootstrap);
                yield return Next(menu, SetupStep.Mode);
                yield return Next(menu, SetupStep.PlayerCharacter);
                menu.Navigate(0, 1); // Ronaldo → Benzema (ligne du bas)
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.AreEqual("BENZEMA", menu.LeftPreviewName);
                rig.Capture("40_grille_4_persos.png");

                yield return Next(menu, SetupStep.PlayerOutfit);
                rig.Capture("41_tenue_benzema.png");

                yield return Next(menu, SetupStep.CpuCharacter);
                menu.Navigate(0, 1); // Messi → Neymar
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.AreEqual("NEYMAR", menu.RightPreviewName);
                rig.Capture("42_choix_ordi_neymar.png");

                yield return Next(menu, SetupStep.CpuOutfit);
                rig.Capture("43_tenue_neymar.png");

                yield return Next(menu, SetupStep.Map);
                yield return Next(menu, SetupStep.Song);
                menu.Confirm();
                menu.Confirm();
                menu.Confirm();
                yield return null;

                RoundController controller = bootstrap.Controller;
                Assert.IsNotNull(controller);
                Assert.AreEqual("benzema", bootstrap.CurrentSetup.Player.Character.Id);
                Assert.AreEqual("neymar", bootstrap.CurrentSetup.Cpu.Character.Id);
                controller.SetAutoPlay(AutoPlayMode.PerfectPlayer);
                rig.RenderCanvases(bootstrap);
                StageView stage = controller.Stage;

                bool match = false, playerPose = false, success = false, cpuPose = false;
                float start = Time.realtimeSinceStartup;
                while (controller.GoalPhase != GoalPhase.Celebration)
                {
                    if (Time.realtimeSinceStartup - start > 150f) Assert.Fail("Délai dépassé : but de Benzema");
                    if (!match && controller.UseCase.Battle.PlayerTurn.Score >= 300)
                    {
                        match = true;
                        rig.Capture("44_match_benzema_vs_neymar.png");
                    }
                    if (!playerPose && stage.Player.Poses.CurrentPoseIndex >= 0)
                    {
                        playerPose = true;
                        rig.Capture($"45_pose_benzema_{stage.Player.Poses.CurrentSprite.name}.png");
                    }
                    if (!success && stage.Player.Poses.IsShowingSuccessPose)
                    {
                        success = true;
                        yield return new WaitForSecondsRealtime(0.2f); // fin du « punch »
                        rig.Capture($"46_reussite_benzema_{stage.Player.Poses.CurrentSprite.name}.png");
                    }
                    if (!cpuPose && controller.UseCase.Phase == BattlePhase.CpuTurn && stage.Cpu.Poses.CurrentPoseIndex >= 0)
                    {
                        cpuPose = true;
                        rig.Capture($"47_pose_neymar_{stage.Cpu.Poses.CurrentSprite.name}.png");
                    }
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.35f);
                rig.Capture("48_but_benzema.png");
                Assert.IsTrue(match && playerPose && success, "Captures du tour de Benzema.");
                Assert.IsTrue(cpuPose, "Neymar a pris une pose de « Parfait » pendant son tour.");

                // Tailles : chaque nouveau personnage face à un des premiers.
                yield return Duel(bootstrap, rig, "ronaldo", "benzema", "49_taille_ronaldo_vs_benzema.png");
                yield return Duel(bootstrap, rig, "neymar", "messi", "49_taille_neymar_vs_messi.png");
                Debug.Log("[Captures] Dossier : " + rig.Folder);
            }
        }

        static IEnumerator Duel(RoundBootstrap bootstrap, CaptureRig rig, string playerId, string cpuId, string fileName)
        {
            bootstrap.Restart(AutoPlayMode.MissEverything, bootstrap.Catalog.CreateSetup(playerId, cpuId));
            yield return new WaitForSecondsRealtime(0.4f);
            rig.RenderCanvases(bootstrap);
            rig.Capture(fileName);
        }

        static IEnumerator Next(MenuView menu, SetupStep expected)
        {
            menu.Confirm();
            Assert.AreEqual(expected, menu.Step);
            yield return new WaitForSecondsRealtime(0.15f);
        }
    }
}
