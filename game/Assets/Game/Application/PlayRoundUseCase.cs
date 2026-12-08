using System;
using System.Collections.Generic;
using Game.Domain;

namespace Game.Application
{
    /// <summary>
    /// Cas d'usage « jouer un round en tour par tour » : le joueur rappe, puis, après une courte pause,
    /// l'ordinateur rappe le même motif en suivant son plan. Le beat repart au début de chaque tour
    /// et le but est inscrit au match une seule fois, à la fin du tour de l'ordinateur.
    /// </summary>
    public sealed class PlayRoundUseCase
    {
        readonly IMusicClock clock;
        readonly Match match;
        readonly CpuPlan cpuPlan;
        readonly double pauseBetweenTurns;
        readonly double turnStartDelay;
        readonly List<PressResult> cpuResults = new List<PressResult>();
        int nextCpuPress;
        bool resultRecorded;

        /// <param name="turnStartDelay">Délai avant le beat du tour de l'ordinateur, en plus de la pause.</param>
        public PlayRoundUseCase(RoundRules rules, IMusicClock clock, Match match, CpuPlan cpuPlan,
            double pauseBetweenTurns, double turnStartDelay)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.match = match ?? throw new ArgumentNullException(nameof(match));
            this.cpuPlan = cpuPlan ?? throw new ArgumentNullException(nameof(cpuPlan));
            if (pauseBetweenTurns < 0) throw new ArgumentOutOfRangeException(nameof(pauseBetweenTurns));
            this.pauseBetweenTurns = pauseBetweenTurns;
            this.turnStartDelay = Math.Max(0, turnStartDelay);
            Battle = new BattleRound(rules);
            RoundNumber = match.CurrentRoundNumber;
        }

        public BattleRound Battle { get; }
        public BattlePhase Phase => Battle.Phase;
        public Side ActiveSide => Battle.ActiveSide;
        /// <summary>Tour en cours (celui du joueur, puis celui de l'ordinateur).</summary>
        public RapTurn CurrentTurn => Battle.ActiveTurn;
        public RoundRules Rules => Battle.Rules;
        public IReadOnlyList<Note> Notes => Battle.Rules.Notes;
        public CpuPlan CpuPlan => cpuPlan;
        /// <summary>Numéro du round dans le match (à partir de 1).</summary>
        public int RoundNumber { get; }
        public Scoreboard Scoreboard => match.Scoreboard;
        public double Now => clock.Now;

        /// <summary>
        /// À appeler à chaque frame avant les appuis. Fait avancer le tour en cours et renvoie ses notes
        /// ratées depuis l'appel précédent. À la fin du tour du joueur, relance le beat pour l'ordinateur.
        /// </summary>
        public IReadOnlyList<int> Update()
        {
            IReadOnlyList<int> missed = CurrentTurn.Advance(clock.Now);
            if (Battle.Phase == BattlePhase.PlayerTurn && Battle.PlayerTurn.IsFinished)
            {
                Battle.StartCpuTurn();
                clock.Start(pauseBetweenTurns + turnStartDelay);
            }
            RecordResultIfFinished();
            return missed;
        }

        /// <summary>Appui du joueur ; ignoré (null) pendant le tour de l'ordinateur.</summary>
        public PressResult? Press(Lane lane) =>
            Battle.Phase == BattlePhase.PlayerTurn ? Battle.PlayerTurn.Press(lane, clock.Now) : null;

        /// <summary>Espace pendant le QTE du joueur ; ignoré pendant le tour de l'ordinateur.</summary>
        public bool PressQte()
        {
            if (Battle.Phase != BattlePhase.PlayerTurn) return false;
            bool success = Battle.PlayerTurn.PressQte(clock.Now);
            Update();
            return success;
        }

        /// <summary>
        /// Joue les appuis de l'ordinateur arrivés à échéance, à l'instant prévu par son plan
        /// (le jugement ne dépend pas de la cadence d'affichage). À appeler avant <see cref="Update"/>.
        /// </summary>
        public IReadOnlyList<PressResult> PlayDueCpuPresses()
        {
            cpuResults.Clear();
            if (Battle.Phase != BattlePhase.CpuTurn) return cpuResults;
            double now = clock.Now;
            IReadOnlyList<CpuPress> presses = cpuPlan.Presses;
            while (nextCpuPress < presses.Count && presses[nextCpuPress].Time <= now)
            {
                CpuPress press = presses[nextCpuPress++];
                PressResult? result = Battle.CpuTurn.Press(press.Lane, press.Time);
                if (result.HasValue) cpuResults.Add(result.Value);
            }
            return cpuResults;
        }

        /// <summary>Espace de l'ordinateur, si son plan le prévoit et que l'instant est passé. À appeler après <see cref="Update"/>.</summary>
        public bool PlayDueCpuQte()
        {
            if (Battle.Phase != BattlePhase.CpuTurn || !cpuPlan.QtePressTime.HasValue) return false;
            double time = cpuPlan.QtePressTime.Value;
            if (clock.Now < time || Battle.CpuTurn.Phase != TurnPhase.Qte) return false;
            bool success = Battle.CpuTurn.PressQte(time);
            RecordResultIfFinished();
            return success;
        }

        void RecordResultIfFinished()
        {
            Battle.RefreshResult();
            if (resultRecorded || Battle.Phase != BattlePhase.Finished) return;
            match.RecordRound(Battle.Result.Outcome);
            resultRecorded = true;
        }
    }
}
