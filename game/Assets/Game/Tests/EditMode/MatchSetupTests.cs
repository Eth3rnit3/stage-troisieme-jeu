using System;
using Game.Application;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>Catalogue des personnages, tenues, maps et morceaux, et configuration d'un match (MatchSetup).</summary>
    public class MatchSetupTests
    {
        internal static GameCatalog Catalog(bool secondMap = false) => new GameCatalog(
            new[]
            {
                new CharacterDefinition("ronaldo", "Ronaldo", new[] { new OutfitDefinition("rm-2017", "Real Madrid 2017") }),
                new CharacterDefinition("messi", "Messi", new[] { new OutfitDefinition("rm-2016", "Real Madrid 2016") }),
            },
            secondMap
                ? new[] { new MapDefinition("city-night", "City Night"), new MapDefinition("stade", "Stade") }
                : new[] { new MapDefinition("city-night", "City Night") },
            new[] { new SongDefinition("Bitume", 90, 0), new SongDefinition("Dernier Round", 125, 0) });

        [Test]
        public void CreateSetup_KeepsBothFighters_MapAndSong()
        {
            MatchSetup setup = Catalog().CreateSetup(0, 0, 1, 0, 0, 1);

            Assert.AreEqual("Ronaldo", setup.Player.Character.DisplayName);
            Assert.AreEqual("Real Madrid 2017", setup.Player.Outfit.Label);
            Assert.AreEqual("Messi", setup.Cpu.Character.DisplayName);
            Assert.AreEqual("Real Madrid 2016", setup.Cpu.Outfit.Label);
            Assert.AreEqual("City Night", setup.Map.DisplayName);
            Assert.AreEqual(1, setup.SongIndex);
            Assert.AreEqual(125, setup.Song.Bpm);
            Assert.IsFalse(setup.IsMirrorMatch);
        }

        [Test]
        public void SameCharacterOnBothSides_IsAllowed_AsMirrorMatch()
        {
            MatchSetup setup = Catalog().CreateSetup("messi", "messi");

            Assert.AreEqual("messi", setup.Player.Character.Id);
            Assert.AreEqual("messi", setup.Cpu.Character.Id);
            Assert.IsTrue(setup.IsMirrorMatch);
        }

        [Test]
        public void SameChoicesAs_ComparesFightersOutfitsMapAndSong()
        {
            GameCatalog catalog = Catalog(secondMap: true);
            MatchSetup setup = catalog.CreateSetup(0, 0, 1, 0, 0, 0);

            Assert.IsTrue(setup.SameChoicesAs(catalog.CreateSetup(0, 0, 1, 0, 0, 0)));
            Assert.IsFalse(setup.SameChoicesAs(catalog.CreateSetup(1, 0, 0, 0, 0, 0)), "Côtés inversés.");
            Assert.IsFalse(setup.SameChoicesAs(catalog.CreateSetup(0, 0, 1, 0, 1, 0)), "Autre map.");
            Assert.IsFalse(setup.SameChoicesAs(catalog.CreateSetup(0, 0, 1, 0, 0, 1)), "Autre morceau.");
            Assert.IsFalse(setup.SameChoicesAs(null));
        }

        [TestCase(2, 0, 1, 0, 0, 0)]
        [TestCase(0, 1, 1, 0, 0, 0)]
        [TestCase(0, 0, -1, 0, 0, 0)]
        [TestCase(0, 0, 1, 3, 0, 0)]
        [TestCase(0, 0, 1, 0, 1, 0)]
        [TestCase(0, 0, 1, 0, 0, 2)]
        public void CreateSetup_RejectsIndexOutsideItsList(int pc, int po, int cc, int co, int map, int song)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Catalog().CreateSetup(pc, po, cc, co, map, song));
        }

        [Test]
        public void CreateSetup_ById_RejectsUnknownCharacter()
        {
            Assert.Throws<ArgumentException>(() => Catalog().CreateSetup("ronaldo", "zidane"));
        }

        [Test]
        public void Catalog_RequiresAtLeastOneOfEach_AndUniqueIds()
        {
            var ronaldo = new CharacterDefinition("ronaldo", "Ronaldo", new[] { new OutfitDefinition("a", "A") });
            var map = new MapDefinition("city-night", "City Night");
            var song = new SongDefinition("Bitume", 90, 0);

            Assert.Throws<ArgumentException>(() => new GameCatalog(new CharacterDefinition[0], new[] { map }, new[] { song }));
            Assert.Throws<ArgumentException>(() => new GameCatalog(new[] { ronaldo }, new MapDefinition[0], new[] { song }));
            Assert.Throws<ArgumentException>(() => new GameCatalog(new[] { ronaldo }, new[] { map }, new SongDefinition[0]));
            Assert.Throws<ArgumentException>(() => new GameCatalog(new[] { ronaldo, ronaldo }, new[] { map }, new[] { song }));
            Assert.Throws<ArgumentException>(() => new GameCatalog(new[] { ronaldo }, new[] { map, map }, new[] { song }));
        }

        [Test]
        public void Character_RequiresAnOutfit_WithUniqueIds()
        {
            Assert.Throws<ArgumentException>(() => new CharacterDefinition("x", "X", new OutfitDefinition[0]));
            Assert.Throws<ArgumentException>(() => new CharacterDefinition("x", "X",
                new[] { new OutfitDefinition("a", "A"), new OutfitDefinition("a", "B") }));
            Assert.Throws<ArgumentException>(() => new CharacterDefinition(" ", "X", new[] { new OutfitDefinition("a", "A") }));
            Assert.Throws<ArgumentException>(() => new OutfitDefinition("a", ""));
            Assert.Throws<ArgumentException>(() => new MapDefinition("", "City Night"));
        }

        [Test]
        public void Names_AreTrimmed()
        {
            var outfit = new OutfitDefinition(" rm ", "  Real Madrid 2017 ");
            var character = new CharacterDefinition(" ronaldo", "Ronaldo  ", new[] { outfit });

            Assert.AreEqual("rm", outfit.Id);
            Assert.AreEqual("Real Madrid 2017", outfit.Label);
            Assert.AreEqual("ronaldo", character.Id);
            Assert.AreEqual("Ronaldo", character.DisplayName);
        }
    }
}
