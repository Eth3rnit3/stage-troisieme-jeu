using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>Niveau de l'ordinateur : probabilités par note (le reste est un Raté) et réussite du QTE.</summary>
    public sealed class CpuSkill
    {
        public CpuSkill(double perfectChance, double okChance, double qteChance)
        {
            if (perfectChance < 0 || okChance < 0 || perfectChance + okChance > 1.0000001)
                throw new ArgumentOutOfRangeException(nameof(perfectChance), "Parfait + OK doivent être entre 0 et 1.");
            if (qteChance < 0 || qteChance > 1) throw new ArgumentOutOfRangeException(nameof(qteChance), "La réussite du QTE doit être entre 0 et 1.");
            PerfectChance = perfectChance;
            OkChance = okChance;
            QteChance = qteChance;
        }

        public double PerfectChance { get; }
        public double OkChance { get; }
        public double MissChance => Math.Max(0, 1 - PerfectChance - OkChance);
        public double QteChance { get; }
    }

    /// <summary>Un appui prévu par l'ordinateur.</summary>
    public readonly struct CpuPress
    {
        public CpuPress(double time, Lane lane)
        {
            Time = time;
            Lane = lane;
        }

        public double Time { get; }
        public Lane Lane { get; }
    }

    /// <summary>Plan de jeu de l'ordinateur pour un tour : ses appuis (triés) et l'instant de son QTE éventuel.</summary>
    public sealed class CpuPlan
    {
        public CpuPlan(IReadOnlyList<CpuPress> presses, double? qtePressTime)
        {
            Presses = presses ?? throw new ArgumentNullException(nameof(presses));
            QtePressTime = qtePressTime;
        }

        public IReadOnlyList<CpuPress> Presses { get; }
        public double? QtePressTime { get; }
    }

    /// <summary>
    /// Décide comment l'ordinateur joue un tour. Le tirage est déterministe pour une graine donnée.
    /// Chaque note est visée Parfait, OK ou Raté (pas d'appui) ; l'instant d'appui est tiré dans la fenêtre
    /// correspondante, et c'est <see cref="RapTurn"/> qui juge ces appuis, comme ceux du joueur.
    /// L'ordinateur n'atteint jamais le score maximal : un joueur parfait gagne toujours.
    /// </summary>
    public static class CpuRapper
    {
        // Marges pour rester franchement à l'intérieur d'une fenêtre (aucun cas limite d'arrondi).
        const double PerfectSpread = 0.6;
        const double OkMargin = 0.15;

        public static CpuPlan Plan(RoundRules rules, CpuSkill skill, Random random)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (skill == null) throw new ArgumentNullException(nameof(skill));
            if (random == null) throw new ArgumentNullException(nameof(random));

            var aims = new Judgement[rules.Notes.Count];
            for (int i = 0; i < aims.Length; i++)
            {
                double roll = random.NextDouble();
                aims[i] = roll < skill.PerfectChance ? Judgement.Perfect
                    : roll < skill.PerfectChance + skill.OkChance ? Judgement.Ok
                    : Judgement.Miss;
            }
            bool qte = random.NextDouble() < skill.QteChance;

            AvoidMaxScore(rules, aims, ref qte);

            double perfect = rules.Windows.Perfect;
            double ok = rules.Windows.Ok;
            var presses = new List<CpuPress>();
            for (int i = 0; i < aims.Length; i++)
            {
                Note note = rules.Notes[i];
                double offset;
                if (aims[i] == Judgement.Perfect)
                {
                    offset = (random.NextDouble() * 2 - 1) * perfect * PerfectSpread;
                }
                else if (aims[i] == Judgement.Ok)
                {
                    double margin = (ok - perfect) * OkMargin;
                    double distance = perfect + margin + random.NextDouble() * (ok - perfect - 2 * margin);
                    offset = random.NextDouble() < 0.5 ? -distance : distance;
                }
                else continue; // Raté : la note passe sans appui.
                presses.Add(new CpuPress(note.Time + offset, note.Lane));
            }
            presses.Sort((a, b) => a.Time.CompareTo(b.Time));

            double? qteTime = qte ? rules.QteStart + rules.QteDuration * (0.2 + 0.4 * random.NextDouble()) : (double?)null;
            return new CpuPlan(presses, qteTime);
        }

        static int PlannedScore(RoundRules rules, Judgement[] aims, bool qte)
        {
            int score = qte ? rules.Scoring.QteBonus : 0;
            foreach (Judgement aim in aims) score += rules.Scoring.PointsFor(aim);
            return score;
        }

        /// <summary>Si le tirage donne le score maximal, dégrade un appui (ou le QTE) pour rester en dessous.</summary>
        static void AvoidMaxScore(RoundRules rules, Judgement[] aims, ref bool qte)
        {
            if (rules.MaxScore == 0 || PlannedScore(rules, aims, qte) < rules.MaxScore) return;
            ScoringRules scoring = rules.Scoring;
            int last = aims.Length - 1;
            if (scoring.PerfectPoints > scoring.OkPoints) aims[last] = Judgement.Ok;
            else if (scoring.PerfectPoints > 0) aims[last] = Judgement.Miss;
            else qte = false;
        }
    }
}
