namespace Game.Domain
{
    /// <summary>Résultat d'un appui sur une flèche.</summary>
    public readonly struct PressResult
    {
        public PressResult(int noteIndex, Judgement judgement, double offset, int points)
        {
            NoteIndex = noteIndex;
            Judgement = judgement;
            Offset = offset;
            Points = points;
        }

        /// <summary>Note consommée par l'appui, ou -1 si aucune note n'était à portée.</summary>
        public int NoteIndex { get; }
        public Judgement Judgement { get; }
        /// <summary>Instant de l'appui moins instant de la note (0 si aucune note).</summary>
        public double Offset { get; }
        public int Points { get; }
        public bool ConsumedNote => NoteIndex >= 0;
    }
}
