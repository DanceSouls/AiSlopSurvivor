using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Briefly tints renderers (hit feedback, attack telegraphs) without creating materials.
    /// A persistent tint can also be set (elites, mutations). Multi-material models are tinted per material,
    /// so they keep their details.
    /// </summary>
    public class HitFlash : MonoBehaviour
    {
        public Renderer[] renderers;
        public Color flashColor = Color.white;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        MaterialPropertyBlock block;
        Color[][] baseColors;
        Color? tint;
        float timer;
        bool flashing;

        void Awake() => Init();

        void Init()
        {
            if (block != null) return;
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<MeshRenderer>();
            block = new MaterialPropertyBlock();
            baseColors = new Color[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i] != null ? renderers[i].sharedMaterials : new Material[0];
                baseColors[i] = new Color[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                    baseColors[i][m] = mats[m] != null && mats[m].HasProperty(BaseColorId) ? mats[m].GetColor(BaseColorId) : Color.white;
            }
        }

        /// <summary>Uses other renderers (the player's model is swapped at spawn).</summary>
        public void SetRenderers(Renderer[] newRenderers)
        {
            if (block != null) Restore();
            renderers = newRenderers;
            block = null;
            Init();
            Restore();
        }

        public void Flash(float duration) => Flash(duration, flashColor);

        public void Flash(float duration, Color color)
        {
            Init();
            timer = Mathf.Max(timer, duration);
            flashing = true;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                int count = baseColors[i].Length;
                if (count <= 1) Apply(r, -1, color);
                else
                    for (int m = 0; m < count; m++) Apply(r, m, color);
            }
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

        void Apply(Renderer r, int materialIndex, Color c)
        {
            block.Clear();
            block.SetColor(BaseColorId, c);
            block.SetColor(ColorId, c);
            if (materialIndex < 0) r.SetPropertyBlock(block);
            else r.SetPropertyBlock(block, materialIndex);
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
                int count = baseColors[i].Length;
                if (count <= 1)
                {
                    if (tint.HasValue) Apply(r, -1, Color.Lerp(count == 1 ? baseColors[i][0] : Color.white, tint.Value, 0.6f));
                    else r.SetPropertyBlock(null);
                    continue;
                }
                for (int m = 0; m < count; m++)
                {
                    if (tint.HasValue) Apply(r, m, Color.Lerp(baseColors[i][m], tint.Value, 0.6f));
                    else r.SetPropertyBlock(null, m);
                }
            }
        }
    }
}
