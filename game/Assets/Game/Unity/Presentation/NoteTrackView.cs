using System.Collections.Generic;
using Game.Domain;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Piste de notes, style de la maquette : panneau bleu nuit translucide aux coins arrondis, une cible par action en haut
    /// (cercle fin et symbole blanc), notes lumineuses avec halo et traînée qui MONTENT vers les cibles au rythme du beat.
    /// La couleur des halos est celle du rappeur dont c'est le tour (cyan pour le joueur, orange pour l'ordi).
    /// Mode Normal : 4 colonnes de flèches. Mode Difficile : 6 colonnes, ← ↓ ↑ → puis Passe (croix bleue) et Dribble
    /// (rond rouge), séparées des flèches par un trait plus marqué et rappelées en bas de colonne (« A / Croix »).
    /// Les symboles sont dessinés (ShapeFactory) : aucun glyphe ✕ ◯, absent de la police du build Web.
    /// </summary>
    public sealed class NoteTrackView
    {
        /// <summary>Hauteur des cibles (ligne de frappe), en haut de la piste.</summary>
        public const float HitLineY = 2.85f;
        /// <summary>Bas de la piste : les notes y apparaissent.</summary>
        public const float BottomY = -2.6f;
        const float TopY = 3.45f;
        const float UnitsPerSecond = 3.2f;
        const float LaneSpacing = 0.82f;
        const float ReceptorSize = 0.72f;
        const float ReceptorArrowSize = 0.44f;
        const float NoteArrowSize = 0.6f;
        const float GlowSize = 1.35f;
        const float TrailWidth = 0.3f;
        const float TrailLength = 1.7f;
        const float FadeInHeight = 0.9f;
        const float LabelY = BottomY + 0.42f;
        const int LabelFontSize = 48;
        const float LabelCharacterSize = 0.055f;

        public static readonly Color PlayerNoteColor = new Color(0.12f, 0.85f, 1f);
        public static readonly Color CpuNoteColor = new Color(1f, 0.45f, 0.13f);
        /// <summary>Couleurs des symboles PlayStation : Croix bleue (Passe), Rond rouge (Dribble), quel que soit le rappeur.</summary>
        public static readonly Color PassColor = new Color(0.36f, 0.62f, 1f);
        public static readonly Color DribbleColor = new Color(1f, 0.32f, 0.38f);

        static readonly Color PanelColor = new Color(0.03f, 0.07f, 0.17f, 0.72f);
        static readonly Color SeparatorColor = new Color(1f, 1f, 1f, 0.14f);
        static readonly Color GroupSeparatorColor = new Color(1f, 1f, 1f, 0.42f);
        static readonly Color LabelColor = new Color(1f, 1f, 1f, 0.85f);
        static readonly Color ReceptorIdle = new Color(1f, 1f, 1f, 0.9f);
        static readonly Color MissedNote = new Color(0.5f, 0.52f, 0.56f, 0.7f);
        static readonly Color MissFlash = new Color(1f, 0.3f, 0.3f);

        /// <summary>Une note à l'écran : flèche pleine, halo et traînée.</summary>
        sealed class NoteVisual
        {
            public Transform Root;
            public SpriteRenderer Arrow;
            public SpriteRenderer Glow;
            public SpriteRenderer Trail;
            /// <summary>Couleur propre du symbole (Passe, Dribble), sinon celle du rappeur.</summary>
            public Color? SymbolColor;
            public bool Missed;
        }

        readonly GameObject root;
        readonly IReadOnlyList<Note> notes;
        readonly Color noteColor;
        readonly int laneCount;
        readonly NoteVisual[] noteVisuals;
        readonly bool[] hit;
        readonly SpriteRenderer[] receptorRings;
        readonly SpriteRenderer[] receptorArrows;
        readonly SpriteRenderer[] receptorGlows;
        readonly Color[] receptorIdle;
        readonly float[] receptorFlash;
        readonly Color[] receptorFlashColor;

        /// <param name="difficulty">Nombre de colonnes : 4 en Normal (piste inchangée), 6 en Difficile.</param>
        /// <param name="labelFont">Police des rappels de touches sous Passe et Dribble (null = police intégrée).</param>
        public NoteTrackView(Transform parent, IReadOnlyList<Note> notes, Color noteColor,
            Difficulty difficulty = Difficulty.Normal, Font labelFont = null)
        {
            this.notes = notes;
            this.noteColor = noteColor;
            Difficulty = difficulty;
            laneCount = LaneSet.Count(difficulty);
            receptorRings = new SpriteRenderer[laneCount];
            receptorArrows = new SpriteRenderer[laneCount];
            receptorGlows = new SpriteRenderer[laneCount];
            receptorIdle = new Color[laneCount];
            receptorFlash = new float[laneCount];
            receptorFlashColor = new Color[laneCount];
            root = new GameObject("PisteDeNotes");
            root.transform.SetParent(parent, false);

            ShapeFactory.AddSliced(root.transform, "Panneau", ShapeFactory.RoundedRect, PanelColor,
                new Vector2(PanelWidth(laneCount), TopY - BottomY), new Vector2(0f, (TopY + BottomY) * 0.5f), 30);
            for (int i = 1; i < laneCount; i++)
            {
                // Trait plus marqué entre les flèches et les deux actions du mode Difficile.
                bool group = i == (int)Lane.Pass;
                ShapeFactory.Add(root.transform, "Separateur" + i, ShapeFactory.Square, group ? GroupSeparatorColor : SeparatorColor,
                    new Vector2(group ? 0.04f : 0.025f, TopY - BottomY - 0.5f),
                    new Vector2((i - laneCount * 0.5f) * LaneSpacing, (TopY + BottomY) * 0.5f), 31);
            }

            for (int lane = 0; lane < laneCount; lane++)
            {
                var kind = (Lane)lane;
                var position = new Vector2(LaneX(kind, laneCount), HitLineY);
                receptorIdle[lane] = IdleColor(kind);
                receptorGlows[lane] = ShapeFactory.Add(root.transform, "Lueur_" + kind, ShapeFactory.Glow, Color.clear,
                    Vector2.one * GlowSize, position, 32);
                receptorRings[lane] = ShapeFactory.Add(root.transform, "Cible_" + kind, ShapeFactory.Ring, receptorIdle[lane],
                    Vector2.one * ReceptorSize, position, 33);
                receptorArrows[lane] = ShapeFactory.Add(root.transform, "SymboleCible_" + kind, ReceptorSymbol(kind), receptorIdle[lane],
                    Vector2.one * ReceptorArrowSize, position, 34, LaneRotation(kind));
            }

            if (difficulty == Difficulty.Hard)
            {
                Font font = labelFont != null ? labelFont : HudView.LoadBuiltinFont();
                AddLaneLabel(font, Lane.Pass, GameAction.Pass);
                AddLaneLabel(font, Lane.Dribble, GameAction.Dribble);
            }

            noteVisuals = new NoteVisual[notes.Count];
            hit = new bool[notes.Count];
            for (int i = 0; i < notes.Count; i++)
            {
                Lane lane = notes[i].Lane;
                var noteRoot = new GameObject("Note_" + i).transform;
                noteRoot.SetParent(root.transform, false);
                noteRoot.localPosition = new Vector3(LaneX(lane, laneCount), BottomY, 0f);
                noteVisuals[i] = new NoteVisual
                {
                    Root = noteRoot,
                    Trail = ShapeFactory.Add(noteRoot, "Trainee", ShapeFactory.Trail, noteColor,
                        new Vector2(TrailWidth, TrailLength), new Vector2(0f, -0.1f), 35),
                    Glow = ShapeFactory.Add(noteRoot, "Halo", ShapeFactory.Glow, noteColor,
                        Vector2.one * GlowSize, Vector2.zero, 36),
                    Arrow = ShapeFactory.Add(noteRoot, "Symbole", NoteSymbol(lane), noteColor,
                        Vector2.one * NoteArrowSize, Vector2.zero, 37, LaneRotation(lane)),
                    SymbolColor = SymbolColor(lane),
                };
                noteRoot.gameObject.SetActive(false);
            }
        }

        public Difficulty Difficulty { get; }
        /// <summary>Nombre de colonnes affichées (4 ou 6).</summary>
        public int LaneCount => laneCount;

        /// <summary>Abscisse de la colonne <paramref name="lane"/> sur la piste à 4 colonnes du mode Normal.</summary>
        public static float LaneX(Lane lane) => LaneX(lane, 4);

        /// <summary>Abscisse de la colonne <paramref name="lane"/> sur une piste de <paramref name="laneCount"/> colonnes, centrée.</summary>
        public static float LaneX(Lane lane, int laneCount) => ((int)lane - (laneCount - 1) * 0.5f) * LaneSpacing;

        static float PanelWidth(int laneCount) => LaneSpacing * laneCount + 0.3f;

        /// <summary>Demi-largeur du panneau (cadrage de la caméra de tour).</summary>
        public static float HalfWidth(Difficulty difficulty) => PanelWidth(LaneSet.Count(difficulty)) * 0.5f;

        /// <summary>
        /// Encombrement total de la piste du mode Normal (panneau, cibles, halos des cibles et des notes), en coordonnées locales.
        /// Sert à placer l'interface sans jamais recouvrir la piste.
        /// </summary>
        public static readonly Rect Extent = ExtentFor(Difficulty.Normal);

        /// <summary>Encombrement total de la piste pour une difficulté (plus large en Difficile).</summary>
        public static Rect ExtentFor(Difficulty difficulty)
        {
            float half = (LaneSet.Count(difficulty) - 1) * 0.5f * LaneSpacing + GlowSize * 0.5f;
            return Rect.MinMaxRect(-half, BottomY - GlowSize * 0.5f, half, TopY + GlowSize * 0.5f);
        }

        /// <summary>Rectangle de la piste à l'écran (pixels de <paramref name="camera"/>).</summary>
        public Rect ScreenRect(Camera camera)
        {
            Rect extent = ExtentFor(Difficulty);
            Vector3 a = camera.WorldToScreenPoint(root.transform.TransformPoint(extent.min));
            Vector3 b = camera.WorldToScreenPoint(root.transform.TransformPoint(extent.max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>Symbole de la note : flèche pleine, croix pleine (Passe) ou anneau épais (Dribble).</summary>
        static Sprite NoteSymbol(Lane lane) =>
            lane == Lane.Pass ? ShapeFactory.Cross : lane == Lane.Dribble ? ShapeFactory.Donut : ShapeFactory.Arrow;

        /// <summary>Symbole de la cible : flèche fine, croix fine ou petit anneau.</summary>
        static Sprite ReceptorSymbol(Lane lane) =>
            lane == Lane.Pass ? ShapeFactory.ThinCross : lane == Lane.Dribble ? ShapeFactory.Ring : ShapeFactory.ThinArrow;

        /// <summary>Couleur propre au symbole (Croix bleue, Rond rouge) ; null pour les flèches, à la couleur du rappeur.</summary>
        static Color? SymbolColor(Lane lane) =>
            lane == Lane.Pass ? PassColor : lane == Lane.Dribble ? DribbleColor : (Color?)null;

        static Color IdleColor(Lane lane)
        {
            Color? symbol = SymbolColor(lane);
            return symbol.HasValue ? Color.Lerp(symbol.Value, Color.white, 0.35f) : ReceptorIdle;
        }

        /// <summary>Rappel des commandes en bas de colonne : touche du clavier (grande) et bouton de la manette.</summary>
        void AddLaneLabel(Font font, Lane lane, GameAction action)
        {
            var label = new GameObject("Rappel_" + lane);
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(LaneX(lane, laneCount), LabelY, 0f);
            var text = label.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = LabelFontSize;
            text.characterSize = LabelCharacterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.richText = true;
            text.color = LabelColor;
            text.text = $"<size=80><b>{GameControls.KeyboardLabel(action)}</b></size>\n{GameControls.PadLabel(action)}";
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = 34;
            LaneLabels.Add(text);
        }

        /// <summary>Rappels de commandes affichés sous les colonnes Passe et Dribble (vide en Normal).</summary>
        public readonly List<TextMesh> LaneLabels = new List<TextMesh>();

        /// <summary>Les flèches de base pointent vers le haut ; on les tourne selon la touche (Passe et Dribble ne tournent pas).</summary>
        static float LaneRotation(Lane lane)
        {
            switch (lane)
            {
                case Lane.Left: return 90f;
                case Lane.Down: return 180f;
                case Lane.Right: return -90f;
                default: return 0f;
            }
        }

        /// <summary>Supprime la piste (fin du tour).</summary>
        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
        }

        /// <summary>Déplace la piste horizontalement.</summary>
        public void SetX(float x)
        {
            Vector3 position = root.transform.localPosition;
            position.x = x;
            root.transform.localPosition = position;
        }

        /// <summary>Vrai si les flèches de la piste sont affichées.</summary>
        public bool Visible => root != null && root.activeSelf;

        public void SetVisible(bool visible)
        {
            if (root.activeSelf != visible) root.SetActive(visible);
        }

        public void OnJudged(int noteIndex, Judgement judgement)
        {
            if (judgement == Judgement.Miss) noteVisuals[noteIndex].Missed = true;
            else hit[noteIndex] = true;
        }

        public void Flash(Lane lane, Judgement judgement)
        {
            // Une action hors de la piste (impossible depuis RoundController, qui ne lit que celles de la difficulté) n'éclaire rien.
            if ((int)lane >= laneCount) return;
            receptorFlash[(int)lane] = 1f;
            receptorFlashColor[(int)lane] = judgement == Judgement.Miss ? MissFlash : noteColor;
        }

        public void Render(double now, float deltaTime)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                NoteVisual note = noteVisuals[i];
                // Les notes montent : sous la ligne de frappe avant leur instant, au-dessus après.
                float y = HitLineY - (float)(notes[i].Time - now) * UnitsPerSecond;
                bool visible = !hit[i] && y >= BottomY && y <= TopY - 0.15f;
                if (note.Root.gameObject.activeSelf != visible) note.Root.gameObject.SetActive(visible);
                if (!visible) continue;

                note.Root.localPosition = new Vector3(LaneX(notes[i].Lane, laneCount), y, 0f);
                float fade = Mathf.Clamp01((y - BottomY) / FadeInHeight);
                if (y > HitLineY) fade *= Mathf.Clamp01((TopY - 0.15f - y) / 0.35f);
                Color body = note.Missed ? MissedNote : noteColor;
                // Cœur de la flèche légèrement éclairci : effet lumineux.
                Color core = note.Missed ? body : Color.Lerp(note.SymbolColor ?? noteColor, Color.white, 0.22f);
                note.Arrow.color = WithAlpha(core, body.a * fade);
                note.Glow.color = WithAlpha(body, (note.Missed ? 0.15f : 0.85f) * fade);
                note.Trail.color = WithAlpha(body, (note.Missed ? 0.25f : 0.8f) * fade);
            }

            for (int lane = 0; lane < laneCount; lane++)
            {
                receptorFlash[lane] = Mathf.Max(0f, receptorFlash[lane] - deltaTime * 5f);
                float flash = receptorFlash[lane];
                Color color = Color.Lerp(receptorIdle[lane], receptorFlashColor[lane], flash);
                receptorRings[lane].color = color;
                receptorArrows[lane].color = color;
                receptorGlows[lane].color = WithAlpha(receptorFlashColor[lane], 0.8f * flash);
                float scale = 1f + 0.18f * flash;
                receptorRings[lane].transform.localScale = Vector3.one * ReceptorSize * scale;
                receptorArrows[lane].transform.localScale = Vector3.one * ReceptorArrowSize * scale;
            }
        }

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
