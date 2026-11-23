using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Zones change every 10 waves (GDD 2.3): colors and light obstacles.</summary>
    public class ArenaTheme : MonoBehaviour
    {
        [System.Serializable]
        public struct Zone
        {
            public string name;
            public Color floorColor;
            public Color wallColor;
            public GameObject obstacles;
        }

        public Renderer floor;
        public Renderer[] walls;
        public Zone[] zones;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        int current = -1;

        public void ApplyZone(int index)
        {
            if (zones == null || zones.Length == 0) return;
            index = ((index % zones.Length) + zones.Length) % zones.Length;
            if (index == current) return;
            bool announce = current >= 0;
            current = index;
            if (block == null) block = new MaterialPropertyBlock();

            Zone z = zones[index];
            SetColor(floor, z.floorColor);
            if (walls != null)
                foreach (Renderer w in walls) SetColor(w, z.wallColor);
            for (int i = 0; i < zones.Length; i++)
                if (zones[i].obstacles != null) zones[i].obstacles.SetActive(i == index);
            if (announce) ToastUI.Show("Nouvelle zone : " + z.name, new Color(0.6f, 0.9f, 1f));
        }

        void SetColor(Renderer r, Color c)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }
    }
}
