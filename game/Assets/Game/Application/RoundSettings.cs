namespace Game.Application
{
    /// <summary>Réglages d'un round, modifiables depuis l'Inspecteur Unity puis transmis tels quels.</summary>
    public sealed class RoundSettings
    {
        /// <summary>Tempo du beat.</summary>
        public double Bpm = 100;
        /// <summary>Instant (s) du premier temps dans le fichier audio du beat.</summary>
        public double BeatOffsetSeconds = 0;
        /// <summary>Temps de décompte avant la première flèche.</summary>
        public int IntroBeats = 4;
        /// <summary>Temps entre la dernière flèche et l'ouverture du QTE.</summary>
        public int BeatsBeforeQte = 2;
        public double QteDurationSeconds = 1.2;
        public double PerfectWindowSeconds = 0.07;
        public double OkWindowSeconds = 0.15;
        public int PerfectPoints = 100;
        public int OkPoints = 50;
        public int QteBonus = 300;
        /// <summary>Score fixe de l'ordinateur, à battre strictement.</summary>
        public int CpuScore = 1100;
        /// <summary>Nombre de buts (rounds gagnés) pour remporter le match.</summary>
        public int GoalsToWin = 2;

        public double SecondsPerBeat => 60.0 / Bpm;
        public double FirstNoteTime => BeatOffsetSeconds + IntroBeats * SecondsPerBeat;
    }
}
