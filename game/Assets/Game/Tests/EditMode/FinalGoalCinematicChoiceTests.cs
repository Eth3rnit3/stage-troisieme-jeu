using Game.Application;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class FinalGoalCinematicChoiceTests
    {
        static readonly (string, string)[] Variants =
        {
            ("messi", "Cinematics/CR7_2017_ButFinal_vs_Messi.mp4"),
            ("neymar", "Cinematics/CR7_2017_ButFinal_vs_Neymar.mp4"),
            ("ronaldo", " Cinematics/CR7_2017_ButFinal_vs_Ronaldo.mp4 "),
            ("benzema", ""),
        };

        [Test]
        public void PicksTheVariantOfTheOpponent()
        {
            Assert.AreEqual("Cinematics/CR7_2017_ButFinal_vs_Messi.mp4", FinalGoalCinematicChoice.For(Variants, null, "messi"));
            Assert.AreEqual("Cinematics/CR7_2017_ButFinal_vs_Neymar.mp4", FinalGoalCinematicChoice.For(Variants, null, "Neymar"));
            Assert.AreEqual("Cinematics/CR7_2017_ButFinal_vs_Ronaldo.mp4", FinalGoalCinematicChoice.For(Variants, null, " ronaldo "),
                "Miroir : Ronaldo contre Ronaldo, noms rognés.");
        }

        [Test]
        public void OpponentWithoutVariant_UsesTheCommonFileOrNothing()
        {
            Assert.IsNull(FinalGoalCinematicChoice.For(Variants, null, "zidane"));
            Assert.IsNull(FinalGoalCinematicChoice.For(Variants, "  ", "benzema"), "Variante vide = pas de variante.");
            Assert.AreEqual("Cinematics/Commune.mp4", FinalGoalCinematicChoice.For(Variants, " Cinematics/Commune.mp4", "zidane"));
        }

        [Test]
        public void NoVariants_UsesTheCommonFile()
        {
            Assert.AreEqual("Cinematics/Commune.mp4", FinalGoalCinematicChoice.For(null, "Cinematics/Commune.mp4", "messi"));
            Assert.IsNull(FinalGoalCinematicChoice.For(null, null, null));
        }
    }
}
