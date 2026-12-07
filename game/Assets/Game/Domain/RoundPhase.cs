namespace Game.Domain
{
    public enum RoundPhase
    {
        /// <summary>Le joueur appuie sur les flèches en rythme.</summary>
        Rhythm,
        /// <summary>Le QTE Espace est ouvert.</summary>
        Qte,
        /// <summary>Le round est terminé, le résultat est connu.</summary>
        Finished
    }
}
