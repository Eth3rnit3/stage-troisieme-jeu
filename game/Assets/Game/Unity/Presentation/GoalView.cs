using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Un but vu de côté. Racine sur la ligne de but, au sol ; filet vers l'extérieur du terrain.</summary>
    public sealed class GoalView
    {
        public const string TargetName = "Cible";
        public const string FloorName = "Sol";

        GoalView(Transform root, Transform target, Transform floor)
        {
            Root = root;
            Target = target;
            Floor = floor;
        }

        public Transform Root { get; }
        /// <summary>Point visé par le tir, dans le filet.</summary>
        public Transform Target { get; }
        /// <summary>Sol du filet, où le ballon retombe après le but (la racine si le prefab n'a pas d'enfant « Sol »).</summary>
        public Transform Floor { get; }

        /// <param name="opensTowardRight">true pour le but de gauche (ouverture vers la droite).</param>
        public static GoalView Create(Transform parent, string name, GameObject prefab, Vector3 position, bool opensTowardRight)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = position;
            // Le prefab et le placeholder sont dessinés filet vers la gauche : on retourne le but de droite.
            root.localScale = new Vector3(opensTowardRight ? 1f : -1f, 1f, 1f);

            Transform target;
            if (prefab != null)
            {
                Object.Instantiate(prefab, root, false);
                target = ActorRig.FindDeep(root, TargetName);
            }
            else
            {
                var white = Color.white;
                ShapeFactory.Add(root, "Filet", ShapeFactory.Square, new Color(1f, 1f, 1f, 0.22f), new Vector2(1.1f, 2.2f), new Vector2(-0.55f, 1.1f), 2);
                for (int i = 1; i <= 4; i++)
                    ShapeFactory.Add(root, "Maille" + i, ShapeFactory.Square, new Color(1f, 1f, 1f, 0.25f), new Vector2(0.03f, 2.2f), new Vector2(-0.22f * i, 1.1f), 3);
                for (int i = 1; i <= 7; i++)
                    ShapeFactory.Add(root, "MailleH" + i, ShapeFactory.Square, new Color(1f, 1f, 1f, 0.25f), new Vector2(1.1f, 0.03f), new Vector2(-0.55f, 0.3f * i), 3);
                ShapeFactory.Add(root, "PoteauArriere", ShapeFactory.Square, new Color(0.85f, 0.85f, 0.85f), new Vector2(0.08f, 2.2f), new Vector2(-1.1f, 1.1f), 3);
                ShapeFactory.Add(root, "Transversale", ShapeFactory.Square, white, new Vector2(1.2f, 0.12f), new Vector2(-0.55f, 2.2f), 4);
                ShapeFactory.Add(root, "Poteau", ShapeFactory.Square, white, new Vector2(0.14f, 2.26f), new Vector2(0f, 1.13f), 4);
                target = null;
            }

            if (target == null)
            {
                target = new GameObject(TargetName).transform;
                target.SetParent(root, false);
                target.localPosition = new Vector3(-0.6f, 0.9f, 0f);
            }

            Transform floor = ActorRig.FindDeep(root, FloorName) ?? root;
            return new GoalView(root, target, floor);
        }
    }
}
