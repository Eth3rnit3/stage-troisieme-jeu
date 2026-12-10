using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Message court en haut de l'écran quand une manette est branchée, débranchée ou reconnectée
    /// (« Manette déconnectée — clavier actif »), et, dans le build Web sans manette détectée, la consigne
    /// « appuie sur un bouton » : le navigateur n'expose une manette qu'après un premier appui, page au premier plan.
    /// Pur affichage : <see cref="GameControls"/> lit toujours toutes les manettes présentes, donc un débranchement
    /// ne casse rien et le clavier continue de marcher.
    /// </summary>
    public sealed class GamepadStatusView : MonoBehaviour
    {
        public const string ConnectedMessage = "Manette connectée";
        public const string DisconnectedMessage = "Manette déconnectée — clavier actif";
        public const string WebConnectHint = "Manette : appuie sur un bouton pour la connecter";
        const float MessageSeconds = 3f;

        Text message;
        Text connectHint;
        float messageLeft;
        bool menusShown;

        /// <summary>Dernier message affiché (vide avant le premier événement).</summary>
        public string LastMessage { get; private set; } = string.Empty;
        public bool MessageVisible => message.gameObject.activeSelf;
        /// <summary>Consigne de connexion Web affichée en ce moment.</summary>
        public bool ConnectHintVisible => connectHint.gameObject.activeSelf;
        /// <summary>Force la consigne Web (tests ; sinon seulement dans le build Web).</summary>
        public bool ShowWebHintOnAnyPlatform { get; set; }

        public static GamepadStatusView Create(Transform parent, Font customFont)
        {
            var canvasGo = new GameObject("EtatManette", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Devant le HUD (10), les menus (20) et le volume (30).
            canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var view = canvasGo.AddComponent<GamepadStatusView>();
            Font font = customFont != null ? customFont : HudView.LoadBuiltinFont();
            view.message = CreateText(canvasGo.transform, "Message", font, new Vector2(0.5f, 1f), new Vector2(0f, -110f), 40);
            view.connectHint = CreateText(canvasGo.transform, "ConsigneWeb", font, new Vector2(0.5f, 1f), new Vector2(0f, -40f), 28);
            view.message.gameObject.SetActive(false);
            view.connectHint.text = WebConnectHint;
            view.connectHint.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Menus affichés (true) ou match en cours (false) : la consigne Web n'apparaît que dans les menus.</summary>
        public void SetMenusShown(bool shown)
        {
            menusShown = shown;
            RefreshConnectHint();
        }

        void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            InputSystem.onDeviceChange += OnDeviceChange;
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            InputSystem.onDeviceChange -= OnDeviceChange;
#endif
        }

        void OnDestroy() => OnDisable();

#if ENABLE_INPUT_SYSTEM
        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad) || this == null) return;
            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                    Show($"{ConnectedMessage} : {device.displayName}");
                    break;
                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                    Show(DisconnectedMessage);
                    break;
            }
        }
#endif

        void Show(string text)
        {
            LastMessage = text;
            message.text = text;
            message.gameObject.SetActive(true);
            messageLeft = MessageSeconds;
            RefreshConnectHint();
        }

        void Update()
        {
            if (messageLeft > 0f)
            {
                messageLeft -= Time.unscaledDeltaTime;
                if (messageLeft <= 0f) message.gameObject.SetActive(false);
            }
            RefreshConnectHint();
        }

        void RefreshConnectHint()
        {
            bool web = UnityEngine.Application.platform == RuntimePlatform.WebGLPlayer || ShowWebHintOnAnyPlatform;
            bool visible = web && menusShown && !AnyGamepad();
            if (connectHint.gameObject.activeSelf != visible) connectHint.gameObject.SetActive(visible);
        }

        static bool AnyGamepad()
        {
#if ENABLE_INPUT_SYSTEM
            return Gamepad.all.Count > 0;
#else
            return false;
#endif
        }

        static Text CreateText(Transform parent, string name, Font font, Vector2 anchor, Vector2 position, int size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1200f, 60f);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }
    }
}
