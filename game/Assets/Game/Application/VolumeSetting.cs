using System;

namespace Game.Application
{
    /// <summary>
    /// Réglage du volume général du jeu (musique et bruitages) : un pourcentage de 0 à 100 et un état muet.
    /// Valeur immuable : chaque changement renvoie un nouveau réglage. Le muet garde le pourcentage pour le rétablir.
    /// </summary>
    public readonly struct VolumeSetting : IEquatable<VolumeSetting>
    {
        public const int MinPercent = 0;
        public const int MaxPercent = 100;
        public const int DefaultPercent = 80;

        /// <summary>Réglage au premier lancement : 80 %, son actif.</summary>
        public static VolumeSetting Default => new VolumeSetting(DefaultPercent, false);

        public VolumeSetting(int percent, bool muted)
        {
            Percent = ClampPercent(percent);
            Muted = muted;
        }

        /// <summary>Pourcentage choisi (0 à 100), conservé pendant le muet.</summary>
        public int Percent { get; }

        public bool Muted { get; }

        /// <summary>Volume à appliquer, de 0 à 1 : 0 quand le son est coupé.</summary>
        public float Volume => Muted ? 0f : Percent / (float)MaxPercent;

        /// <summary>Texte affiché à côté du curseur : « 80 % » ou « Muet ».</summary>
        public string Label => Muted ? "Muet" : $"{Percent} %";

        /// <summary>Nouveau pourcentage (borné à 0–100). Bouger le curseur rétablit le son.</summary>
        public VolumeSetting WithPercent(int percent) => new VolumeSetting(percent, false);

        /// <summary>Coupe le son, ou le rétablit au pourcentage précédent.</summary>
        public VolumeSetting ToggleMute() => new VolumeSetting(Percent, !Muted);

        /// <summary>Pourcentage entier le plus proche d'un volume de 0 à 1 (borné).</summary>
        public static int PercentFromVolume(float volume)
        {
            if (float.IsNaN(volume)) return MinPercent;
            return ClampPercent((int)Math.Round(volume * MaxPercent, MidpointRounding.AwayFromZero));
        }

        public static int ClampPercent(int percent) => Math.Max(MinPercent, Math.Min(MaxPercent, percent));

        public bool Equals(VolumeSetting other) => Percent == other.Percent && Muted == other.Muted;
        public override bool Equals(object obj) => obj is VolumeSetting other && Equals(other);
        public override int GetHashCode() => Percent * 2 + (Muted ? 1 : 0);
        public override string ToString() => Label;
    }
}
