using System.Collections;
using System.Collections.Generic;
using Game.Domain;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.Video;
using static Game.Tests.PlayMode.PlayModeSupport;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Cinématique du but final de Ronaldo « Real Madrid 2017 », une vidéo par adversaire (il y joue le gardien) :
    /// elle remplace ralenti et confettis, se passe avec Entrée, laisse place à l'effet habituel si la vidéo manque ou si
    /// l'adversaire n'a pas de variante, ne concerne pas les autres tenues et ne laisse rien derrière elle.
    /// Même système pour Messi « Real Madrid 2016 » (crochet puis ballon piqué, gardien anonyme, défenseur = l'adversaire),
    /// avec ses propres instants de frappe et de filet pour les bruitages.
    /// Le lecteur est un faux (<see cref="FakeCinematicPlayer"/>) : le décodage vidéo n'est pas garanti en batch.
    /// Configuration par défaut de la scène : Ronaldo (joueur) contre Messi (ordi).
    /// </summary>
    public class FinalGoalCinematicTests
    {
        const string RonaldoVsMessi = "Cinematics/CR7_2017_ButFinal_vs_Messi.mp4";
        /// <summary>Identifiants des personnages de la scène et nom de leur variante.</summary>
        static readonly string[] Opponents = { "messi", "neymar", "benzema", "ronaldo" };

        static string VariantFor(string opponentId) =>
            "Cinematics/CR7_2017_ButFinal_vs_" + char.ToUpperInvariant(opponentId[0]) + opponentId.Substring(1) + ".mp4";
        static string MessiVariantFor(string opponentId) =>
            "Cinematics/Messi_2016_ButFinal_vs_" + char.ToUpperInvariant(opponentId[0]) + opponentId.Substring(1) + ".mp4";
        /// <summary>Piqué (image 198) et filet (image 231) de la cinématique de Messi, à 30 i/s.</summary>
        const double MessiKickSeconds = 6.567, MessiImpactSeconds = 7.667;
        readonly List<FakeCinematicPlayer> fakes = new List<FakeCinematicPlayer>();
        VirtualKeyboard keyboard;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            fakes.Clear();
            keyboard = new VirtualKeyboard("ClavierCinematique");
        }

        [TearDown]
        public void TearDown()
        {
            keyboard?.Dispose();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        RoundBootstrap UseFakePlayer(RoundBootstrap bootstrap, float durationSeconds, bool fails = false)
        {
            bootstrap.CinematicPlayerFactory = parent =>
            {
                var fake = new FakeCinematicPlayer(durationSeconds, fails);
                fakes.Add(fake);
                return fake;
            };
            return bootstrap;
        }

        [Test]
        public void RonaldoRealMadrid2017_HasOneVariantPerOpponentInTheScene()
        {
            // Lecture directe de la scène sérialisée : une variante par personnage, et chaque vidéo est dans StreamingAssets.
            string scene = System.IO.File.ReadAllText(ScenePath);
            int ronaldo = scene.IndexOf("label: Real Madrid 2017", System.StringComparison.Ordinal);
            Assert.Greater(ronaldo, 0);
            int next = scene.IndexOf("  - id: ", ronaldo, System.StringComparison.Ordinal);
            string outfit = scene.Substring(ronaldo, next - ronaldo);
            foreach (string opponent in Opponents)
            {
                StringAssert.Contains("- opponentId: " + opponent + "\n        file: " + VariantFor(opponent), outfit.Replace("\r", ""));
                Assert.IsTrue(System.IO.File.Exists(UnityEngine.Application.streamingAssetsPath + "/" + VariantFor(opponent)),
                    VariantFor(opponent) + " est dans StreamingAssets.");
            }
        }

        [Test]
        public void MessiRealMadrid2016_HasOneVariantPerOpponentInTheScene()
        {
            string scene = System.IO.File.ReadAllText(ScenePath).Replace("\r", "");
            int messi = scene.IndexOf("label: Real Madrid 2016", System.StringComparison.Ordinal);
            Assert.Greater(messi, 0);
            int next = scene.IndexOf("  - id: ", messi, System.StringComparison.Ordinal);
            string outfit = scene.Substring(messi, next - messi);
            foreach (string opponent in Opponents)
            {
                StringAssert.Contains("- opponentId: " + opponent + "\n        file: " + MessiVariantFor(opponent), outfit);
                Assert.IsTrue(System.IO.File.Exists(UnityEngine.Application.streamingAssetsPath + "/" + MessiVariantFor(opponent)),
                    MessiVariantFor(opponent) + " est dans StreamingAssets.");
            }
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator PlayerMessi_PlaysTheVariantOfTheCpuOpponent([ValueSource(nameof(Opponents))] string opponent)
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 0.5f);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer, bootstrap.Catalog.CreateSetup("messi", opponent));
            RoundController controller = bootstrap.Controller;

            bool sawPlaying = false, sawSlowMotion = false;
            yield return WaitUntil(() =>
            {
                if (controller.FinalCinematic != null && controller.FinalCinematic.IsPlaying) sawPlaying = true;
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                return controller.IsMatchComplete;
            }, "fin du match, Messi contre " + opponent);
            Assert.AreEqual(1, fakes.Count);
            StringAssert.EndsWith(MessiVariantFor(opponent), fakes[0].Url, "Cinématique de Messi, " + opponent + " en défenseur.");
            Assert.AreEqual(MessiKickSeconds, controller.FinalCinematic.KickAt, 1e-3, "Bruitage du piqué.");
            Assert.AreEqual(MessiImpactSeconds, controller.FinalCinematic.ImpactAt, 1e-3, "Bruitage du filet.");
            Assert.IsTrue(sawPlaying);
            Assert.IsFalse(sawSlowMotion);
            Assert.AreEqual(RoundOutcome.PlayerWins, controller.Match.Match.Winner);
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator CpuMessi_PlaysTheVariantOfThePlayerCharacter([ValueSource(nameof(Opponents))] string playerCharacter)
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 0.5f);
            // Le joueur rate tout : Messi (ordi) marque le but décisif contre le personnage du joueur.
            bootstrap.Restart(AutoPlayMode.MissEverything, bootstrap.Catalog.CreateSetup(playerCharacter, "messi"));
            RoundController controller = bootstrap.Controller;

            bool sawPlaying = false, sawSlowMotion = false;
            yield return WaitUntil(() =>
            {
                if (controller.FinalCinematic != null && controller.FinalCinematic.IsPlaying) sawPlaying = true;
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                return controller.IsMatchComplete;
            }, "fin du match, " + playerCharacter + " contre Messi");
            Assert.AreEqual(1, fakes.Count);
            StringAssert.EndsWith(MessiVariantFor(playerCharacter), fakes[0].Url, "La cinématique suit la tenue de l'ordi.");
            Assert.AreEqual(MessiKickSeconds, controller.FinalCinematic.KickAt, 1e-3);
            Assert.IsTrue(sawPlaying);
            Assert.IsFalse(sawSlowMotion);
            Assert.AreEqual(RoundOutcome.CpuWins, controller.Match.Match.Winner);
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator PlayerRonaldo_PlaysTheVariantOfTheCpuOpponent([ValueSource(nameof(Opponents))] string opponent)
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 0.5f);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer, bootstrap.Catalog.CreateSetup("ronaldo", opponent));
            RoundController controller = bootstrap.Controller;

            bool sawPlaying = false, sawSlowMotion = false;
            yield return WaitUntil(() =>
            {
                if (controller.FinalCinematic != null && controller.FinalCinematic.IsPlaying) sawPlaying = true;
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                return controller.IsMatchComplete;
            }, "fin du match contre " + opponent);
            Assert.AreEqual(1, fakes.Count);
            StringAssert.EndsWith(VariantFor(opponent), fakes[0].Url, "Vidéo où " + opponent + " est le gardien.");
            Assert.IsTrue(sawPlaying);
            Assert.IsFalse(sawSlowMotion);
            Assert.AreEqual(RoundOutcome.PlayerWins, controller.Match.Match.Winner);
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator RonaldoFinalGoal_PlaysCinematic_NoSlowMotionNoConfetti_ThenEndScreen()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 2f).Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;
            AudioSource music = controller.GetComponent<AudioSource>();

            yield return WaitUntil(() => controller.RoundsCompleted >= 1, "round 1");
            Assert.AreEqual(0, fakes.Count, "Pas de cinématique pour un but qui ne termine pas le match.");
            float normalVolume = music.volume;

            bool sawPlaying = false, sawSlowMotion = false, sawConfetti = false, sawBigText = false, ducked = false;
            float minTimeScale = 1f;
            yield return WaitUntil(() =>
            {
                FinalGoalCinematic cinematic = controller.FinalCinematic;
                if (cinematic != null && cinematic.IsPlaying)
                {
                    sawPlaying = true;
                    Assert.IsNotNull(cinematic.Overlay, "Écran plein de la cinématique affiché.");
                    Assert.AreEqual(GoalPhase.Cinematic, controller.GoalPhase);
                    if (music.volume < normalVolume * 0.5f) ducked = true;
                }
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                minTimeScale = Mathf.Min(minTimeScale, Time.timeScale);
                if (CountConfetti(bootstrap) > 0) sawConfetti = true;
                if (controller.Hud.BigGoalText == "BUT !") sawBigText = true;
                return controller.IsMatchComplete;
            }, "fin du match après la cinématique", 60f);

            Assert.IsTrue(sawPlaying, "La cinématique a été jouée.");
            Assert.AreEqual(1, fakes.Count, "Un seul lecteur, pour le but décisif.");
            StringAssert.EndsWith(RonaldoVsMessi, fakes[0].Url, "Configuration par défaut : Messi est le gardien.");
            Assert.AreEqual(FinalGoalCinematic.KickSeconds, controller.FinalCinematic.KickAt, 1e-3, "Instants de CR7 inchangés.");
            Assert.AreEqual(FinalGoalCinematic.ImpactSeconds, controller.FinalCinematic.ImpactAt, 1e-3);
            Assert.IsFalse(sawSlowMotion, "Pas de ralenti avec la cinématique.");
            Assert.AreEqual(1f, minTimeScale, 1e-3f, "Le temps reste normal (timeScale ≈ 1).");
            Assert.IsFalse(sawConfetti, "Pas de confettis avec la cinématique.");
            Assert.IsFalse(sawBigText, "Pas de gros « BUT ! » du but final par-dessus la vidéo.");
            Assert.IsTrue(ducked, "La musique est baissée pendant la cinématique.");
            Assert.AreEqual(normalVolume, music.volume, 1e-4f, "Volume de la musique rétabli ensuite.");
            Assert.IsTrue(controller.FinalCinematic.Completed && !controller.FinalCinematic.Skipped);
            Assert.IsTrue(fakes[0].Released, "Lecteur et texture libérés.");
            Assert.IsNull(controller.FinalCinematic.Overlay, "Écran de la cinématique retiré.");
            // Écran de fin directement, score inchangé (le Domain l'a compté avant la vidéo).
            Assert.IsTrue(controller.Hud.ReplayVisible, "Rejouer et Menu affichés.");
            Assert.AreEqual(RoundOutcome.PlayerWins, controller.Match.Match.Winner);
            Assert.AreEqual(2, controller.Match.Match.Scoreboard.PlayerGoals);
            Assert.AreEqual(0, controller.Match.Match.Scoreboard.CpuGoals);
            Assert.AreEqual(2, controller.Hud.DisplayedPlayerGoals);
            StringAssert.Contains("2 - 0", controller.Hud.ScoreboardText);
            Assert.AreEqual(1f, Time.timeScale, 1e-4f);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator Cinematic_IsSkippedWithEnter()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 60f).Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            yield return WaitUntil(() => controller.FinalCinematic != null && controller.FinalCinematic.IsPlaying, "début de la cinématique");
            yield return new WaitForSecondsRealtime(FinalGoalCinematic.SkipGuardSeconds + 0.2f);
            Assert.IsTrue(controller.FinalCinematic.IsPlaying, "Vidéo de 60 s : toujours en cours.");
            yield return keyboard.Press(Key.Enter);
            yield return WaitUntil(() => controller.IsMatchComplete, "écran de fin après Entrée", 5f);
            Assert.IsTrue(controller.FinalCinematic.Skipped);
            Assert.IsTrue(fakes[0].Released);
            Assert.AreEqual(2, controller.Match.Match.Scoreboard.PlayerGoals, "Passer la vidéo ne change pas le score.");
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator MissingVideoFile_FallsBackToSlowMotionAndConfetti()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            // Vrai lecteur VideoPlayer, fichier absent.
            OutfitAsset ronaldo = bootstrap.Characters[0].Outfit(0);
            OpponentCinematic vsMessi = ronaldo.finalGoalCinematicsByOpponent.Find(v => v.opponentId == "messi");
            Assert.AreEqual(RonaldoVsMessi, vsMessi.file);
            vsMessi.file = "Cinematics/Absent.mp4";
            bootstrap.CinematicPlayerFactory = null;
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            bool sawSlowMotion = false, sawConfetti = false;
            float start = -1f;
            yield return WaitUntil(() =>
            {
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                if (CountConfetti(bootstrap) > 0) sawConfetti = true;
                if (controller.FinalCinematic != null && start < 0f) start = Time.realtimeSinceStartup;
                return controller.IsMatchComplete;
            }, "fin du match");

            Assert.IsNotNull(controller.FinalCinematic, "Chargement tenté.");
            Assert.IsFalse(controller.FinalCinematic.Started, "Vidéo absente : rien n'est lu.");
            Assert.IsTrue(sawSlowMotion, "Repli : ralenti habituel.");
            Assert.IsTrue(sawConfetti, "Repli : confettis habituels.");
            Assert.AreEqual(0, Object.FindObjectsByType<VideoPlayer>().Length, "Aucun VideoPlayer restant.");
            Assert.AreEqual(2, controller.Match.Match.Scoreboard.PlayerGoals);
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator FailingPlayer_FallsBackWithoutBlocking()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 2f, fails: true).Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            bool sawSlowMotion = false;
            yield return WaitUntil(() =>
            {
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                return controller.IsMatchComplete;
            }, "fin du match");
            Assert.AreEqual(1, fakes.Count);
            Assert.IsFalse(controller.FinalCinematic.Started);
            Assert.IsTrue(sawSlowMotion, "Erreur du lecteur : effet habituel.");
            Assert.IsTrue(fakes[0].Released);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator OtherCharacterFinalGoal_KeepsTheUsualEffect()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            // L'ordi (Neymar, Santos 2011, sans cinématique) marque les deux buts.
            UseFakePlayer(bootstrap, 2f).Restart(AutoPlayMode.MissEverything, bootstrap.Catalog.CreateSetup("ronaldo", "neymar"));
            RoundController controller = bootstrap.Controller;

            bool sawSlowMotion = false, sawConfetti = false, sawBigText = false;
            yield return WaitUntil(() =>
            {
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                if (CountConfetti(bootstrap) > 0) sawConfetti = true;
                if (controller.Hud.BigGoalText == "BUT !") sawBigText = true;
                return controller.IsMatchComplete;
            }, "fin du match");
            Assert.AreEqual(0, fakes.Count, "Aucune cinématique chargée pour Neymar.");
            Assert.IsNull(controller.FinalCinematic);
            Assert.IsTrue(sawSlowMotion, "Ralenti habituel.");
            Assert.IsTrue(sawConfetti, "Confettis habituels.");
            Assert.IsTrue(sawBigText, "Gros « BUT ! » habituel.");
            Assert.AreEqual(RoundOutcome.CpuWins, controller.Match.Match.Winner);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator CpuRonaldo_PlaysTheVariantOfThePlayerCharacter([ValueSource(nameof(Opponents))] string playerCharacter)
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 0.5f);
            // Le joueur rate tout : c'est Ronaldo (ordi) qui marque le but décisif, le perso du joueur est le gardien.
            bootstrap.Restart(AutoPlayMode.MissEverything, bootstrap.Catalog.CreateSetup(playerCharacter, "ronaldo"));
            RoundController controller = bootstrap.Controller;

            bool sawPlaying = false, sawSlowMotion = false;
            yield return WaitUntil(() =>
            {
                if (controller.FinalCinematic != null && controller.FinalCinematic.IsPlaying) sawPlaying = true;
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                return controller.IsMatchComplete;
            }, "fin du match, " + playerCharacter + " contre Ronaldo");
            Assert.AreEqual(1, fakes.Count);
            StringAssert.EndsWith(VariantFor(playerCharacter), fakes[0].Url, "La cinématique suit la tenue, joueur ou ordi.");
            Assert.IsTrue(sawPlaying);
            Assert.IsFalse(sawSlowMotion);
            Assert.AreEqual(RoundOutcome.CpuWins, controller.Match.Match.Winner);
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator OpponentWithoutVariant_KeepsTheUsualEffect()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            // Un nouvel adversaire sans vidéo : on retire la variante de Neymar (la tenue n'a pas de cinématique commune).
            OutfitAsset ronaldo = bootstrap.Characters[0].Outfit(0);
            Assert.IsTrue(string.IsNullOrWhiteSpace(ronaldo.finalGoalCinematic));
            Assert.AreEqual(1, ronaldo.finalGoalCinematicsByOpponent.RemoveAll(v => v.opponentId == "neymar"));
            UseFakePlayer(bootstrap, 2f).Restart(AutoPlayMode.PerfectPlayer, bootstrap.Catalog.CreateSetup("ronaldo", "neymar"));
            RoundController controller = bootstrap.Controller;

            bool sawSlowMotion = false, sawConfetti = false;
            yield return WaitUntil(() =>
            {
                if (controller.InFinalSlowMotion) sawSlowMotion = true;
                if (CountConfetti(bootstrap) > 0) sawConfetti = true;
                return controller.IsMatchComplete;
            }, "fin du match");
            Assert.AreEqual(0, fakes.Count, "Aucune vidéo chargée contre un adversaire sans variante.");
            Assert.IsNull(controller.FinalCinematic);
            Assert.IsTrue(sawSlowMotion, "Repli : ralenti habituel.");
            Assert.IsTrue(sawConfetti, "Repli : confettis habituels.");
            Assert.AreEqual(2, controller.Match.Match.Scoreboard.PlayerGoals);
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator ReplayAfterCinematic_AndMenuDuringCinematic_LeaveNothingBehind()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            UseFakePlayer(bootstrap, 1f).Restart(AutoPlayMode.PerfectPlayer);
            RoundController previous = bootstrap.Controller;
            yield return WaitUntil(() => previous.IsMatchComplete, "fin du premier match");
            Assert.IsTrue(previous.FinalCinematic.Completed);

            previous.Hud.ReplayButton.onClick.Invoke();
            yield return null;
            yield return null;
            RoundController current = bootstrap.Controller;
            Assert.AreNotSame(previous, current);
            Assert.IsNull(current.FinalCinematic);
            AssertNoCinematicLeft(bootstrap, "après Rejouer");
            Assert.AreEqual(0, current.Match.Match.Scoreboard.PlayerGoals);
            Assert.AreEqual(1f, Time.timeScale, 1e-4f);

            // Deuxième match : retour au menu en pleine cinématique (vidéo longue).
            bootstrap.CinematicPlayerFactory = parent =>
            {
                var fake = new FakeCinematicPlayer(60f, false);
                fakes.Add(fake);
                return fake;
            };
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            current = bootstrap.Controller;
            AudioSource music = current.GetComponent<AudioSource>();
            yield return WaitUntil(() => current.FinalCinematic != null && current.FinalCinematic.IsPlaying, "cinématique du deuxième match");
            Assert.IsNotNull(current.FinalCinematic.Overlay);

            bootstrap.ReturnToMenu();
            yield return null;
            yield return null;
            Assert.IsNotNull(bootstrap.Menu, "Écran titre affiché.");
            Assert.IsTrue(fakes[fakes.Count - 1].Released, "Lecteur libéré au Menu.");
            AssertNoCinematicLeft(bootstrap, "après Menu");
            Assert.AreEqual(1f, Time.timeScale, 1e-4f);
            Assert.IsTrue(music == null, "La musique du match est détruite avec lui.");
        }

        static void AssertNoCinematicLeft(RoundBootstrap bootstrap, string when)
        {
            foreach (Transform t in bootstrap.GetComponentsInChildren<Transform>(true))
                StringAssert.DoesNotStartWith("Cinématique", t.name, "Objet de cinématique restant " + when);
            Assert.AreEqual(0, Object.FindObjectsByType<VideoPlayer>().Length, "VideoPlayer restant " + when);
        }

        static int CountConfetti(RoundBootstrap bootstrap)
        {
            int count = 0;
            foreach (SpriteRenderer r in bootstrap.GetComponentsInChildren<SpriteRenderer>())
                if (r.name == "Confetti") count++;
            return count;
        }
    }

    /// <summary>Faux lecteur : prêt tout de suite (ou en erreur), « lit » pendant une durée donnée en temps réel.</summary>
    sealed class FakeCinematicPlayer : ICinematicPlayer
    {
        readonly float duration;
        readonly bool fails;
        Texture2D texture;
        float startedAt;
        CinematicState state = CinematicState.Idle;

        public FakeCinematicPlayer(float duration, bool fails)
        {
            this.duration = duration;
            this.fails = fails;
        }

        public bool Released { get; private set; }
        public string Url { get; private set; }

        public CinematicState State
        {
            get
            {
                if (state == CinematicState.Playing && Time >= duration) state = CinematicState.Finished;
                return state;
            }
        }

        public Texture Texture => texture;
        public double Time => state == CinematicState.Playing || state == CinematicState.Finished
            ? UnityEngine.Time.unscaledTime - startedAt : 0d;
        public string Error => fails ? "Erreur simulée" : null;

        public void Prepare(string url)
        {
            Url = url;
            if (fails) { state = CinematicState.Failed; return; }
            texture = new Texture2D(16, 9);
            state = CinematicState.Ready;
        }

        public void Play()
        {
            if (state != CinematicState.Ready) return;
            startedAt = UnityEngine.Time.unscaledTime;
            state = CinematicState.Playing;
        }

        public void Release()
        {
            Released = true;
            if (state != CinematicState.Failed) state = CinematicState.Finished;
            if (texture != null) Object.Destroy(texture);
            texture = null;
        }
    }
}
