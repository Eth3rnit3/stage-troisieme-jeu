using System;
using System.Collections.Generic;
using Game.Domain;

namespace Game.Application
{
    /// <summary>Écrans des menus, dans l'ordre du parcours. <see cref="Ready"/> : la configuration est complète, le match peut commencer.</summary>
    public enum SetupStep
    {
        Title,
        Mode,
        PlayerCharacter,
        PlayerOutfit,
        CpuCharacter,
        CpuOutfit,
        Map,
        Song,
        /// <summary>Normal (4 actions) ou Difficile (6 actions), choisi après le morceau.</summary>
        Difficulty,
        Versus,
        Ready,
    }

    /// <summary>Modes de jeu de l'écran « Mode ». Seul <see cref="PlayerVsCpu"/> est disponible pour l'instant.</summary>
    public enum GameMode
    {
        PlayerVsCpu,
        TwoPlayers,
    }

    /// <summary>
    /// Parcours des menus avant le match, sans Unity : titre, mode, personnage et tenue du joueur, personnage et tenue
    /// de l'ordinateur, map, morceau, difficulté, écran « VS » (optionnel). Chaque écran a un curseur (option mise en avant) ;
    /// <see cref="Confirm"/> retient l'option et passe à l'écran suivant, <see cref="Back"/> revient à l'écran précédent
    /// (pile d'écrans) en gardant le curseur sur le choix déjà fait. À l'étape <see cref="SetupStep.Ready"/>,
    /// <see cref="Result"/> contient la configuration du match.
    /// </summary>
    public sealed class MatchSetupFlow
    {
        /// <summary>Nombre d'options de l'écran « Mode » (la seconde est grisée : « Bientôt »).</summary>
        public const int ModeCount = 2;
        /// <summary>Nombre d'options de l'écran « Difficulté » (index = valeur de <see cref="Game.Domain.Difficulty"/>).</summary>
        public const int DifficultyCount = 2;

        readonly GameCatalog catalog;
        readonly bool showVersus;
        readonly Stack<SetupStep> history = new Stack<SetupStep>();
        readonly int[] cursors = new int[(int)SetupStep.Ready + 1];
        int playerCharacter = -1;
        int playerOutfit = -1;
        int cpuCharacter = -1;
        int cpuOutfit = -1;
        int map = -1;
        int song = -1;
        int difficulty = -1;
        // Personnage auquel appartient le curseur de l'écran des tenues : il repart à 0 si le personnage change.
        int playerOutfitOwner;
        int cpuOutfitOwner;

        /// <param name="showVersus">Écran « VS » entre le choix du morceau et le match.</param>
        /// <param name="previous">Configuration précédente (retour au menu) : les curseurs partent de ses choix.</param>
        public MatchSetupFlow(GameCatalog catalog, bool showVersus = true, MatchSetup previous = null)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.showVersus = showVersus;
            if (previous != null)
            {
                cursors[(int)SetupStep.PlayerCharacter] = previous.Player.CharacterIndex;
                cursors[(int)SetupStep.PlayerOutfit] = previous.Player.OutfitIndex;
                cursors[(int)SetupStep.CpuCharacter] = previous.Cpu.CharacterIndex;
                cursors[(int)SetupStep.CpuOutfit] = previous.Cpu.OutfitIndex;
                cursors[(int)SetupStep.Map] = previous.MapIndex;
                cursors[(int)SetupStep.Song] = previous.SongIndex;
                // Retour au menu : la difficulté du dernier match est proposée, un autre choix reste possible.
                cursors[(int)SetupStep.Difficulty] = (int)previous.Difficulty;
            }
            else
            {
                // Par défaut, l'ordi part sur un autre personnage que le premier : Entrée à chaque écran donne un vrai duel.
                cursors[(int)SetupStep.CpuCharacter] = Math.Min(1, catalog.Characters.Count - 1);
            }
            for (int i = 0; i < cursors.Length; i++) cursors[i] = ClampCursor((SetupStep)i, cursors[i]);
            playerOutfitOwner = cursors[(int)SetupStep.PlayerCharacter];
            cpuOutfitOwner = cursors[(int)SetupStep.CpuCharacter];
        }

        public GameCatalog Catalog => catalog;
        public SetupStep Step { get; private set; } = SetupStep.Title;
        public bool ShowsVersus => showVersus;
        /// <summary>Nombre d'écrans empilés derrière l'écran actuel (0 sur le titre).</summary>
        public int Depth => history.Count;
        /// <summary>Option mise en avant sur l'écran actuel.</summary>
        public int Cursor => cursors[(int)Step];
        /// <summary>Configuration choisie, une fois à l'étape <see cref="SetupStep.Ready"/> (null avant).</summary>
        public MatchSetup Result { get; private set; }

