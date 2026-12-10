using System.Collections.Generic;
using Game.Domain;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace Game.Unity.Presentation
{
    /// <summary>Actions logiques du jeu, indépendantes du périphérique (clavier ou manette).</summary>
    public enum GameAction
    {
        /// <summary>Flèche/lane gauche en jeu, déplacement à gauche dans les menus.</summary>
        Left,
        Down,
        Up,
        Right,
        /// <summary>Action Passe (Lane.Pass), mode Difficile, seulement pendant la phase de rythme.</summary>
        Pass,
        /// <summary>Action Dribble (Lane.Dribble), mode Difficile, seulement pendant la phase de rythme.</summary>
        Dribble,
        /// <summary>QTE pendant un tour (seulement pendant la phase QTE).</summary>
        Qte,
        /// <summary>Valider dans les menus, le choix du morceau et l'écran « VS ».</summary>
        Confirm,
        /// <summary>Revenir à l'écran précédent des menus.</summary>
        Back,
        /// <summary>Passer la cinématique du but final.</summary>
        Skip,
        /// <summary>Couper / remettre le son (partout).</summary>
        Mute,
        /// <summary>Rejouer sur l'écran de fin de match.</summary>
        Replay,
        /// <summary>Retour à l'écran titre depuis l'écran de fin de match.</summary>
        ToMenu,
    }

    /// <summary>
    /// Correspondance bouton physique → action logique, clavier et manette (DualSense en USB, ou toute manette reconnue
    /// par l'Input System). Toutes les vues lisent les entrées par ici ; les actions de jeu (lane, QTE) sont ensuite
    /// transmises telles quelles à Application (<c>PlayRoundUseCase.Press</c> / <c>PressQte</c>) : le jugement et le score
    /// ne savent pas quel périphérique a été utilisé.
    /// Seul le front montant compte (<c>wasPressedThisFrame</c>) : maintenir un bouton ne répète rien, un appui compte une fois.
    /// </summary>
    public static class GameControls
    {
#if ENABLE_INPUT_SYSTEM
        // ==================================================================================================
        //  CORRESPONDANCE DES COMMANDES : le seul endroit à modifier pour changer une touche ou un bouton.
        //  Une ligne par action : touches du clavier, puis boutons de la manette.
        //  Noms PlayStation des boutons : Cross = Croix, Circle = Rond, Square = Carré, Triangle = Triangle,
        //  Start = Options, Select = Create, DpadLeft/DpadDown/DpadUp/DpadRight = croix directionnelle.
        //  Le stick gauche n'est volontairement pas utilisé (pas de double appui avec la croix directionnelle).
        //  Validé avec Kenzo le 10/12 : croix directionnelle = 4 flèches, Croix = QTE/valider/Rejouer,
        //  Rond = retour/Menu, Options = passer la cinématique, Create = couper le son.
        //  Mode Difficile (choisi par Kenzo le 10/12) : Passe = Croix et A, Dribble = Rond et E.
        //  Key.* désigne une POSITION physique, nommée d'après le clavier QWERTY : la touche marquée A sur un clavier
        //  AZERTY est Key.Q ; E est au même endroit sur les deux claviers. Le libellé affiché, lui, vient du nom réel
        //  de la touche dans la disposition active (voir KeyLabel).
        //  Croix sert aussi au QTE : RoundController ne lit Passe que pendant la phase de rythme et le QTE que pendant
        //  la phase QTE (deux phases distinctes de RapTurn), donc un même appui ne fait jamais les deux.
        // ==================================================================================================
        static readonly Binding[] Bindings =
        {
            new Binding(GameAction.Left,    Keys(Key.LeftArrow),                  Pad(GamepadButton.DpadLeft)),
            new Binding(GameAction.Down,    Keys(Key.DownArrow),                  Pad(GamepadButton.DpadDown)),
            new Binding(GameAction.Up,      Keys(Key.UpArrow),                    Pad(GamepadButton.DpadUp)),
            new Binding(GameAction.Right,   Keys(Key.RightArrow),                 Pad(GamepadButton.DpadRight)),
            new Binding(GameAction.Pass,    Keys(Key.Q),                          Pad(GamepadButton.Cross)),
            new Binding(GameAction.Dribble, Keys(Key.E),                          Pad(GamepadButton.Circle)),
            new Binding(GameAction.Qte,     Keys(Key.Space),                      Pad(GamepadButton.Cross)),
            new Binding(GameAction.Confirm, Keys(Key.Enter, Key.NumpadEnter),     Pad(GamepadButton.Cross)),
            new Binding(GameAction.Back,    Keys(Key.Escape, Key.Backspace),      Pad(GamepadButton.Circle)),
            new Binding(GameAction.Skip,    Keys(Key.Enter, Key.NumpadEnter, Key.Space), Pad(GamepadButton.Start)),
            new Binding(GameAction.Mute,    Keys(Key.M),                          Pad(GamepadButton.Select)),
            new Binding(GameAction.Replay,  Keys(Key.Enter, Key.NumpadEnter),     Pad(GamepadButton.Cross)),
            new Binding(GameAction.ToMenu,  Keys(Key.Escape, Key.Backspace),      Pad(GamepadButton.Circle)),
        };
        // ==================================================================================================

        /// <summary>Vrai à la frame où une touche ou un bouton de l'action vient d'être enfoncé (jamais pendant un maintien).</summary>
        public static bool Pressed(GameAction action)
        {
            Binding binding = Find(action);
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
                foreach (Key key in binding.Keys)
                    if (keyboard[key].wasPressedThisFrame) return true;

            // Toutes les manettes branchées ; liste vide si aucune (débranchement : pas d'exception, le clavier continue).
            var gamepads = Gamepad.all;
            for (int i = 0; i < gamepads.Count; i++)
                foreach (GamepadButton button in binding.Buttons)
                    if (gamepads[i][button].wasPressedThisFrame) return true;

            // Passer la cinématique : le clic gauche reste accepté.
            return action == GameAction.Skip && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        }

        /// <summary>Index (0 pour la touche 1) du chiffre pressé à cette frame, -1 sinon (clavier seulement : choix direct dans les menus).</summary>
        public static int Digit()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return -1;
            for (int i = 0; i < 9; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame) return i;
            return -1;
        }

        /// <summary>Libellé affiché d'une action, clavier puis manette : « Espace / Croix ».</summary>
        public static string Label(GameAction action)
        {
            Binding binding = Find(action);
            string keys = binding.Keys.Length > 0 ? KeyLabel(binding.Keys[0]) : null;
            string pad = binding.Buttons.Length > 0 ? ButtonLabel(binding.Buttons[0]) : null;
            if (keys == null) return pad ?? string.Empty;
            return pad == null ? keys : $"{keys} / {pad}";
        }

        /// <summary>Libellé de la manette seule (« Croix »), vide si l'action n'a pas de bouton.</summary>
        public static string PadLabel(GameAction action)
        {
            Binding binding = Find(action);
            return binding.Buttons.Length > 0 ? ButtonLabel(binding.Buttons[0]) : string.Empty;
        }

        /// <summary>Bouton de la manette pour une action (tests et documentation).</summary>
        public static GamepadButton PadButton(GameAction action) => Find(action).Buttons[0];

        /// <summary>Libellé du clavier seul (« A »), vide si l'action n'a pas de touche.</summary>
        public static string KeyboardLabel(GameAction action)
        {
            Binding binding = Find(action);
            return binding.Keys.Length > 0 ? KeyLabel(binding.Keys[0]) : string.Empty;
        }

        /// <summary>Touche principale d'une action (tests et documentation).</summary>
        public static Key KeyOf(GameAction action) => Find(action).Keys[0];

        static string KeyLabel(Key key)
        {
            if (key >= Key.A && key <= Key.Z) return LetterLabel(key);
            switch (key)
            {
                case Key.Space: return "Espace";
                case Key.Enter: case Key.NumpadEnter: return "Entrée";
                case Key.Escape: return "Échap";
                case Key.Backspace: return "Retour arrière";
                case Key.LeftArrow: return "←";
                case Key.RightArrow: return "→";
                case Key.UpArrow: return "↑";
                case Key.DownArrow: return "↓";
                default: return key.ToString();
            }
        }

        /// <summary>
        /// Lettre imprimée sur la touche dans la disposition active (Key.Q → « A » sur AZERTY), lue dans le nom que
        /// l'Input System donne à la touche (Windows, éditeur). Dans le build Web, le navigateur ne donne pas la disposition :
        /// le nom vaut toujours la lettre QWERTY (« Q », constaté le 10/12), on affiche donc la lettre du clavier AZERTY,
        /// celui du projet. Sans clavier ou sans nom exploitable, même chose.
        /// </summary>
        static string LetterLabel(Key key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return AzertyLetter(key);
#else
            Keyboard keyboard = Keyboard.current;
            string name = keyboard != null ? keyboard[key].displayName : null;
            if (!string.IsNullOrEmpty(name) && name.Length == 1 && char.IsLetter(name[0])) return name.ToUpperInvariant();
            return AzertyLetter(key);
#endif
        }

        static string AzertyLetter(Key key)
        {
            switch (key)
            {
                case Key.Q: return "A";
                case Key.A: return "Q";
                case Key.W: return "Z";
                case Key.Z: return "W";
                case Key.M: return ",";
                default: return key.ToString();
            }
        }

        // Noms français des boutons PlayStation. Pas de symboles ✕ ◯ : la police par défaut ne les a pas dans le build Web.
        static string ButtonLabel(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.Cross: return "Croix";
                case GamepadButton.Circle: return "Rond";
                case GamepadButton.Square: return "Carré";
                case GamepadButton.Triangle: return "Triangle";
                case GamepadButton.Start: return "Options";
                case GamepadButton.Select: return "Create";
                case GamepadButton.DpadLeft: return "croix ←";
                case GamepadButton.DpadRight: return "croix →";
                case GamepadButton.DpadUp: return "croix ↑";
                case GamepadButton.DpadDown: return "croix ↓";
                case GamepadButton.LeftShoulder: return "L1";
                case GamepadButton.RightShoulder: return "R1";
                case GamepadButton.LeftTrigger: return "L2";
                case GamepadButton.RightTrigger: return "R2";
                default: return button.ToString();
            }
        }

        static Binding Find(GameAction action)
        {
            foreach (Binding binding in Bindings)
                if (binding.Action == action) return binding;
            throw new KeyNotFoundException($"Aucune correspondance pour l'action {action}.");
        }

        static Key[] Keys(params Key[] keys) => keys;
        static GamepadButton[] Pad(params GamepadButton[] buttons) => buttons;

        readonly struct Binding
        {
            public readonly GameAction Action;
            public readonly Key[] Keys;
            public readonly GamepadButton[] Buttons;

            public Binding(GameAction action, Key[] keys, GamepadButton[] buttons)
            {
                Action = action;
                Keys = keys;
                Buttons = buttons;
            }
        }
