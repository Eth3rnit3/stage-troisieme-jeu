using System;

namespace Game.Application
{
    /// <summary>Une tenue d'un personnage : identifiant stable et libellé affiché (par exemple « Real Madrid 2017 »).</summary>
    public sealed class OutfitDefinition
    {
        public OutfitDefinition(string id, string label)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("La tenue doit avoir un identifiant.", nameof(id));
            if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException("La tenue doit avoir un libellé.", nameof(label));
            Id = id.Trim();
            Label = label.Trim();
        }

        public string Id { get; }
        public string Label { get; }

        public override string ToString() => Label;
    }
}