        /// <summary>Personnage du joueur retenu (-1 avant ce choix).</summary>
        public int PlayerCharacterIndex => playerCharacter;
        public int PlayerOutfitIndex => playerOutfit;
        public int CpuCharacterIndex => cpuCharacter;
        public int CpuOutfitIndex => cpuOutfit;
        public int MapIndex => map;
        public int SongIndex => song;
        /// <summary>Difficulté retenue (celle du curseur avant ce choix).</summary>
        public Difficulty Difficulty => (Difficulty)(difficulty >= 0 ? difficulty : cursors[(int)SetupStep.Difficulty]);

        /// <summary>Nombre d'options de l'écran actuel (1 pour le titre et l'écran « VS »).</summary>
        public int OptionCount => OptionCountOf(Step);

        /// <summary>Curseur de l'écran <paramref name="step"/> (dernier choix ou option mise en avant).</summary>
        public int CursorOf(SetupStep step) => cursors[(int)step];

        /// <summary>Vrai si l'option <paramref name="index"/> de l'écran actuel peut être choisie.</summary>
        public bool IsAvailable(int index)
        {
            if (index < 0 || index >= OptionCount) return false;
            return Step != SetupStep.Mode || index == (int)GameMode.PlayerVsCpu;
        }

        /// <summary>Déplace le curseur de <paramref name="delta"/> options, en boucle, en sautant les options indisponibles.</summary>
        public void MoveCursor(int delta)
        {
            int count = OptionCount;
            if (count <= 1 || delta == 0) return;
            int step = Math.Sign(delta);
            int remaining = Math.Abs(delta);
            int cursor = Cursor;
            int guard = count * remaining + count;
            while (remaining > 0 && guard-- > 0)
            {
                cursor = ((cursor + step) % count + count) % count;
                if (IsAvailable(cursor)) remaining--;
            }
            cursors[(int)Step] = cursor;
        }

        /// <summary>
        /// Nombre de colonnes d'une grille de <paramref name="count"/> options, au plus <paramref name="maxColumns"/>,
        /// avec des lignes aussi pleines que possible : 4 options donnent 2 × 2 plutôt que 3 + 1.
        /// </summary>
        public static int GridColumns(int count, int maxColumns)
        {
            if (count <= 0 || maxColumns <= 1) return 1;
            int rows = (count + maxColumns - 1) / maxColumns;
            return (count + rows - 1) / rows;
        }

