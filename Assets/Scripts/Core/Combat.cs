using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    public struct DamageInfo
    {
        public int amount;
        public bool crit;
        public Vector3 knockback;
        public Weapon weapon;
        public bool hidePopup;
        public bool useColor;
        public Color color;
    }

    /// <summary>Shared damage rules (GDD 15) and area helpers.</summary>
    public static class Combat
    {
        static readonly List<Enemy> scratch = new List<Enemy>();
        static readonly List<ProjectileBase> projScratch = new List<ProjectileBase>();

        /// <summary>Living enemies whose body touches the circle (XZ plane).</summary>
        public static void EnemiesInRadius(Vector3 center, float radius, List<Enemy> results, Enemy exclude = null)
        {
            results.Clear();
            IReadOnlyList<Enemy> all = EnemyRegistry.Active;
            for (int i = 0; i < all.Count; i++)
            {
                Enemy e = all[i];
                if (e == null || !e.IsAlive || e == exclude) continue;
                Vector3 d = e.transform.position - center;
                d.y = 0f;
                float r = radius + e.radius;
                if (d.sqrMagnitude <= r * r) results.Add(e);
            }
        }

        /// <summary>Main weapon hit: crit, bonuses, on-hit effects, passives, life steal.</summary>
        public static int HitEnemy(Enemy e, Weapon w, float baseDamage, Vector3 dir, float multiplier = 1f, bool allowPassives = true)
        {
            if (e == null || !e.IsAlive || w == null || w.Owner == null) return 0;
            WeaponDefinition def = w.Definition;
            PlayerController owner = w.Owner;
            PlayerStats stats = owner.Stats;

            float mult = multiplier * w.BoostDamageMultiplier;
            if (def.bonusVsTag != EnemyTag.None && e.HasTag(def.bonusVsTag)) mult *= def.bonusVsTagMultiplier;
            if (e.IsMarked) mult *= 1.1f;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Slop.IsZero && owner.Inventory.Has(ItemPassive.HumanityCertificate)) mult *= 1.3f;

            int dmg = stats.ComputeWeaponDamage(baseDamage * mult, def.critChance + w.BonusCritChance, def.critMultiplier, def.type, out bool crit);

            bool executed = false;
            if (def.passive == WeaponPassive.ExecuteLowHp && !e.IsBoss && e.Hp - dmg <= e.MaxHp * 0.1f * w.PassivePower)
            {
                dmg = Mathf.Max(dmg, e.Hp);
                executed = true;
            }

            dir.y = 0f;
            float knock = def.knockback + stats.Get(StatType.Knockback);
            Vector3 enemyPos = e.transform.position;
            e.TakeDamage(new DamageInfo { amount = dmg, crit = crit, knockback = dir.normalized * knock, weapon = w });
            if (executed) DamagePopup.SpawnText(enemyPos, "Effacé", new Color(0.8f, 0.5f, 1f), 0.8f);
            owner.Health.AddLifesteal(dmg);

            float elemental = Mathf.Max(0f, 1f + stats.Get(StatType.ElementalDamage) / 100f);
            if (owner.Inventory.Has(ItemPassive.InvertedWatermark)) e.Mark();
            if (def.slowPercent > 0f) e.ApplySlow(def.slowPercent, def.slowDuration);
            if (def.stunDuration > 0f) e.ApplyStun(def.stunDuration);
            if (def.burnDps > 0f) e.ApplyBurn(def.burnDps * elemental, def.burnDuration, w);

            if (!allowPassives) return dmg;
            float power = w.PassivePower;
            switch (def.passive)
            {
                case WeaponPassive.CritStun:
                    if (crit) e.ApplyStun(1f * power);
                    break;
                case WeaponPassive.CaptchaImmobilize:
                    e.ApplyStun(0.5f * power);
                    if (e.IsAlive) DamagePopup.SpawnText(enemyPos, "Je ne suis pas un robot", new Color(0.6f, 0.8f, 1f), 0.7f);
                    break;
                case WeaponPassive.EmpDisable:
                    if (e.HasTag(EnemyTag.Mechanical)) e.ApplyStun(2f * power);
                    break;
                case WeaponPassive.AxeCleave:
                    if (crit)
                    {
                        EnemiesInRadius(enemyPos + dir.normalized * 1.2f, 1.5f * power, scratch, e);
                        foreach (Enemy other in scratch.ToArray())
                            HitEnemy(other, w, baseDamage, dir, 0.5f, false);
                    }
                    break;
                case WeaponPassive.BurnSpread:
                    EnemiesInRadius(enemyPos, 1.5f * power, scratch, e);
                    foreach (Enemy other in scratch)
                        other.ApplyBurn(def.burnDps * elemental * 0.5f, def.burnDuration, w);
                    break;
            }
            return dmg;
        }

        /// <summary>Damages every enemy around a point (player explosions).</summary>
        public static void Explode(Vector3 pos, float radius, float damage, Weapon w, bool showVisual = true)
        {
            GameManager gm = GameManager.Instance;
            if (showVisual && gm != null && gm.config.explosionPrefab != null)
                PoolManager.Spawn(gm.config.explosionPrefab, pos, Quaternion.identity).Play(radius);
            if (w == null) return;
            EnemiesInRadius(pos, radius, scratch);
            foreach (Enemy e in scratch.ToArray())
            {
                Vector3 dir = e.transform.position - pos;
                HitEnemy(e, w, damage, dir.sqrMagnitude > 0.01f ? dir : Vector3.forward, 1f, false);
            }
        }

        /// <summary>Flat damage around a point, not tied to a weapon (structures, shockwaves).</summary>
        public static void ExplodeFlat(Vector3 pos, float radius, int damage, float stun = 0f, bool showVisual = true)
        {
            GameManager gm = GameManager.Instance;
            if (showVisual && gm != null && gm.config.explosionPrefab != null)
                PoolManager.Spawn(gm.config.explosionPrefab, pos, Quaternion.identity).Play(radius);
            EnemiesInRadius(pos, radius, scratch);
            foreach (Enemy e in scratch.ToArray())
            {
                Vector3 dir = e.transform.position - pos;
                dir.y = 0f;
                e.TakeDamage(new DamageInfo { amount = damage, knockback = dir.normalized * 3f });
                if (stun > 0f) e.ApplyStun(stun);
            }
        }

        /// <summary>Explosion that hurts the player (mutations, bombs, bosses).</summary>
        public static void HostileExplosion(Vector3 pos, float radius, int damage)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.config.hostileExplosionPrefab != null)
                PoolManager.Spawn(gm.config.hostileExplosionPrefab, pos, Quaternion.identity).Play(radius);
            PlayerController p = gm.Player;
            if (p == null) return;
            Vector3 d = p.Position - pos;
            d.y = 0f;
            if (d.magnitude <= radius + p.radius) p.Health.TakeHit(damage, HitSource.Hazard);
        }

        /// <summary>Removes enemy projectiles in a circle. Returns how many.</summary>
        public static int EraseEnemyProjectiles(Vector3 center, float radius)
        {
            projScratch.Clear();
            projScratch.AddRange(ProjectileBase.Active);
            int count = 0;
            foreach (ProjectileBase p in projScratch)
            {
                if (!(p is EnemyProjectile)) continue;
                Vector3 d = p.transform.position - center;
                d.y = 0f;
                if (d.magnitude > radius) continue;
                p.Despawn();
                count++;
            }
            return count;
        }

        /// <summary>Melee hit: thrust (arc = 0, a line of given width) or sweep (arc in degrees).</summary>
        public static int MeleeStrike(Weapon w, Vector3 origin, Vector3 dir, float range, float arc, float width, float damage)
        {
            dir.y = 0f;
            dir.Normalize();
            EnemiesInRadius(origin, range, scratch);
            int hits = 0;
            foreach (Enemy e in scratch.ToArray())
            {
                Vector3 to = e.transform.position - origin;
                to.y = 0f;
                if (arc <= 0f)
                {
                    float along = Vector3.Dot(to, dir);
                    if (along < -e.radius) continue;
                    float lateral = (to - dir * along).magnitude;
                    if (lateral > width * 0.5f + e.radius) continue;
                }
                else
                {
                    float angle = Vector3.Angle(dir, to);
                    if (angle > arc * 0.5f && to.magnitude > e.radius + 0.6f) continue;
                }
                HitEnemy(e, w, damage, to.sqrMagnitude > 0.01f ? to : dir);
                hits++;
            }

            WeaponPassive passive = w.Definition.passive;
            if (passive == WeaponPassive.EraseProjectiles || passive == WeaponPassive.ReflectProjectiles)
            {
                int erased = EraseEnemyProjectiles(origin + dir * range * 0.5f, range * 0.6f * w.PassivePower);
                if (erased > 0)
                    DamagePopup.SpawnText(origin, passive == WeaponPassive.ReflectProjectiles ? "BONG !" : "Effacé !", Color.white, 0.6f);
            }
            return hits;
        }
    }
}
