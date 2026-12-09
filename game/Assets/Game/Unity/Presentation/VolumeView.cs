using System;
using Game.Application;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Réglage du volume (uGUI créé au lancement, dans le style du HUD), visible en permanence en bas à droite :
    /// le bouton haut-parleur ouvre ou ferme un curseur 0–100 %, l'icône à gauche du curseur coupe ou rétablit le son,
    /// la touche M aussi. Le volume s'applique à tout le jeu via <see cref="AudioListener.volume"/>.
    /// Les contrôles ne gardent jamais le focus clavier : les flèches et Espace restent au jeu.
    /// </summary>
    public sealed class VolumeView : MonoBehaviour
    {
        static readonly Color PlayerAccent = new Color(.12f, .85f, 1f);
        static readonly Color MutedColor = new Color(1f, 0.35f, 0.35f);
        static readonly Color CardColor = new Color(.04f, .08f, .13f, .92f);
        static readonly Color TrackColor = new Color(1f, 1f, 1f, .18f);

        /// <summary>Marge au coin bas-droite et taille du bouton (unités du canevas 1920 × 1080).</summary>
        public const float Margin = 28f;
        public static readonly Vector2 ButtonSize = new Vector2(88f, 88f);
        public static readonly Vector2 PanelSize = new Vector2(440f, 88f);
        const float PanelGap = 12f;

        IVolumeStore store;
        Font font;
        Image buttonIcon;
        Image muteIcon;
        Text label;
        GameObject panel;

        static Sprite speakerSprite;
        static Sprite mutedSprite;

        public VolumeSetting Setting { get; private set; }
        public bool IsOpen => panel.activeSelf;
        public Button ToggleButton { get; private set; }
        public Button MuteButton { get; private set; }
        public Slider Slider { get; private set; }
        public Canvas Canvas { get; private set; }
        public string LabelText => label.text;
        public RectTransform ButtonRect => (RectTransform)ToggleButton.transform;
        public RectTransform PanelRect => (RectTransform)panel.transform;

        public static VolumeView Create(Transform parent, IVolumeStore volumeStore, Font customFont)
        {
            var canvasGo = new GameObject("Volume", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Devant le HUD (10) et l'écran de choix (20) : le bouton reste cliquable partout.
            canvas.sortingOrder = 30;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var view = canvasGo.AddComponent<VolumeView>();
            view.Canvas = canvas;
            view.store = volumeStore ?? throw new ArgumentNullException(nameof(volumeStore));
            view.font = customFont != null ? customFont : HudView.LoadBuiltinFont();
            view.Build(canvasGo.transform);
            view.Reload();
            return view;
        }

        /// <summary>Relit le réglage enregistré et l'applique (lancement, Rejouer). Le curseur se referme.</summary>
        public void Reload()
        {
            panel.SetActive(false);
            Show(store.Load());
        }

        /// <summary>Ouvre ou ferme le curseur (clic sur le bouton haut-parleur).</summary>
        public void TogglePanel()
        {
            panel.SetActive(!panel.activeSelf);
            ReleaseFocus();
        }

        /// <summary>Coupe ou rétablit le son (icône du curseur, touche M).</summary>
        public void ToggleMute()
        {
            Change(Setting.ToggleMute());
            ReleaseFocus();
        }

        /// <summary>Règle le volume en pourcentage (curseur) ; rétablit le son s'il était coupé.</summary>
        public void SetPercent(int percent)
        {
            Change(Setting.WithPercent(percent));
            ReleaseFocus();
        }

        void Change(VolumeSetting setting)
        {
            bool changed = !setting.Equals(Setting);
            Show(setting);
            if (changed) store.Save(setting);
        }

        void Show(VolumeSetting setting)
        {
            Setting = setting;
            AudioListener.volume = setting.Volume;
            Slider.SetValueWithoutNotify(setting.Percent);
            label.text = setting.Label;
            Sprite icon = setting.Muted ? MutedSprite : SpeakerSprite;
            Color color = setting.Muted ? MutedColor : Color.white;
            buttonIcon.sprite = muteIcon.sprite = icon;
            buttonIcon.color = muteIcon.color = color;
        }

        void Update()
        {
            if (MutePressed()) ToggleMute();
        }

        void LateUpdate()
        {
            // Filet de sécurité : si un contrôle du volume a été sélectionné (clic, glisser), il rend la main tout de suite,
            // sinon les flèches déplaceraient le curseur et Espace recliquerait le bouton.
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return;
            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform)) eventSystem.SetSelectedGameObject(null);
        }

        static void ReleaseFocus()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

