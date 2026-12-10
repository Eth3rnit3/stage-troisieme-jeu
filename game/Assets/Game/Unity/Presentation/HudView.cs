using Game.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Interface provisoire (uGUI créé au lancement) : tableau des buts, points des deux rappeurs, jugement, QTE, bandeau et bouton Rejouer.
    /// </summary>
    public sealed class HudView
    {
        static readonly Color PerfectColor = new Color(1f, 0.85f, 0.2f);
        static readonly Color OkColor = new Color(0.45f, 0.85f, 1f);
        static readonly Color MissColor = new Color(1f, 0.35f, 0.35f);

        /// <summary>
        /// Bandeau de début de tour (« À toi ! », « Au tour de l'ordi ») : du côté du rappeur actif, centré entre
        /// le bord de l'écran et la piste de notes, à cette hauteur au-dessus du centre (unités du canevas 1920 × 1080) :
        /// au-dessus de la tête des rappeurs et sous le tableau des buts. Il ne recouvre ainsi ni la piste ni le tableau.
        /// </summary>
        const float TurnBannerY = 300f;
        const int TurnBannerFontSize = 68;
        /// <summary>Bandeau central (fin de round, « BUT ! ») : la piste est alors cachée.</summary>
        static readonly Vector2 CenterBannerPosition = new Vector2(0f, 300f);
        static readonly Vector2 CenterBannerSize = new Vector2(1600f, 140f);
        const int CenterBannerFontSize = 84;
        /// <summary>Échelle maximale du bandeau pendant son « punch » d'apparition.</summary>
        public const float BannerMaxScale = 1.3f;

        readonly Font font;
        /// <summary>Police de l'interface (reprise par les libellés de la piste de notes).</summary>
        public Font Font => font;
        readonly Canvas canvas;
        readonly RectTransform board;
        bool turnBannerOnLeft;
        bool turnBannerActive;
        readonly Text scoreboard;
        readonly Image scoreFlash;
        readonly Text resultTitle;
        readonly Text resultScore;
        readonly GameObject resultGroup;
        static readonly Color PlayerAccent = new Color(.12f, .85f, 1f);
        static readonly Color CpuAccent = new Color(1f, .40f, .13f);
        readonly Text playerPoints;
        readonly Text target;
        readonly Text center;
        readonly Text bonus;
        readonly Text banner;
        readonly GameObject qteGroup;
        readonly Text qteText;
        readonly Text resultReplayHint;
        readonly Text resultMenuHint;
        readonly RectTransform qteFill;
        readonly Image screenFlash;
        readonly Text bigGoal;

        float bigGoalTimer;
        float bigGoalAge;

        float centerTimer;
        float centerPunch;
        float bonusTimer;
        float scoreboardPunch;
        float bannerPunch;
        float time;

        public HudView(Transform parent, Font customFont)
        {
            font = customFont != null ? customFont : LoadBuiltinFont();

            var canvasGo = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Transform ui = canvasGo.transform;

            var top = new Vector2(0.5f, 1f);
            // Tableau de la maquette : bandeau bleu nuit en parallélogramme, liseré cyan incliné à gauche, orange à droite.
            board = CreatePanel(ui, "Tableau", top, top, new Vector2(0f, -14f), BoardSize, Color.clear);
            var boardCenter = new Vector2(.5f, .5f);
            CreateBoardImage(board, "Fond", BoardShape(0), BoardColor);
            scoreFlash = CreateBoardImage(board, "Flash", BoardShape(0), Color.clear);
            CreateBoardImage(board, "AccentJoueur", BoardShape(-1), PlayerAccent);
            CreateBoardImage(board, "AccentOrdi", BoardShape(1), CpuAccent);
            scoreboard = CreateText(board, "Score", boardCenter, boardCenter, Vector2.zero, BoardSize, 50, Color.white, TextAnchor.MiddleCenter);

            playerPoints = CreateText(ui, "PointsJoueur", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -28f), new Vector2(620f, 60f), 40, Color.white, TextAnchor.UpperLeft);
            target = CreateText(ui, "ScoreAdverse", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -28f), new Vector2(620f, 60f), 40, Color.white, TextAnchor.UpperRight);

            var middle = new Vector2(0.5f, 0.5f);
            center = CreateText(ui, "Jugement", middle, middle, new Vector2(0f, -90f), new Vector2(900f, 120f), 76, Color.white, TextAnchor.MiddleCenter);
            bonus = CreateText(ui, "Bonus", middle, middle, new Vector2(0f, 40f), new Vector2(900f, 90f), 56, PerfectColor, TextAnchor.MiddleCenter);
            banner = CreateText(ui, "Bandeau", middle, middle, CenterBannerPosition, CenterBannerSize, CenterBannerFontSize, Color.white, TextAnchor.MiddleCenter);

            qteGroup = new GameObject("QTE", typeof(RectTransform));
            qteGroup.transform.SetParent(ui, false);
            var qteRect = (RectTransform)qteGroup.transform;
            qteRect.anchorMin = qteRect.anchorMax = middle;
            qteRect.anchoredPosition = new Vector2(0f, 170f);
            qteText = CreateText(qteGroup.transform, "Touche", middle, middle, Vector2.zero, new Vector2(1200f, 130f), 88, PerfectColor, TextAnchor.MiddleCenter);
            // Touche et bouton du QTE, lus dans la correspondance des commandes (GameControls) : « ESPACE / CROIX ! ».
            qteText.text = GameControls.Label(GameAction.Qte).ToUpperInvariant() + " !";
            CreatePanel(qteGroup.transform, "JaugeFond", middle, middle, new Vector2(0f, -85f), new Vector2(520f, 26f), new Color(0f, 0f, 0f, 0.6f));
            qteFill = CreatePanel(qteGroup.transform, "Jauge", middle, new Vector2(0f, 0.5f), new Vector2(-255f, -85f), new Vector2(510f, 18f), PerfectColor);
            qteGroup.SetActive(false);

            bigGoal = CreateText(ui, "GrosBut", middle, middle, new Vector2(0f, 60f), new Vector2(1600f, 300f), 230, Color.white, TextAnchor.MiddleCenter);
            bigGoal.GetComponent<Outline>().effectDistance = new Vector2(8f, -8f);
            bigGoal.text = string.Empty;
            screenFlash = CreatePanel(ui, "FlashEcran", middle, middle, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0f)).GetComponent<Image>();
            var flashRect = screenFlash.rectTransform;
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = flashRect.offsetMax = Vector2.zero;

            var shade = CreatePanel(ui, "FinDuMatch", middle, middle, Vector2.zero, Vector2.zero,
                new Color(.015f, .026f, .045f, .64f));
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            resultGroup = shade.gameObject;
            var card = CreatePanel(shade, "Resultat", middle, middle, Vector2.zero,
                new Vector2(640f, 412f), new Color(.04f, .08f, .13f, .98f));
            resultTitle = CreateText(card, "Verdict", middle, middle, new Vector2(0f, 134f),
                new Vector2(540f, 94f), 72, PlayerAccent, TextAnchor.MiddleCenter);
            resultScore = CreateText(card, "ScoreFinal", middle, middle, new Vector2(0f, 38f),
                new Vector2(540f, 84f), 58, Color.white, TextAnchor.MiddleCenter);

            // Rejouer (même configuration, 0–0) et Menu (retour à l'écran titre), côte à côte.
            ReplayButton = CreateResultButton(card, "BoutonRejouer", new Vector2(-140f, -70f), new Color(1f, 0.55f, 0.1f), "Rejouer");
            MenuButton = CreateResultButton(card, "BoutonMenu", new Vector2(140f, -70f), new Color(.1f, .42f, .62f), "Menu");
            // Commandes clavier et manette sous chaque bouton (« Entrée / Croix », « Échap / Rond »).
            resultReplayHint = CreateText(card, "AideRejouer", middle, middle, new Vector2(-140f, -158f), new Vector2(300f, 40f), 24,
                new Color(1f, 1f, 1f, .8f), TextAnchor.MiddleCenter);
            resultReplayHint.text = GameControls.Label(GameAction.Replay);
            resultMenuHint = CreateText(card, "AideMenu", middle, middle, new Vector2(140f, -158f), new Vector2(300f, 40f), 24,
                new Color(1f, 1f, 1f, .8f), TextAnchor.MiddleCenter);
            resultMenuHint.text = GameControls.Label(GameAction.ToMenu);
            resultGroup.SetActive(false);

            center.text = bonus.text = banner.text = string.Empty;
            SetScoreboard(0, 0, false);
            SetPlayerPoints(0);
            SetCpuPoints(0);
        }

        public Button ReplayButton { get; }
        /// <summary>Bouton « Menu » de l'écran de fin : retour à l'écran titre.</summary>
        public Button MenuButton { get; }
        public bool ReplayVisible => resultGroup.activeSelf;
        /// <summary>Texte de la consigne du QTE (« ESPACE / CROIX ! »).</summary>
        public string QteLabel => qteText.text;
        /// <summary>Commandes affichées sous Rejouer et Menu sur l'écran de fin.</summary>
        public string ResultHints => $"{resultReplayHint.text} | {resultMenuHint.text}";
        public int DisplayedPlayerGoals { get; private set; }
        public int DisplayedCpuGoals { get; private set; }
        public string ScoreboardText => scoreboard.text;
        public string BannerText => banner.text;
        public RectTransform BannerRect => banner.rectTransform;
        public RectTransform ScoreboardRect => board;
        public string BigGoalText => bigGoal.text;
        public float ScreenFlashAlpha => screenFlash.color.a;

        public void SetScoreboard(int playerGoals, int cpuGoals, bool punch)
        {
            DisplayedPlayerGoals = playerGoals;
            DisplayedCpuGoals = cpuGoals;
            scoreboard.text = $"TOI   {playerGoals} - {cpuGoals}   ORDI";
            if (punch) scoreboardPunch = 1f;
        }

        public void SetPlayerPoints(int points) => playerPoints.text = $"Tes points : {points}";

        public void SetCpuPoints(int points) => target.text = $"Points de l'ordi : {points}";

        public string PlayerPointsText => playerPoints.text;
        public string CpuPointsText => target.text;

        /// <summary>Met en avant les points du rappeur dont c'est le tour.</summary>
        public void SetActiveSide(bool playerTurn)
        {
            playerPoints.color = playerTurn ? PlayerAccent : new Color(1f, 1f, 1f, 0.55f);
            target.color = playerTurn ? new Color(1f, 1f, 1f, 0.55f) : CpuAccent;
        }

        public void ShowJudgement(Judgement judgement)
        {
            switch (judgement)
            {
                case Judgement.Perfect: ShowCenterMessage("Parfait", PerfectColor, 0.45f); break;
                case Judgement.Ok: ShowCenterMessage("OK", OkColor, 0.45f); break;
                default: ShowCenterMessage("Raté", MissColor, 0.45f); break;
            }
        }

        public void ShowCenterMessage(string message, Color color, float duration)
        {
            center.text = message;
            center.color = color;
            centerTimer = duration;
            centerPunch = 1f;
        }

        public void ShowQte(float remaining01)
        {
            if (!qteGroup.activeSelf) qteGroup.SetActive(true);
            qteFill.localScale = new Vector3(Mathf.Clamp01(remaining01), 1f, 1f);
        }

        public void HideQte()
        {
            if (qteGroup.activeSelf) qteGroup.SetActive(false);
        }

        public void ShowBonus(string message, Color color)
        {
            bonus.text = message;
            bonus.color = color;
            bonusTimer = 1.5f;
        }

        /// <summary>Bandeau au centre, en haut (fin de round, but) : à utiliser quand la piste est cachée.</summary>
        public void ShowBanner(string message, Color color)
        {
            turnBannerActive = false;
            banner.fontSize = CenterBannerFontSize;
            banner.rectTransform.sizeDelta = CenterBannerSize;
            banner.rectTransform.anchoredPosition = CenterBannerPosition;
            SetBanner(message, color);
        }

        /// <summary>
        /// Bandeau de début de tour, du côté du rappeur actif (<paramref name="playerSide"/> : à gauche).
        /// Sa position est fixée à chaque frame par <see cref="PlaceTurnBanner"/>.
        /// </summary>
        public void ShowTurnBanner(string message, Color color, bool playerSide)
        {
            turnBannerActive = true;
            turnBannerOnLeft = playerSide;
            banner.fontSize = TurnBannerFontSize;
            SetBanner(message, color);
            // Rectangle ajusté au texte (contour compris) : c'est l'encombrement réel du bandeau.
            float outline = 2f * Mathf.Abs(banner.GetComponent<Outline>().effectDistance.x);
            banner.rectTransform.sizeDelta = new Vector2(banner.preferredWidth + outline, banner.preferredHeight + outline);
        }

        /// <summary>
        /// Centre le bandeau de tour entre le bord de l'écran et la piste (<paramref name="trackScreenRect"/>, en pixels
        /// de la caméra du jeu), du côté du rappeur actif. La piste étant toujours entre les deux rappeurs, ce côté est libre.
        /// </summary>
        public void PlaceTurnBanner(Rect trackScreenRect)
        {
            if (!turnBannerActive) return;
            var canvasRect = (RectTransform)canvas.transform;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var edge = new Vector2(turnBannerOnLeft ? trackScreenRect.xMin : trackScreenRect.xMax, trackScreenRect.center.y);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, edge, uiCamera, out Vector2 local)) return;
            Rect bounds = canvasRect.rect;
            float x = turnBannerOnLeft ? (bounds.xMin + local.x) * 0.5f : (local.x + bounds.xMax) * 0.5f;
            banner.rectTransform.anchoredPosition = new Vector2(x, TurnBannerY);
        }

        public void HideBanner()
        {
            banner.text = string.Empty;
            turnBannerActive = false;
        }

        void SetBanner(string message, Color color)
        {
            banner.text = message;
            banner.color = color;
            bannerPunch = 1f;
        }

        public void HideMatchResult() => resultGroup.SetActive(false);

        public void FlashScoreboard(bool playerScored)
        {
            Color color = playerScored ? PlayerAccent : CpuAccent;
            color.a = .65f;
            scoreFlash.color = color;
        }

        /// <summary>Flash blanc plein écran qui s'efface en une demi-seconde.</summary>
        public void FlashScreen() => screenFlash.color = Color.white;

        /// <summary>Gros texte animé au centre de l'écran (but décisif).</summary>
        public void ShowBigGoal(string message, Color color, float duration)
        {
            bigGoal.text = message;
            bigGoal.color = color;
            bigGoalTimer = duration;
            bigGoalAge = 0f;
        }

        public void ShowMatchResult(bool playerWon, int playerGoals, int cpuGoals)
        {
            HideBanner();
            bigGoal.text = string.Empty;
            resultTitle.text = playerWon ? "VICTOIRE" : "DÉFAITE";
            resultTitle.color = playerWon ? PlayerAccent : CpuAccent;
            resultScore.text = $"{playerGoals} – {cpuGoals}";
            resultGroup.SetActive(true);
        }

        public static Color ColorFor(Judgement judgement) =>
            judgement == Judgement.Perfect ? PerfectColor : judgement == Judgement.Ok ? OkColor : MissColor;

        public void Tick(float deltaTime)
        {
            time += deltaTime;

            centerTimer -= deltaTime;
            centerPunch = Mathf.Max(0f, centerPunch - deltaTime * 6f);
            var centerColor = center.color;
            centerColor.a = Mathf.Clamp01(centerTimer / 0.15f);
            center.color = centerColor;
            center.transform.localScale = Vector3.one * (1f + 0.35f * centerPunch);

            bonusTimer -= deltaTime;
            var bonusColor = bonus.color;
            bonusColor.a = Mathf.Clamp01(bonusTimer / 0.3f);
            bonus.color = bonusColor;

            scoreboardPunch = Mathf.Max(0f, scoreboardPunch - deltaTime * 2f);
            Color flash = scoreFlash.color;
            if (flash.a > 0f)
            {
                flash.a = Mathf.MoveTowards(flash.a, 0f, deltaTime * 1.5f);
                scoreFlash.color = flash;
            }
            scoreboard.transform.localScale = Vector3.one * (1f + 0.4f * scoreboardPunch);

            Color screen = screenFlash.color;
            if (screen.a > 0f)
            {
                screen.a = Mathf.MoveTowards(screen.a, 0f, deltaTime * 2f);
                screenFlash.color = screen;
            }

            if (bigGoal.text.Length > 0)
            {
                bigGoalAge += deltaTime;
                bigGoalTimer -= deltaTime;
                // Arrive en grand, rebondit à sa taille, oscille, puis s'efface.
                float arrive = Mathf.Clamp01(bigGoalAge / 0.35f);
                float overshoot = 1f + 1.6f * (1f - arrive) * (1f - arrive) + 0.12f * Mathf.Sin(bigGoalAge * 18f) * Mathf.Exp(-bigGoalAge * 4f);
                bigGoal.transform.localScale = Vector3.one * overshoot;
                bigGoal.transform.localRotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(bigGoalAge * 9f));
                Color goalColor = bigGoal.color;
                goalColor.a = Mathf.Clamp01(bigGoalTimer / 0.3f);
                bigGoal.color = goalColor;
                if (bigGoalTimer <= 0f) bigGoal.text = string.Empty;
            }

            bannerPunch = Mathf.Max(0f, bannerPunch - deltaTime * 4f);
            banner.transform.localScale = Vector3.one * Mathf.Lerp(1f, BannerMaxScale, bannerPunch);

            if (qteGroup.activeSelf)
                qteText.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(time * 20f));
        }

        static readonly Vector2 BoardSize = new Vector2(600f, 88f);
        static readonly Color BoardColor = new Color(0.02f, 0.045f, 0.11f, 0.96f);
        const float BoardSlant = 30f;
        const float BoardMargin = 26f;
        static readonly Sprite[] boardShapes = new Sprite[3];

        /// <summary>
        /// Masques du tableau, à la taille exacte du bandeau : 0 = parallélogramme du fond,
        /// -1 = liseré parallèle au bord gauche (à l'extérieur), 1 = liseré parallèle au bord droit.
        /// </summary>
        static Sprite BoardShape(int part)
        {
            if (boardShapes[part + 1] != null) return boardShapes[part + 1];
            int width = (int)BoardSize.x;
            int height = (int)BoardSize.y;
            boardShapes[part + 1] = ShapeFactory.CreateMask("Tableau" + part, width, height, (x, y) =>
            {
                float t = (y + 0.5f) / height;
                float px = x + 0.5f;
                float left = BoardMargin + BoardSlant * t;
                float right = width - BoardMargin - BoardSlant + BoardSlant * t;
                switch (part)
                {
                    case 0: return Mathf.Min(px - left, right - px) + 0.5f;
                    case -1: return 3f - Mathf.Abs(px - (left - 13f)) + 0.5f;
                    default: return 3f - Mathf.Abs(px - (right + 13f)) + 0.5f;
                }
            }, new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            return boardShapes[part + 1];
        }

        Button CreateResultButton(RectTransform card, string name, Vector2 position, Color color, string label)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var size = new Vector2(260f, 110f);
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(card, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = middle;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            // Pas de navigation clavier : Espace et les flèches restent au jeu.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            CreateText(go.transform, "Texte", middle, middle, Vector2.zero, size, 54, Color.white, TextAnchor.MiddleCenter).text = label;
            return button;
        }

        static Image CreateBoardImage(RectTransform board, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(board, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        RectTransform CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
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

        Text CreateText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            int fontSize, Color color, TextAnchor alignment)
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
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        internal static Font LoadBuiltinFont()
        {
            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtin != null ? builtin : Font.CreateDynamicFontFromOSFont("Arial", 32);
        }
    }
}
