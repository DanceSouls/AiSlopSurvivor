using UnityEngine;

namespace Slopocalypse
{
    public enum BoostType { Damage, Projectiles, Explosive, Cooldown, Pierce }

    /// <summary>
    /// Token boosts on one weapon (GDD 5.1): full power during the wave, then a residue
    /// (40 % by default) becomes permanent. Max 3 residues per weapon.
    /// </summary>
    public class WeaponBoosts
    {
        const int Count = 5;
        readonly float[] temporary = new float[Count];
        readonly float[] permanent = new float[Count];

        public int Residues { get; private set; }

        public float Get(BoostType t) => temporary[(int)t] + permanent[(int)t];
        public float GetPermanent(BoostType t) => permanent[(int)t];

        public bool HasTemporary
        {
            get
            {
                foreach (float v in temporary)
                    if (v > 0f) return true;
                return false;
            }
        }

        public void AddTemporary(BoostType t, float value) => temporary[(int)t] += value;

        /// <summary>End of wave: temporary boosts shrink to a permanent residue.</summary>
        public void EndWave(float residueRatio, int maxResidues = 3)
        {
            if (HasTemporary && Residues < maxResidues)
            {
                for (int i = 0; i < Count; i++)
                {
                    // GDD 5.3: explosive shots keep 20 % (half of the usual ratio).
                    float ratio = (BoostType)i == BoostType.Explosive ? residueRatio * 0.5f : residueRatio;
                    float v = temporary[i] * ratio;
                    if ((BoostType)i == BoostType.Projectiles || (BoostType)i == BoostType.Pierce) v = Mathf.Max(temporary[i] > 0f ? 1f : 0f, Mathf.Round(v));
                    permanent[i] += v;
                }
                Residues++;
            }
            for (int i = 0; i < Count; i++) temporary[i] = 0f;
        }

        public static string Describe(BoostType t, float v)
        {
            switch (t)
            {
                case BoostType.Damage: return "+" + v.ToString("0") + " % dégâts";
                case BoostType.Projectiles: return "+" + Mathf.RoundToInt(v) + " projectile(s)";
                case BoostType.Explosive: return v.ToString("0") + " % de tirs explosifs";
                case BoostType.Cooldown: return "−" + v.ToString("0") + " % rechargement";
                default: return "+" + Mathf.RoundToInt(v) + " transpercement";
            }
        }

        public string DescribePermanent()
        {
            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < Count; i++)
                if (permanent[i] > 0.001f) parts.Add(Describe((BoostType)i, permanent[i]));
            return parts.Count == 0 ? "" : "Résidus : " + string.Join(", ", parts);
        }
    }
}
