using System;
using System.Collections.Generic;
using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// Placement des notes et du QTE pour chaque morceau : les motifs sont écrits en temps,
    /// le tempo et le décalage du morceau les placent en secondes dans le clip.
    /// </summary>
    public class SongTimingTests
    {
        const double Millisecond = 0.001;
        const int BeatsPerClip = 24;
        const int RoundsToCheck = 3;

        public static IEnumerable<TestCaseData> Songs()
        {
            // Morceau, temps attendu du premier appui, début attendu du QTE (depuis le début du clip).
            yield return new TestCaseData(new SongDefinition("Bitume", 90, 0), 2.6667, 13.333).SetName("{m}(Bitume, 90 BPM)");
            yield return new TestCaseData(new SongDefinition("Dernier Round", 125, 0), 1.92, 9.6).SetName("{m}(Dernier Round, 125 BPM)");
            // Un décalage décale tout le match du même nombre de secondes.
            yield return new TestCaseData(new SongDefinition("Avec décalage", 125, 0.25), 2.17, 9.85).SetName("{m}(Décalage 0,25 s, 125 BPM)");
        }

        static RoundSettings SettingsFor(SongDefinition song)
        {
            var settings = new RoundSettings();
            song.ApplyTo(settings);
            return settings;
        }

        [TestCaseSource(nameof(Songs))]
        public void FirstPress_ComesAfterFourBeats(SongDefinition song, double expectedFirstPress, double expectedQte)
        {
            RoundSettings settings = SettingsFor(song);
            double formula = 4 * 60.0 / song.Bpm + song.BeatOffsetSeconds;
            Assert.AreEqual(formula, settings.FirstNoteTime, 1e-9);
            Assert.AreEqual(expectedFirstPress, settings.FirstNoteTime, Millisecond);
            for (int round = 0; round < RoundsToCheck; round++)
            {
                RoundRules rules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(round));
                Assert.AreEqual(formula, rules.Notes[0].Time, 1e-9, $"Round {round + 1} : premier appui.");
            }
        }

        [TestCaseSource(nameof(Songs))]
        public void Qte_StartsOnBeatTwenty(SongDefinition song, double expectedFirstPress, double expectedQte)
        {
            RoundSettings settings = SettingsFor(song);
            for (int round = 0; round < RoundsToCheck; round++)
            {
                RoundRules rules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(round));
                Assert.AreEqual(song.BeatOffsetSeconds + 20 * 60.0 / song.Bpm, rules.QteStart, 1e-9, $"Round {round + 1}");
                Assert.AreEqual(expectedQte, rules.QteStart, Millisecond, $"Round {round + 1}");
            }
        }

        [TestCaseSource(nameof(Songs))]
        public void EveryNote_FallsOnABeatOrHalfBeat(SongDefinition song, double expectedFirstPress, double expectedQte)
        {
            RoundSettings settings = SettingsFor(song);
            for (int round = 0; round < RoundsToCheck; round++)
            {
                RoundRules rules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(round));
                foreach (Note note in rules.Notes)
                {
                    double halfBeats = (note.Time - song.BeatOffsetSeconds) / song.SecondsPerBeat * 2;
                    Assert.AreEqual(Math.Round(halfBeats), halfBeats, 1e-6,
                        $"Round {round + 1} : note à {note.Time:0.####} s hors temps / demi-temps.");
                }
            }
        }

        [TestCaseSource(nameof(Songs))]
        public void Pattern_FitsInTwentyFourBeats(SongDefinition song, double expectedFirstPress, double expectedQte)
        {
            RoundSettings settings = SettingsFor(song);
            double clipEnd = song.BeatOffsetSeconds + BeatsPerClip * song.SecondsPerBeat;
            for (int round = 0; round < RoundsToCheck; round++)
            {
                RoundRules rules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(round));
                Assert.Less(rules.Notes[rules.Notes.Count - 1].Time, rules.QteStart, $"Round {round + 1}");
                Assert.LessOrEqual(rules.QteEnd, clipEnd, $"Round {round + 1} : le QTE doit finir avant le temps {BeatsPerClip}.");
            }
        }

        [Test]
        public void ApplyTo_ChangesOnlyTempoAndOffset()
        {
            var settings = new RoundSettings { IntroBeats = 4, QteDurationSeconds = 1.2, GoalsToWin = 2 };
            new SongDefinition("Dernier Round", 125, 0.1).ApplyTo(settings);
            Assert.AreEqual(125, settings.Bpm);
            Assert.AreEqual(0.1, settings.BeatOffsetSeconds);
            Assert.AreEqual(4, settings.IntroBeats);
            Assert.AreEqual(1.2, settings.QteDurationSeconds);
            Assert.AreEqual(2, settings.GoalsToWin);
        }

        [Test]
        public void Label_ShowsNameAndTempo()
        {
            Assert.AreEqual("Bitume — 90 BPM", new SongDefinition("Bitume", 90, 0).Label);
            Assert.AreEqual("Dernier Round — 125 BPM", new SongDefinition(" Dernier Round ", 125, 0).Label);
            Assert.AreEqual("Lent — 87.5 BPM", new SongDefinition("Lent", 87.5, 0).Label);
        }

        [Test]
        public void InvalidSong_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new SongDefinition(" ", 90, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SongDefinition("Bitume", 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SongDefinition("Bitume", double.NaN, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SongDefinition("Bitume", 90, -0.1));
            Assert.Throws<ArgumentNullException>(() => new SongDefinition("Bitume", 90, 0).ApplyTo(null));
        }

        [Test]
        public void PlayMatch_UsesTheAppliedSongForEveryRound()
        {
            var settings = new RoundSettings();
            new SongDefinition("Dernier Round", 125, 0).ApplyTo(settings);
            var match = new PlayMatchUseCase(settings, new FakeClock(), new Random(1));
            PlayRoundUseCase round = match.StartNextRound(0);
            Assert.AreEqual(1.92, round.Notes[0].Time, 1e-9);
            Assert.AreEqual(9.6, round.Rules.QteStart, 1e-9);
        }
    }
}
