using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Zones change every 10 waves (GDD 2.3): each zone has its own décor (floor, obstacles, outside scenery, lights)
    /// and re-colors the shared perimeter walls, the neon strips, the ambient light, the sun and the sky/fog.
    /// </summary>
    public class ArenaTheme : MonoBehaviour
    {
        [System.Serializable]
        public struct Zone
        {
            public string name;
            [Tooltip("Floor, obstacles, outside scenery and lights of this zone. Only the active zone is enabled.")]
            public GameObject root;
            public Color wallColor;
            public Color trimColor;
            [ColorUsage(false, true)] public Color neonColor;
            public Color ambientColor;
            public Color sunColor;
            public float sunIntensity;
            [Tooltip("Camera background and fog color.")]
            public Color skyColor;
        }

        [Header("Shared perimeter (re-colored per zone)")]
        public Renderer[] walls;
        public Renderer[] trims;
        public Renderer[] neons;
        public Light sun;

        public Zone[] zones;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        int current = -1;

        public int CurrentZone => current;

        void Start()
        {
            if (current < 0) ApplyZone(0);
        }

        public void ApplyZone(int index)
        {
            if (zones == null || zones.Length == 0) return;
            index = ((index % zones.Length) + zones.Length) % zones.Length;
            if (index == current) return;
            bool announce = current >= 0;
            current = index;
            if (block == null) block = new MaterialPropertyBlock();

            Zone z = zones[index];
            for (int i = 0; i < zones.Length; i++)
                if (zones[i].root != null) zones[i].root.SetActive(i == index);

            Paint(walls, z.wallColor, null);
            Paint(trims, z.trimColor, null);
            float peak = Mathf.Max(1f, z.neonColor.maxColorComponent);
            Paint(neons, z.neonColor / peak, z.neonColor);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = z.ambientColor;
            RenderSettings.fogColor = z.skyColor;
            if (sun != null)
            {
                sun.color = z.sunColor;
                sun.intensity = z.sunIntensity;
            }
            Camera cam = Camera.main;
            if (cam != null) cam.backgroundColor = z.skyColor;

            if (announce) ToastUI.Show("New area: " + z.name, new Color(0.6f, 0.9f, 1f));
        }

        void Paint(Renderer[] renderers, Color baseColor, Color? emission)
        {
            if (renderers == null) return;
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, baseColor);
                if (emission.HasValue) block.SetColor(EmissionColorId, emission.Value);
                r.SetPropertyBlock(block);
            }
        }
    }
}
