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
    /// Captures 1920 × 1080 de chaque écran des menus puis d'un match Messi (joueur) contre Ronaldo (ordi), dans
    /// %TEMP%/RoundCaptures (20_titre.png à 30_but_messi_vs_ronaldo.png). Exclu des lancements habituels ; à lancer par son nom :
    /// -runTests -testPlatform PlayMode -testFilter Game.Tests.PlayMode.MenuCaptureTests
    /// </summary>
    [Explicit("Captures d'écran à la demande, pas un test de règle.")]
    public class MenuCaptureTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureMenusThenMessiVsRonaldo()
        {
            Time.timeScale = 1f;
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;

            using (var rig = new CaptureRig())
            {
                rig.RenderCanvases(bootstrap);
                yield return new WaitForSecondsRealtime(0.2f);
                rig.Capture("20_titre.png");

                yield return Next(menu, SetupStep.Mode);
                rig.Capture("21_mode.png");

                yield return Next(menu, SetupStep.PlayerCharacter);
                menu.Navigate(1, 0); // Messi
                yield return new WaitForSecondsRealtime(0.1f);
                rig.Capture("22_choix_joueur.png");

                yield return Next(menu, SetupStep.PlayerOutfit);
                rig.Capture("23_tenue_joueur.png");

                yield return Next(menu, SetupStep.CpuCharacter);
                menu.Navigate(-1, 0); // Ronaldo
                yield return new WaitForSecondsRealtime(0.1f);
                rig.Capture("24_choix_ordi.png");

                yield return Next(menu, SetupStep.CpuOutfit);
                rig.Capture("25_tenue_ordi.png");

                yield return Next(menu, SetupStep.Map);
                rig.Capture("26_map.png");

                yield return Next(menu, SetupStep.Song);
                rig.Capture("27_morceau.png");

                menu.Confirm();
                Assert.AreEqual(SetupStep.Difficulty, menu.Step);
                yield return new WaitForSecondsRealtime(0.3f);
                rig.Capture("27b_difficulte.png");
                menu.Confirm();
                Assert.AreEqual(SetupStep.Versus, menu.Step);
                yield return new WaitForSecondsRealtime(0.45f);
                rig.Capture("28_vs.png");
                menu.Confirm();
                yield return null;

                RoundController controller = bootstrap.Controller;
                Assert.IsNotNull(controller);
                Assert.AreEqual("messi", bootstrap.CurrentSetup.Player.Character.Id);
                Assert.AreEqual("ronaldo", bootstrap.CurrentSetup.Cpu.Character.Id);
                controller.SetAutoPlay(AutoPlayMode.PerfectPlayer);
                rig.RenderCanvases(bootstrap);

                yield return WaitUntil(() => controller.UseCase.Battle.PlayerTurn.Score >= 300, "tour de Messi");
                yield return new WaitForSecondsRealtime(0.1f);
                rig.Capture("29_jeu_messi_vs_ronaldo.png");

                yield return WaitUntil(() => controller.GoalPhase == GoalPhase.Celebration, "but de Messi");
                yield return new WaitForSecondsRealtime(0.35f);
                rig.Capture("30_but_messi_vs_ronaldo.png");
                Debug.Log("[Captures] Dossier : " + rig.Folder);
            }
        }

        static IEnumerator Next(MenuView menu, SetupStep expected)
        {
            menu.Confirm();
            Assert.AreEqual(expected, menu.Step);
            // Une frame pour la mise en page, puis le cadre de sélection a le temps de s'animer.
            yield return new WaitForSecondsRealtime(0.15f);
        }
    }
}
