using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Garde tout le terrain (buts compris) visible, quel que soit le format de l'écran.
    /// Une séquence peut prendre la main temporairement (zoom, centre, secousse) avec <see cref="SetFocus"/> ;
    /// <see cref="ClearFocus"/> rend le cadrage normal exact.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFitter : MonoBehaviour
    {
        public static readonly Vector3 HomePosition = new Vector3(0f, 0f, -10f);

        [SerializeField] float minHalfWidth = 8.6f;
        [SerializeField] float minHalfHeight = 5f;

        Camera cam;
        Vector2 focusCenter;
        float focusSize;
        float focusWeight;
        Vector2 shakeOffset;

        /// <summary>Vrai tant qu'une séquence contrôle la caméra.</summary>
        public bool HasFocus { get; private set; }

        /// <summary>Demi-hauteur du cadrage normal pour l'écran actuel.</summary>
        public float NormalSize => cam != null && cam.aspect > 0f ? Mathf.Max(minHalfHeight, minHalfWidth / cam.aspect) : minHalfHeight;

        public float Aspect => cam != null && cam.aspect > 0f ? cam.aspect : 16f / 9f;

        void Awake() => cam = GetComponent<Camera>();

        /// <summary>Mélange le cadrage normal (weight 0) et le cadrage demandé (weight 1).</summary>
        public void SetFocus(Vector2 center, float size, float weight, Vector2 shake)
        {
            HasFocus = true;
            focusCenter = center;
            focusSize = size;
            focusWeight = Mathf.Clamp01(weight);
            shakeOffset = shake;
            Apply();
        }

        public void ClearFocus()
        {
            HasFocus = false;
            focusWeight = 0f;
            shakeOffset = Vector2.zero;
            Apply();
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            if (cam == null || cam.aspect <= 0f) return;
            cam.orthographic = true;
            float normal = NormalSize;
            if (!HasFocus)
            {
                cam.orthographicSize = normal;
                transform.position = HomePosition;
                return;
            }
            cam.orthographicSize = Mathf.Lerp(normal, focusSize, focusWeight);
            Vector2 center = Vector2.Lerp(Vector2.zero, focusCenter, focusWeight) + shakeOffset;
            transform.position = new Vector3(center.x, center.y, HomePosition.z);
        }
    }
}
