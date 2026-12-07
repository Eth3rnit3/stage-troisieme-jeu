using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Garde tout le terrain (buts compris) visible, quel que soit le format de l'écran.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFitter : MonoBehaviour
    {
        [SerializeField] float minHalfWidth = 8.6f;
        [SerializeField] float minHalfHeight = 5f;

        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (cam == null || cam.aspect <= 0f) return;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(minHalfHeight, minHalfWidth / cam.aspect);
        }
    }
}
