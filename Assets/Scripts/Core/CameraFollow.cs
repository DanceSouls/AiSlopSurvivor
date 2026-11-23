using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Wide top-down camera that smoothly follows the player.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("Camera position relative to the player.")]
        public Vector3 offset = new Vector3(0f, 22f, -12f);
        public float smoothTime = 0.15f;
        public float fieldOfView = 55f;
        [Tooltip("Optional explicit target. If empty, follows GameManager's player.")]
        public Transform target;

        Vector3 velocity;
        bool snapped;

        void Awake()
        {
            GetComponent<Camera>().fieldOfView = fieldOfView;
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
        }

        void LateUpdate()
        {
            Transform t = target;
            if (t == null && GameManager.Instance != null && GameManager.Instance.Player != null)
                t = GameManager.Instance.Player.transform;
            if (t == null) return;

            Vector3 goal = t.position + offset;
            if (!snapped)
            {
                transform.position = goal;
                snapped = true;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime,
                    Mathf.Infinity, Time.unscaledDeltaTime);
            }
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
        }
    }
}
