using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Modular stats (GDD 16.1): base value + modifiers, clamped (GDD 15.1).
    /// Formulas from GDD section 15.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        readonly List<StatModifier> modifiers = new List<StatModifier>();
        float[] values;
        bool dirty = true;

        public event Action Changed;
        public IReadOnlyList<StatModifier> Modifiers => modifiers;

        public float Get(StatType type)
        {
            if (dirty) Recompute();
            return values[(int)type];
        }

        /// <summary>Value the stat would have with extra modifiers (shop preview).</summary>
        public float GetWithExtra(StatType type, IEnumerable<StatModifier> extra)
        {
            float v = StatInfo.BaseValue(type);
            foreach (StatModifier m in modifiers)
                if (m.stat == type) v += m.value;
            if (extra != null)
                foreach (StatModifier m in extra)
                    if (m.stat == type) v += m.value;
            return StatInfo.Clamp(type, v);
        }

        public void AddModifier(StatModifier mod)
        {
            modifiers.Add(mod);
            MarkDirty();
        }

        public void AddModifiers(IEnumerable<StatModifier> mods)
        {
            if (mods == null) return;
            modifiers.AddRange(mods);
            MarkDirty();
        }

        public bool RemoveModifier(StatModifier mod)
        {
            bool removed = modifiers.Remove(mod);
            if (removed) MarkDirty();
            return removed;
        }

        void MarkDirty()
        {
            dirty = true;
            Changed?.Invoke();
        }

        void Recompute()
        {
            if (values == null || values.Length != StatInfo.Count) values = new float[StatInfo.Count];
            for (int i = 0; i < values.Length; i++) values[i] = StatInfo.BaseValue((StatType)i);
            foreach (StatModifier m in modifiers) values[(int)m.stat] += m.value;
            for (int i = 0; i < values.Length; i++) values[i] = StatInfo.Clamp((StatType)i, values[i]);
            dirty = false;
        }

        // ---------- Derived values ----------

        public int MaxHpValue => Mathf.Max(1, Mathf.RoundToInt(Get(StatType.MaxHp) * Get(StatType.MaxHpPercent) / 100f));
        public float DamageMultiplier => Get(StatType.Damage) / 100f;
        public float AttackSpeedMultiplier => Get(StatType.AttackSpeed) / 100f;
        public float SpeedMultiplier => Get(StatType.Speed) / 100f;
        public float ProjectileSizeMultiplier => Get(StatType.ProjectileSize) / 100f;
        public int BonusProjectiles => Mathf.RoundToInt(Get(StatType.ProjectileCount));
        public float HealingMultiplier => Mathf.Max(0f, Get(StatType.HealingEfficiency) / 100f);
        public float MoneyMultiplier => Mathf.Max(0f, 1f + Get(StatType.MoneyGain) / 100f);

        /// <summary>Final cooldown = weapon cooldown ÷ attack speed (cap: 1 attack / 0.05 s).</summary>
        public float ComputeCooldown(float weaponCooldown) => Mathf.Max(0.05f, weaponCooldown / AttackSpeedMultiplier);

        /// <summary>Final damage = weapon damage × global damage % × crit multiplier.</summary>
        public int ComputeWeaponDamage(float weaponDamage, float weaponCritChance, float weaponCritMultiplier, WeaponType type, out bool crit)
        {
            float chance = Mathf.Clamp(Get(StatType.CritChance) + weaponCritChance, 0f, 100f);
            crit = UnityEngine.Random.value * 100f < chance;
            float percent = Get(StatType.Damage);
            if (type == WeaponType.Melee) percent += Get(StatType.MeleeDamage);
            else if (type == WeaponType.Ranged) percent += Get(StatType.RangedDamage);
            float dmg = weaponDamage * Mathf.Max(0.05f, percent / 100f);
            if (crit) dmg *= weaponCritMultiplier + Get(StatType.CritDamage) / 100f;
            return Mathf.Max(1, Mathf.RoundToInt(dmg));
        }

        /// <summary>Armor formula (GDD 15): positive divides, negative amplifies.</summary>
        public int ComputeDamageTaken(int rawDamage)
        {
            float armor = Get(StatType.Armor);
            float dmg = armor >= 0f
                ? rawDamage / (1f + armor / 15f)
                : rawDamage * (2f - 1f / (1f - armor / 15f));
            return Mathf.Max(1, Mathf.RoundToInt(dmg));
        }

        public bool RollDodge() => UnityEngine.Random.value * 100f < Get(StatType.Dodge);

        /// <summary>1 HP every 5 ÷ (1 + (regen − 1) ÷ 2.25) s, min 0.2 s. Infinity when regen ≤ 0.</summary>
        public float RegenInterval
        {
            get
            {
                float regen = Get(StatType.HpRegen);
                if (regen <= 0f) return float.PositiveInfinity;
                return Mathf.Max(0.2f, 5f / (1f + (regen - 1f) / 2.25f));
            }
        }
    }
}
