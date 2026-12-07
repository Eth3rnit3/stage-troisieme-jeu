using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Formes simples générées au lancement (carré, rond, triangle) pour les visuels provisoires.</summary>
    public static class ShapeFactory
    {
        static Sprite square;
        static Sprite circle;
        static Sprite triangle;
        static Sprite arrow;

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

        static Sprite Build(string name, int size, System.Func<int, int, int, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha(x, y, size) * 255f));
            texture.SetPixels32(pixels);
            texture.Apply();
            // Pixels par unité = taille : chaque forme mesure 1 × 1 unité, l'échelle du GameObject donne sa taille.
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = name;
            return sprite;
        }
    }
}
