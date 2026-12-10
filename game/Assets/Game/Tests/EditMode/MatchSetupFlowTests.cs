using Game.Application;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>Parcours des menus (pile d'écrans) : ordre des écrans, retour, curseurs mémorisés, configuration produite.</summary>
    public class MatchSetupFlowTests
    {
        static readonly SetupStep[] Path =
        {
            SetupStep.Title, SetupStep.Mode, SetupStep.PlayerCharacter, SetupStep.PlayerOutfit,
            SetupStep.CpuCharacter, SetupStep.CpuOutfit, SetupStep.Map, SetupStep.Song, SetupStep.Difficulty, SetupStep.Versus,
        };

        [Test]
        public void EnterOnEveryScreen_GoesThroughAllScreens_ToRonaldoVsMessi()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());

            foreach (SetupStep step in Path)
            {
                Assert.AreEqual(step, flow.Step);
                Assert.IsNull(flow.Result, "Pas de configuration avant la fin du parcours.");
                Assert.IsTrue(flow.Confirm(), "Entrée sur " + step);
            }

            Assert.AreEqual(SetupStep.Ready, flow.Step);
            MatchSetup setup = flow.Result;
            Assert.AreEqual("ronaldo", setup.Player.Character.Id);
            Assert.AreEqual("messi", setup.Cpu.Character.Id, "Par défaut, l'ordi part sur un autre personnage.");
            Assert.AreEqual("City Night", setup.Map.DisplayName);
            Assert.AreEqual("Bitume", setup.Song.DisplayName);
            Assert.IsFalse(flow.Confirm(), "Rien après Ready.");
            Assert.IsFalse(flow.Back(), "Une fois prêt, le match commence : pas de retour.");
        }

        [Test]
        public void Back_ReturnsToPreviousScreen_AtEveryStep_AndNotPastTitle()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());
            Assert.IsFalse(flow.Back(), "Pas d'écran avant le titre.");

            for (int i = 1; i < Path.Length; i++)
            {
                flow.Confirm();
                Assert.AreEqual(Path[i], flow.Step);
                Assert.AreEqual(i, flow.Depth);
                Assert.IsTrue(flow.Back());
                Assert.AreEqual(Path[i - 1], flow.Step, "Échap sur " + Path[i]);
                flow.Confirm();
            }
        }

        [Test]
        public void CpuCanPickTheSameCharacter_AndSidesAreKept()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());
            flow.Confirm(); // titre
            flow.Confirm(); // mode
            flow.MoveCursor(1); // Messi
            flow.Confirm();
            flow.Confirm(); // tenue
            Assert.AreEqual(SetupStep.CpuCharacter, flow.Step);
            Assert.IsTrue(flow.SetCursor(1), "Messi aussi pour l'ordi.");
            flow.Confirm();
            flow.Confirm();
            flow.Confirm(); // map
            flow.MoveCursor(1); // Dernier Round
            flow.Confirm();
            flow.Confirm(); // difficulté
            flow.Confirm(); // VS

            MatchSetup setup = flow.Result;
            Assert.AreEqual("messi", setup.Player.Character.Id);
            Assert.AreEqual("messi", setup.Cpu.Character.Id);
            Assert.IsTrue(setup.IsMirrorMatch);
            Assert.AreEqual(125, setup.Song.Bpm);
        }

        [Test]
        public void ComingSoonMode_CannotBeHighlightedOrChosen()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());
            flow.Confirm();
            Assert.AreEqual(SetupStep.Mode, flow.Step);
            Assert.AreEqual(2, flow.OptionCount);
            Assert.IsTrue(flow.IsAvailable((int)GameMode.PlayerVsCpu));
            Assert.IsFalse(flow.IsAvailable((int)GameMode.TwoPlayers));
            Assert.IsFalse(flow.SetCursor((int)GameMode.TwoPlayers));
            flow.MoveCursor(1);
            Assert.AreEqual((int)GameMode.PlayerVsCpu, flow.Cursor, "Le curseur saute la carte « Bientôt ».");
        }

        [Test]
        public void Cursor_WrapsAround_AndBackKeepsThePreviousChoiceHighlighted()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());
            flow.Confirm();
            flow.Confirm();
            Assert.AreEqual(0, flow.Cursor);
            flow.MoveCursor(-1);
            Assert.AreEqual(1, flow.Cursor, "Boucle vers le dernier.");
            flow.MoveCursor(1);
            Assert.AreEqual(0, flow.Cursor);

            flow.MoveCursor(1);
            flow.Confirm(); // Messi
            Assert.AreEqual(1, flow.PlayerCharacterIndex);
            flow.Back();
            Assert.AreEqual(SetupStep.PlayerCharacter, flow.Step);
            Assert.AreEqual(1, flow.Cursor, "Le curseur revient sur Messi.");
        }

        [Test]
        public void WithoutVersusScreen_SongChoiceMakesTheSetupReady()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog(), showVersus: false);
            for (int i = 0; i < 7; i++) flow.Confirm();
            Assert.AreEqual(SetupStep.Song, flow.Step);
            flow.Confirm();
            Assert.AreEqual(SetupStep.Difficulty, flow.Step);
            flow.Confirm();
            Assert.AreEqual(SetupStep.Ready, flow.Step);
            Assert.IsNotNull(flow.Result);
        }

        [Test]
        public void PreviousSetup_StartsCursorsOnItsChoices()
        {
            GameCatalog catalog = MatchSetupTests.Catalog(secondMap: true);
            MatchSetup previous = catalog.CreateSetup(1, 0, 1, 0, 1, 1);
            var flow = new MatchSetupFlow(catalog, true, previous);

            Assert.AreEqual(SetupStep.Title, flow.Step, "Retour au menu : on repart du titre.");
            Assert.AreEqual(1, flow.CursorOf(SetupStep.PlayerCharacter));
            Assert.AreEqual(1, flow.CursorOf(SetupStep.CpuCharacter));
            Assert.AreEqual(1, flow.CursorOf(SetupStep.Map));
            Assert.AreEqual(1, flow.CursorOf(SetupStep.Song));
            Assert.AreEqual(-1, flow.PlayerCharacterIndex, "Rien n'est choisi tant que l'écran n'est pas validé.");

            for (int i = 0; i < Path.Length; i++) flow.Confirm();
            Assert.IsTrue(flow.Result.SameChoicesAs(previous), "Entrée partout redonne la même configuration.");
        }

        [Test]
        public void SetupWithSong_UsesChoicesMadeSoFar()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());
            MatchSetup setup = flow.SetupWithSong(1);
            Assert.AreEqual("ronaldo", setup.Player.Character.Id);
            Assert.AreEqual("messi", setup.Cpu.Character.Id);
            Assert.AreEqual(1, setup.SongIndex);
        }

        [TestCase(1, 3, 1)]
        [TestCase(2, 3, 2)]
        [TestCase(3, 3, 3)]
        [TestCase(4, 3, 2)]
        [TestCase(5, 3, 3)]
        [TestCase(6, 3, 3)]
        [TestCase(7, 3, 3)]
        public void GridColumns_FillsRowsEvenly(int count, int maxColumns, int expected)
        {
            Assert.AreEqual(expected, MatchSetupFlow.GridColumns(count, maxColumns));
        }

        [Test]
        public void FourCharacters_TwoByTwoGrid_ArrowsMoveInTwoDimensions()
        {
            // Grille 2 × 2 : Ronaldo Messi / Benzema Neymar.
            var flow = new MatchSetupFlow(CatalogWithCharacters(4));
            flow.Confirm(); // titre
            flow.Confirm(); // mode
            Assert.AreEqual(SetupStep.PlayerCharacter, flow.Step);
            int columns = MatchSetupFlow.GridColumns(4, 3);
            Assert.AreEqual(2, columns);

            Assert.AreEqual(0, flow.Cursor);
            flow.MoveCursorInGrid(0, 1, columns);
            Assert.AreEqual(2, flow.Cursor, "Bas : Ronaldo → Benzema.");
            flow.MoveCursorInGrid(1, 0, columns);
            Assert.AreEqual(3, flow.Cursor, "Droite : Benzema → Neymar.");
            flow.MoveCursorInGrid(0, -1, columns);
            Assert.AreEqual(1, flow.Cursor, "Haut : Neymar → Messi.");
            flow.MoveCursorInGrid(0, -1, columns);
            Assert.AreEqual(3, flow.Cursor, "Haut depuis la première ligne : retour en bas, même colonne.");
            flow.MoveCursorInGrid(0, 1, columns);
            Assert.AreEqual(1, flow.Cursor, "Bas depuis la dernière ligne : retour en haut.");
            flow.MoveCursorInGrid(1, 0, columns);
            Assert.AreEqual(2, flow.Cursor, "Droite au bout d'une ligne : début de la suivante.");
            flow.MoveCursorInGrid(-1, 0, columns);
            Assert.AreEqual(1, flow.Cursor);
        }

        [Test]
        public void IncompleteLastRow_IsCentered_DownGoesToNearestCase()
        {
            // 3 + 1 : la case seule de la seconde ligne est centrée sous la deuxième.
            var flow = new MatchSetupFlow(CatalogWithCharacters(4));
            flow.Confirm();
            flow.Confirm();
            for (int start = 0; start < 3; start++)
            {
                flow.SetCursor(start);
                flow.MoveCursorInGrid(0, 1, 3);
                Assert.AreEqual(3, flow.Cursor, "Bas depuis la case " + start);
            }
            flow.MoveCursorInGrid(0, 1, 3);
            Assert.AreEqual(1, flow.Cursor, "Bas depuis la case seule : la case du milieu au-dessus (en boucle).");
        }

        [Test]
        public void SingleRow_VerticalArrows_DoNotMoveTheCursor()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());
            flow.Confirm();
            flow.Confirm();
            flow.MoveCursorInGrid(0, 1, 2);
            Assert.AreEqual(0, flow.Cursor);
            flow.MoveCursorInGrid(0, -1, 2);
            Assert.AreEqual(0, flow.Cursor);
        }

        static GameCatalog CatalogWithCharacters(int count)
        {
            string[] names = { "Ronaldo", "Messi", "Benzema", "Neymar", "Zidane" };
            var characters = new CharacterDefinition[count];
            for (int i = 0; i < count; i++)
                characters[i] = new CharacterDefinition(names[i].ToLowerInvariant(), names[i],
                    new[] { new OutfitDefinition("tenue", "Tenue") });
            return new GameCatalog(characters, new[] { new MapDefinition("city-night", "City Night") },
                new[] { new SongDefinition("Bitume", 90, 0) });
        }
    }
}
