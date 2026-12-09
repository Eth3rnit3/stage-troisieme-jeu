using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Écran de choix du morceau avant le match (uGUI créé au lancement, dans le style du HUD) :
    /// un bouton par morceau, touches 1, 2… pour choisir directement, flèches + Entrée pour naviguer.
    /// Ne décide de rien : il signale l'index choisi, le Bootstrap applique le morceau et construit le match.
    /// Dans les menus, il est intégré à <see cref="MenuView"/> (<see cref="CreateEmbedded"/>) qui lui transmet les touches.
    /// </summary>
    public sealed class SongSelectView : MonoBehaviour
    {
        static readonly Color PlayerAccent = new Color(.12f, .85f, 1f);
        static readonly Color ButtonColor = new Color(1f, 0.55f, 0.1f);
        static readonly Color ButtonIdleColor = new Color(.55f, .32f, .1f);
        static readonly Color CardColor = new Color(.04f, .08f, .13f, .98f);
        static readonly Vector2 ButtonSize = new Vector2(760f, 110f);
        const float ButtonSpacing = 136f;

        readonly List<Button> buttons = new List<Button>();
        readonly List<Image> frames = new List<Image>();
        readonly List<string> labels = new List<string>();
        Action<int> onChosen;
        Font font;
        bool chosen;
        bool readsKeyboard = true;

        /// <summary>Morceau mis en avant (choisi par Entrée).</summary>
        public int Highlighted { get; private set; }
        public int Count => buttons.Count;
        public Button ButtonAt(int index) => buttons[index];
        public string LabelAt(int index) => labels[index];

        public static SongSelectView Create(Transform parent, IReadOnlyList<string> songLabels, Font customFont, Action<int> onChosen)
        {
            if (songLabels == null || songLabels.Count == 0) throw new ArgumentException("Il faut au moins un morceau.", nameof(songLabels));

            var canvasGo = new GameObject("ChoixDuMorceau", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var view = canvasGo.AddComponent<SongSelectView>();
            view.font = customFont != null ? customFont : HudView.LoadBuiltinFont();
            view.onChosen = onChosen ?? throw new ArgumentNullException(nameof(onChosen));
            view.Build(canvasGo.transform, songLabels, true);
            view.Highlight(0);
            return view;
        }

        /// <summary>
        /// Carte de choix du morceau dans un écran existant (sans canevas ni voile) ; les touches sont lues par l'écran parent,
        /// qui appelle <see cref="Navigate"/>, <see cref="ConfirmHighlighted"/> et <see cref="Choose"/>.
        /// </summary>
        public static SongSelectView CreateEmbedded(RectTransform parent, IReadOnlyList<string> songLabels, Font font, int highlighted, Action<int> onChosen)
        {
            if (songLabels == null || songLabels.Count == 0) throw new ArgumentException("Il faut au moins un morceau.", nameof(songLabels));
            var go = new GameObject("ChoixDuMorceau", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var view = go.AddComponent<SongSelectView>();
            view.readsKeyboard = false;
            view.font = font != null ? font : HudView.LoadBuiltinFont();
            view.onChosen = onChosen ?? throw new ArgumentNullException(nameof(onChosen));
            view.Build(rect, songLabels, false);
            view.Highlight(highlighted);
            return view;
        }

        void Build(Transform ui, IReadOnlyList<string> songLabels, bool withShade)
        {
            var middle = new Vector2(0.5f, 0.5f);
            Transform shade = ui;
            if (withShade)
            {
                RectTransform shadeRect = CreatePanel(ui, "Voile", middle, Vector2.zero, Vector2.zero, new Color(.015f, .026f, .045f, .55f));
                shadeRect.anchorMin = Vector2.zero;
                shadeRect.anchorMax = Vector2.one;
                shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
                shade = shadeRect;
            }

            int count = songLabels.Count;
            float listHeight = (count - 1) * ButtonSpacing;
            float cardHeight = 290f + listHeight + ButtonSize.y;
            RectTransform card = CreatePanel(shade, "Carte", middle, Vector2.zero, new Vector2(900f, cardHeight), CardColor);
            float top = cardHeight * 0.5f;

            CreateText(card, "Titre", new Vector2(0f, top - 72f), new Vector2(860f, 90f), 66, PlayerAccent).text = "CHOISIS TON MORCEAU";

            float firstY = listHeight * 0.5f + 10f;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var position = new Vector2(0f, firstY - i * ButtonSpacing);
                Image frame = CreatePanel(card, "Cadre" + (i + 1), position, ButtonSize + new Vector2(16f, 16f), PlayerAccent).GetComponent<Image>();
                frames.Add(frame);

                var go = new GameObject("Morceau" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(card, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = middle;
                rect.anchoredPosition = position;
                rect.sizeDelta = ButtonSize;
                var image = go.GetComponent<Image>();
                image.color = ButtonColor;
                var button = go.GetComponent<Button>();
                button.targetGraphic = image;
                // Les flèches et Entrée sont lues ici, pas par la navigation uGUI (sinon double choix).
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Choose(index));
                buttons.Add(button);

                string label = songLabels[i];
                labels.Add(label);
                CreateText(go.transform, "Texte", Vector2.zero, ButtonSize, 50, Color.white).text = label;
            }

            CreateText(card, "Aide", new Vector2(0f, -top + 52f), new Vector2(860f, 50f), 30, new Color(1f, 1f, 1f, .7f)).text =
                count == 1 ? (withShade ? "Entrée pour jouer" : "Entrée pour choisir")
                : count == 2 ? "Touches 1 ou 2, ou flèches + Entrée"
                : $"Touches 1 à {Mathf.Min(count, 9)}, ou flèches + Entrée";
        }

        /// <summary>Met en avant le morceau <paramref name="index"/> (cadre cyan, bouton plus vif).</summary>
        public void Highlight(int index)
        {
            Highlighted = Mathf.Clamp(index, 0, buttons.Count - 1);
            for (int i = 0; i < buttons.Count; i++)
            {
                bool on = i == Highlighted;
                frames[i].enabled = on;
                buttons[i].targetGraphic.color = on ? ButtonColor : ButtonIdleColor;
            }
        }

        /// <summary>Déplace la mise en avant (flèches), en boucle.</summary>
        public void Navigate(int delta)
        {
            int count = buttons.Count;
            Highlight(((Highlighted + delta) % count + count) % count);
        }

        public void ConfirmHighlighted() => Choose(Highlighted);

        /// <summary>Choisit le morceau <paramref name="index"/>. Un seul choix est transmis.</summary>
        public void Choose(int index)
        {
            if (chosen || index < 0 || index >= buttons.Count) return;
            chosen = true;
            Highlight(index);
            onChosen(index);
        }

        void Update()
        {
            if (chosen || !readsKeyboard) return;
            for (int i = 0; i < buttons.Count && i < 9; i++)
            {
                if (!DigitPressed(i)) continue;
                Choose(i);
                return;
            }
            if (KeyPressed(KeyName.Up) || KeyPressed(KeyName.Left)) Navigate(-1);
            if (KeyPressed(KeyName.Down) || KeyPressed(KeyName.Right)) Navigate(1);
            if (KeyPressed(KeyName.Enter)) ConfirmHighlighted();
        }

        enum KeyName { Up, Down, Left, Right, Enter }

#if ENABLE_INPUT_SYSTEM
        static bool DigitPressed(int index)
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard[Key.Digit1 + index].wasPressedThisFrame || keyboard[Key.Numpad1 + index].wasPressedThisFrame);
        }

        static bool KeyPressed(KeyName key)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;
            switch (key)
            {
                case KeyName.Up: return keyboard.upArrowKey.wasPressedThisFrame;
                case KeyName.Down: return keyboard.downArrowKey.wasPressedThisFrame;
                case KeyName.Left: return keyboard.leftArrowKey.wasPressedThisFrame;
                case KeyName.Right: return keyboard.rightArrowKey.wasPressedThisFrame;
                default: return keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            }
        }
#else
        static bool DigitPressed(int index) =>
            Input.GetKeyDown(KeyCode.Alpha1 + index) || Input.GetKeyDown(KeyCode.Keypad1 + index);

        static bool KeyPressed(KeyName key)
        {
            switch (key)
            {
                case KeyName.Up: return Input.GetKeyDown(KeyCode.UpArrow);
                case KeyName.Down: return Input.GetKeyDown(KeyCode.DownArrow);
                case KeyName.Left: return Input.GetKeyDown(KeyCode.LeftArrow);
                case KeyName.Right: return Input.GetKeyDown(KeyCode.RightArrow);
                default: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            }
        }
#endif

        static RectTransform CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        static RectTransform CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = CreatePanel(parent, name, position, size, color);
            rect.anchorMin = rect.anchorMax = anchor;
            return rect;
        }

        Text CreateText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }
    }
}
