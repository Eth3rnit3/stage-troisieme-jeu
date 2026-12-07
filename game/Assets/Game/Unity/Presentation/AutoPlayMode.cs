namespace Game.Unity.Presentation
{
    /// <summary>Joueur automatique, pour vérifier les deux issues du round sans toucher au clavier.</summary>
    public enum AutoPlayMode
    {
        /// <summary>Tu joues au clavier.</summary>
        Off,
        /// <summary>Appuie pile sur chaque note et réussit le QTE : le joueur gagne.</summary>
        PerfectPlayer,
        /// <summary>N'appuie sur rien : l'ordinateur gagne.</summary>
        MissEverything
    }
}
