using System;
using System.Collections.Generic;

namespace Game.Application
{
    /// <summary>
    /// Un personnage jouable : identifiant stable, nom affiché et tenues proposées (au moins une).
    /// N'importe quel personnage peut jouer à gauche (joueur) comme à droite (ordinateur).
    /// </summary>
    public sealed class CharacterDefinition
    {
        readonly OutfitDefinition[] outfits;

        public CharacterDefinition(string id, string displayName, IReadOnlyList<OutfitDefinition> outfits)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Le personnage doit avoir un identifiant.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Le personnage doit avoir un nom.", nameof(displayName));
            if (outfits == null || outfits.Count == 0)
                throw new ArgumentException($"« {displayName} » doit avoir au moins une tenue.", nameof(outfits));

            var ids = new HashSet<string>();
            this.outfits = new OutfitDefinition[outfits.Count];
            for (int i = 0; i < outfits.Count; i++)
            {
                OutfitDefinition outfit = outfits[i] ?? throw new ArgumentException($"Tenue {i} de « {displayName} » vide.", nameof(outfits));
                if (!ids.Add(outfit.Id))
                    throw new ArgumentException($"« {displayName} » a deux tenues d'identifiant « {outfit.Id} ».", nameof(outfits));
                this.outfits[i] = outfit;
            }

            Id = id.Trim();
            DisplayName = displayName.Trim();
        }

        public string Id { get; }
        public string DisplayName { get; }
        public IReadOnlyList<OutfitDefinition> Outfits => outfits;

        public override string ToString() => DisplayName;
    }
}
