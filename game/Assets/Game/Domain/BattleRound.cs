using System;

namespace Game.Domain
{
    public enum BattlePhase
    {
        /// <summary>Le joueur rappe.</summary>
        PlayerTurn,
        /// <summary>L'ordinateur rappe le même motif.</summary>
        CpuTurn,
        /// <summary>Les deux tours sont joués, le résultat est connu.</summary>
        Finished
    }

    public enum Side
    {
        Player,
        Cpu
    }

    /// <summary>
    /// Un round de battle en tour par tour : d'abord le joueur, puis l'ordinateur sur le même motif.
    /// Le plus haut score marque le but ; une égalité donne le round à l'ordinateur.
    /// </summary>
    public sealed class BattleRound
    {
        public BattleRound(RoundRules rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            Rules = rules;
            PlayerTurn = new RapTurn(rules);
            CpuTurn = new RapTurn(rules);
        }

        public RoundRules Rules { get; }
        public RapTurn PlayerTurn { get; }
        public RapTurn CpuTurn { get; }
        public bool CpuTurnStarted { get; private set; }

        public BattlePhase Phase =>
            !CpuTurnStarted ? BattlePhase.PlayerTurn :
            !CpuTurn.IsFinished ? BattlePhase.CpuTurn :
            BattlePhase.Finished;

        /// <summary>Rappeur dont c'est le tour (le dernier à avoir joué une fois le round fini).</summary>
        public Side ActiveSide => CpuTurnStarted ? Side.Cpu : Side.Player;

        public RapTurn ActiveTurn => CpuTurnStarted ? CpuTurn : PlayerTurn;

        /// <summary>Connu uniquement quand <see cref="Phase"/> vaut Finished.</summary>
        public RoundResult Result { get; private set; }

        /// <summary>Passe la main à l'ordinateur ; le tour du joueur doit être terminé.</summary>
        public void StartCpuTurn()
        {
            if (!PlayerTurn.IsFinished) throw new InvalidOperationException("Le tour du joueur n'est pas terminé.");
            if (CpuTurnStarted) throw new InvalidOperationException("Le tour de l'ordinateur a déjà commencé.");
            CpuTurnStarted = true;
        }

        /// <summary>À appeler après chaque action sur le tour de l'ordinateur : fixe le résultat quand il est fini.</summary>
        public void RefreshResult()
        {
            if (Result == null && Phase == BattlePhase.Finished)
                Result = new RoundResult(PlayerTurn.Score, CpuTurn.Score);
        }
    }
}
