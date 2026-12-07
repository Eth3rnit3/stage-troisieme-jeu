using System;

namespace Game.Domain
{
    /// <summary>Points gagnés selon la qualité des appuis et le QTE final.</summary>
    public sealed class ScoringRules
    {
        public ScoringRules(int perfectPoints, int okPoints, int qteBonus)
        {
            if (perfectPoints < 0 || okPoints < 0 || qteBonus < 0)
                throw new ArgumentOutOfRangeException(nameof(perfectPoints), "Les points ne peuvent pas être négatifs.");
            PerfectPoints = perfectPoints;
            OkPoints = okPoints;
            QteBonus = qteBonus;
        }

        public int PerfectPoints { get; }
        public int OkPoints { get; }
        public int QteBonus { get; }

        public int PointsFor(Judgement judgement)
        {
            switch (judgement)
            {
                case Judgement.Perfect: return PerfectPoints;
                case Judgement.Ok: return OkPoints;
                default: return 0;
            }
        }
    }
}
