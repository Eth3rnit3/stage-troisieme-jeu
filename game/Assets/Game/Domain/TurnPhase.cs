namespace Game.Domain
{
    public enum TurnPhase
    {
        /// <summary>Le rappeur appuie sur les flèches en rythme.</summary>
        Rhythm,
        /// <summary>Le QTE Espace est ouvert.</summary>
        Qte,
        /// <summary>Le tour est terminé, son score est définitif.</summary>
        Finished
    }
}
