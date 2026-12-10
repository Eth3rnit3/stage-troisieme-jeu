using System;
using Game.Domain;

namespace Game.Application
{
    /// <summary>Un combattant choisi : personnage et tenue, avec leur place dans le catalogue.</summary>
    public sealed class FighterChoice
    {
        internal FighterChoice(int characterIndex, CharacterDefinition character, int outfitIndex)
        {
            CharacterIndex = characterIndex;
            Character = character;
            OutfitIndex = outfitIndex;
        }

        public int CharacterIndex { get; }
        public CharacterDefinition Character { get; }
        public int OutfitIndex { get; }
        public OutfitDefinition Outfit => Character.Outfits[OutfitIndex];

        public bool SameAs(FighterChoice other) =>
            other != null && other.Character.Id == Character.Id && other.Outfit.Id == Outfit.Id;

        public override string ToString() => $"{Character.DisplayName} ({Outfit.Label})";
    }

    /// <summary>
    /// Configuration complète d'un match, choisie dans les menus (ou par défaut en mode automatique) :
    /// personnage et tenue du joueur (à gauche), personnage et tenue de l'ordinateur (à droite), map, morceau et difficulté.
    /// Le même personnage peut être choisi des deux côtés (match miroir). Valeur immuable : Rejouer la réutilise telle quelle.
    /// Créée et validée par <see cref="GameCatalog.CreateSetup"/>.
    /// </summary>
    public sealed class MatchSetup
    {
        internal MatchSetup(FighterChoice player, FighterChoice cpu, int mapIndex, MapDefinition map, int songIndex, SongDefinition song,
            Difficulty difficulty = Difficulty.Normal)
        {
            LaneSet.For(difficulty); // Valide la valeur.
            Difficulty = difficulty;
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Cpu = cpu ?? throw new ArgumentNullException(nameof(cpu));
            MapIndex = mapIndex;
            Map = map ?? throw new ArgumentNullException(nameof(map));
            SongIndex = songIndex;
            Song = song ?? throw new ArgumentNullException(nameof(song));
        }

        /// <summary>Combattant du joueur, à gauche, qui regarde vers la droite.</summary>
        public FighterChoice Player { get; }
        /// <summary>Combattant de l'ordinateur, à droite, qui regarde vers la gauche.</summary>
        public FighterChoice Cpu { get; }
        public int MapIndex { get; }
        public MapDefinition Map { get; }
        public int SongIndex { get; }
        public SongDefinition Song { get; }
        /// <summary>Normal (4 actions) ou Difficile (6 actions) ; conservée par Rejouer comme le reste.</summary>
        public Difficulty Difficulty { get; }

        /// <summary>Même configuration avec une autre difficulté.</summary>
        public MatchSetup WithDifficulty(Difficulty difficulty) =>
            new MatchSetup(Player, Cpu, MapIndex, Map, SongIndex, Song, difficulty);

        /// <summary>Même personnage des deux côtés.</summary>
        public bool IsMirrorMatch => Player.Character.Id == Cpu.Character.Id;

        /// <summary>Mêmes personnages, tenues, map et morceau.</summary>
        public bool SameChoicesAs(MatchSetup other) =>
            other != null && Player.SameAs(other.Player) && Cpu.SameAs(other.Cpu)
            && Map.Id == other.Map.Id && SongIndex == other.SongIndex && Song.DisplayName == other.Song.DisplayName
            && Difficulty == other.Difficulty;

        public override string ToString() => $"{Player} vs {Cpu}, {Map.DisplayName}, {Song.Label}, {Difficulty}";
    }
}
