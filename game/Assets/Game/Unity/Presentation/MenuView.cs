using System;
using System.Collections.Generic;
using Game.Application;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Menus avant le match (uGUI construit au lancement, dans le style du HUD) : titre, mode, personnage et tenue du joueur,
    /// personnage et tenue de l'ordinateur (face-à-face), map, morceau, écran « VS ». L'ordre des écrans, le retour et
    /// les choix sont décidés par <see cref="MatchSetupFlow"/> (Application) ; cette vue affiche l'écran courant,
    /// lit souris et clavier (flèches, Entrée, Échap / Retour arrière) et signale la configuration finale.
    /// Couleurs liées au côté : cyan pour le joueur, orange pour l'ordinateur.
    /// Aucun contrôle ne garde le focus clavier : une fois en jeu, les flèches et Espace restent au gameplay.
    /// </summary>
    public sealed class MenuView : MonoBehaviour
    {
        /// <summary>Ce que les menus affichent, réglé dans l'Inspecteur du Bootstrap.</summary>
        public sealed class Content
        {
            public string Title = "FOOT RAP BATTLE";
            public string Subtitle = "Battle de rap au rythme · premier à 2 buts";
            public IReadOnlyList<CharacterAsset> Characters;
            public IReadOnlyList<MapAsset> Maps;
            public IReadOnlyList<string> SongLabels;
            /// <summary>Durée de l'écran « VS » avant le match (temps réel).</summary>
            public float VersusSeconds = 1.5f;
        }

        public static readonly Color PlayerAccent = new Color(.12f, .85f, 1f);
        public static readonly Color CpuAccent = new Color(1f, .40f, .13f);
        static readonly Color Gold = new Color(1f, .85f, .2f);
        static readonly Color ButtonColor = new Color(1f, .55f, .1f);
        static readonly Color CardColor = new Color(.04f, .08f, .13f, .96f);
        static readonly Color PanelColor = new Color(.03f, .06f, .11f, .78f);
        static readonly Color CellBackground = new Color(.09f, .15f, .24f, 1f);
        static readonly Color DisabledColor = new Color(.45f, .48f, .55f, 1f);
        static readonly Color HintColor = new Color(1f, 1f, 1f, .75f);

        // Aides du bas de l'écran : clavier / manette, lues dans GameControls (elles suivent un changement de correspondance).
        static string NavigationHint => "Flèches / croix directionnelle : choisir   ·   " +
            GameControls.Hint((GameAction.Confirm, "valider"), (GameAction.Back, "retour"));
        static readonly Vector2 CellSize = new Vector2(196f, 196f);
        const float CellGap = 22f;
        const int GridColumns = 3;
        static readonly Vector2 SidePanelSize = new Vector2(520f, 740f);
        const float SidePanelX = 610f;
        const float SidePanelY = -30f;

        MatchSetupFlow flow;
        Content content;
        Font font;
        Action<MatchSetup> onReady;
        Transform worldRoot;
        GameObject backdrop;
        int backdropMap = -1;

        RectTransform canvasRect;
        Image shade;
        Text header;
        Text hint;
        RectTransform screen;
        RectTransform frame;
        Image frameImage;
        Text versusText;
        Action refresh;
        int columns = 1;
        int builtFrame = -1;
        float animTime;
        float stepTime;
        float versusLeft;
        bool finished;

        readonly List<Button> options = new List<Button>();
        readonly List<Image> optionImages = new List<Image>();
        SidePanel left;
        SidePanel right;

        public Canvas Canvas { get; private set; }
        CanvasScaler scaler;
        public MatchSetupFlow Flow => flow;
        public SetupStep Step => flow.Step;
        public Button BackButton { get; private set; }
        /// <summary>Bouton JOUER de l'écran titre (null ailleurs).</summary>
        public Button PlayButton { get; private set; }
        /// <summary>Carte de choix du morceau (null hors de l'écran Morceau).</summary>
        public SongSelectView SongMenu { get; private set; }
        /// <summary>Options cliquables de l'écran (cartes, cases, tenues ; vide sur le titre, le morceau et « VS »).</summary>
        public int OptionCount => options.Count;
        public Button OptionAt(int index) => options[index];
        /// <summary>Nom affiché dans l'aperçu de gauche (joueur) et de droite (ordi), vide si l'aperçu n'est pas affiché.</summary>
        public string LeftPreviewName => left != null ? left.NameText : string.Empty;
        public string RightPreviewName => right != null ? right.NameText : string.Empty;
        /// <summary>Échelle x signée du sprite des aperçus (+ : tel qu'importé, - : retourné).</summary>
        public float LeftPreviewScaleX => left != null ? left.BodyScaleX : 0f;
        public float RightPreviewScaleX => right != null ? right.BodyScaleX : 0f;
        public string HeaderText => header.text;
        /// <summary>Temps restant (s) avant la fin de l'écran « VS ».</summary>
        public float VersusTimeLeft => versusLeft;
        /// <summary>Racine des éléments de l'écran courant (vérifications de mise en page dans les tests).</summary>
        public RectTransform ScreenRoot => screen;

        /// <param name="worldRoot">Parent du décor de fond (objets du monde, rendus par la caméra du jeu).</param>
        public static MenuView Create(Transform parent, Transform worldRoot, MatchSetupFlow flow, Content content, Font customFont,
            Action<MatchSetup> onReady)
        {
            var canvasGo = new GameObject("Menus", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Derrière le bouton de volume (30), qui reste cliquable sur tous les menus.
            canvas.sortingOrder = 20;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var view = canvasGo.AddComponent<MenuView>();
            view.Canvas = canvas;
            view.scaler = scaler;
            view.FitReferenceBox();
            view.canvasRect = (RectTransform)canvasGo.transform;
            view.flow = flow ?? throw new ArgumentNullException(nameof(flow));
            view.content = content ?? throw new ArgumentNullException(nameof(content));
            view.onReady = onReady ?? throw new ArgumentNullException(nameof(onReady));
            view.worldRoot = worldRoot;
            view.font = customFont != null ? customFont : HudView.LoadBuiltinFont();
            view.BuildFrame();
            view.ShowStep();
            return view;
        }

        // ---------------------------------------------------------------- Actions (clavier, souris, tests)

        /// <summary>Déplace le curseur : <paramref name="dx"/> d'une option, <paramref name="dy"/> d'une ligne de la grille.</summary>
        public void Navigate(int dx, int dy)
        {
            if (finished) return;
            if (flow.Step == SetupStep.Song && SongMenu != null)
            {
                SongMenu.Navigate(dx + dy);
                return;
            }
            int before = flow.Cursor;
            flow.MoveCursorInGrid(dx, dy, columns);
            if (flow.Cursor != before) refresh?.Invoke();
        }

        /// <summary>Valide l'option mise en avant (Entrée) et passe à l'écran suivant.</summary>
        public void Confirm()
        {
            if (finished) return;
            if (flow.Step == SetupStep.Song && SongMenu != null)
            {
                SongMenu.ConfirmHighlighted();
                return;
            }
            Advance();
        }

        /// <summary>Choisit l'option <paramref name="index"/> (clic) : mise en avant puis validation.</summary>
        public void Select(int index)
        {
            if (finished || !flow.SetCursor(index)) return;
            Advance();
        }

        /// <summary>Met l'option <paramref name="index"/> en avant (survol de la souris).</summary>
        public void Hover(int index)
        {
            if (finished || index == flow.Cursor) return;
            if (flow.SetCursor(index)) refresh?.Invoke();
        }

        /// <summary>Revient à l'écran précédent (Échap, Retour arrière, bouton Retour).</summary>
        public void Back()
        {
            if (finished) return;
            if (flow.Back()) ShowStep();
            ReleaseFocus();
        }

        void Advance()
        {
            ReleaseFocus();
            if (!flow.Confirm()) return;
            if (flow.Step == SetupStep.Ready)
            {
                finished = true;
                onReady(flow.Result);
                return;
            }
            ShowStep();
        }

        /// <summary>
        /// Les écrans sont composés dans une boîte 1920 × 1080 : sur un écran plus étroit que 16:9 (4:3, 16:10), on cale la largeur
        /// pour que les aperçus des côtés restent entiers ; sur un écran plus large, la hauteur.
        /// </summary>
        void FitReferenceBox()
        {
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            scaler.matchWidthOrHeight = aspect < 16f / 9f ? 0f : 1f;
        }

        void Update()
        {
            FitReferenceBox();
            float dt = Time.unscaledDeltaTime;
            animTime += dt;
            stepTime += dt;
            Animate();
            // L'écran vient d'être construit (par une touche ou un clic de cette frame) : la même touche ne compte pas deux fois.
            if (finished || Time.frameCount == builtFrame) return;

            if (GameControls.Pressed(GameAction.Back))
            {
                Back();
                return;
            }

            switch (flow.Step)
            {
                case SetupStep.Versus:
                    versusLeft -= dt;
                    if (GameControls.Pressed(GameAction.Confirm) || versusLeft <= 0f) Advance();
                    return;
                case SetupStep.Song:
                    int digit = GameControls.Digit();
                    if (digit >= 0 && SongMenu != null && digit < SongMenu.Count)
                    {
                        SongMenu.Choose(digit);
                        return;
                    }
                    break;
            }

            int dx = (GameControls.Pressed(GameAction.Right) ? 1 : 0) - (GameControls.Pressed(GameAction.Left) ? 1 : 0);
            int dy = (GameControls.Pressed(GameAction.Down) ? 1 : 0) - (GameControls.Pressed(GameAction.Up) ? 1 : 0);
            if (dx != 0 || dy != 0) Navigate(dx, dy);
            if (GameControls.Pressed(GameAction.Confirm)) Confirm();
        }

        /// <summary>Filet de sécurité : un contrôle du menu sélectionné (clic) rend aussitôt le focus.</summary>
        void LateUpdate()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return;
            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform)) eventSystem.SetSelectedGameObject(null);
        }

        void OnDestroy()
        {
            if (backdrop != null) Destroy(backdrop);
        }

        static void ReleaseFocus()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void Animate()
        {
            if (frame != null)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(animTime * 6f);
                frame.localScale = Vector3.one * (1f + 0.025f * wave);
                Color color = frameImage.color;
                color.a = 0.65f + 0.35f * wave;
                frameImage.color = color;
            }
            if (PlayButton != null)
                PlayButton.transform.localScale = Vector3.one * (1f + 0.045f * Mathf.Sin(animTime * 4f));
            if (versusText != null)
            {
                float t = Mathf.Clamp01(stepTime / 0.25f);
                versusText.transform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, t * t * (3f - 2f * t));
            }
        }

        // ---------------------------------------------------------------- Construction des écrans

        void BuildFrame()
        {
            shade = CreatePanel(canvasRect, "Voile", Vector2.zero, Vector2.zero, new Color(.015f, .026f, .045f, .62f)).GetComponent<Image>();
            Stretch(shade.rectTransform);

            var top = new Vector2(0.5f, 1f);
            header = CreateText(canvasRect, "Titre", new Vector2(0f, -78f), new Vector2(1300f, 90f), 62, Color.white);
            header.rectTransform.anchorMin = header.rectTransform.anchorMax = top;

            var bottom = new Vector2(0.5f, 0f);
            hint = CreateText(canvasRect, "Aide", new Vector2(0f, 52f), new Vector2(1300f, 50f), 30, HintColor);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = bottom;
            hint.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);

            // Bouton Retour en haut à gauche, sur chaque écran sauf le titre.
            var corner = new Vector2(0f, 1f);
            RectTransform back = CreatePanel(canvasRect, "BoutonRetour", new Vector2(36f, -30f), new Vector2(250f, 84f), CardColor);
            back.anchorMin = back.anchorMax = back.pivot = corner;
            Image backImage = back.GetComponent<Image>();
            backImage.sprite = ShapeFactory.RoundedRect;
            backImage.type = Image.Type.Sliced;
            AddOutline(back.gameObject, PlayerAccent, .6f);
            RectTransform arrow = CreatePanel(back, "Fleche", new Vector2(-78f, 0f), new Vector2(30f, 30f), Color.white);
            arrow.GetComponent<Image>().sprite = ShapeFactory.Triangle;
            arrow.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateText(back, "Texte", new Vector2(22f, 0f), new Vector2(180f, 70f), 40, Color.white).text = "Retour";
            BackButton = MakeButton(back.gameObject, backImage);
            BackButton.onClick.AddListener(Back);
        }

        void ShowStep()
        {
            if (screen != null)
            {
                // Désactivé tout de suite : Destroy n'agit qu'en fin de frame (les anciens boutons ne reçoivent plus de clic).
                screen.gameObject.SetActive(false);
                Destroy(screen.gameObject);
            }
            options.Clear();
            optionImages.Clear();
            SongMenu = null;
            PlayButton = null;
            frame = null;
            frameImage = null;
            versusText = null;
            left = right = null;
            refresh = null;
            columns = 1;
            stepTime = 0f;
            builtFrame = Time.frameCount;

            screen = CreatePanel(canvasRect, "Ecran", Vector2.zero, Vector2.zero, Color.clear);
            Stretch(screen);
            // Le bouton Retour et le titre restent devant l'écran.
            screen.SetSiblingIndex(1);

            SetupStep step = flow.Step;
            BackButton.gameObject.SetActive(step != SetupStep.Title);
            header.text = string.Empty;
            header.color = Color.white;
            hint.text = NavigationHint;
            shade.color = new Color(.015f, .026f, .045f, step == SetupStep.Title ? .45f : .64f);

            switch (step)
            {
                case SetupStep.Title: BuildTitle(); break;
                case SetupStep.Mode: BuildMode(); break;
                case SetupStep.PlayerCharacter: BuildCharacterSelect(true); break;
                case SetupStep.PlayerOutfit: BuildOutfitSelect(true); break;
                case SetupStep.CpuCharacter: BuildCharacterSelect(false); break;
                case SetupStep.CpuOutfit: BuildOutfitSelect(false); break;
                case SetupStep.Map: BuildMapSelect(); break;
                case SetupStep.Song: BuildSongSelect(); break;
                case SetupStep.Difficulty: BuildDifficultySelect(); break;
                case SetupStep.Versus: BuildVersus(); break;
            }
            refresh?.Invoke();
            UpdateBackdrop();
        }

        void BuildTitle()
        {
            hint.text = GameControls.Hint((GameAction.Confirm, "jouer"), (GameAction.Mute, "couper le son"));
            Text title = CreateText(screen, "NomDuJeu", new Vector2(0f, 190f), new Vector2(1800f, 200f), 150, Color.white);
            title.GetComponent<Outline>().effectDistance = new Vector2(7f, -7f);
            title.text = content.Title;
            CreatePanel(screen, "LisereJoueur", new Vector2(-226f, 72f), new Vector2(440f, 12f), PlayerAccent);
            CreatePanel(screen, "LisereOrdi", new Vector2(226f, 72f), new Vector2(440f, 12f), CpuAccent);
            CreateText(screen, "SousTitre", new Vector2(0f, 6f), new Vector2(1600f, 60f), 42, new Color(1f, 1f, 1f, .9f)).text = content.Subtitle;

            RectTransform play = CreatePanel(screen, "BoutonJouer", new Vector2(0f, -200f), new Vector2(540f, 140f), ButtonColor);
            Image playImage = play.GetComponent<Image>();
            playImage.sprite = ShapeFactory.RoundedRect;
            playImage.type = Image.Type.Sliced;
            AddOutline(play.gameObject, Color.white, .8f);
            CreateText(play, "Texte", Vector2.zero, new Vector2(540f, 140f), 80, Color.white).text = "JOUER";
            PlayButton = MakeButton(play.gameObject, playImage);
            PlayButton.onClick.AddListener(Advance);
        }

        void BuildMode()
        {
            header.text = "MODE DE JEU";
            var size = new Vector2(620f, 400f);
            BuildFrameHighlight(PlayerAccent);

            // Joueur vs Ordi : seule carte disponible.
            RectTransform solo = AddOptionCard(0, new Vector2(-340f, -10f), size, CardColor);
            CreateText(solo, "Nom", new Vector2(0f, 120f), new Vector2(600f, 80f), 58, Color.white).text = "JOUEUR VS ORDI";
            AddChip(solo, "Toi", new Vector2(-150f, 0f), "TOI", PlayerAccent);
            CreateText(solo, "VS", new Vector2(0f, 0f), new Vector2(120f, 80f), 52, Gold).text = "VS";
            AddChip(solo, "Ordi", new Vector2(150f, 0f), "ORDI", CpuAccent);
            CreateText(solo, "Description", new Vector2(0f, -120f), new Vector2(600f, 50f), 32, HintColor).text = "Toi contre l'ordinateur";

            // Carte grisée : pas encore disponible.
            RectTransform duo = CreatePanel(screen, "Option2", new Vector2(340f, -10f), size, new Color(.06f, .08f, .11f, .85f));
            RoundCorners(duo.GetComponent<Image>());
            Color grey = new Color(DisabledColor.r, DisabledColor.g, DisabledColor.b, .8f);
            CreateText(duo, "Nom", new Vector2(0f, 120f), new Vector2(600f, 80f), 58, grey).text = "2 JOUEURS";
            AddChip(duo, "J1", new Vector2(-150f, 0f), "J1", new Color(.3f, .32f, .38f));
            CreateText(duo, "VS", new Vector2(0f, 0f), new Vector2(120f, 80f), 52, grey).text = "VS";
            AddChip(duo, "J2", new Vector2(150f, 0f), "J2", new Color(.3f, .32f, .38f));
            CreateText(duo, "Description", new Vector2(0f, -120f), new Vector2(600f, 50f), 32, grey).text = "Sur le même clavier";
            RectTransform badge = CreatePanel(duo, "Bientot", new Vector2(200f, 175f), new Vector2(220f, 64f), new Color(.55f, .3f, .12f, 1f));
            badge.localRotation = Quaternion.Euler(0f, 0f, -8f);
            RoundCorners(badge.GetComponent<Image>());
            CreateText(badge, "Texte", Vector2.zero, new Vector2(220f, 64f), 36, Color.white).text = "BIENTÔT";

            columns = MatchSetupFlow.ModeCount;
            refresh = () => PlaceFrame(flow.Cursor);
        }

        void BuildCharacterSelect(bool playerSide)
        {
            Color accent = playerSide ? PlayerAccent : CpuAccent;
            header.text = playerSide ? "CHOISIS TON PERSONNAGE" : "PERSONNAGE DE L'ORDI";
            header.color = accent;
            left = new SidePanel(this, screen, -SidePanelX, PlayerAccent, "TOI");
            right = new SidePanel(this, screen, SidePanelX, CpuAccent, "ORDI");
            CreateText(screen, "VS", new Vector2(0f, -300f), new Vector2(300f, 160f), 130, Gold).text = "VS";

            IReadOnlyList<CharacterAsset> characters = content.Characters;
            int count = characters.Count;
            columns = MatchSetupFlow.GridColumns(count, GridColumns);
            int rows = (count + columns - 1) / columns;
            float gridHeight = rows * CellSize.y + (rows - 1) * CellGap;
            BuildFrameHighlight(accent);
            for (int i = 0; i < count; i++)
            {
                int row = i / columns;
                int column = i % columns;
                int inRow = Mathf.Min(columns, count - row * columns);
                float x = (column - (inRow - 1) * 0.5f) * (CellSize.x + CellGap);
                float y = 60f + gridHeight * 0.5f - CellSize.y * 0.5f - row * (CellSize.y + CellGap);
                RectTransform cell = AddOptionCard(i, new Vector2(x, y), CellSize, CellBackground);
                BuildPortrait(cell, characters[i], playerSide ? 1 : -1);
                RectTransform strip = CreatePanel(cell, "Bandeau", new Vector2(0f, -CellSize.y * 0.5f + 24f), new Vector2(CellSize.x, 48f), new Color(0f, 0f, 0f, .68f));
                CreateText(strip, "Nom", Vector2.zero, new Vector2(CellSize.x - 8f, 48f), 28, Color.white).text = characters[i].displayName.ToUpperInvariant();

                // Pendant le choix de l'ordi, la case du joueur garde un repère cyan.
                if (!playerSide && i == flow.PlayerCharacterIndex)
                {
                    RectTransform tag = CreatePanel(cell, "RepereJoueur", new Vector2(-CellSize.x * 0.5f + 40f, CellSize.y * 0.5f - 22f), new Vector2(76f, 38f), PlayerAccent);
                    CreateText(tag, "Texte", Vector2.zero, new Vector2(76f, 38f), 24, new Color(.02f, .05f, .1f)).text = "TOI";
                    tag.GetComponentInChildren<Outline>().enabled = false;
                }
            }

            refresh = () =>
            {
                PlaceFrame(flow.Cursor);
                if (playerSide)
                {
                    int hovered = flow.Cursor;
                    left.Show(characters[hovered], hovered == flow.PlayerCharacterIndex ? flow.CursorOf(SetupStep.PlayerOutfit) : 0, 1);
                    right.ShowUnknown();
                }
                else
                {
                    left.Show(characters[flow.PlayerCharacterIndex], flow.PlayerOutfitIndex, 1);
                    int hovered = flow.Cursor;
                    right.Show(characters[hovered], hovered == flow.CpuCharacterIndex ? flow.CursorOf(SetupStep.CpuOutfit) : 0, -1);
                }
            };
        }

        void BuildOutfitSelect(bool playerSide)
        {
            Color accent = playerSide ? PlayerAccent : CpuAccent;
            int characterIndex = playerSide ? flow.PlayerCharacterIndex : flow.CpuCharacterIndex;
            CharacterAsset character = content.Characters[characterIndex];
            header.text = playerSide ? "CHOISIS TA TENUE" : "TENUE DE L'ORDI";
            header.color = accent;
            left = new SidePanel(this, screen, -SidePanelX, PlayerAccent, "TOI");
            right = new SidePanel(this, screen, SidePanelX, CpuAccent, "ORDI");

            CreateText(screen, "Personnage", new Vector2(0f, 300f), new Vector2(640f, 60f), 40, accent).text =
                "TENUES DE " + character.displayName.ToUpperInvariant();
            int count = character.outfits.Count;
            var size = new Vector2(600f, 116f);
            const float spacing = 140f;
            BuildFrameHighlight(accent);
            for (int i = 0; i < count; i++)
            {
                float y = 60f + (count - 1) * spacing * 0.5f - i * spacing;
                RectTransform card = AddOptionCard(i, new Vector2(0f, y), size, CardColor);
                CreateText(card, "Libelle", Vector2.zero, size, 46, Color.white).text = character.outfits[i].label;
            }
            CreateText(screen, "Nombre", new Vector2(0f, 60f - (count - 1) * spacing * 0.5f - 110f), new Vector2(640f, 44f), 28, HintColor).text =
                count == 1 ? "1 tenue disponible" : $"{count} tenues disponibles";

            refresh = () =>
            {
                PlaceFrame(flow.Cursor);
                if (playerSide)
                {
                    left.Show(character, flow.Cursor, 1);
                    right.ShowUnknown();
                }
                else
                {
                    left.Show(content.Characters[flow.PlayerCharacterIndex], flow.PlayerOutfitIndex, 1);
                    right.Show(character, flow.Cursor, -1);
                }
            };
        }

        void BuildMapSelect()
        {
            header.text = "CHOISIS LA MAP";
            IReadOnlyList<MapAsset> maps = content.Maps;
            int count = maps.Count;
            float width = Mathf.Min(760f, (1640f - (count - 1) * 40f) / count);
            // Vignette exactement en 16:9 (pas de bandes noires), 12 px de marge dans la carte.
            float thumbWidth = width - 24f;
            float thumbHeight = thumbWidth * 9f / 16f;
            var size = new Vector2(width, thumbHeight + 24f + 110f);
            BuildFrameHighlight(PlayerAccent);
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * (width + 40f);
                RectTransform card = AddOptionCard(i, new Vector2(x, -10f), size, CardColor);
                RectTransform thumbArea = CreatePanel(card, "Vignette", new Vector2(0f, size.y * 0.5f - 12f - thumbHeight * 0.5f),
                    new Vector2(thumbWidth, thumbHeight), Color.black);
                Sprite thumbnail = MapThumbnail(maps[i]);
                if (thumbnail != null)
                {
                    Image image = CreatePanel(thumbArea, "Image", Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
                    Stretch(image.rectTransform);
                    image.sprite = thumbnail;
                    image.preserveAspect = true;
                }
                CreateText(card, "Nom", new Vector2(0f, -size.y * 0.5f + 58f), new Vector2(width, 70f), 56, Color.white).text = maps[i].displayName;
            }
            columns = count;
            refresh = () =>
            {
                PlaceFrame(flow.Cursor);
                UpdateBackdrop();
            };
        }

        void BuildSongSelect()
        {
            hint.text = "Flèches / croix directionnelle : choisir   ·   " +
                GameControls.Hint((GameAction.Confirm, "jouer ce morceau"), (GameAction.Back, "retour"));
            SongMenu = SongSelectView.CreateEmbedded(screen, content.SongLabels, font, flow.Cursor, index =>
            {
                if (finished || flow.Step != SetupStep.Song || !flow.SetCursor(index)) return;
                Advance();
            });
        }

        /// <summary>
        /// Choix Normal / Difficile, après le morceau : chaque carte montre ses symboles (dessinés, comme sur la piste)
        /// et les commandes clavier / manette des actions, lues dans GameControls.
        /// </summary>
        void BuildDifficultySelect()
        {
            header.text = "DIFFICULTÉ";
            hint.text = "Flèches / croix directionnelle : choisir   ·   " +
                GameControls.Hint((GameAction.Confirm, "valider"), (GameAction.Back, "retour"));
            var size = new Vector2(700f, 470f);
            BuildFrameHighlight(Gold);

            RectTransform normal = AddOptionCard((int)Game.Domain.Difficulty.Normal, new Vector2(-380f, -10f), size, CardColor);
            CreateText(normal, "Nom", new Vector2(0f, 165f), new Vector2(680f, 80f), 62, Color.white).text = "NORMAL";
            CreateText(normal, "Actions", new Vector2(0f, 105f), new Vector2(680f, 44f), 32, HintColor).text = "4 actions";
            AddSymbolRow(normal, Game.Domain.Difficulty.Normal, 10f);
            CreateText(normal, "Commandes", new Vector2(0f, -110f), new Vector2(680f, 90f), 30, Color.white).text =
                "Flèches / croix directionnelle";

            RectTransform hard = AddOptionCard((int)Game.Domain.Difficulty.Hard, new Vector2(380f, -10f), size, CardColor);
            CreateText(hard, "Nom", new Vector2(0f, 165f), new Vector2(680f, 80f), 62, Gold).text = "DIFFICILE";
            CreateText(hard, "Actions", new Vector2(0f, 105f), new Vector2(680f, 44f), 32, HintColor).text = "6 actions";
            AddSymbolRow(hard, Game.Domain.Difficulty.Hard, 10f);
            CreateText(hard, "Commandes", new Vector2(0f, -120f), new Vector2(680f, 110f), 30, Color.white).text =
                "Flèches / croix directionnelle\n" +
                $"+ {GameControls.Label(GameAction.Pass)} (passe)   ·   {GameControls.Label(GameAction.Dribble)} (dribble)";

            string song = flow.SongIndex >= 0 && flow.SongIndex < content.SongLabels.Count ? content.SongLabels[flow.SongIndex] : null;
            CreateText(screen, "MemeMorceau", new Vector2(0f, -310f), new Vector2(1400f, 50f), 30, HintColor).text =
                (song != null ? $"Morceau : {song}   ·   " : string.Empty) + "même tempo dans les deux modes";

            columns = MatchSetupFlow.DifficultyCount;
            refresh = () => PlaceFrame(flow.Cursor);
        }

        /// <summary>Symboles des actions d'une difficulté, dans l'ordre des colonnes de la piste.</summary>
        void AddSymbolRow(RectTransform card, Game.Domain.Difficulty difficulty, float y)
        {
            IReadOnlyList<Game.Domain.Lane> lanes = Game.Domain.LaneSet.For(difficulty);
            const float step = 96f;
            for (int i = 0; i < lanes.Count; i++)
            {
                Game.Domain.Lane lane = lanes[i];
                var position = new Vector2((i - (lanes.Count - 1) * 0.5f) * step, y);
                RectTransform ring = CreatePanel(card, "Cible_" + lane, position, new Vector2(84f, 84f), new Color(1f, 1f, 1f, .85f));
                ring.GetComponent<Image>().sprite = ShapeFactory.Ring;
                Color color = lane == Game.Domain.Lane.Pass ? NoteTrackView.PassColor
                    : lane == Game.Domain.Lane.Dribble ? NoteTrackView.DribbleColor : PlayerAccent;
                Sprite sprite = lane == Game.Domain.Lane.Pass ? ShapeFactory.Cross
                    : lane == Game.Domain.Lane.Dribble ? ShapeFactory.Donut : ShapeFactory.Arrow;
                RectTransform symbol = CreatePanel(card, "Symbole_" + lane, position, new Vector2(60f, 60f), color);
                symbol.GetComponent<Image>().sprite = sprite;
                symbol.localRotation = Quaternion.Euler(0f, 0f, ArrowRotation(lane));
            }
        }

        static float ArrowRotation(Game.Domain.Lane lane)
        {
            switch (lane)
            {
                case Game.Domain.Lane.Left: return 90f;
                case Game.Domain.Lane.Down: return 180f;
                case Game.Domain.Lane.Right: return -90f;
                default: return 0f;
            }
        }

        void BuildVersus()
        {
            hint.text = GameControls.Hint((GameAction.Confirm, "passer"), (GameAction.Back, "retour"));
            shade.color = new Color(.015f, .026f, .045f, .5f);
            versusLeft = Mathf.Max(0.1f, content.VersusSeconds);

            RectTransform leftHalf = CreatePanel(screen, "MoitieJoueur", Vector2.zero, Vector2.zero, new Color(PlayerAccent.r, PlayerAccent.g, PlayerAccent.b, .16f));
            leftHalf.anchorMin = Vector2.zero;
            leftHalf.anchorMax = new Vector2(.5f, 1f);
            leftHalf.offsetMin = leftHalf.offsetMax = Vector2.zero;
            RectTransform rightHalf = CreatePanel(screen, "MoitieOrdi", Vector2.zero, Vector2.zero, new Color(CpuAccent.r, CpuAccent.g, CpuAccent.b, .16f));
            rightHalf.anchorMin = new Vector2(.5f, 0f);
            rightHalf.anchorMax = Vector2.one;
            rightHalf.offsetMin = rightHalf.offsetMax = Vector2.zero;

            CharacterAsset player = content.Characters[flow.PlayerCharacterIndex];
            CharacterAsset cpu = content.Characters[flow.CpuCharacterIndex];
            left = new SidePanel(this, screen, -500f, PlayerAccent, "TOI", versus: true);
            right = new SidePanel(this, screen, 500f, CpuAccent, "ORDI", versus: true);
            left.Show(player, flow.PlayerOutfitIndex, 1);
            right.Show(cpu, flow.CpuOutfitIndex, -1);

            versusText = CreateText(screen, "VS", new Vector2(0f, 40f), new Vector2(500f, 280f), 230, Gold);
            versusText.GetComponent<Outline>().effectDistance = new Vector2(8f, -8f);
            versusText.text = "VS";

            string map = content.Maps[flow.MapIndex].displayName;
            string song = content.SongLabels[flow.SongIndex];
            CreateText(screen, "Match", new Vector2(0f, -170f), new Vector2(560f, 110f), 34, Color.white).text = $"{map}\n{song}";
        }

        // ---------------------------------------------------------------- Options et cadre de sélection

        void BuildFrameHighlight(Color accent)
        {
            frame = CreatePanel(screen, "CadreSelection", Vector2.zero, Vector2.zero, accent);
            frameImage = frame.GetComponent<Image>();
            RoundCorners(frameImage);
        }

        /// <summary>Carte cliquable (option <paramref name="index"/> de l'écran) : clic = choisir, survol = mettre en avant.</summary>
        RectTransform AddOptionCard(int index, Vector2 position, Vector2 size, Color color)
        {
            RectTransform card = CreatePanel(screen, "Option" + (index + 1), position, size, color);
            Image image = card.GetComponent<Image>();
            RoundCorners(image);
            Button button = MakeButton(card.gameObject, image);
            button.onClick.AddListener(() => Select(index));
            card.gameObject.AddComponent<MenuPointerHandler>().Entered = () => Hover(index);
            options.Add(button);
            optionImages.Add(image);
            return card;
        }

        void PlaceFrame(int index)
        {
            if (frame == null || index < 0 || index >= options.Count) return;
            var target = (RectTransform)options[index].transform;
            frame.anchoredPosition = target.anchoredPosition;
            frame.sizeDelta = target.sizeDelta + new Vector2(20f, 20f);
            for (int i = 0; i < optionImages.Count; i++)
            {
                Color color = optionImages[i].color;
                color.a = i == index ? 1f : .82f;
                optionImages[i].color = color;
            }
        }

        // ---------------------------------------------------------------- Images des personnages et des maps

        /// <summary>Sprite de base d'un prefab de tenue et son Flip X (le portrait et l'aperçu partent de ce sprite).</summary>
        internal static Sprite BaseSprite(OutfitAsset outfit, out bool flipX)
        {
            flipX = false;
            if (outfit == null || outfit.prefab == null) return null;
            var renderer = outfit.prefab.GetComponentInChildren<SpriteRenderer>(true);
            if (renderer == null) return null;
            flipX = renderer.flipX;
            return renderer.sprite;
        }

        /// <summary>
        /// Échelle x d'une image d'interface pour que le personnage regarde dans le sens <paramref name="wanted"/> (+1 droite, -1 gauche) :
        /// le sprite importé regarde dans le sens natif de la tenue, corrigé du Flip X du prefab.
        /// </summary>
        internal static float FacingScale(OutfitAsset outfit, bool flipX, int wanted) =>
            wanted * outfit.NativeFacingSign * (flipX ? -1f : 1f);

        void BuildPortrait(RectTransform cell, CharacterAsset character, int facing)
        {
            RectTransform mask = CreatePanel(cell, "Portrait", Vector2.zero, CellSize - new Vector2(12f, 12f), new Color(.13f, .2f, .32f, 1f));
            mask.gameObject.AddComponent<RectMask2D>();
            if (character.portrait != null)
            {
                Image image = CreatePanel(mask, "Image", Vector2.zero, mask.sizeDelta, Color.white).GetComponent<Image>();
                image.sprite = character.portrait;
                image.preserveAspect = true;
                return;
            }

            OutfitAsset outfit = character.outfits.Count > 0 ? character.outfits[0] : null;
            Sprite sprite = BaseSprite(outfit, out bool flipX);
            if (sprite == null)
            {
                CreateText(mask, "Initiale", Vector2.zero, mask.sizeDelta, 110, Color.white).text =
                    string.IsNullOrEmpty(character.displayName) ? "?" : character.displayName.Substring(0, 1).ToUpperInvariant();
                return;
            }

            // Recadrage sur le haut du corps : le sprite entier, agrandi pour que sa partie haute remplisse la case.
            float height = mask.sizeDelta.y / Mathf.Clamp(character.portraitCrop, 0.2f, 1f);
            float width = height * sprite.rect.width / sprite.rect.height;
            RectTransform body = CreatePanel(mask, "Image", Vector2.zero, new Vector2(width, height), Color.white);
            body.anchorMin = body.anchorMax = body.pivot = new Vector2(0.5f, 1f);
            body.anchoredPosition = new Vector2(0f, 2f);
            body.GetComponent<Image>().sprite = sprite;
            body.localScale = new Vector3(FacingScale(outfit, flipX, facing), 1f, 1f);
        }

        static Sprite MapThumbnail(MapAsset map)
        {
            if (map.thumbnail != null) return map.thumbnail;
            if (map.decorPrefab == null) return null;
            var renderer = map.decorPrefab.GetComponentInChildren<SpriteRenderer>(true);
            return renderer != null ? renderer.sprite : null;
        }

        /// <summary>Décor de la map en fond des menus (celle sous le curseur sur l'écran des maps, sinon celle choisie).</summary>
        void UpdateBackdrop()
        {
            if (worldRoot == null || content.Maps == null || content.Maps.Count == 0) return;
            int index = flow.Step == SetupStep.Map ? flow.Cursor
                : flow.MapIndex >= 0 ? flow.MapIndex : flow.CursorOf(SetupStep.Map);
            index = Mathf.Clamp(index, 0, content.Maps.Count - 1);
            if (index == backdropMap && backdrop != null) return;
            if (backdrop != null) Destroy(backdrop);
            backdrop = new GameObject("DecorDesMenus");
            backdrop.transform.SetParent(worldRoot, false);
            StageView.BuildDecor(backdrop.transform, content.Maps[index].decorPrefab);
            backdropMap = index;
        }

        // ---------------------------------------------------------------- Aperçu d'un côté (joueur à gauche, ordi à droite)

        sealed class SidePanel
        {
            readonly Text name;
            readonly Text outfit;
            readonly Text unknown;
            readonly RectTransform body;
            readonly Image bodyImage;

            public SidePanel(MenuView view, RectTransform parent, float x, Color accent, string tag, bool versus = false)
            {
                Vector2 size = versus ? new Vector2(640f, 820f) : SidePanelSize;
                float y = versus ? -20f : SidePanelY;
                RectTransform root = view.CreatePanel(parent, tag == "TOI" ? "ApercuJoueur" : "ApercuOrdi", new Vector2(x, y), size,
                    versus ? Color.clear : PanelColor);
                if (!versus)
                {
                    RoundCorners(root.GetComponent<Image>());
                    view.CreatePanel(root, "Liseré", new Vector2(0f, -size.y * 0.5f + 5f), new Vector2(size.x - 24f, 10f), accent);
                    RectTransform chip = view.CreatePanel(root, "Cote", new Vector2(0f, size.y * 0.5f - 42f), new Vector2(180f, 56f), accent);
                    RoundCorners(chip.GetComponent<Image>());
                    Text chipText = view.CreateText(chip, "Texte", Vector2.zero, new Vector2(180f, 56f), 36, new Color(.02f, .05f, .1f));
                    chipText.text = tag;
                    chipText.GetComponent<Outline>().enabled = false;
                }

                float bottom = -size.y * 0.5f;
                Vector2 bodySize = versus ? new Vector2(560f, 540f) : new Vector2(470f, 470f);
                body = view.CreatePanel(root, "Corps", new Vector2(0f, bottom + (versus ? 120f : 150f)), bodySize, Color.white);
                body.pivot = new Vector2(0.5f, 0f);
                bodyImage = body.GetComponent<Image>();
                bodyImage.preserveAspect = true;

                if (versus)
                {
                    name = view.CreateText(root, "Nom", new Vector2(0f, size.y * 0.5f - 30f), new Vector2(620f, 100f), 84, accent);
                    outfit = view.CreateText(root, "Tenue", new Vector2(0f, size.y * 0.5f - 100f), new Vector2(620f, 50f), 34, Color.white);
                    view.CreateText(root, "Cote", new Vector2(0f, bottom + 60f), new Vector2(300f, 60f), 44, accent).text = tag;
                }
                else
                {
                    name = view.CreateText(root, "Nom", new Vector2(0f, bottom + 100f), new Vector2(500f, 80f), 64, accent);
                    outfit = view.CreateText(root, "Tenue", new Vector2(0f, bottom + 44f), new Vector2(500f, 44f), 30, new Color(1f, 1f, 1f, .85f));
                }
                unknown = view.CreateText(root, "Inconnu", new Vector2(0f, 30f), new Vector2(400f, 300f), 260, new Color(1f, 1f, 1f, .22f));
                unknown.text = "?";
            }

            public string NameText => name.text;
            public float BodyScaleX => bodyImage.enabled ? body.localScale.x : 0f;

            /// <summary>Personnage en tenue <paramref name="outfitIndex"/>, tourné vers <paramref name="facing"/> (+1 droite, -1 gauche).</summary>
            public void Show(CharacterAsset character, int outfitIndex, int facing)
            {
                OutfitAsset outfitAsset = character.outfits.Count > 0 ? character.Outfit(outfitIndex) : null;
                Sprite sprite = BaseSprite(outfitAsset, out bool flipX);
                bodyImage.enabled = sprite != null;
                bodyImage.sprite = sprite;
                body.localScale = new Vector3(sprite != null ? FacingScale(outfitAsset, flipX, facing) : 1f, 1f, 1f);
                name.text = character.displayName.ToUpperInvariant();
                outfit.text = outfitAsset != null ? outfitAsset.label : string.Empty;
                unknown.enabled = sprite == null;
                if (sprite == null) unknown.text = string.IsNullOrEmpty(character.displayName) ? "?" : character.displayName.Substring(0, 1).ToUpperInvariant();
            }

            /// <summary>Côté pas encore choisi : silhouette « ? ».</summary>
            public void ShowUnknown()
            {
                bodyImage.enabled = false;
                name.text = "?";
                outfit.text = "À choisir";
                unknown.enabled = true;
                unknown.text = "?";
            }
        }

        // ---------------------------------------------------------------- Briques d'interface

        static Button MakeButton(GameObject go, Image image)
        {
            image.raycastTarget = true;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            // Les flèches et Entrée sont lues par le menu, pas par la navigation uGUI : aucun focus clavier.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(.92f, .97f, 1f);
            colors.pressedColor = new Color(.7f, .8f, .9f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            return button;
        }

        void AddChip(RectTransform parent, string name, Vector2 position, string label, Color color)
        {
            RectTransform chip = CreatePanel(parent, name, position, new Vector2(170f, 72f), color);
            RoundCorners(chip.GetComponent<Image>());
            Text text = CreateText(chip, "Texte", Vector2.zero, new Vector2(170f, 72f), 40, new Color(.02f, .05f, .1f));
            text.text = label;
            text.GetComponent<Outline>().enabled = false;
        }

        static void RoundCorners(Image image)
        {
            image.sprite = ShapeFactory.RoundedRect;
            image.type = Image.Type.Sliced;
        }

        static void AddOutline(GameObject go, Color color, float alpha)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(color.r, color.g, color.b, alpha);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        RectTransform CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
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
