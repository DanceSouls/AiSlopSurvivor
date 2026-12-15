using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// The player's visible body: the selected character's model (CharacterDefinition.model), turned toward
    /// the movement direction, with a small bounce while walking.
    /// </summary>
    public class PlayerModel : MonoBehaviour
    {
        [Tooltip("Holder of the character model (feet at its origin).")]
        public Transform modelRoot;
        public float turnSpeed = 900f;
        [Tooltip("Bounce height while walking (m).")]
        public float bounce = 0.07f;
        [Tooltip("Steps per second × π.")]
        public float stepRate = 11f;

        Rigidbody body;
        Vector3 basePos;
        Quaternion facing = Quaternion.identity;
        float stepPhase, moveBlend;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (modelRoot != null) basePos = modelRoot.localPosition;
        }

        /// <summary>Replaces the model under modelRoot by the character's one (keeps the current one if it has none).</summary>
        public void Apply(CharacterDefinition character)
        {
            if (modelRoot == null || character == null || character.model == null) return;
            for (int i = modelRoot.childCount - 1; i >= 0; i--) Destroy(modelRoot.GetChild(i).gameObject);
            GameObject model = Instantiate(character.model, modelRoot, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;

            HitFlash flash = GetComponent<HitFlash>();
            if (flash != null) flash.SetRenderers(model.GetComponentsInChildren<Renderer>());
        }

        void LateUpdate()
        {
            if (modelRoot == null) return;
            Vector3 v = body != null ? body.linearVelocity : Vector3.zero;
            v.y = 0f;
            bool moving = v.sqrMagnitude > 0.05f && Time.timeScale > 0f;
            if (moving)
            {
                facing = Quaternion.RotateTowards(facing, Quaternion.LookRotation(v.normalized, Vector3.up), turnSpeed * Time.deltaTime);
                stepPhase += Time.deltaTime * stepRate;
            }
            moveBlend = Mathf.MoveTowards(moveBlend, moving ? 1f : 0f, Time.deltaTime * 6f);
            float hop = Mathf.Abs(Mathf.Sin(stepPhase)) * bounce * moveBlend;
            float idle = Mathf.Sin(Time.time * 2.2f) * 0.012f * (1f - moveBlend);
            modelRoot.localPosition = basePos + Vector3.up * (hop + idle);
            float lean = 7f * moveBlend;
            modelRoot.rotation = facing * Quaternion.Euler(lean, 0f, Mathf.Sin(stepPhase) * 4f * moveBlend);
        }
    }
}
