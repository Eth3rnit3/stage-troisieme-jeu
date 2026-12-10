using System;
using System.Collections.Generic;
using Game.Application;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Sens du regard d'un prefab de personnage tel qu'il s'affiche (Flip X du SpriteRenderer compris).</summary>
    public enum NativeFacing
    {
        Right,
        Left,
    }

    /// <summary>Cinématique de but final propre à un adversaire : il y apparaît en gardien.</summary>
    [Serializable]
    public sealed class OpponentCinematic
    {
        [Tooltip("Identifiant du personnage adverse (id de la rubrique Personnages), par exemple « messi ».")]
        public string opponentId;
        [Tooltip("Fichier vidéo de Assets/StreamingAssets, par exemple « Cinematics/CR7_2017_ButFinal_vs_Messi.mp4 ».")]
        public string file;
    }

    /// <summary>Une tenue réglée dans l'Inspecteur : libellé affiché et prefab du personnage habillé.</summary>
    [Serializable]
    public sealed class OutfitAsset
    {
        [Tooltip("Identifiant stable (minuscules, sans espace). Vide = dérivé du libellé.")]
        public string id;
        [Tooltip("Nom de la tenue affiché dans les menus, par exemple « Real Madrid 2017 ».")]
        public string label = "Tenue";
        [Tooltip("Personnage habillé : pivot aux pieds, enfants optionnels « MainMicro » et « Pied », PoseSwitcher pour les poses.")]
        public GameObject prefab;
        [Tooltip("Sens du regard du prefab tel qu'il s'affiche dans la scène (Flip X compris). Le jeu le retourne selon le côté : " +
                 "à gauche (joueur) il regarde à droite, à droite (ordi) il regarde à gauche.")]
        public NativeFacing nativeFacing = NativeFacing.Right;
        [Tooltip("Cinématique de but final commune (optionnelle) : fichier vidéo de Assets/StreamingAssets, jouée à la place " +
                 "du ralenti et des confettis quand cette tenue marque le but décisif contre un adversaire qui n'a pas de " +
                 "variante ci-dessous. Vide = effet habituel contre ces adversaires.")]
        public string finalGoalCinematic;
        [Tooltip("Variantes par adversaire (le personnage adverse y joue le gardien) : prioritaires sur la cinématique commune.")]
        public List<OpponentCinematic> finalGoalCinematicsByOpponent = new List<OpponentCinematic>();
        [Tooltip("Instant (s) de la frappe dans les vidéos de but final de cette tenue : bruitage du tir.")]
        public float finalGoalKickSeconds = (float)FinalGoalCinematic.KickSeconds;
        [Tooltip("Instant (s) où le ballon entre dans le filet dans ces vidéos : bruitage du but.")]
        public float finalGoalImpactSeconds = (float)FinalGoalCinematic.ImpactSeconds;

        /// <summary>
        /// Cinématique du but final de cette tenue contre le personnage <paramref name="opponentCharacterId"/> :
        /// sa variante, sinon la cinématique commune, sinon null (effet habituel).
        /// </summary>
        public string FinalGoalCinematicAgainst(string opponentCharacterId)
        {
            var variants = new List<(string, string)>();
            if (finalGoalCinematicsByOpponent != null)
                foreach (OpponentCinematic v in finalGoalCinematicsByOpponent)
                    if (v != null) variants.Add((v.opponentId, v.file));
            return FinalGoalCinematicChoice.For(variants, finalGoalCinematic, opponentCharacterId);
        }

        /// <summary>+1 si le prefab regarde vers la droite, -1 vers la gauche.</summary>
        public int NativeFacingSign => nativeFacing == NativeFacing.Right ? 1 : -1;

        public OutfitDefinition ToDefinition() => new OutfitDefinition(CharacterAsset.IdOrSlug(id, label), label);
    }

    /// <summary>
    /// Un personnage réglé dans l'Inspecteur : nom affiché, portrait optionnel et tenues (au moins une).
    /// Sans portrait, les menus recadrent le sprite de base de la première tenue sur le haut du corps.
    /// </summary>
    [Serializable]
    public sealed class CharacterAsset
    {
        [Tooltip("Identifiant stable (minuscules, sans espace). Vide = dérivé du nom.")]
        public string id;
        [Tooltip("Nom affiché dans les menus (en majuscules sur l'aperçu).")]
        public string displayName = "Personnage";
        [Tooltip("Portrait carré de la grille de sélection. Vide = sprite de base recadré sur le haut du corps.")]
        public Sprite portrait;
        [Tooltip("Sans portrait : part du sprite (depuis le haut) montrée dans la case de la grille. 0,5 = tête et buste.")]
        [Range(0.2f, 1f)] public float portraitCrop = 0.5f;
        [Tooltip("Tenues proposées après le choix du personnage. La première est celle mise en avant.")]
        public List<OutfitAsset> outfits = new List<OutfitAsset>();

        /// <summary>Identifiant stable : celui de l'Inspecteur, sinon dérivé du nom.</summary>
        public string Id => IdOrSlug(id, displayName);

        public CharacterDefinition ToDefinition()
        {
            var definitions = new List<OutfitDefinition>();
            if (outfits != null)
                foreach (OutfitAsset outfit in outfits) definitions.Add(outfit.ToDefinition());
            return new CharacterDefinition(IdOrSlug(id, displayName), displayName, definitions);
        }

        /// <summary>Tenue <paramref name="index"/>, bornée à la liste.</summary>
        public OutfitAsset Outfit(int index) => outfits[Mathf.Clamp(index, 0, outfits.Count - 1)];

        internal static string IdOrSlug(string id, string name)
        {
            if (!string.IsNullOrWhiteSpace(id)) return id.Trim();
            if (string.IsNullOrWhiteSpace(name)) return id;
            var slug = new System.Text.StringBuilder();
            foreach (char c in name.Trim().ToLowerInvariant())
                slug.Append(char.IsLetterOrDigit(c) ? c : '-');
            return slug.ToString();
        }
    }

    /// <summary>Une map réglée dans l'Inspecteur : nom, vignette des menus et décor du match.</summary>
    [Serializable]
    public sealed class MapAsset
    {
        [Tooltip("Identifiant stable (minuscules, sans espace). Vide = dérivé du nom.")]
        public string id;
        [Tooltip("Nom affiché dans les menus.")]
        public string displayName = "Terrain";
        [Tooltip("Vignette 16:9 de l'écran de choix. Vide = sprite du décor.")]
        public Sprite thumbnail;
        [Tooltip("Décor plein écran ; la ligne des pieds est à y = 0 dans le prefab. Vide = terrain provisoire dessiné par code.")]
        public GameObject decorPrefab;
        [Tooltip("But vu de côté (enfants « Cible » et « Sol »). Vide = celui de la rubrique Visuels.")]
        public GameObject goalPrefab;

        public MapDefinition ToDefinition() => new MapDefinition(CharacterAsset.IdOrSlug(id, displayName), displayName);
    }
}
