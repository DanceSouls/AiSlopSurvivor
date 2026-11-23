using System.Text;
using UnityEngine;

namespace Slopocalypse
{
    public enum SlopEffect { EnemyHp, EnemySpeed, EnemyDamage, RangedFireRate, ExtraElites, ArmoredChance, ExtraDecoys }

    /// <summary>
    /// "Niveau de Slop" (GDD 5): enemy power added by Token backlashes.
    /// Full power during the wave, then 40 % stays permanently (capped).
    /// </summary>
    public class SlopLevel
    {
        static readonly int Count = System.Enum.GetValues(typeof(SlopEffect)).Length;
        static readonly float[] PermanentCaps = { 60f, 40f, 40f, 60f, 4f, 50f, 6f };

        readonly float[] temporary = new float[Count];
        readonly float[] permanent = new float[Count];

        public float residueRatio = 0.4f;

        public float Get(SlopEffect e) => temporary[(int)e] + permanent[(int)e];

        public bool IsZero
        {
            get
            {
                for (int i = 0; i < Count; i++)
                    if (temporary[i] > 0.001f || permanent[i] > 0.001f) return false;
                return true;
            }
        }

        public void AddTemporary(SlopEffect e, float value) => temporary[(int)e] += value;

        public void EndWave()
        {
            for (int i = 0; i < Count; i++)
            {
                permanent[i] = Mathf.Min(PermanentCaps[i], permanent[i] + temporary[i] * residueRatio);
                temporary[i] = 0f;
            }
        }

        public float HpMultiplier => 1f + Get(SlopEffect.EnemyHp) / 100f;
        public float SpeedMultiplier => 1f + Get(SlopEffect.EnemySpeed) / 100f;
        public float DamageMultiplier => 1f + Get(SlopEffect.EnemyDamage) / 100f;
        public float FireRateMultiplier => 1f + Get(SlopEffect.RangedFireRate) / 100f;

        /// <summary>A single number for the HUD and mutation chances.</summary>
        public float Score => Get(SlopEffect.EnemyHp) + Get(SlopEffect.EnemySpeed) + Get(SlopEffect.EnemyDamage) +
                              Get(SlopEffect.RangedFireRate) * 0.5f + Get(SlopEffect.ArmoredChance) * 0.5f +
                              Get(SlopEffect.ExtraElites) * 8f + Get(SlopEffect.ExtraDecoys) * 4f;

        public static string Label(SlopEffect e)
        {
            switch (e)
            {
                case SlopEffect.EnemyHp: return "PV ennemis";
                case SlopEffect.EnemySpeed: return "Vitesse ennemis";
                case SlopEffect.EnemyDamage: return "Dégâts ennemis";
                case SlopEffect.RangedFireRate: return "Cadence ennemis à distance";
                case SlopEffect.ExtraElites: return "Élites en plus";
                case SlopEffect.ArmoredChance: return "Ennemis Surentraînés";
                default: return "Hallucinations en plus";
            }
        }

        public static bool IsPercent(SlopEffect e) => e != SlopEffect.ExtraElites && e != SlopEffect.ExtraDecoys;

        public static string Format(SlopEffect e, float value)
        {
            string v = IsPercent(e) ? "+" + value.ToString("0") + " %" : "+" + value.ToString("0.#");
            return Label(e) + " " + v;
        }

        public string Describe()
        {
            if (IsZero) return "Niveau de Slop : 0";
            var sb = new StringBuilder("Niveau de Slop : ");
            bool first = true;
            for (int i = 0; i < Count; i++)
            {
                float v = Get((SlopEffect)i);
                if (v <= 0.001f) continue;
                if (!first) sb.Append(" · ");
                sb.Append(Format((SlopEffect)i, v));
                first = false;
            }
            return sb.ToString();
        }
    }
}
