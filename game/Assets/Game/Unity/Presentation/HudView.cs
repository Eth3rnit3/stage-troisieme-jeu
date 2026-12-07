using Game.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Interface provisoire (uGUI créé au lancement) : tableau des buts, points, jugement, QTE, bandeau et bouton Rejouer.
    /// </summary>
    public sealed class HudView
    {
        static readonly Color PerfectColor = new Color(1f, 0.85f, 0.2f);
        static readonly Color OkColor = new Color(0.45f, 0.85f, 1f);
        static readonly Color MissColor = new Color(1f, 0.35f, 0.35f);

        readonly Font font;
        readonly Text scoreboard;
        readonly Text playerPoints;
        readonly Text target;
        readonly Text center;
        readonly Text bonus;
        readonly Text banner;
        readonly GameObject qteGroup;
        readonly Text qteText;
        readonly RectTransform qteFill;
        readonly GameObject replayGroup;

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
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Transform ui = canvasGo.transform;

            var top = new Vector2(0.5f, 1f);
            RectTransform board = CreatePanel(ui, "Tableau", top, top, new Vector2(0f, -16f), new Vector2(560f, 92f), new Color(0.04f, 0.08f, 0.13f, 0.96f));
            var boardCenter = new Vector2(.5f, .5f);
            CreatePanel(board, "AccentJoueur", boardCenter, boardCenter, new Vector2(-270f, 0f),
                new Vector2(5f, 64f), new Color(.12f, .85f, 1f));
            CreatePanel(board, "AccentOrdi", boardCenter, boardCenter, new Vector2(270f, 0f),
                new Vector2(5f, 64f), new Color(1f, .40f, .13f));
            scoreboard = CreateText(board, "Score", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 92f), 52, Color.white, TextAnchor.MiddleCenter);

            playerPoints = CreateText(ui, "PointsJoueur", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -28f), new Vector2(620f, 60f), 40, Color.white, TextAnchor.UpperLeft);
            target = CreateText(ui, "ScoreAdverse", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -28f), new Vector2(620f, 60f), 40, Color.white, TextAnchor.UpperRight);

            var middle = new Vector2(0.5f, 0.5f);
            center = CreateText(ui, "Jugement", middle, middle, new Vector2(0f, -90f), new Vector2(900f, 120f), 76, Color.white, TextAnchor.MiddleCenter);
            bonus = CreateText(ui, "Bonus", middle, middle, new Vector2(0f, 40f), new Vector2(900f, 90f), 56, PerfectColor, TextAnchor.MiddleCenter);
            banner = CreateText(ui, "Bandeau", middle, middle, new Vector2(0f, 300f), new Vector2(1600f, 140f), 84, Color.white, TextAnchor.MiddleCenter);

            qteGroup = new GameObject("QTE", typeof(RectTransform));
            qteGroup.transform.SetParent(ui, false);
            var qteRect = (RectTransform)qteGroup.transform;
            qteRect.anchorMin = qteRect.anchorMax = middle;
            qteRect.anchoredPosition = new Vector2(0f, 170f);
            qteText = CreateText(qteGroup.transform, "Touche", middle, middle, Vector2.zero, new Vector2(900f, 130f), 100, PerfectColor, TextAnchor.MiddleCenter);
            qteText.text = "ESPACE !";
            CreatePanel(qteGroup.transform, "JaugeFond", middle, middle, new Vector2(0f, -85f), new Vector2(520f, 26f), new Color(0f, 0f, 0f, 0.6f));
            qteFill = CreatePanel(qteGroup.transform, "Jauge", middle, new Vector2(0f, 0.5f), new Vector2(-255f, -85f), new Vector2(510f, 18f), PerfectColor);
            qteGroup.SetActive(false);

            replayGroup = new GameObject("BoutonRejouer", typeof(RectTransform), typeof(Image), typeof(Button));
            replayGroup.transform.SetParent(ui, false);
            var replayRect = (RectTransform)replayGroup.transform;
            replayRect.anchorMin = replayRect.anchorMax = middle;
            replayRect.anchoredPosition = new Vector2(0f, 140f);
            replayRect.sizeDelta = new Vector2(380f, 110f);
            var replayImage = replayGroup.GetComponent<Image>();
            replayImage.color = new Color(1f, 0.55f, 0.1f);
            ReplayButton = replayGroup.GetComponent<Button>();
            ReplayButton.targetGraphic = replayImage;
            CreateText(replayGroup.transform, "Texte", middle, middle, Vector2.zero, new Vector2(380f, 110f), 56, Color.white, TextAnchor.MiddleCenter).text = "Rejouer";
            replayGroup.SetActive(false);

            center.text = bonus.text = banner.text = string.Empty;
            SetScoreboard(0, 0, false);
            SetPlayerPoints(0);
        }

        public Button ReplayButton { get; }
        public bool ReplayVisible => replayGroup.activeSelf;
        public int DisplayedPlayerGoals { get; private set; }
        public int DisplayedCpuGoals { get; private set; }
        public string ScoreboardText => scoreboard.text;
        public string BannerText => banner.text;

        public void SetScoreboard(int playerGoals, int cpuGoals, bool punch)
        {
            DisplayedPlayerGoals = playerGoals;
            DisplayedCpuGoals = cpuGoals;
            scoreboard.text = $"TOI  {playerGoals} – {cpuGoals}  ORDI";
            if (punch) scoreboardPunch = 1f;
        }

        public void SetPlayerPoints(int points) => playerPoints.text = $"Tes points : {points}";

        public void SetTarget(int cpuScore) => target.text = $"Score à battre : {cpuScore}";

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

        public void ShowBanner(string message, Color color)
        {
            banner.text = message;
            banner.color = color;
            bannerPunch = 1f;
        }

        public void HideBanner() => banner.text = string.Empty;

        public void SetReplayVisible(bool visible) => replayGroup.SetActive(visible);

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
            scoreboard.transform.localScale = Vector3.one * (1f + 0.4f * scoreboardPunch);

            bannerPunch = Mathf.Max(0f, bannerPunch - deltaTime * 4f);
            banner.transform.localScale = Vector3.one * (1f + 0.3f * bannerPunch);

            if (qteGroup.activeSelf)
                qteText.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(time * 20f));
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

        static Font LoadBuiltinFont()
        {
            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtin != null ? builtin : Font.CreateDynamicFontFromOSFont("Arial", 32);
        }
    }
}
