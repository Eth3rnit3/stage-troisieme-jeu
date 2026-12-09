using System;
using System.Collections;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Phase en cours de la séquence du but (affichage seulement ; lue par les tests et les captures).</summary>
    public enum GoalPhase
    {
        None,
        Approach,
        Dribble,
        Hook,
        WindUp,
        Shot,
        Celebration,
        /// <summary>Cinématique vidéo du but final (à la place du ralenti, de la célébration et des confettis).</summary>
        Cinematic,
    }

    /// <summary>
    /// Courte animation scriptée de fin de round : le gagnant récupère le ballon, fait un crochet à son adversaire,
    /// prépare son tir, frappe et marque, puis célèbre. Elle ne déplace que des Transform : elle fonctionne avec les formes
    /// provisoires comme avec les visuels. Elle ne compte rien : le but est déjà enregistré par le cœur du jeu
    /// (PlayRoundUseCase → Match.RecordRound) quand RoundController la lance ; <c>onGoal</c> met seulement l'affichage à jour.
    /// Le but qui termine le match ajoute ralenti, zoom, flash et gros « BUT ! » (<see cref="FinalGoalDirector"/>).
    /// Si la tenue du buteur a une cinématique de but final chargée (<see cref="FinalGoalCinematic"/>), elle est jouée
    /// à la frappe à la place de tout cela : le tableau est mis à jour derrière, le ballon posé au fond de la cage,
    /// puis la séquence s'arrête (l'écran de fin vient juste après). Si elle ne se charge pas, l'effet habituel est gardé.
    ///
    /// Découpage (durées en secondes de jeu ; au but final, la phase Tir est jouée au ralenti) :
    ///   1. Approche     0,40  le gagnant va chercher le ballon au centre (petits sauts).
    ///   2. Conduite     0,50  il conduit le ballon jusqu'à son adversaire.
    ///   3. Crochet      0,60  feinte : le perdant plonge et tombe, le ballon le contourne ; message « Crochet ! ».
    ///   4. Préparation  0,30 + 0,20  le gagnant recule d'un pas, buste penché en arrière et jambe armée (léger écrasement),
    ///                                puis tient la position une courte pause : c'est l'élan du tir.
    ///   5. Tir          0,60  frappe (le buste bascule vers l'avant), bruit de frappe ; le ballon suit une courbe
    ///                         (Bézier quadratique, sommet 1,4 unité au-dessus de la ligne droite) jusqu'à la cible de la cage.
    ///   6. But et célébration 1,30  à l'entrée du ballon : effet de but (une gerbe, couleur du buteur), son du but,
    ///                         « BUT ! », tableau d'affichage mis à jour ; le filet tremble, le gagnant prend sa pose de
    ///                         célébration et saute deux fois, le perdant se relève en pose de base, le ballon retombe.
    ///   Fin : les deux rappeurs reviennent en pose de base. Le round suivant (StageView.ResetForRound) efface l'effet et
    ///   replace rappeurs et ballon ; Rejouer reconstruit toute la scène.
    /// Les flèches restent cachées pendant toute la séquence (RoundController) ; le tableau des buts reste affiché.
    /// </summary>
    public static class GoalSequence
    {
        public const float ApproachSeconds = 0.4f;
        public const float DribbleSeconds = 0.5f;
        public const float HookSeconds = 0.6f;
        public const float WindUpSeconds = 0.3f;
        public const float WindUpHoldSeconds = 0.2f;
        public const float ShotSeconds = 0.6f;
        public const float CelebrationSeconds = 1.3f;

        /// <summary>Recul du gagnant pendant la préparation du tir, en unités.</summary>
        const float WindUpStepBack = 0.3f;
        /// <summary>Inclinaison du buste vers l'arrière pendant la préparation (degrés).</summary>
        const float WindUpLeanDegrees = 16f;
        /// <summary>Inclinaison vers l'avant au moment de la frappe (degrés).</summary>
        const float KickLeanDegrees = 10f;
        /// <summary>Part de la phase Tir consacrée au mouvement de frappe du gagnant.</summary>
        const float KickPortion = 0.2f;
        /// <summary>Hauteur du sommet de la courbe du ballon au-dessus de la ligne droite, en unités.</summary>
        public const float ShotArcHeight = 1.4f;
        const float CelebrationJumpHeight = 0.6f;

        /// <summary>Couleur de l'effet quand le joueur marque.</summary>
        public static readonly Color PlayerScorerColor = new Color(0.12f, 0.85f, 1f);
        /// <summary>Couleur de l'effet quand l'ordinateur marque.</summary>
        public static readonly Color CpuScorerColor = new Color(1f, 0.4f, 0.13f);

        public static IEnumerator Play(StageView stage, bool playerWins, SfxPlayer sfx, RoundSoundAssets sounds,
            HudView hud, Action onGoal, FinalGoalDirector finalGoal = null, Action<GoalPhase> onPhase = null,
            FinalGoalCinematic cinematic = null)
        {
            ActorRig winner = playerWins ? stage.Player : stage.Cpu;
            ActorRig loser = playerWins ? stage.Cpu : stage.Player;
            GoalView goal = playerWins ? stage.CpuGoal : stage.PlayerGoal;
            Transform ball = stage.Ball;
            float dir = winner.Facing;
            winner.ResetPose();
            loser.ResetPose();

            // 1. Le gagnant va chercher le ballon.
            onPhase?.Invoke(GoalPhase.Approach);
            float startX = winner.Root.position.x;
            float ballX = ball.position.x;
            float approachX = ballX - dir * 0.45f;
            yield return Tween(ApproachSeconds, t =>
            {
                SetX(winner.Root, Mathf.Lerp(startX, approachX, Ease(t)));
                Hop(winner, t, 2);
            });

            // 2. Conduite de balle vers l'adversaire.
            onPhase?.Invoke(GoalPhase.Dribble);
            startX = winner.Root.position.x;
            float dribbleEndX = loser.Root.position.x - dir * 1.4f;
            yield return Tween(DribbleSeconds, t =>
            {
                float x = Mathf.Lerp(startX, dribbleEndX, t);
                SetX(winner.Root, x);
                ball.position = new Vector3(x + dir * 0.45f, StageView.BallRestY, 0f);
                Spin(ball, dir, 720f);
                Hop(winner, t, 3);
            });

            // 3. Crochet : feinte, l'adversaire plonge et tombe, le ballon le contourne.
            onPhase?.Invoke(GoalPhase.Hook);
            hud.ShowCenterMessage("Crochet !", new Color(1f, 0.85f, 0.2f), 0.8f);
            float loserStartX = loser.Root.position.x;
            float passX = loserStartX + dir * 1.3f;
            startX = winner.Root.position.x;
            float ballStartX = ball.position.x;
            yield return Tween(HookSeconds, t =>
            {
                SetX(loser.Root, loserStartX - dir * 0.5f * Ease(Mathf.Clamp01(t * 2f)));
                loser.Visual.localRotation = Quaternion.Euler(0f, 0f, dir * 75f * Mathf.Clamp01((t - 0.2f) / 0.6f));

                float feintX = startX - dir * 0.25f;
                float winnerX = t < 0.25f
                    ? Mathf.Lerp(startX, feintX, t / 0.25f)
                    : Mathf.Lerp(feintX, passX, Ease((t - 0.25f) / 0.75f));
                SetX(winner.Root, winnerX);

                float x = Mathf.Lerp(ballStartX, passX + dir * 0.45f, Ease(t));
                float y = StageView.BallRestY - 0.45f * Mathf.Sin(Mathf.PI * t);
                ball.position = new Vector3(x, y, 0f);
                Spin(ball, dir, 900f);
            });
            winner.Visual.localPosition = Vector3.zero;

            // 4. Préparation du tir : recul d'un pas, buste en arrière et jambe armée, puis courte pause.
            onPhase?.Invoke(GoalPhase.WindUp);
            startX = winner.Root.position.x;
            float windUpX = startX - dir * WindUpStepBack;
            yield return Tween(WindUpSeconds, t =>
            {
                float e = Ease(t);
                SetX(winner.Root, Mathf.Lerp(startX, windUpX, e));
                winner.Visual.localRotation = Quaternion.Euler(0f, 0f, dir * WindUpLeanDegrees * e);
                winner.Visual.localScale = new Vector3(winner.VisualScaleX * (1f + 0.06f * e), 1f - 0.06f * e, 1f);
            });
            yield return Tween(WindUpHoldSeconds, _ => { });

            // 5. Tir : frappe, puis le ballon file en courbe jusqu'au fond de la cage.
            onPhase?.Invoke(GoalPhase.Shot);
            if (cinematic != null)
            {
                // Le chargement a commencé au début de la fin du round ; au pire on attend ici la fin du délai.
                yield return cinematic.WaitForLoad();
                if (cinematic.Ready)
                {
                    yield return PlayCinematic(stage, winner, loser, goal, sfx, sounds, onGoal, onPhase, cinematic);
                    yield break;
                }
            }
            sfx.Play(sounds.ballKick);
            // But qui termine le match : ralenti et caméra qui suit le ballon jusqu'au filet.
            finalGoal?.BeginShot(ball);
            float kickFromX = winner.Root.position.x;
            float kickToX = kickFromX + dir * WindUpStepBack;
            Vector3 from = ball.position;
            Vector3 to = goal.Target.position;
            // Point de contrôle à mi-chemin, deux fois plus haut que le sommet voulu (propriété de la Bézier quadratique).
            Vector3 control = (from + to) * 0.5f + Vector3.up * (ShotArcHeight * 2f);
            yield return Tween(ShotSeconds, t =>
            {
                float kick = Mathf.Clamp01(t / KickPortion);
                SetX(winner.Root, Mathf.Lerp(kickFromX, kickToX, Ease(kick)));
                float lean = t < KickPortion
                    ? Mathf.Lerp(WindUpLeanDegrees, -KickLeanDegrees, kick)
                    : Mathf.Lerp(-KickLeanDegrees, 0f, (t - KickPortion) / (1f - KickPortion));
                winner.Visual.localRotation = Quaternion.Euler(0f, 0f, dir * lean);
                float squash = 0.06f * (1f - kick);
                winner.Visual.localScale = new Vector3(winner.VisualScaleX * (1f + squash), 1f - squash, 1f);

                ball.position = Bezier(from, control, to, t);
                Spin(ball, dir, 900f);
            });

            // 6. But : effet dans la cage (une seule gerbe), tableau mis à jour, célébration du gagnant.
            onPhase?.Invoke(GoalPhase.Celebration);
            sfx.Play(sounds.goal);
            Color scorerColor = playerWins ? PlayerScorerColor : CpuScorerColor;
            stage.GoalEffect?.Play(to, scorerColor);
            if (finalGoal != null) finalGoal.OnGoal(to, scorerColor);
            else hud.ShowBanner("BUT !", Color.white);
            onGoal?.Invoke();

            winner.Visual.localRotation = Quaternion.identity;
            winner.Visual.localScale = new Vector3(winner.VisualScaleX, 1f, 1f);
            if (winner.Poses != null) winner.Poses.ShowCelebrationPose();
            if (loser.Poses != null) loser.Poses.ShowBasePose();

            Vector3 goalScale = goal.Root.localScale;
            Vector3 winnerPosition = winner.Root.position;
            float loserFall = loser.Visual.localEulerAngles.z;
            // Le ballon retombe sur le sol du but (enfant « Sol » du prefab, sinon la ligne des pieds).
            Vector3 ballRest = new Vector3(to.x, goal.Floor.position.y + StageView.BallRadius, 0f);
            yield return Tween(CelebrationSeconds, t =>
            {
                float shake = Mathf.Sin(t * 40f) * (1f - t) * 0.08f;
                goal.Root.localScale = new Vector3(goalScale.x * (1f + shake), goalScale.y * (1f - shake), 1f);
                winner.Root.position = winnerPosition + Vector3.up * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * CelebrationJumpHeight;
                ball.position = Vector3.Lerp(to, ballRest, Ease(Mathf.Clamp01(t * 2f)));
                // Le perdant se relève vite, puis reste debout en pose de base.
                loser.Visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(loserFall, 0f, Ease(Mathf.Clamp01(t / 0.35f))));
            });
            goal.Root.localScale = goalScale;
            winner.Root.position = winnerPosition;
            winner.ResetPose();
            loser.ResetPose();
            onPhase?.Invoke(GoalPhase.None);
        }

        /// <summary>But final en cinématique : pas de ralenti, de flash, de « BUT ! » ni de confettis.</summary>
        static IEnumerator PlayCinematic(StageView stage, ActorRig winner, ActorRig loser, GoalView goal, SfxPlayer sfx,
            RoundSoundAssets sounds, Action onGoal, Action<GoalPhase> onPhase, FinalGoalCinematic cinematic)
        {
            onPhase?.Invoke(GoalPhase.Cinematic);
            // Derrière la vidéo, la scène prend son état de fin : ballon au fond de la cage, rappeurs en pose de base.
            Vector3 to = goal.Target.position;
            stage.Ball.position = new Vector3(to.x, goal.Floor.position.y + StageView.BallRadius, 0f);
            winner.ResetPose();
            loser.ResetPose();
            onGoal?.Invoke();
            yield return cinematic.Play(() => sfx.Play(sounds.ballKick), () => sfx.Play(sounds.goal));
            onPhase?.Invoke(GoalPhase.None);
        }

        static IEnumerator Tween(float duration, Action<float> step)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                step(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            step(1f);
        }

        static float Ease(float t) => t * t * (3f - 2f * t);

        /// <summary>Point d'une courbe de Bézier quadratique (départ, contrôle, arrivée).</summary>
        public static Vector3 Bezier(Vector3 from, Vector3 control, Vector3 to, float t)
        {
            float u = 1f - t;
            return u * u * from + 2f * u * t * control + t * t * to;
        }

        static void SetX(Transform transform, float x)
        {
            Vector3 position = transform.position;
            position.x = x;
            transform.position = position;
        }

        static void Hop(ActorRig actor, float t, int hops) =>
            actor.Visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * Mathf.PI * hops)) * 0.12f, 0f);

        static void Spin(Transform ball, float dir, float degreesPerSecond) =>
            ball.Rotate(0f, 0f, -dir * degreesPerSecond * Time.deltaTime);
    }
}