#else
        // Ancien Input Manager (projet réglé sans Input System) : clavier seulement, mêmes touches que ci-dessus.
        public static bool Pressed(GameAction action)
        {
            switch (action)
            {
                case GameAction.Left: return Input.GetKeyDown(KeyCode.LeftArrow);
                case GameAction.Down: return Input.GetKeyDown(KeyCode.DownArrow);
                case GameAction.Up: return Input.GetKeyDown(KeyCode.UpArrow);
                case GameAction.Right: return Input.GetKeyDown(KeyCode.RightArrow);
                case GameAction.Pass: return Input.GetKeyDown(KeyCode.Q);
                case GameAction.Dribble: return Input.GetKeyDown(KeyCode.E);
                case GameAction.Qte: return Input.GetKeyDown(KeyCode.Space);
                case GameAction.Confirm:
                case GameAction.Replay: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                case GameAction.Back:
                case GameAction.ToMenu: return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
                case GameAction.Skip:
                    return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                        Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
                case GameAction.Mute: return Input.GetKeyDown(KeyCode.M);
                default: return false;
            }
        }

        public static int Digit()
        {
            for (int i = 0; i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) return i;
            return -1;
        }

        public static string Label(GameAction action)
        {
            switch (action)
            {
                case GameAction.Qte: return "Espace";
                case GameAction.Confirm: case GameAction.Replay: return "Entrée";
                case GameAction.Back: case GameAction.ToMenu: return "Échap";
                case GameAction.Mute: return "M";
                case GameAction.Pass: return "A";
                case GameAction.Dribble: return "E";
                default: return action.ToString();
            }
        }

        public static string PadLabel(GameAction action) => string.Empty;
        public static string KeyboardLabel(GameAction action) => Label(action);
