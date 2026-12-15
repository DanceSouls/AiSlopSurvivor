using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Cheap procedural animation for a model under an enemy: bob, squash &amp; stretch, sway, spin,
    /// and optionally turning toward the movement or the player (for enemies whose root does not rotate).
    /// </summary>
    public class ModelAnimator : MonoBehaviour
    {
        public enum Facing { None, Movement, Player }

        [Tooltip("Hop height (m, in the parent's scale).")]
        public float bobHeight = 0.03f;
        [Tooltip("Hops per second × 2π.")]
        public float bobSpeed = 8f;
        [Tooltip("Squash & stretch amount (0.05 = ±5%).")]
        public float squash = 0.04f;
        [Tooltip("Side-to-side tilt (degrees).")]
        public float sway;
        [Tooltip("Constant spin around Y (degrees per second).")]
        public float spin;
        public Facing facing = Facing.None;
        public float turnSpeed = 360f;

        Vector3 basePos, baseScale;
        Quaternion baseRot;
        Rigidbody body;
        float phase, spinAngle;
        Quaternion worldFacing = Quaternion.identity;
        bool cached;

        void Awake() => Cache();

        void Cache()
        {
            if (cached) return;
            basePos = transform.localPosition;
            baseScale = transform.localScale;
            baseRot = transform.localRotation;
            body = GetComponentInParent<Rigidbody>();
            cached = true;
        }

        void OnEnable()
        {
            Cache();
            phase = Random.value * 10f;
            worldFacing = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            Vector3 dir = facing != Facing.None ? ToPlayer() : Vector3.zero;
            if (dir.sqrMagnitude > 0.04f) worldFacing = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        Vector3 ToPlayer()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return Vector3.zero;
            Vector3 d = gm.Player.Position - transform.position;
            d.y = 0f;
            return d;
        }

        void LateUpdate()
        {
            float t = Time.time * bobSpeed + phase;
            float s = Mathf.Sin(t);
            transform.localPosition = basePos + Vector3.up * (Mathf.Abs(s) * bobHeight);
            float k = squash * Mathf.Sin(t * 2f);
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + k * 0.5f, 1f - k, 1f + k * 0.5f));

            spinAngle += spin * Time.deltaTime;
            Quaternion wobble = Quaternion.Euler(0f, spinAngle, sway * Mathf.Sin(t * 0.5f));

            if (facing == Facing.None || transform.parent == null)
            {
                transform.localRotation = baseRot * wobble;
                return;
            }

            Vector3 dir = Vector3.zero;
            if (facing == Facing.Movement && body != null)
                dir = body.linearVelocity;
            else if (facing == Facing.Player)
                dir = ToPlayer();
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.04f)
                worldFacing = Quaternion.RotateTowards(worldFacing, Quaternion.LookRotation(dir.normalized, Vector3.up), turnSpeed * Time.deltaTime);
            transform.rotation = worldFacing * wobble;
        }
    }
}
