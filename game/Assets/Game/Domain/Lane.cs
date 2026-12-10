namespace Game.Domain
{
    /// <summary>
    /// Actions logiques du rappeur : ce que la note demande, sans rien dire du périphérique.
    /// Les quatre directions servent dans tous les modes ; <see cref="Pass"/> et <see cref="Dribble"/> s'ajoutent en
    /// <see cref="Difficulty.Hard"/>. La touche ou le bouton qui déclenche chaque action est choisi dans Presentation
    /// (GameControls) : changer de bouton ne touche ni aux motifs, ni au jugement, ni à l'ordinateur.
    /// </summary>
    public enum Lane
    {
        Left = 0,
        Down = 1,
        Up = 2,
        Right = 3,
        /// <summary>Passe : cinquième action, mode Difficile (affichée Croix).</summary>
        Pass = 4,
        /// <summary>Dribble : sixième action, mode Difficile (affichée Rond).</summary>
        Dribble = 5,
    }
}
