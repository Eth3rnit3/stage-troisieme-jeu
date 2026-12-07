namespace Game.Domain
{
    /// <summary>Une note à jouer : une flèche attendue à un instant précis du morceau (en secondes).</summary>
    public readonly struct Note
    {
        public Note(double time, Lane lane)
        {
            Time = time;
            Lane = lane;
        }

        public double Time { get; }
        public Lane Lane { get; }
    }
}