        /// <summary>
        /// Déplace le curseur dans une grille de <paramref name="columns"/> colonnes dont chaque ligne est centrée
        /// (la dernière peut être incomplète) : <paramref name="dx"/> passe à l'option voisine dans l'ordre de lecture,
        /// <paramref name="dy"/> change de ligne, en boucle, vers l'option disponible la plus proche à l'écran.
        /// </summary>
        public void MoveCursorInGrid(int dx, int dy, int columns)
        {
            if (dx != 0) MoveCursor(dx);
            int count = OptionCount;
            if (dy == 0 || count <= 1) return;
            columns = Math.Max(1, Math.Min(columns, count));
            int rows = (count + columns - 1) / columns;
            if (rows <= 1) return;

            int cursor = Cursor;
            float x = GridX(cursor, count, columns);
            int targetRow = ((cursor / columns + dy) % rows + rows) % rows;
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = targetRow * columns; i < Math.Min(count, (targetRow + 1) * columns); i++)
            {
                float distance = Math.Abs(GridX(i, count, columns) - x);
                if (IsAvailable(i) && distance < bestDistance - 0.001f)
                {
                    best = i;
                    bestDistance = distance;
                }
            }
            if (best >= 0) cursors[(int)Step] = best;
        }

        /// <summary>Abscisse de l'option <paramref name="index"/> dans la grille, en cases, 0 au centre de sa ligne.</summary>
        static float GridX(int index, int count, int columns)
        {
            int row = index / columns;
            int inRow = Math.Min(columns, count - row * columns);
            return index % columns - (inRow - 1) * 0.5f;
        }

        /// <summary>Met l'option <paramref name="index"/> en avant (survol de la souris). Faux si elle est indisponible.</summary>
        public bool SetCursor(int index)
        {
            if (!IsAvailable(index)) return false;
            cursors[(int)Step] = index;
            return true;
        }

        /// <summary>Retient l'option sous le curseur et passe à l'écran suivant. Faux si rien ne change (option indisponible, déjà prêt).</summary>
        public bool Confirm()
        {
            if (Step == SetupStep.Ready || !IsAvailable(Cursor)) return false;
            int choice = Cursor;
            SetupStep next;
            switch (Step)
            {
                case SetupStep.Title:
                    next = SetupStep.Mode;
                    break;
                case SetupStep.Mode:
                    next = SetupStep.PlayerCharacter;
                    break;
                case SetupStep.PlayerCharacter:
                    if (choice != playerOutfitOwner) cursors[(int)SetupStep.PlayerOutfit] = 0;
                    playerCharacter = playerOutfitOwner = choice;
                    next = SetupStep.PlayerOutfit;
                    break;
                case SetupStep.PlayerOutfit:
                    playerOutfit = choice;
                    next = SetupStep.CpuCharacter;
                    break;
                case SetupStep.CpuCharacter:
                    if (choice != cpuOutfitOwner) cursors[(int)SetupStep.CpuOutfit] = 0;
                    cpuCharacter = cpuOutfitOwner = choice;
                    next = SetupStep.CpuOutfit;
                    break;
                case SetupStep.CpuOutfit:
                    cpuOutfit = choice;
                    next = SetupStep.Map;
                    break;
                case SetupStep.Map:
                    map = choice;
                    next = SetupStep.Song;
                    break;
                case SetupStep.Song:
                    song = choice;
                    next = SetupStep.Difficulty;
                    break;
                case SetupStep.Difficulty:
                    difficulty = choice;
                    next = showVersus ? SetupStep.Versus : SetupStep.Ready;
                    break;
                default:
                    next = SetupStep.Ready;
                    break;
            }

            if (next == SetupStep.Ready)
                Result = catalog.CreateSetup(playerCharacter, playerOutfit, cpuCharacter, cpuOutfit, map, song, Difficulty);
            history.Push(Step);
            Step = next;
            return true;
        }

        /// <summary>Revient à l'écran précédent (Échap, Retour). Faux sur le titre et une fois prêt.</summary>
        public bool Back()
        {
            if (Step == SetupStep.Ready || history.Count == 0) return false;
            Step = history.Pop();
            return true;
        }

        /// <summary>
        /// Configuration provisoire pour un morceau choisi directement (raccourci de test) :
        /// les choix déjà faits, sinon les curseurs.
        /// </summary>
        public MatchSetup SetupWithSong(int songIndex)
        {
            int pc = playerCharacter >= 0 ? playerCharacter : cursors[(int)SetupStep.PlayerCharacter];
            int po = playerOutfit >= 0 ? playerOutfit : cursors[(int)SetupStep.PlayerOutfit];
            int cc = cpuCharacter >= 0 ? cpuCharacter : cursors[(int)SetupStep.CpuCharacter];
            int co = cpuOutfit >= 0 ? cpuOutfit : cursors[(int)SetupStep.CpuOutfit];
            int m = map >= 0 ? map : cursors[(int)SetupStep.Map];
            return catalog.CreateSetup(pc, ClampOutfit(pc, po), cc, ClampOutfit(cc, co), m, songIndex, Difficulty);
        }

        int OptionCountOf(SetupStep step)
        {
            switch (step)
            {
                case SetupStep.Mode: return ModeCount;
                case SetupStep.PlayerCharacter:
                case SetupStep.CpuCharacter: return catalog.Characters.Count;
                case SetupStep.PlayerOutfit: return OutfitCount(playerCharacter >= 0 ? playerCharacter : cursors[(int)SetupStep.PlayerCharacter]);
                case SetupStep.CpuOutfit: return OutfitCount(cpuCharacter >= 0 ? cpuCharacter : cursors[(int)SetupStep.CpuCharacter]);
                case SetupStep.Map: return catalog.Maps.Count;
                case SetupStep.Song: return catalog.Songs.Count;
                case SetupStep.Difficulty: return DifficultyCount;
                default: return 1;
            }
        }

        int OutfitCount(int character) => catalog.Characters[character].Outfits.Count;

        int ClampOutfit(int character, int outfit) => Math.Max(0, Math.Min(outfit, OutfitCount(character) - 1));

        int ClampCursor(SetupStep step, int value) => Math.Max(0, Math.Min(value, OptionCountOf(step) - 1));
    }
}
