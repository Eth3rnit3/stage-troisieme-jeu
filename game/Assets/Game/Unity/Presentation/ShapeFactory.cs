using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Formes simples générées au lancement (carré, rond, flèches, halo, traînée, panneau arrondi) pour les visuels dessinés par code.</summary>
    public static class ShapeFactory
    {
        static Sprite square;
        static Sprite circle;
        static Sprite triangle;
        static Sprite arrow;
        static Sprite ring;
        static Sprite thinArrow;
        static Sprite glow;
        static Sprite trail;
        static Sprite roundedRect;
        static Sprite cross;
        static Sprite thinCross;
        static Sprite donut;

        public static Sprite Arrow => arrow != null ? arrow : (arrow = Build("Flèche", 64, (x, y, n) =>
        {
            float horizontal = Mathf.Abs((x + 0.5f) / n - 0.5f);
            float vertical = (y + 0.5f) / n;
            float shaft = Mathf.Min(0.095f - horizontal, Mathf.Min(vertical - 0.11f, 0.67f - vertical));
            float head = Mathf.Min(0.34f - Mathf.Abs(horizontal + vertical - 0.60f),
                Mathf.Min(0.94f - horizontal - vertical, vertical - 0.43f));
            return Mathf.Clamp01(Mathf.Max(shaft, head) * n + 0.5f);
        }));

        public static Sprite Square => square != null ? square : (square = Build("Carré", 8, (x, y, n) => 1f));

        public static Sprite Circle => circle != null ? circle : (circle = Build("Rond", 64, (x, y, n) =>
        {
            float radius = n * 0.5f;
            float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
            return Mathf.Clamp01(radius - distance);
        }));

        /// <summary>Triangle pointant vers le haut.</summary>
        public static Sprite Triangle => triangle != null ? triangle : (triangle = Build("Triangle", 64, (x, y, n) =>
        {
            float halfWidth = (1f - (y + 0.5f) / n) * n * 0.5f;
            float distance = Mathf.Abs(x + 0.5f - n * 0.5f);
            return Mathf.Clamp01(halfWidth - distance + 0.5f);
        }));

        /// <summary>Cercle au contour blanc fin (cibles de la piste).</summary>
        public static Sprite Ring => ring != null ? ring : (ring = Build("Anneau", 128, (x, y, n) =>
        {
            float radius = n * 0.5f - 1f;
            float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
            const float thickness = 5f;
            return Mathf.Clamp01(Mathf.Min(radius - distance, distance - (radius - thickness)) + 0.5f);
        }));

        /// <summary>Flèche fine au trait (tige et chevron), pointant vers le haut.</summary>
        public static Sprite ThinArrow => thinArrow != null ? thinArrow : (thinArrow = Build("FlècheFine", 128, (x, y, n) =>
        {
            var p = new Vector2((x + 0.5f) / n, (y + 0.5f) / n);
            float d = Mathf.Min(SegmentDistance(p, new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.86f)),
                Mathf.Min(SegmentDistance(p, new Vector2(0.5f, 0.88f), new Vector2(0.22f, 0.6f)),
                    SegmentDistance(p, new Vector2(0.5f, 0.88f), new Vector2(0.78f, 0.6f))));
            return (0.045f - d) * n + 0.5f;
        }));

        /// <summary>Croix pleine (note Passe, bouton Croix) : deux barres en diagonale, bouts arrondis.</summary>
        public static Sprite Cross => cross != null ? cross : (cross = Build("Croix", 128, (x, y, n) => CrossAlpha(x, y, n, 0.11f)));

        /// <summary>Croix au trait fin (cible de la colonne Passe), même épaisseur que <see cref="ThinArrow"/>.</summary>
        public static Sprite ThinCross => thinCross != null ? thinCross : (thinCross = Build("CroixFine", 128, (x, y, n) => CrossAlpha(x, y, n, 0.045f)));

        /// <summary>Anneau épais (note Dribble, bouton Rond).</summary>
        public static Sprite Donut => donut != null ? donut : (donut = Build("Anneau épais", 128, (x, y, n) =>
        {
            float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / n;
            return (0.085f - Mathf.Abs(distance - 0.33f)) * n + 0.5f;
        }));

        static float CrossAlpha(int x, int y, int n, float halfThickness)
        {
            var p = new Vector2((x + 0.5f) / n, (y + 0.5f) / n);
            float d = Mathf.Min(SegmentDistance(p, new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.8f)),
                SegmentDistance(p, new Vector2(0.2f, 0.8f), new Vector2(0.8f, 0.2f)));
            return (halfThickness - d) * n + 0.5f;
        }

        /// <summary>Halo lumineux : disque très doux.</summary>
        public static Sprite Glow => glow != null ? glow : (glow = Build("Halo", 64, (x, y, n) =>
        {
            float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
            float a = Mathf.Clamp01(1f - distance);
            return a * a;
        }));

        /// <summary>Traînée verticale : pivot en haut, opaque en haut et qui s'estompe vers le bas, bords adoucis.</summary>
        public static Sprite Trail => trail != null ? trail : (trail = CreateMask("Traînée", 32, 128, (x, y) =>
        {
            float vertical = (y + 0.5f) / 128f;
            float horizontal = 1f - Mathf.Abs((x + 0.5f) / 32f - 0.5f) * 2f;
            return vertical * vertical * Mathf.Sqrt(Mathf.Clamp01(horizontal));
        }, new Vector2(0.5f, 1f), 128f, Vector4.zero));

        /// <summary>Rectangle aux coins arrondis, à afficher en mode Sliced (rayon ≈ 0,3 unité).</summary>
        public static Sprite RoundedRect => roundedRect != null ? roundedRect : (roundedRect = CreateMask("RectangleArrondi", 64, 64, (x, y) =>
        {
            const float radius = 20f;
            float cx = Mathf.Clamp(x + 0.5f, radius, 64f - radius);
            float cy = Mathf.Clamp(y + 0.5f, radius, 64f - radius);
            return radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) + 0.5f;
        }, new Vector2(0.5f, 0.5f), 64f, new Vector4(24f, 24f, 24f, 24f)));

        /// <summary>Forme découpée en 9 (coins conservés) à la taille <paramref name="size"/>.</summary>
        public static SpriteRenderer AddSliced(Transform parent, string name, Sprite sprite, Color color,
            Vector2 size, Vector2 localPosition, int sortingOrder)
        {
            SpriteRenderer renderer = Add(parent, name, sprite, color, Vector2.one, localPosition, sortingOrder);
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            return renderer;
        }

        public static SpriteRenderer Add(Transform parent, string name, Sprite sprite, Color color,
            Vector2 size, Vector2 localPosition, int sortingOrder, float rotation = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        static Sprite Build(string name, int size, System.Func<int, int, int, float> alpha) =>
            // Pixels par unité = taille : chaque forme mesure 1 × 1 unité, l'échelle du GameObject donne sa taille.
            CreateMask(name, size, size, (x, y) => alpha(x, y, size), new Vector2(0.5f, 0.5f), size, Vector4.zero);

        /// <summary>
        /// Sprite blanc dont seule la transparence varie (teinté par la couleur du SpriteRenderer ou de l'Image).
        /// <paramref name="border"/> non nul : bordures pour un affichage « Sliced » (coins conservés).
        /// </summary>
        public static Sprite CreateMask(string name, int width, int height, System.Func<int, int, float> alpha,
            Vector2 pivot, float pixelsPerUnit, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255f));
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, pixelsPerUnit, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = name;
            return sprite;
        }

        /// <summary>Distance du point p au segment [a, b].</summary>
        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