#endif

        /// <summary>Action de jeu qui déclenche l'action logique <paramref name="lane"/> du cœur.</summary>
        public static GameAction ActionOf(Lane lane)
        {
            switch (lane)
            {
                case Lane.Left: return GameAction.Left;
                case Lane.Down: return GameAction.Down;
                case Lane.Up: return GameAction.Up;
                case Lane.Right: return GameAction.Right;
                case Lane.Pass: return GameAction.Pass;
                case Lane.Dribble: return GameAction.Dribble;
                default: throw new System.ArgumentOutOfRangeException(nameof(lane));
            }
        }

        /// <summary>
        /// Actions pressées à cette frame parmi celles de la difficulté (dans l'ordre des colonnes). En Normal, Passe et
        /// Dribble ne sont pas lues : Croix et Rond ne font rien pendant le rythme, comme avant le mode Difficile.
        /// </summary>
        public static void CollectLanePresses(List<Lane> into, Difficulty difficulty = Difficulty.Normal)
        {
            foreach (Lane lane in LaneSet.For(difficulty))
                if (Pressed(ActionOf(lane))) into.Add(lane);
        }

        /// <summary>Ligne d'aide « Entrée / Croix : valider   ·   Échap / Rond : retour ».</summary>
        public static string Hint(params (GameAction action, string meaning)[] entries)
        {
            var parts = new string[entries.Length];
            for (int i = 0; i < entries.Length; i++) parts[i] = $"{Label(entries[i].action)} : {entries[i].meaning}";
            return string.Join("   ·   ", parts);
        }
    }
}
