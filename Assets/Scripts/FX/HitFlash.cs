using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Briefly tints renderers (hit feedback, attack telegraphs) without creating materials.
    /// A persistent tint can also be set (elites, mutations).
    /// </summary>
    public class HitFlash : MonoBehaviour
    {
        public Renderer[] renderers;
        public Color flashColor = Color.white;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        MaterialPropertyBlock block;
        Color[] baseColors;
        Color? tint;
        float timer;
        bool flashing;

        void Awake() => Init();

        void Init()
        {
            if (block != null) return;
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<MeshRenderer>();
            block = new MaterialPropertyBlock();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material m = renderers[i] != null ? renderers[i].sharedMaterial : null;
                baseColors[i] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
            }
        }

        public void Flash(float duration) => Flash(duration, flashColor);

        public void Flash(float duration, Color color)
        {
            Init();
            timer = Mathf.Max(timer, duration);
            flashing = true;
            ApplyAll(color);
        }

        /// <summary>Persistent tint blended with the original color (null = original).</summary>
        public void SetTint(Color? color)
        {
            Init();
            tint = color;
            if (!flashing) Restore();
        }

        void Update()
        {
            if (!flashing) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) Restore();
        }

        void ApplyAll(Color c)
        {
            foreach (Renderer r in renderers) Apply(r, c);
        }

        void Apply(Renderer r, Color c)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(ColorId, c);
            r.SetPropertyBlock(block);
        }

        public void Restore()
        {
            Init();
            timer = 0f;
            flashing = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                if (tint.HasValue) Apply(r, Color.Lerp(baseColors[i], tint.Value, 0.6f));
                else r.SetPropertyBlock(null);
            }
        }
    }
}
