using System.Collections.Generic;
using Game.Domain;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Unity.Presentation
{
    /// <summary>Lit les quatre flèches et la barre Espace, avec l'Input System ou l'ancien Input Manager selon le réglage du projet.</summary>
    public sealed class KeyboardRoundInput
    {
        public void CollectLanePresses(List<Lane> into)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.leftArrowKey.wasPressedThisFrame) into.Add(Lane.Left);
            if (keyboard.downArrowKey.wasPressedThisFrame) into.Add(Lane.Down);
            if (keyboard.upArrowKey.wasPressedThisFrame) into.Add(Lane.Up);
            if (keyboard.rightArrowKey.wasPressedThisFrame) into.Add(Lane.Right);
#else
            if (Input.GetKeyDown(KeyCode.LeftArrow)) into.Add(Lane.Left);
            if (Input.GetKeyDown(KeyCode.DownArrow)) into.Add(Lane.Down);
            if (Input.GetKeyDown(KeyCode.UpArrow)) into.Add(Lane.Up);
            if (Input.GetKeyDown(KeyCode.RightArrow)) into.Add(Lane.Right);
#endif
        }

        public bool QtePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }
}
