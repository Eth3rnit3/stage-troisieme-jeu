using System.Collections;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Tests.PlayMode.PlayModeSupport;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Deux captures du jeu pendant la vraie cinématique de Ronaldo (VideoPlayer, StreamingAssets), dans %TEMP%/RoundCaptures,
    /// contre Messi puis contre Neymar (chacun joue le gardien de sa variante).
    /// Si la vidéo ne se décode pas sur cette machine (batch sans décodeur), le test est ignoré, pas raté.
    /// </summary>
    [Explicit("Captures d'écran à la demande, pas un test de règle.")]
    public class CinematicCaptureTests
    {
        static readonly string[] Opponents = { "messi", "neymar" };

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureRonaldoCinematic([ValueSource(nameof(Opponents))] string opponent)
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.CinematicPlayerFactory = null;
            bootstrap.Restart(AutoPlayMode.PerfectPlayer, bootstrap.Catalog.CreateSetup("ronaldo", opponent));
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.FinalCinematic != null &&
                (controller.FinalCinematic.Started || controller.FinalCinematic.Failed || controller.IsMatchComplete), "cinématique");
            if (!controller.FinalCinematic.Started)
                Assert.Ignore("Vidéo non décodée ici : " + controller.FinalCinematic.Player.Error);

            using (var rig = new CaptureRig())
            {
                rig.RenderCanvases(bootstrap);
                foreach (double at in new[] { 2.2, 3.2 })   // frappe, puis plongeon du gardien
                {
                    float start = Time.realtimeSinceStartup;
                    while (controller.FinalCinematic.IsPlaying && controller.FinalCinematic.Player.Time < at &&
                           Time.realtimeSinceStartup - start < 15f)
                        yield return null;
                    if (!controller.FinalCinematic.IsPlaying)
                        Assert.Ignore("La vidéo s'est arrêtée avant " + at + " s (temps " + controller.FinalCinematic.Player.Time + ").");
                    yield return null;
                    // La RawImage reçoit la texture vidéo pendant la frame : nouveau rendu des canevas passés en espace caméra.
                    rig.RenderCanvases(bootstrap);
                    rig.Capture($"cinematique_vs_{opponent}_{at:0.0}s.png");
                }
            }
        }
    }
}
