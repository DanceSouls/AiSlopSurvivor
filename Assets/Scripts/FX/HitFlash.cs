using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Briefly tints renderers (hit feedback, attack telegraphs) without creating materials.</summary>
    public class HitFlash : MonoBehaviour
    {
        public Renderer[] renderers;
        public Color flashColor = Color.white;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        MaterialPropertyBlock block;
        float timer;
        bool flashing;

        void Awake()
        {
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<MeshRenderer>();
            block = new MaterialPropertyBlock();
        }

        public void Flash(float duration) => Flash(duration, flashColor);

        public void Flash(float duration, Color color)
        {
            timer = Mathf.Max(timer, duration);
            flashing = true;
            Apply(color);
        }

        void Update()
        {
            if (!flashing) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) Restore();
        }

        void Apply(Color c)
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(ColorId, c);
                r.SetPropertyBlock(block);
            }
        }

        public void Restore()
        {
            timer = 0f;
            flashing = false;
            if (renderers == null) return;
            foreach (Renderer r in renderers)
                if (r != null) r.SetPropertyBlock(null);
        }
    }
}
