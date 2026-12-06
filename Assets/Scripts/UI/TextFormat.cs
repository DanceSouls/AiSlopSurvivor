using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Formatted descriptions for weapons, items and stats.</summary>
    public static class TextFormat
    {
        public static string TypeLabel(WeaponType t) => t == WeaponType.Melee ? "Melee" : t == WeaponType.Ranged ? "Ranged" : "Area";

        static string F(float v) => v % 1f == 0f ? v.ToString("0") : v.ToString("0.##");

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public static string Weapon(WeaponDefinition d, int level = 1, Weapon instance = null)
        {
            var sb = new StringBuilder();
            float dmg = d.damage * (1f + 0.3f * (level - 1));
            float range = d.range * (1f + 0.1f * (level - 1));
            sb.Append("Damage: ").Append(F(Mathf.Round(dmg * 10f) / 10f));
            if (d.attack == AttackKind.Aura || d.attack == AttackKind.Cone) sb.Append(" / ").Append(F(d.cooldown)).Append(" s");
            sb.Append("   Crit: ×").Append(F(d.critMultiplier)).Append(" (").Append(F(d.critChance)).Append("%)\n");
            if (d.attack != AttackKind.Aura && d.attack != AttackKind.Cone) sb.Append("Cooldown: ").Append(F(d.cooldown)).Append(" s   ");
            sb.Append("Range: ").Append(F(Mathf.Round(range))).Append('\n');
            if (d.attack == AttackKind.Projectile)
            {
                sb.Append("Projectiles: ").Append(d.projectileCount);
                if (d.pierce > 0) sb.Append("   Pierce: ").Append(d.pierce);
                sb.Append('\n');
            }
            if (d.bounces > 0) sb.Append("Bounces ").Append(d.bounces).Append(" times off arena edges\n");
            if (d.explosionRadius > 0f) sb.Append("Explosion: ").Append(F(d.explosionRadius)).Append(" m\n");
            if (d.areaDuration > 0f) sb.Append("Ground area: ").Append(F(d.areaDuration)).Append(" s\n");
            if (d.slowPercent > 0f) sb.Append("Slows by ").Append(F(d.slowPercent * 100f)).Append("%\n");
            if (d.stunDuration > 0f) sb.Append("Stuns for ").Append(F(d.stunDuration)).Append(" s\n");
            if (d.burnDps > 0f) sb.Append("Burn: ").Append(F(d.burnDps)).Append("/s for ").Append(F(d.burnDuration)).Append(" s\n");
            if (d.bonusVsTag != EnemyTag.None) sb.Append("×").Append(F(d.bonusVsTagMultiplier)).Append(" vs. ").Append(TagLabel(d.bonusVsTag)).Append('\n');
            if (!string.IsNullOrEmpty(d.passiveText))
                sb.Append("<color=#D9B8FF>Passive: ").Append(d.passiveText).Append(level >= 3 ? " (enhanced)" : "").Append("</color>\n");
            if (!string.IsNullOrEmpty(d.description)) sb.Append("<i>").Append(d.description).Append("</i>\n");
            if (instance != null)
            {
                string residues = instance.Boosts.DescribePermanent();
                if (residues.Length > 0) sb.Append("<color=#B48CFF>").Append(residues).Append("</color>\n");
            }
            return sb.ToString().TrimEnd('\n');
        }

        public static string Item(ItemDefinition d)
        {
            var sb = new StringBuilder();
            foreach (StatModifier m in d.modifiers) sb.Append(StatInfo.FormatModifier(m)).Append('\n');
            if (d.structure != StructureKind.None) sb.Append(StructureLabel(d.structure, d.structureCount)).Append('\n');
            if (!string.IsNullOrEmpty(d.passiveText)) sb.Append("<color=#D9B8FF>Passive: ").Append(d.passiveText).Append("</color>\n");
            if (d.limited) sb.Append("<color=#FFB060>Limited</color>\n");
            if (!string.IsNullOrEmpty(d.description)) sb.Append("<i>").Append(d.description).Append("</i>\n");
            return sb.ToString().TrimEnd('\n');
        }

        public static string StructureLabel(StructureKind k, int count)
        {
            switch (k)
            {
                case StructureKind.CaptchaMine: return "Deploy " + count + (count == 1 ? " mine" : " mines") + " per wave";
                case StructureKind.BearTrap: return "Deploy " + count + (count == 1 ? " trap" : " traps") + " per wave";
                case StructureKind.SandbagWall: return "Deploy " + count + (count == 1 ? " wall" : " walls") + " per wave";
                case StructureKind.Turret: return "Deploy " + count + (count == 1 ? " turret" : " turrets") + " per wave";
                default: return "";
            }
        }

        public static string TagLabel(EnemyTag t)
        {
            switch (t)
            {
                case EnemyTag.Mechanical: return "machines";
                case EnemyTag.Armored: return "armored enemies";
                case EnemyTag.Hallucination: return "Hallucinations";
                case EnemyTag.SixFingers: return "Six-Fingered Hands";
                case EnemyTag.Small: return "small enemies";
                default: return t.ToString();
            }
        }

        public static string StatValue(StatType t, float v)
        {
            string s = F(Mathf.Round(v * 10f) / 10f);
            return StatInfo.IsPercent(t) ? s + " %" : s;
        }

        public static string WeaponTitle(WeaponDefinition d, int level) => d.displayName + (level > 1 ? " " + new string('+', level - 1) : "");

        public static string Join(IEnumerable<string> parts, string sep = ", ")
        {
            var list = new List<string>(parts);
            return list.Count == 0 ? "-" : string.Join(sep, list);
        }
    }
}
