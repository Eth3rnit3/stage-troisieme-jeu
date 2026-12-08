using System;
using System.Collections;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Courte animation scriptée de fin de round : le gagnant récupère le ballon, fait un crochet
    /// à son adversaire, tire et marque. Elle ne déplace que des Transform : elle fonctionne avec
    /// les formes provisoires comme avec les futurs visuels. Pour le but qui termine le match,
    /// un <see cref="FinalGoalDirector"/> ajoute ralenti, zoom et célébration.
    /// </summary>
    public static class GoalSequence
    {
        public static IEnumerator Play(StageView stage, bool playerWins, SfxPlayer sfx, RoundSoundAssets sounds,
            HudView hud, Action onGoal, FinalGoalDirector finalGoal = null)
        {
            ActorRig winner = playerWins ? stage.Player : stage.Cpu;
            ActorRig loser = playerWins ? stage.Cpu : stage.Player;
            GoalView goal = playerWins ? stage.CpuGoal : stage.PlayerGoal;
            Transform ball = stage.Ball;
            float dir = winner.Facing;
            winner.ResetPose();
            loser.ResetPose();

            // 1. Le gagnant va chercher le ballon.
            float startX = winner.Root.position.x;
            float ballX = ball.position.x;
            float approachX = ballX - dir * 0.45f;
            yield return Tween(0.4f, t =>
            {
                SetX(winner.Root, Mathf.Lerp(startX, approachX, Ease(t)));
                Hop(winner, t, 2);
            });

            // 2. Conduite de balle vers l'adversaire.
            startX = winner.Root.position.x;
            float dribbleEndX = loser.Root.position.x - dir * 1.4f;
            yield return Tween(0.5f, t =>
            {
                float x = Mathf.Lerp(startX, dribbleEndX, t);
                SetX(winner.Root, x);
                ball.position = new Vector3(x + dir * 0.45f, StageView.BallRestY, 0f);
                Spin(ball, dir, 720f);
                Hop(winner, t, 3);
            });

            // 3. Crochet : feinte, l'adversaire plonge et tombe, le ballon le contourne.
            hud.ShowCenterMessage("Crochet !", new Color(1f, 0.85f, 0.2f), 0.8f);
            float loserStartX = loser.Root.position.x;
            float passX = loserStartX + dir * 1.3f;
            startX = winner.Root.position.x;
            float ballStartX = ball.position.x;
            yield return Tween(0.6f, t =>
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

            // 4. Tir.
            yield return Tween(0.15f, t => winner.Visual.localRotation = Quaternion.Euler(0f, 0f, dir * 12f * t));
            sfx.Play(sounds.ballKick);
            // But qui termine le match : ralenti et caméra qui suit le ballon jusqu'au filet.
            finalGoal?.BeginShot(ball);
            Vector3 from = ball.position;
            Vector3 to = goal.Target.position;
            yield return Tween(0.55f, t =>
            {
                Vector3 position = Vector3.Lerp(from, to, t);
                position.y += Mathf.Sin(Mathf.PI * t) * 1.2f;
                ball.position = position;
                Spin(ball, dir, 900f);
                winner.Visual.localRotation = Quaternion.Euler(0f, 0f, dir * 12f * (1f - t));
            });

            // 5. But : le filet tremble, le tableau change, le gagnant célèbre, le perdant se relève.
            sfx.Play(sounds.goal);
            if (finalGoal != null) finalGoal.OnGoal(to, playerWins ? new Color(0.12f, 0.85f, 1f) : new Color(1f, 0.4f, 0.13f));
            else hud.ShowBanner("BUT !", Color.white);
            onGoal?.Invoke();
            Vector3 goalScale = goal.Root.localScale;
            Vector3 winnerPosition = winner.Root.position;
            // Le ballon retombe sur le sol du but (enfant « Sol » du prefab, sinon la ligne des pieds).
            Vector3 ballRest = new Vector3(to.x, goal.Floor.position.y + StageView.BallRadius, 0f);
            yield return Tween(1.3f, t =>
            {
                float shake = Mathf.Sin(t * 40f) * (1f - t) * 0.08f;
                goal.Root.localScale = new Vector3(goalScale.x * (1f + shake), goalScale.y * (1f - shake), 1f);
                winner.Root.position = winnerPosition + Vector3.up * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.6f;
                ball.position = Vector3.Lerp(to, ballRest, Ease(Mathf.Clamp01(t * 2f)));
                loser.Visual.localRotation = Quaternion.Euler(0f, 0f, dir * 75f * (1f - Mathf.Clamp01((t - 0.4f) / 0.5f)));
            });
            goal.Root.localScale = goalScale;
            winner.Root.position = winnerPosition;
            winner.ResetPose();
            loser.ResetPose();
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
