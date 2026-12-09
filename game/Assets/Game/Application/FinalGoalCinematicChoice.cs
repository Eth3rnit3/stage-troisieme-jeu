using System;
using System.Collections.Generic;

namespace Game.Application
{
    /// <summary>
    /// Choix de la cinématique de but final d'une tenue selon l'adversaire (le personnage qui garde le but dans la vidéo).
    /// Règle : la variante dont l'identifiant d'adversaire correspond (casse ignorée), sinon la cinématique commune
    /// de la tenue, sinon aucune (null : effet habituel).
    /// </summary>
    public static class FinalGoalCinematicChoice
    {
        /// <param name="variants">Couples (identifiant du personnage adverse, fichier). Les entrées vides sont ignorées.</param>
        /// <param name="commonFile">Cinématique jouée contre un adversaire sans variante (vide = aucune).</param>
        /// <param name="opponentId">Identifiant du personnage adverse.</param>
        public static string For(IEnumerable<(string opponentId, string file)> variants, string commonFile, string opponentId)
        {
            string opponent = opponentId?.Trim();
            if (variants != null && !string.IsNullOrEmpty(opponent))
                foreach ((string id, string file) in variants)
                    if (!string.IsNullOrWhiteSpace(file) && !string.IsNullOrWhiteSpace(id) &&
                        string.Equals(id.Trim(), opponent, StringComparison.OrdinalIgnoreCase))
                        return file.Trim();
            return string.IsNullOrWhiteSpace(commonFile) ? null : commonFile.Trim();
        }
    }
}
