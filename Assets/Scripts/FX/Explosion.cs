using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Expanding sphere showing an explosion's radius (visual only; damage is applied by Combat).</summary>
    public class Explosion : MonoBehaviour, IPoolable
    {
        public float lifetime = 0.25f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;
        float radius, elapsed;
        bool flat;

        void Awake()
        {
            meshRenderer = GetComponentInChildren<MeshRenderer>();
            block = new MaterialPropertyBlock();
        }

        public void Play(float r) => Play(r, null);

        /// <summary>flat = thin disc on the ground (big pulses that would otherwise hide the screen).</summary>
        public void Play(float r, Color? color, bool flatDisc = false)
        {
            radius = Mathf.Max(0.1f, r);
            elapsed = 0f;
            flat = flatDisc;
            transform.localScale = Scale(0.3f);
            if (meshRenderer != null)
            {
                if (color.HasValue)
                {
                    block.SetColor(BaseColorId, color.Value);
                    meshRenderer.SetPropertyBlock(block);
                }
                else meshRenderer.SetPropertyBlock(null);
            }
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / lifetime);
            transform.localScale = Scale(Mathf.Lerp(0.3f, 1f, t) * (1f - 0.3f * t * t));
            if (elapsed >= lifetime) PoolManager.Despawn(gameObject);
        }

        Vector3 Scale(float f)
        {
            float d = radius * 2f * f;
            return flat ? new Vector3(d, 0.05f, d) : Vector3.one * d;
        }

        public void OnSpawned() => elapsed = 0f;
        public void OnDespawned() { }
    }
}
