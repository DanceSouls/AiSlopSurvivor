using System;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>All player stats from GDD section 4 (4.1 + recommended 4.2).</summary>
    public enum StatType
    {
        MaxHp,
        HpRegen,
        LifeSteal,
        Damage,
        AttackSpeed,
        CritChance,
        CritDamage,
        Engineering,
        Range,
        Armor,
        Dodge,
        Speed,
        Luck,
        MoneyGain,
        ProjectileCount,
        ProjectileSize,
        Knockback,
        PickupRange,
        TokenCapacity,
        Pierce,
        MaxHpPercent,
        MeleeDamage,
        RangedDamage,
        ElementalDamage,
        ShopDiscount,
        SlopResistance,
        HealingEfficiency,
        TokenGain,
    }

    /// <summary>A flat additive change to one stat (items, characters, Token residues...).</summary>
    [Serializable]
    public struct StatModifier
    {
        public StatType stat;
        public float value;

        public StatModifier(StatType stat, float value)
        {
            this.stat = stat;
            this.value = value;
        }
    }

    public static class StatInfo
    {
        public static readonly int Count = Enum.GetValues(typeof(StatType)).Length;

        /// <summary>Order used by stat panels.</summary>
        public static readonly StatType[] DisplayOrder =
        {
            StatType.MaxHp, StatType.HpRegen, StatType.LifeSteal, StatType.Armor, StatType.Dodge, StatType.Speed,
            StatType.Damage, StatType.MeleeDamage, StatType.RangedDamage, StatType.ElementalDamage,
            StatType.AttackSpeed, StatType.CritChance, StatType.CritDamage, StatType.Range,
            StatType.ProjectileCount, StatType.Pierce, StatType.ProjectileSize, StatType.Knockback,
            StatType.Engineering, StatType.Luck, StatType.MoneyGain, StatType.PickupRange, StatType.ShopDiscount,
            StatType.TokenCapacity, StatType.TokenGain, StatType.SlopResistance, StatType.HealingEfficiency,
        };

        /// <summary>Text like "+8 % Dégâts" for an item modifier.</summary>
        public static string FormatModifier(StatModifier m)
        {
            string sign = m.value >= 0f ? "+" : "−";
            float abs = Mathf.Abs(m.value);
            string num = abs % 1f == 0f ? abs.ToString("0") : abs.ToString("0.#");
            string color = IsGood(m.stat, m.value) ? "#7CFC8A" : "#FF7070";
            return "<color=" + color + ">" + sign + num + (IsPercent(m.stat) ? " %" : "") + " " + Label(m.stat) + "</color>";
        }

        /// <summary>True if this change helps the player.</summary>
        public static bool IsGood(StatType type, float delta) => delta >= 0f;

        /// <summary>Starting values (GDD 4.1). Percent stats start at 100.</summary>
        public static float BaseValue(StatType type)
        {
            switch (type)
            {
                case StatType.MaxHp: return 20f;
                case StatType.Damage:
                case StatType.AttackSpeed:
                case StatType.Speed:
                case StatType.ProjectileSize:
                case StatType.PickupRange:
                case StatType.TokenCapacity:
                case StatType.MaxHpPercent:
                case StatType.HealingEfficiency:
                case StatType.TokenGain:
                    return 100f;
                default: return 0f;
            }
        }

        /// <summary>Floors and caps (GDD 15.1).</summary>
        public static float Clamp(StatType type, float value)
        {
            switch (type)
            {
                case StatType.MaxHp: return Mathf.Max(1f, value);
                case StatType.Dodge: return Mathf.Clamp(value, 0f, 60f);
                case StatType.Speed: return Mathf.Max(40f, value);
                case StatType.AttackSpeed: return Mathf.Max(30f, value);
                case StatType.CritChance: return Mathf.Clamp(value, 0f, 100f);
                case StatType.LifeSteal: return Mathf.Clamp(value, 0f, 50f);
                case StatType.Armor: return Mathf.Max(-30f, value);
                case StatType.ProjectileCount: return Mathf.Max(0f, value);
                case StatType.ProjectileSize: return Mathf.Max(10f, value);
                case StatType.PickupRange: return Mathf.Max(0f, value);
                case StatType.TokenCapacity: return Mathf.Max(0f, value);
                case StatType.Pierce: return Mathf.Max(0f, value);
                case StatType.MaxHpPercent: return Mathf.Max(10f, value);
                case StatType.ShopDiscount: return Mathf.Clamp(value, -100f, 80f);
                case StatType.SlopResistance: return Mathf.Clamp(value, 0f, 90f);
                case StatType.HealingEfficiency: return Mathf.Max(0f, value);
                case StatType.TokenGain: return Mathf.Max(0f, value);
                default: return value;
            }
        }

        public static string Label(StatType type)
        {
            switch (type)
            {
                case StatType.MaxHp: return "PV max";
                case StatType.HpRegen: return "Régénération";
                case StatType.LifeSteal: return "Vol de vie";
                case StatType.Damage: return "Dégâts";
                case StatType.AttackSpeed: return "Vitesse d'attaque";
                case StatType.CritChance: return "Chance de crit";
                case StatType.CritDamage: return "Dégâts critiques";
                case StatType.Engineering: return "Ingénierie";
                case StatType.Range: return "Portée";
                case StatType.Armor: return "Armure";
                case StatType.Dodge: return "Évasion";
                case StatType.Speed: return "Vitesse";
                case StatType.Luck: return "Chance";
                case StatType.MoneyGain: return "Gain de sous";
                case StatType.ProjectileCount: return "Projectiles";
                case StatType.ProjectileSize: return "Taille des projectiles";
                case StatType.Knockback: return "Recul";
                case StatType.PickupRange: return "Portée de ramassage";
                case StatType.TokenCapacity: return "Capacité de Tokens";
                case StatType.Pierce: return "Transpercement";
                case StatType.MaxHpPercent: return "PV max (%)";
                case StatType.MeleeDamage: return "Dégâts de mêlée";
                case StatType.RangedDamage: return "Dégâts à distance";
                case StatType.ElementalDamage: return "Dégâts élémentaires";
                case StatType.ShopDiscount: return "Remise boutique";
                case StatType.SlopResistance: return "Résistance au Slop";
                case StatType.HealingEfficiency: return "Efficacité des soins";
                case StatType.TokenGain: return "Gain de Tokens";
                default: return type.ToString();
            }
        }

        public static bool IsPercent(StatType type)
        {
            switch (type)
            {
                case StatType.LifeSteal:
                case StatType.Damage:
                case StatType.AttackSpeed:
                case StatType.CritChance:
                case StatType.CritDamage:
                case StatType.Dodge:
                case StatType.Speed:
                case StatType.MoneyGain:
                case StatType.ProjectileSize:
                case StatType.PickupRange:
                case StatType.MaxHpPercent:
                case StatType.MeleeDamage:
                case StatType.RangedDamage:
                case StatType.ElementalDamage:
                case StatType.ShopDiscount:
                case StatType.SlopResistance:
                case StatType.HealingEfficiency:
                case StatType.TokenGain:
                    return true;
                default: return false;
            }
        }
    }
}
