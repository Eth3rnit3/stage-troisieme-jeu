using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Le terrain vu de côté : fond, tribunes, pelouse, buts, deux footballeurs et le ballon.</summary>
    public sealed class StageView
    {
        public const float GroundY = -3.4f;
        public const float BallRadius = 0.35f;
        public const float BallRestY = GroundY + BallRadius;
        // Écartés pour laisser la piste de notes au centre entre les deux rappeurs (grands sprites).
        const float ActorDistanceFromCenter = 3.9f;
        const float GoalDistanceFromCenter = 7.0f;

        public ActorRig Player { get; private set; }
        public ActorRig Cpu { get; private set; }
        public Transform Ball { get; private set; }
        /// <summary>But de gauche, défendu par le joueur.</summary>
        public GoalView PlayerGoal { get; private set; }
        /// <summary>But de droite, défendu par l'ordinateur.</summary>
        public GoalView CpuGoal { get; private set; }
        /// <summary>Effet joué une fois par but dans la cage (gerbe de particules par défaut).</summary>
        public IGoalEffect GoalEffect { get; private set; }

        public static StageView Build(Transform parent, RoundVisualAssets assets)
        {
            var root = new GameObject("Terrain").transform;
            root.SetParent(parent, false);

            if (assets.pitchPrefab != null)
            {
                Transform pitch = Object.Instantiate(assets.pitchPrefab, root, false).transform;
                pitch.position = new Vector3(0f, GroundY, 0f);
            }
            else
            {
                BuildPlaceholderPitch(root);
            }

            var view = new StageView
            {
                PlayerGoal = GoalView.Create(root, "ButJoueur", assets.goalPrefab, new Vector3(-GoalDistanceFromCenter, GroundY, 0f), true),
                CpuGoal = GoalView.Create(root, "ButOrdi", assets.goalPrefab, new Vector3(GoalDistanceFromCenter, GroundY, 0f), false),
                Player = ActorRig.Create(root, "Joueur", assets.playerPrefab, assets.micPrefab, assets.playerColor,
                    new Vector3(-ActorDistanceFromCenter, GroundY, 0f), 1),
                Cpu = ActorRig.Create(root, "Ordi", assets.cpuPrefab, assets.micPrefab, assets.cpuColor,
                    new Vector3(ActorDistanceFromCenter, GroundY, 0f), -1),
                // Pour remplacer l'effet (flash, texte « BUT ! »…), créer ici un autre IGoalEffect.
                GoalEffect = GoalParticles.Create(root, assets.goalEffect),
            };

            if (assets.ballPrefab != null)
            {
                view.Ball = Object.Instantiate(assets.ballPrefab, root, false).transform;
                view.Ball.name = "Ballon";
            }
            else
            {
                view.Ball = new GameObject("Ballon").transform;
                view.Ball.SetParent(root, false);
                ShapeFactory.Add(view.Ball, "Cuir", ShapeFactory.Circle, Color.white, Vector2.one * BallRadius * 2f, Vector2.zero, 20);
                ShapeFactory.Add(view.Ball, "Motif1", ShapeFactory.Circle, Color.black, Vector2.one * 0.11f, new Vector2(0.05f, 0.04f), 21);
                ShapeFactory.Add(view.Ball, "Motif2", ShapeFactory.Circle, Color.black, Vector2.one * 0.07f, new Vector2(-0.09f, -0.06f), 21);
            }
            view.ResetForRound();
            return view;
        }

        /// <summary>Remet les deux footballeurs et le ballon à leur place de départ, en pose de base, et efface l'effet de but, avant chaque round.</summary>
        public void ResetForRound()
        {
            GoalEffect?.Clear();
            Player.Root.position = new Vector3(-ActorDistanceFromCenter, GroundY, 0f);
            Cpu.Root.position = new Vector3(ActorDistanceFromCenter, GroundY, 0f);
            Player.ResetPose();
            Cpu.ResetPose();
            Ball.position = new Vector3(0f, BallRestY, 0f);
            Ball.rotation = Quaternion.identity;
        }

        static void BuildPlaceholderPitch(Transform root)
        {
            const float horizon = -1.5f;
            const float bottom = -9f;
            ShapeFactory.Add(root, "Ciel", ShapeFactory.Square, new Color(0.08f, 0.1f, 0.2f), new Vector2(40f, 30f), Vector2.zero, -20);
            ShapeFactory.Add(root, "Tribunes", ShapeFactory.Square, new Color(0.18f, 0.18f, 0.24f), new Vector2(40f, 2.2f), new Vector2(0f, horizon + 1.1f), -15);

            var random = new System.Random(5);
            for (int i = 0; i < 160; i++)
            {
                float x = (float)(random.NextDouble() * 22 - 11);
                float y = horizon + 0.2f + (float)(random.NextDouble() * 1.8);
                var color = Color.HSVToRGB((float)random.NextDouble(), 0.5f, 0.55f);
                ShapeFactory.Add(root, "Supporter", ShapeFactory.Circle, color, Vector2.one * 0.22f, new Vector2(x, y), -14);
            }

            float height = horizon - bottom;
            for (int i = -6; i < 6; i++)
            {
                var green = i % 2 == 0 ? new Color(0.2f, 0.55f, 0.22f) : new Color(0.17f, 0.5f, 0.2f);
                ShapeFactory.Add(root, "Pelouse", ShapeFactory.Square, green, new Vector2(2f, height), new Vector2(i * 2f + 1f, (horizon + bottom) * 0.5f), -10);
            }
            ShapeFactory.Add(root, "LigneDeTouche", ShapeFactory.Square, new Color(1f, 1f, 1f, 0.8f), new Vector2(24f, 0.06f), new Vector2(0f, horizon), -9);
            ShapeFactory.Add(root, "LigneMediane", ShapeFactory.Square, new Color(1f, 1f, 1f, 0.6f), new Vector2(0.06f, height), new Vector2(0f, (horizon + bottom) * 0.5f), -9);
        }
    }
}
