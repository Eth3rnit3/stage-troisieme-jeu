using System;

namespace Game.Application
{
    /// <summary>Un terrain jouable : identifiant stable et nom affiché (le décor lui-même reste côté Unity).</summary>
    public sealed class MapDefinition
    {
        public MapDefinition(string id, string displayName)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("La map doit avoir un identifiant.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("La map doit avoir un nom.", nameof(displayName));
            Id = id.Trim();
            DisplayName = displayName.Trim();
        }

        public string Id { get; }
        public string DisplayName { get; }

        public override string ToString() => DisplayName;
    }
}
