using System.Collections.Generic;
using Game.Domain;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Piste de notes : les flèches descendent vers la ligne de frappe au rythme du beat.</summary>
    public sealed class NoteTrackView
    {
        public const float HitLineY = 0.3f;
        const float TopY = 3.5f;
        const float UnitsPerSecond = 3.2f;
        const float LaneSpacing = 1.05f;
        const float ArrowSize = 0.7f;

        static readonly Color[] LaneColors =
        {
            new Color(0.78f, 0.4f, 1f),
            new Color(0.25f, 0.8f, 1f),
            new Color(0.35f, 0.95f, 0.4f),
            new Color(1f, 0.4f, 0.4f),
        };

        static readonly Color ReceptorIdle = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color MissedNote = new Color(0.45f, 0.45f, 0.45f, 0.7f);

        readonly GameObject root;
        readonly IReadOnlyList<Note> notes;
        readonly SpriteRenderer[] noteRenderers;
        readonly bool[] hit;
        readonly SpriteRenderer[] receptors = new SpriteRenderer[4];
        readonly float[] receptorFlash = new float[4];
        readonly Color[] receptorFlashColor = new Color[4];

        public NoteTrackView(Transform parent, IReadOnlyList<Note> notes)
        {
            this.notes = notes;
            root = new GameObject("PisteDeNotes");
            root.transform.SetParent(parent, false);

            float width = LaneSpacing * 4f + 0.3f;
            float bottom = HitLineY - 0.6f;
            float top = TopY + 0.4f;
            ShapeFactory.Add(root.transform, "Fond", ShapeFactory.Square, new Color(0f, 0f, 0f, 0.45f),
                new Vector2(width, top - bottom), new Vector2(0f, (top + bottom) * 0.5f), 30);
            ShapeFactory.Add(root.transform, "LigneDeFrappe", ShapeFactory.Square, new Color(1f, 1f, 1f, 0.5f),
                new Vector2(width, 0.04f), new Vector2(0f, HitLineY), 31);

            for (int lane = 0; lane < 4; lane++)
            {
                receptors[lane] = ShapeFactory.Add(root.transform, "Cible_" + (Lane)lane, ShapeFactory.Triangle, ReceptorIdle,
                    Vector2.one * ArrowSize, new Vector2(LaneX((Lane)lane), HitLineY), 32, LaneRotation((Lane)lane));
            }

            noteRenderers = new SpriteRenderer[notes.Count];
            hit = new bool[notes.Count];
            for (int i = 0; i < notes.Count; i++)
            {
                Lane lane = notes[i].Lane;
                noteRenderers[i] = ShapeFactory.Add(root.transform, "Note_" + i, ShapeFactory.Triangle, LaneColors[(int)lane],
                    Vector2.one * ArrowSize, new Vector2(LaneX(lane), TopY + 1f), 33, LaneRotation(lane));
                noteRenderers[i].gameObject.SetActive(false);
            }
        }

        public static float LaneX(Lane lane) => ((int)lane - 1.5f) * LaneSpacing;

        /// <summary>Le triangle de base pointe vers le haut ; on le tourne selon la flèche.</summary>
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

        public void SetVisible(bool visible)
        {
            if (root.activeSelf != visible) root.SetActive(visible);
        }

        public void OnJudged(int noteIndex, Judgement judgement)
        {
            if (judgement == Judgement.Miss) noteRenderers[noteIndex].color = MissedNote;
            else hit[noteIndex] = true;
        }

        public void Flash(Lane lane, Judgement judgement)
        {
            receptorFlash[(int)lane] = 1f;
            receptorFlashColor[(int)lane] = judgement == Judgement.Miss ? new Color(1f, 0.3f, 0.3f) : LaneColors[(int)lane];
        }

        public void Render(double now, float deltaTime)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                SpriteRenderer renderer = noteRenderers[i];
                float y = HitLineY + (float)(notes[i].Time - now) * UnitsPerSecond;
                bool visible = !hit[i] && y <= TopY + 0.4f && y >= HitLineY - 1.2f;
                if (renderer.gameObject.activeSelf != visible) renderer.gameObject.SetActive(visible);
                if (visible) renderer.transform.localPosition = new Vector3(LaneX(notes[i].Lane), y, 0f);
            }

            for (int lane = 0; lane < 4; lane++)
            {
                receptorFlash[lane] = Mathf.Max(0f, receptorFlash[lane] - deltaTime * 5f);
                float flash = receptorFlash[lane];
                receptors[lane].color = Color.Lerp(ReceptorIdle, receptorFlashColor[lane], flash);
                receptors[lane].transform.localScale = Vector3.one * ArrowSize * (1f + 0.3f * flash);
            }
        }
    }
}
