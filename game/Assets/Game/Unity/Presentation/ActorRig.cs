using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Un footballeur à l'écran : racine aux pieds, visuel (retourné selon le sens du regard),
    /// point d'attache du micro et du ballon.
    /// Orientation : <see cref="Facing"/> est le sens voulu par le côté (joueur à gauche = +1, vers la droite ;
    /// ordi à droite = -1, vers la gauche) ; <see cref="NativeFacing"/> est le sens du prefab tel qu'il s'affiche.
    /// Le visuel reçoit l'échelle x <see cref="VisualScaleX"/> = Facing × NativeFacing : tout ce qui est dans le prefab
    /// (sprite et poses, MainMicro, Pied) est retourné ensemble, quel que soit le côté où joue le personnage.
    /// </summary>
    public sealed class ActorRig
    {
        public const string MicAnchorName = "MainMicro";
        public const string FootAnchorName = "Pied";

        ActorRig(Transform root, Transform visual, Transform micAnchor, Transform footAnchor, int facing, int nativeFacing,
            PoseSwitcher poses)
        {
            NativeFacing = nativeFacing;
            Root = root;
            Visual = visual;
            MicAnchor = micAnchor;
            FootAnchor = footAnchor;
            Facing = facing;
            Poses = poses;
        }

        public Transform Root { get; }
        /// <summary>Partie animée (sauts, chute, pulsation) ; échelle x = sens du regard.</summary>
        public Transform Visual { get; }
        public Transform MicAnchor { get; }
        public Transform FootAnchor { get; }
        /// <summary>Sens du regard voulu à l'écran : +1 vers la droite, -1 vers la gauche (vers l'adversaire).</summary>
        public int Facing { get; }
        /// <summary>Sens du regard du prefab tel qu'il s'affiche (Flip X compris) : +1 vers la droite, -1 vers la gauche.</summary>
        public int NativeFacing { get; }
        /// <summary>Échelle x du visuel au repos : retourne le prefab s'il ne regarde pas déjà dans le sens voulu.</summary>
        public int VisualScaleX => Facing * NativeFacing;
        /// <summary>Poses du sprite (changement sur « Parfait ») ; null si le prefab n'a pas de PoseSwitcher (forme provisoire).</summary>
        public PoseSwitcher Poses { get; }

        /// <summary>Position, échelle et sprite de base (pieds au sol) : début de tour, avant le crochet, le tir et le but.</summary>
        public void ResetPose()
        {
            Visual.localPosition = Vector3.zero;
            Visual.localRotation = Quaternion.identity;
            Visual.localScale = new Vector3(VisualScaleX, 1f, 1f);
            if (Poses != null) Poses.ShowBasePose();
        }

        /// <param name="nativeFacing">Sens du prefab tel qu'il s'affiche : +1 vers la droite, -1 vers la gauche (ignoré sans prefab).</param>
        public static ActorRig Create(Transform parent, string name, GameObject prefab, int nativeFacing, GameObject micPrefab,
            Color jerseyColor, Vector3 position, int facing)
        {
            nativeFacing = prefab != null && nativeFacing < 0 ? -1 : 1;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = position;

            var visual = new GameObject("Visuel").transform;
            visual.SetParent(root, false);
            visual.localScale = new Vector3(facing * nativeFacing, 1f, 1f);

            Transform micAnchor;
            Transform footAnchor;
            if (prefab != null)
            {
                Object.Instantiate(prefab, visual, false);
                // Ancres par défaut devant le personnage, dans le repère du prefab (donc du côté de son regard natif).
                micAnchor = FindDeep(visual, MicAnchorName) ?? CreateAnchor(visual, MicAnchorName, new Vector3(0.55f * nativeFacing, 1.75f, 0f));
                footAnchor = FindDeep(visual, FootAnchorName) ?? CreateAnchor(visual, FootAnchorName, new Vector3(0.35f * nativeFacing, 0.08f, 0f));
            }
            else
            {
                BuildPlaceholderBody(visual, jerseyColor);
                micAnchor = CreateAnchor(visual, MicAnchorName, new Vector3(0.55f, 1.75f, 0f));
                footAnchor = CreateAnchor(visual, FootAnchorName, new Vector3(0.35f, 0.08f, 0f));
            }

            if (micPrefab != null) Object.Instantiate(micPrefab, micAnchor, false);
            else BuildPlaceholderMic(micAnchor);

            PoseSwitcher poses = visual.GetComponentInChildren<PoseSwitcher>(true);
            return new ActorRig(root, visual, micAnchor, footAnchor, facing, nativeFacing, poses);
        }

        static void BuildPlaceholderBody(Transform visual, Color jersey)
        {
            var skin = new Color(0.86f, 0.66f, 0.5f);
            var socks = new Color(0.12f, 0.12f, 0.15f);
            ShapeFactory.Add(visual, "JambeArriere", ShapeFactory.Square, socks, new Vector2(0.16f, 0.7f), new Vector2(-0.15f, 0.35f), 10);
            ShapeFactory.Add(visual, "JambeAvant", ShapeFactory.Square, socks, new Vector2(0.16f, 0.7f), new Vector2(0.15f, 0.35f), 10);
            ShapeFactory.Add(visual, "Short", ShapeFactory.Square, Color.white, new Vector2(0.62f, 0.32f), new Vector2(0f, 0.78f), 11);
            ShapeFactory.Add(visual, "Maillot", ShapeFactory.Square, jersey, new Vector2(0.7f, 0.85f), new Vector2(0f, 1.32f), 11);
            ShapeFactory.Add(visual, "Tete", ShapeFactory.Circle, skin, new Vector2(0.55f, 0.55f), new Vector2(0f, 2.0f), 12);
            ShapeFactory.Add(visual, "Bras", ShapeFactory.Square, skin, new Vector2(0.5f, 0.14f), new Vector2(0.35f, 1.55f), 13, 35f);
        }

        static void BuildPlaceholderMic(Transform anchor)
        {
            ShapeFactory.Add(anchor, "MicroManche", ShapeFactory.Square, new Color(0.15f, 0.15f, 0.17f), new Vector2(0.1f, 0.38f), new Vector2(0f, -0.12f), 14, 20f);
            ShapeFactory.Add(anchor, "MicroTete", ShapeFactory.Circle, new Color(0.75f, 0.75f, 0.78f), new Vector2(0.2f, 0.2f), new Vector2(-0.06f, 0.08f), 15);
        }

        static Transform CreateAnchor(Transform parent, string name, Vector3 localPosition)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = localPosition;
            return anchor;
        }

        internal static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
