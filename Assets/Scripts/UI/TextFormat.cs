using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>French descriptions for weapons, items and stats.</summary>
    public static class TextFormat
    {
        public static string TypeLabel(WeaponType t) => t == WeaponType.Melee ? "Mêlée" : t == WeaponType.Ranged ? "Distance" : "Zone";

        static string F(float v) => v % 1f == 0f ? v.ToString("0") : v.ToString("0.##");

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public static string Weapon(WeaponDefinition d, int level = 1, Weapon instance = null)
        {
            var sb = new StringBuilder();
            float dmg = d.damage * (1f + 0.3f * (level - 1));
            float range = d.range * (1f + 0.1f * (level - 1));
            sb.Append("Dégâts : ").Append(F(Mathf.Round(dmg * 10f) / 10f));
            if (d.attack == AttackKind.Aura || d.attack == AttackKind.Cone) sb.Append(" / ").Append(F(d.cooldown)).Append(" s");
            sb.Append("   Crit : ×").Append(F(d.critMultiplier)).Append(" (").Append(F(d.critChance)).Append(" %)\n");
            if (d.attack != AttackKind.Aura && d.attack != AttackKind.Cone) sb.Append("Rechargement : ").Append(F(d.cooldown)).Append(" s   ");
            sb.Append("Portée : ").Append(F(Mathf.Round(range))).Append('\n');
            if (d.attack == AttackKind.Projectile)
            {
                sb.Append("Projectiles : ").Append(d.projectileCount);
                if (d.pierce > 0) sb.Append("   Transpercement : ").Append(d.pierce);
                sb.Append('\n');
            }
            if (d.bounces > 0) sb.Append("Rebondit ").Append(d.bounces).Append(" fois sur les bords\n");
            if (d.explosionRadius > 0f) sb.Append("Explosion : ").Append(F(d.explosionRadius)).Append(" m\n");
            if (d.areaDuration > 0f) sb.Append("Zone au sol : ").Append(F(d.areaDuration)).Append(" s\n");
            if (d.slowPercent > 0f) sb.Append("Ralentit de ").Append(F(d.slowPercent * 100f)).Append(" %\n");
            if (d.stunDuration > 0f) sb.Append("Étourdit ").Append(F(d.stunDuration)).Append(" s\n");
            if (d.burnDps > 0f) sb.Append("Brûlure : ").Append(F(d.burnDps)).Append("/s pendant ").Append(F(d.burnDuration)).Append(" s\n");
            if (d.bonusVsTag != EnemyTag.None) sb.Append("×").Append(F(d.bonusVsTagMultiplier)).Append(" contre ").Append(TagLabel(d.bonusVsTag)).Append('\n');
            if (!string.IsNullOrEmpty(d.passiveText))
                sb.Append("<color=#D9B8FF>Passif : ").Append(d.passiveText).Append(level >= 3 ? " (renforcé)" : "").Append("</color>\n");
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
            if (!string.IsNullOrEmpty(d.passiveText)) sb.Append("<color=#D9B8FF>Passif : ").Append(d.passiveText).Append("</color>\n");
            if (d.limited) sb.Append("<color=#FFB060>Limité</color>\n");
            if (!string.IsNullOrEmpty(d.description)) sb.Append("<i>").Append(d.description).Append("</i>\n");
            return sb.ToString().TrimEnd('\n');
        }

        public static string StructureLabel(StructureKind k, int count)
        {
            switch (k)
            {
                case StructureKind.CaptchaMine: return "Pose " + count + " mine(s) par vague";
                case StructureKind.BearTrap: return "Pose " + count + " piège(s) par vague";
                case StructureKind.SandbagWall: return "Pose " + count + " mur(s) par vague";
                case StructureKind.Turret: return "Pose " + count + " tourelle(s) par vague";
                default: return "";
            }
        }

        public static string TagLabel(EnemyTag t)
        {
            switch (t)
            {
                case EnemyTag.Mechanical: return "les machines";
                case EnemyTag.Armored: return "les blindés";
                case EnemyTag.Hallucination: return "les Hallucinations";
                case EnemyTag.SixFingers: return "les Mains à Six Doigts";
                case EnemyTag.Small: return "les petits ennemis";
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
