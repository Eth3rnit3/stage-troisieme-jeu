using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Unity.Presentation
{
    /// <summary>Touches des menus (flèches, Entrée, Échap / Retour arrière, chiffres, passage de cinématique), avec l'Input System ou l'ancien Input Manager.</summary>
    public static class MenuKeys
    {
#if ENABLE_INPUT_SYSTEM
        static Keyboard Keyboard => UnityEngine.InputSystem.Keyboard.current;

        public static bool Left => Keyboard != null && Keyboard.leftArrowKey.wasPressedThisFrame;
        public static bool Right => Keyboard != null && Keyboard.rightArrowKey.wasPressedThisFrame;
        public static bool Up => Keyboard != null && Keyboard.upArrowKey.wasPressedThisFrame;
        public static bool Down => Keyboard != null && Keyboard.downArrowKey.wasPressedThisFrame;
        public static bool Confirm => Keyboard != null && (Keyboard.enterKey.wasPressedThisFrame || Keyboard.numpadEnterKey.wasPressedThisFrame);
        public static bool Back => Keyboard != null && (Keyboard.escapeKey.wasPressedThisFrame || Keyboard.backspaceKey.wasPressedThisFrame);
        /// <summary>Passer une cinématique : Entrée, Espace ou clic gauche.</summary>
        public static bool SkipCinematic => Confirm || (Keyboard != null && Keyboard.spaceKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        /// <summary>Index (0 pour la touche 1) du chiffre pressé à cette frame, -1 sinon.</summary>
        public static int Digit()
        {
            if (Keyboard == null) return -1;
            for (int i = 0; i < 9; i++)
                if (Keyboard[Key.Digit1 + i].wasPressedThisFrame || Keyboard[Key.Numpad1 + i].wasPressedThisFrame) return i;
            return -1;
        }
#else
        public static bool Left => Input.GetKeyDown(KeyCode.LeftArrow);
        public static bool Right => Input.GetKeyDown(KeyCode.RightArrow);
        public static bool Up => Input.GetKeyDown(KeyCode.UpArrow);
        public static bool Down => Input.GetKeyDown(KeyCode.DownArrow);
        public static bool Confirm => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        public static bool Back => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
        public static bool SkipCinematic => Confirm || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);

        public static int Digit()
        {
            for (int i = 0; i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) return i;
            return -1;
        }
#endif
    }
}
