using System.Collections.Generic;
using Game.Domain;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Piste de notes, style de la maquette : panneau bleu nuit translucide aux coins arrondis, 4 cibles en haut
    /// (cercle fin et flèche blanche), notes lumineuses avec halo et traînée qui MONTENT vers les cibles au rythme du beat.
    /// La couleur des notes est celle du rappeur dont c'est le tour (cyan pour le joueur, orange pour l'ordi).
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

        public static readonly Color PlayerNoteColor = new Color(0.12f, 0.85f, 1f);
        public static readonly Color CpuNoteColor = new Color(1f, 0.45f, 0.13f);

        static readonly Color PanelColor = new Color(0.03f, 0.07f, 0.17f, 0.72f);
        static readonly Color SeparatorColor = new Color(1f, 1f, 1f, 0.14f);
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
            public bool Missed;
        }

        readonly GameObject root;
        readonly IReadOnlyList<Note> notes;
        readonly Color noteColor;
        readonly NoteVisual[] noteVisuals;
        readonly bool[] hit;
        readonly SpriteRenderer[] receptorRings = new SpriteRenderer[4];
        readonly SpriteRenderer[] receptorArrows = new SpriteRenderer[4];
        readonly SpriteRenderer[] receptorGlows = new SpriteRenderer[4];
        readonly float[] receptorFlash = new float[4];
        readonly Color[] receptorFlashColor = new Color[4];

        public NoteTrackView(Transform parent, IReadOnlyList<Note> notes, Color noteColor)
        {
            this.notes = notes;
            this.noteColor = noteColor;
            root = new GameObject("PisteDeNotes");
            root.transform.SetParent(parent, false);

            float width = LaneSpacing * 4f + 0.3f;
            ShapeFactory.AddSliced(root.transform, "Panneau", ShapeFactory.RoundedRect, PanelColor,
                new Vector2(width, TopY - BottomY), new Vector2(0f, (TopY + BottomY) * 0.5f), 30);
            for (int i = 1; i < 4; i++)
                ShapeFactory.Add(root.transform, "Separateur" + i, ShapeFactory.Square, SeparatorColor,
                    new Vector2(0.025f, TopY - BottomY - 0.5f), new Vector2((i - 2f) * LaneSpacing, (TopY + BottomY) * 0.5f), 31);

            for (int lane = 0; lane < 4; lane++)
            {
                var position = new Vector2(LaneX((Lane)lane), HitLineY);
                receptorGlows[lane] = ShapeFactory.Add(root.transform, "Lueur_" + (Lane)lane, ShapeFactory.Glow, Color.clear,
                    Vector2.one * GlowSize, position, 32);
                receptorRings[lane] = ShapeFactory.Add(root.transform, "Cible_" + (Lane)lane, ShapeFactory.Ring, ReceptorIdle,
                    Vector2.one * ReceptorSize, position, 33);
                receptorArrows[lane] = ShapeFactory.Add(root.transform, "FlecheCible_" + (Lane)lane, ShapeFactory.ThinArrow, ReceptorIdle,
                    Vector2.one * ReceptorArrowSize, position, 34, LaneRotation((Lane)lane));
            }

            noteVisuals = new NoteVisual[notes.Count];
            hit = new bool[notes.Count];
            for (int i = 0; i < notes.Count; i++)
            {
                Lane lane = notes[i].Lane;
                var noteRoot = new GameObject("Note_" + i).transform;
                noteRoot.SetParent(root.transform, false);
                noteRoot.localPosition = new Vector3(LaneX(lane), BottomY, 0f);
                noteVisuals[i] = new NoteVisual
                {
                    Root = noteRoot,
                    Trail = ShapeFactory.Add(noteRoot, "Trainee", ShapeFactory.Trail, noteColor,
                        new Vector2(TrailWidth, TrailLength), new Vector2(0f, -0.1f), 35),
                    Glow = ShapeFactory.Add(noteRoot, "Halo", ShapeFactory.Glow, noteColor,
                        Vector2.one * GlowSize, Vector2.zero, 36),
                    Arrow = ShapeFactory.Add(noteRoot, "Fleche", ShapeFactory.Arrow, noteColor,
                        Vector2.one * NoteArrowSize, Vector2.zero, 37, LaneRotation(lane)),
                };
                noteRoot.gameObject.SetActive(false);
            }
        }

        public static float LaneX(Lane lane) => ((int)lane - 1.5f) * LaneSpacing;

        /// <summary>
        /// Encombrement total de la piste (panneau, cibles, halos des cibles et des notes), en coordonnées locales.
        /// Sert à placer l'interface sans jamais recouvrir la piste.
        /// </summary>
        public static readonly Rect Extent = Rect.MinMaxRect(
            -1.5f * LaneSpacing - GlowSize * 0.5f, BottomY - GlowSize * 0.5f,
            1.5f * LaneSpacing + GlowSize * 0.5f, TopY + GlowSize * 0.5f);

        /// <summary>Rectangle de la piste à l'écran (pixels de <paramref name="camera"/>).</summary>
        public Rect ScreenRect(Camera camera)
        {
            Vector3 a = camera.WorldToScreenPoint(root.transform.TransformPoint(Extent.min));
            Vector3 b = camera.WorldToScreenPoint(root.transform.TransformPoint(Extent.max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>Les flèches de base pointent vers le haut ; on les tourne selon la touche.</summary>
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

                note.Root.localPosition = new Vector3(LaneX(notes[i].Lane), y, 0f);
                float fade = Mathf.Clamp01((y - BottomY) / FadeInHeight);
                if (y > HitLineY) fade *= Mathf.Clamp01((TopY - 0.15f - y) / 0.35f);
                Color body = note.Missed ? MissedNote : noteColor;
                // Cœur de la flèche légèrement éclairci : effet lumineux.
                Color core = note.Missed ? body : Color.Lerp(noteColor, Color.white, 0.22f);
                note.Arrow.color = WithAlpha(core, body.a * fade);
                note.Glow.color = WithAlpha(body, (note.Missed ? 0.15f : 0.85f) * fade);
                note.Trail.color = WithAlpha(body, (note.Missed ? 0.25f : 0.8f) * fade);
            }

            for (int lane = 0; lane < 4; lane++)
            {
                receptorFlash[lane] = Mathf.Max(0f, receptorFlash[lane] - deltaTime * 5f);
                float flash = receptorFlash[lane];
                Color color = Color.Lerp(ReceptorIdle, receptorFlashColor[lane], flash);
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
