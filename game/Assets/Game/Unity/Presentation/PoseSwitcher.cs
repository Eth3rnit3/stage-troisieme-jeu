using System;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Change le sprite d'un rappeur : pose de base, une pose tirée au hasard (à chaque « Parfait »),
    /// ou une pose de réussite après un QTE réussi (alternance A, B, A…, puis retour automatique à la pose de base),
    /// ou une pose de célébration tenue pendant la célébration d'un but.
    /// À placer sur le GameObject qui porte le SpriteRenderer du prefab ; le Flip X du SpriteRenderer est conservé.
    /// Pur affichage : aucune règle de jeu ici. Conventions des poses : voir doc/ASSETS.md.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PoseSwitcher : MonoBehaviour
    {
        /// <summary>Durée (s) du retour du « punch » d'échelle à la taille normale.</summary>
        const float PunchSettleSeconds = 0.15f;

        [Serializable]
        public struct Pose
        {
            [Tooltip("Sprite de la pose : pivot en bas au centre (sous les pieds), même sens du regard que la pose de base.")]
            public Sprite sprite;

            [Tooltip("Décalage vertical en unités (ex. 0,3 pour une pose sautée qui doit décoller du sol). 0 = pieds au sol.")]
            public float lift;
        }

        [Tooltip("Pose affichée hors des « Parfait » (début de tour, crochet, tir, but). Vide = sprite actuel du SpriteRenderer.")]
        [SerializeField] Sprite basePose;

        [Tooltip("Poses tirées au hasard à chaque « Parfait ». Les cases vides sont ignorées.")]
        [SerializeField] Pose[] poses = Array.Empty<Pose>();

        [Header("Pose de réussite (QTE)")]
        [Tooltip("Première pose de réussite, affichée après un QTE réussi. Les QTE réussis alternent A, B, A… Vide = on utilise l'autre ; les deux vides = pas de réaction.")]
        [SerializeField] Pose successPoseA;

        [Tooltip("Seconde pose de réussite, affichée au QTE réussi suivant (alternance avec A).")]
        [SerializeField] Pose successPoseB;

        [Tooltip("Durée d'affichage de la pose de réussite, en secondes de temps réel (le ralenti du but ne la rallonge pas). Ensuite, retour à la pose de base.")]
        [SerializeField, Min(0.05f)] float successPoseDuration = 2.0f;

        [Tooltip("Grossissement à l'apparition de la pose de réussite (1 = aucun effet, 1,15 = +15 %). Revient à la taille normale en 0,15 s.")]
        [SerializeField, Min(1f)] float successPunchScale = 1.15f;

        SpriteRenderer spriteRenderer;
        Vector3 baseLocalPosition;
        Vector3 baseLocalScale;
        int currentPose = -1;
        int currentSuccessPose = -1;
        int nextSuccessPose;
        float successStartTime;
        bool celebrating;

        public Sprite BasePose { get { EnsureInitialized(); return basePose; } }
        public Sprite CurrentSprite { get { EnsureInitialized(); return spriteRenderer.sprite; } }
        /// <summary>Index dans <see cref="Poses"/> de la pose affichée, -1 pour la pose de base ou une pose de réussite.</summary>
        public int CurrentPoseIndex => currentPose;
        public int PoseCount => poses.Length;
        public Sprite PoseSprite(int index) => poses[index].sprite;
        public bool IsShowingBasePose => currentPose < 0 && currentSuccessPose < 0 && !celebrating;

        /// <summary>Vrai pendant la célébration d'un but (<see cref="ShowCelebrationPose"/>), jusqu'au retour à la pose de base.</summary>
        public bool IsCelebrating => celebrating;

        /// <summary>Vrai pendant la réaction à un QTE réussi.</summary>
        public bool IsShowingSuccessPose => currentSuccessPose >= 0;
        /// <summary>0 (A) ou 1 (B) pendant la réaction, -1 sinon.</summary>
        public int CurrentSuccessPoseIndex => currentSuccessPose;
        public bool HasSuccessPoses => successPoseA.sprite != null || successPoseB.sprite != null;
        public Sprite SuccessPoseSprite(int index) => SuccessPose(index).sprite;
        public float SuccessPoseDuration => successPoseDuration;

        void Awake() => EnsureInitialized();

        void EnsureInitialized()
        {
            if (spriteRenderer != null) return;
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (basePose == null) basePose = spriteRenderer.sprite;
            baseLocalPosition = transform.localPosition;
            baseLocalScale = transform.localScale;
        }

        /// <summary>Temps réel : le ralenti du but décisif (Time.timeScale) n'allonge pas la réaction.</summary>
        void Update()
        {
            if (currentSuccessPose < 0) return;
            float elapsed = Time.unscaledTime - successStartTime;
            if (elapsed >= successPoseDuration)
            {
                ShowBasePose();
                return;
            }
            float settle = Mathf.Clamp01(elapsed / PunchSettleSeconds);
            transform.localScale = baseLocalScale * Mathf.Lerp(successPunchScale, 1f, settle);
        }

        /// <summary>
        /// Affiche une pose au hasard, différente de la pose actuelle quand c'est possible.
        /// Sans effet pendant une pose de réussite : un « Parfait » ne l'écrase pas.
        /// </summary>
        public void ShowRandomPose()
        {
            EnsureInitialized();
            if (IsShowingSuccessPose) return;
            int candidates = 0;
            for (int i = 0; i < poses.Length; i++)
                if (i != currentPose && poses[i].sprite != null) candidates++;
            if (candidates == 0) return;

            int pick = UnityEngine.Random.Range(0, candidates);
            for (int i = 0; i < poses.Length; i++)
            {
                if (i == currentPose || poses[i].sprite == null) continue;
                if (pick-- == 0)
                {
                    Apply(i, poses[i].sprite, poses[i].lift);
                    return;
                }
            }
        }

        /// <summary>
        /// Réaction à un QTE réussi : pose A, puis B au QTE réussi suivant, et ainsi de suite ;
        /// retour à la pose de base après <see cref="SuccessPoseDuration"/>. Sans sprite de réussite, ne fait rien.
        /// </summary>
        public void ShowSuccessPose()
        {
            EnsureInitialized();
            int index = nextSuccessPose;
            if (SuccessPose(index).sprite == null) index = 1 - index;
            Pose pose = SuccessPose(index);
            if (pose.sprite == null) return;

            nextSuccessPose = 1 - index;
            Apply(-1, pose.sprite, pose.lift);
            currentSuccessPose = index;
            successStartTime = Time.unscaledTime;
            transform.localScale = baseLocalScale * successPunchScale;
        }

        /// <summary>
        /// Célébration d'un but : pose de réussite A (B si A est vide), tenue jusqu'au prochain <see cref="ShowBasePose"/>
        /// (fin de la séquence du but, round suivant, Rejouer). Ne change pas l'alternance A / B des QTE.
        /// Retourne false, sans rien changer, si aucune pose de réussite n'est assignée.
        /// </summary>
        public bool ShowCelebrationPose()
        {
            EnsureInitialized();
            Pose pose = successPoseA.sprite != null ? successPoseA : successPoseB;
            if (pose.sprite == null) return false;
            Apply(-1, pose.sprite, pose.lift);
            celebrating = true;
            return true;
        }

        /// <summary>Revient à la pose de base, pieds au sol, et annule une réaction au QTE ou une célébration en cours.</summary>
        public void ShowBasePose()
        {
            EnsureInitialized();
            Apply(-1, basePose, 0f);
        }

        Pose SuccessPose(int index) => index == 0 ? successPoseA : successPoseB;

        void Apply(int index, Sprite sprite, float lift)
        {
            currentPose = index;
            currentSuccessPose = -1;
            celebrating = false;
            spriteRenderer.sprite = sprite;
            transform.localPosition = baseLocalPosition + new Vector3(0f, lift, 0f);
            transform.localScale = baseLocalScale;
        }
    }
}
