using System;
using System.Collections.Generic;
using Game.Domain;

namespace Game.Application
{
    /// <summary>
    /// Ce que les menus proposent : personnages (avec leurs tenues), maps et morceaux, dans l'ordre d'affichage.
    /// Construit par le Bootstrap à partir des listes de l'Inspecteur ; crée et valide les <see cref="MatchSetup"/>.
    /// </summary>
    public sealed class GameCatalog
    {
        readonly CharacterDefinition[] characters;
        readonly MapDefinition[] maps;
        readonly SongDefinition[] songs;

        public GameCatalog(IReadOnlyList<CharacterDefinition> characters, IReadOnlyList<MapDefinition> maps, IReadOnlyList<SongDefinition> songs)
        {
            this.characters = Copy(characters, nameof(characters), "personnage");
            this.maps = Copy(maps, nameof(maps), "map");
            this.songs = Copy(songs, nameof(songs), "morceau");
            RequireUniqueIds(this.characters, c => c.Id, "personnages");
            RequireUniqueIds(this.maps, m => m.Id, "maps");
        }

        public IReadOnlyList<CharacterDefinition> Characters => characters;
        public IReadOnlyList<MapDefinition> Maps => maps;
        public IReadOnlyList<SongDefinition> Songs => songs;

        /// <summary>Index du personnage d'identifiant <paramref name="id"/>, -1 s'il n'existe pas.</summary>
        public int IndexOfCharacter(string id) => Array.FindIndex(characters, c => c.Id == id);

        /// <summary>Index de la map d'identifiant <paramref name="id"/>, -1 si elle n'existe pas.</summary>
        public int IndexOfMap(string id) => Array.FindIndex(maps, m => m.Id == id);

        /// <summary>
        /// Configuration d'un match à partir des index du catalogue (ceux des menus).
        /// Lève une exception claire si un index sort de sa liste.
        /// </summary>
        public MatchSetup CreateSetup(int playerCharacter, int playerOutfit, int cpuCharacter, int cpuOutfit, int map, int song,
            Difficulty difficulty = Difficulty.Normal)
        {
            FighterChoice player = Fighter(playerCharacter, playerOutfit, "joueur");
            FighterChoice cpu = Fighter(cpuCharacter, cpuOutfit, "ordi");
            Check(map, maps.Length, nameof(map), "map");
            Check(song, songs.Length, nameof(song), "morceau");
            return new MatchSetup(player, cpu, map, maps[map], song, songs[song], difficulty);
        }

        /// <summary>Configuration par identifiants de personnages, avec leur première tenue (pratique pour les tests).</summary>
        public MatchSetup CreateSetup(string playerCharacterId, string cpuCharacterId, int map = 0, int song = 0)
        {
            int player = IndexOfCharacter(playerCharacterId);
            int cpu = IndexOfCharacter(cpuCharacterId);
            if (player < 0) throw new ArgumentException($"Aucun personnage « {playerCharacterId} ».", nameof(playerCharacterId));
            if (cpu < 0) throw new ArgumentException($"Aucun personnage « {cpuCharacterId} ».", nameof(cpuCharacterId));
            return CreateSetup(player, 0, cpu, 0, map, song);
        }

        FighterChoice Fighter(int character, int outfit, string side)
        {
            Check(character, characters.Length, "character", $"personnage ({side})");
            CharacterDefinition definition = characters[character];
            Check(outfit, definition.Outfits.Count, "outfit", $"tenue de {definition.DisplayName} ({side})");
            return new FighterChoice(character, definition, outfit);
        }

        static void Check(int index, int count, string parameter, string what)
        {
            if (index < 0 || index >= count)
                throw new ArgumentOutOfRangeException(parameter, $"Aucun(e) {what} d'index {index} (il y en a {count}).");
        }

        static T[] Copy<T>(IReadOnlyList<T> source, string parameter, string what) where T : class
        {
            if (source == null || source.Count == 0) throw new ArgumentException($"Il faut au moins un(e) {what}.", parameter);
            var copy = new T[source.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = source[i] ?? throw new ArgumentException($"{what} {i} vide.", parameter);
            return copy;
        }

        static void RequireUniqueIds<T>(T[] items, Func<T, string> id, string what)
        {
            var seen = new HashSet<string>();
            foreach (T item in items)
                if (!seen.Add(id(item)))
                    throw new ArgumentException($"Deux {what} ont l'identifiant « {id(item)} ».");
        }
    }
}