#if ENABLE_INPUT_SYSTEM
        static bool MutePressed()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.mKey.wasPressedThisFrame;
        }
#else
        static bool MutePressed() => Input.GetKeyDown(KeyCode.M);
#endif

        void Build(Transform ui)
        {
            var corner = new Vector2(1f, 0f);

            // Bouton haut-parleur, toujours visible.
            ToggleButton = CreateButton(ui, "BoutonVolume", corner, corner, new Vector2(-Margin, Margin), ButtonSize, CardColor, out _);
            buttonIcon = CreateIcon(ToggleButton.transform, "Icone", new Vector2(64f, 64f));
            ToggleButton.onClick.AddListener(TogglePanel);

            // Curseur, à gauche du bouton : [icône muet] [curseur] [pourcentage].
            RectTransform panelRect = CreatePanel(ui, "PanneauVolume", corner, corner,
                new Vector2(-Margin - ButtonSize.x - PanelGap, Margin), PanelSize, CardColor);
            panel = panelRect.gameObject;
            var panelImage = panelRect.GetComponent<Image>();
            panelImage.sprite = ShapeFactory.RoundedRect;
            panelImage.type = Image.Type.Sliced;

            var left = new Vector2(0f, 0.5f);
            MuteButton = CreateButton(panelRect, "BoutonMuet", left, left, new Vector2(12f, 0f), new Vector2(64f, 64f), Color.clear, out _);
            muteIcon = CreateIcon(MuteButton.transform, "Icone", new Vector2(52f, 52f));
            MuteButton.onClick.AddListener(ToggleMute);

            Slider = CreateSlider(panelRect, new Vector2(92f, 0f), new Vector2(230f, 40f));
            Slider.onValueChanged.AddListener(value => SetPercent(Mathf.RoundToInt(value)));

            label = CreateText(panelRect, "Pourcentage", left, left, new Vector2(334f, 0f), new Vector2(96f, 60f), 34);
            panel.SetActive(false);
        }

        Slider CreateSlider(Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject("Curseur", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var middleRow = new Vector2(0f, 0.5f);
            var middleRowEnd = new Vector2(1f, 0.5f);
            RectTransform track = CreatePanel(rect, "Fond", middleRow, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, TrackColor);
            track.anchorMax = middleRowEnd;
            track.sizeDelta = new Vector2(0f, 10f);
            track.GetComponent<Image>().raycastTarget = true;

            RectTransform fillArea = CreateRect(rect, "Remplissage");
            fillArea.anchorMin = middleRow;
            fillArea.anchorMax = middleRowEnd;
            fillArea.sizeDelta = new Vector2(0f, 10f);
            RectTransform fill = CreatePanel(fillArea, "Barre", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, PlayerAccent);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.sizeDelta = Vector2.zero;

            // La poignée reste dans la piste : zone réduite d'une demi-poignée de chaque côté.
            RectTransform handleArea = CreateRect(rect, "ZonePoignee");
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(size.y * 0.5f, 0f);
            handleArea.offsetMax = new Vector2(-size.y * 0.5f, 0f);
            RectTransform handle = CreatePanel(handleArea, "Poignee", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.sizeDelta = new Vector2(size.y, 0f);
            var handleImage = handle.GetComponent<Image>();
            handleImage.sprite = ShapeFactory.Circle;
            handleImage.raycastTarget = true;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = VolumeSetting.MinPercent;
            slider.maxValue = VolumeSetting.MaxPercent;
            slider.wholeNumbers = true;
            // Pas de navigation clavier : les flèches appartiennent au jeu.
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        Button CreateButton(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color color, out Image background)
        {
            RectTransform rect = CreatePanel(parent, name, anchor, pivot, position, size, color);
            background = rect.GetComponent<Image>();
            background.raycastTarget = true;
            if (color.a > 0f)
            {
                background.sprite = ShapeFactory.RoundedRect;
                background.type = Image.Type.Sliced;
                var outline = rect.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(PlayerAccent.r, PlayerAccent.g, PlayerAccent.b, .55f);
                outline.effectDistance = new Vector2(2f, -2f);
            }
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            // Pas de navigation clavier : Espace et les flèches ne doivent pas atteindre ce bouton.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(.85f, .95f, 1f);
            colors.pressedColor = new Color(.6f, .75f, .85f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            return button;
        }

        Image CreateIcon(Transform parent, string name, Vector2 size)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var image = CreatePanel(parent, name, middle, middle, Vector2.zero, size, Color.white).GetComponent<Image>();
            image.sprite = SpeakerSprite;
            image.preserveAspect = true;
            return image;
        }

        static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static RectTransform CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        Text CreateText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        /// <summary>Haut-parleur avec deux ondes sonores.</summary>
        static Sprite SpeakerSprite => speakerSprite != null ? speakerSprite
            : (speakerSprite = ShapeFactory.CreateMask("HautParleur", 64, 64, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float alpha = Speaker(px, py);
                alpha = Mathf.Max(alpha, Wave(px, py, 11f));
                alpha = Mathf.Max(alpha, Wave(px, py, 20f));
                return alpha;
            }, new Vector2(0.5f, 0.5f), 64f, Vector4.zero));

        /// <summary>Haut-parleur barré d'une croix (son coupé).</summary>
        static Sprite MutedSprite => mutedSprite != null ? mutedSprite
            : (mutedSprite = ShapeFactory.CreateMask("HautParleurMuet", 64, 64, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cross = Mathf.Max(
                    Segment(px, py, new Vector2(42f, 23f), new Vector2(58f, 41f), 3.2f),
                    Segment(px, py, new Vector2(42f, 41f), new Vector2(58f, 23f), 3.2f));
                return Mathf.Max(Speaker(px, py), cross);
            }, new Vector2(0.5f, 0.5f), 64f, Vector4.zero));

        /// <summary>Corps (rectangle) et pavillon (trapèze) du haut-parleur, centrés en y = 32.</summary>
        static float Speaker(float px, float py)
        {
            const float cy = 32f;
            float body = Mathf.Min(Mathf.Min(px - 6f, 19f - px), 8f - Mathf.Abs(py - cy)) + 0.5f;
            float halfHeight = Mathf.Lerp(8f, 20f, Mathf.InverseLerp(18f, 34f, px));
            float cone = Mathf.Min(Mathf.Min(px - 18f, 34f - px), halfHeight - Mathf.Abs(py - cy)) + 0.5f;
            return Mathf.Clamp01(Mathf.Max(body, cone));
        }

        /// <summary>Arc d'onde sonore de rayon <paramref name="radius"/>, ouvert vers la droite.</summary>
        static float Wave(float px, float py, float radius)
        {
            var center = new Vector2(30f, 32f);
            Vector2 d = new Vector2(px, py) - center;
            if (d.x <= 0f || Mathf.Abs(Mathf.Atan2(d.y, d.x)) > 0.85f) return 0f;
            return Mathf.Clamp01(2.6f - Mathf.Abs(d.magnitude - radius) + 0.5f - 1f);
        }

        static float Segment(float px, float py, Vector2 a, Vector2 b, float halfWidth)
        {
            var p = new Vector2(px, py);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Mathf.Clamp01(halfWidth - Vector2.Distance(p, a + ab * t) + 0.5f);
        }
    }
}
