using System;

namespace Game.Domain
{
    /// <summary>Écarts de timing tolérés, en secondes, de part et d'autre de la note.</summary>
    public sealed class TimingWindows
    {
        public TimingWindows(double perfect, double ok)
        {
            if (perfect <= 0) throw new ArgumentOutOfRangeException(nameof(perfect), "La fenêtre Parfait doit être positive.");
            if (ok < perfect) throw new ArgumentOutOfRangeException(nameof(ok), "La fenêtre OK doit être au moins égale à la fenêtre Parfait.");
            Perfect = perfect;
            Ok = ok;
        }

        public double Perfect { get; }
        public double Ok { get; }

        /// <param name="offset">Instant de l'appui moins instant de la note (négatif = en avance).</param>
        public Judgement Judge(double offset)
        {
            double distance = Math.Abs(offset);
            if (distance <= Perfect) return Judgement.Perfect;
            if (distance <= Ok) return Judgement.Ok;
            return Judgement.Miss;
        }
    }
}
