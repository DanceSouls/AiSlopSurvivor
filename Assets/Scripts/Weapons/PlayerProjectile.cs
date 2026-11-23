using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Projectile fired by the player's weapons: crit, pierce, bounce, explosions, passives.</summary>
    public class PlayerProjectile : ProjectileBase
    {
        readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();
        Weapon weapon;
        int pierceLeft;
        int hitCount;
        float damage;
        float explosionRadius;
        float explosiveChance;

        protected override int HitMask => Layers.EnemyMask;

        public void Launch(Weapon source, Vector3 position, Vector3 dir, float damageMultiplier = 1f, int extraPierce = 0,
            bool forceExplosive = false, float speedMultiplier = 1f, float rangeOverride = 0f)
        {
            weapon = source;
            WeaponDefinition def = source.Definition;
            GameConfig cfg = GameManager.Instance.config;
            damage = source.BaseDamage * damageMultiplier;
            pierceLeft = def.pierce + extraPierce;
            hitCount = 0;
            explosionRadius = def.explosionRadius;
            explosiveChance = forceExplosive ? 1f : source.Boosts.Get(BoostType.Explosive) / 100f;
            alreadyHit.Clear();
            float range = rangeOverride > 0f ? rangeOverride : source.RangeMeters + 0.5f;
            if (def.bounces > 0) range *= 1f + 0.5f * def.bounces;
            Begin(position, dir, cfg.ToMeters(def.projectileSpeed) * speedMultiplier, range, source.Owner.Stats.ProjectileSizeMultiplier);
            bouncesLeft = def.bounces;
        }

        protected override void OnBounce() => alreadyHit.Clear();

        protected override bool OnHit(Collider other)
        {
            Enemy enemy = other.GetComponentInParent<Enemy>();
            if (enemy == null || !enemy.IsAlive || alreadyHit.Contains(enemy) || weapon == null || weapon.Owner == null) return true;
            alreadyHit.Add(enemy);
            WeaponDefinition def = weapon.Definition;
            Vector3 pos = enemy.transform.position;
            float size = weapon.Owner.Stats.ProjectileSizeMultiplier;

            // Rockets explode on the first hit.
            if (explosionRadius > 0f)
            {
                Combat.Explode(pos, explosionRadius * size, damage, weapon);
                if (def.passive == WeaponPassive.SubMunitions)
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 o = Quaternion.Euler(0f, 90f * i + 45f, 0f) * Vector3.forward * explosionRadius;
                        Combat.Explode(pos + o, 1.2f * size * weapon.PassivePower, damage * 0.3f, weapon);
                    }
                return false;
            }

            float mult = 1f;
            if (def.passive == WeaponPassive.SniperPierceBonus) mult += 0.1f * hitCount * weapon.PassivePower;
            mult += 0.05f * hitCount * weapon.Owner.Inventory.Count(ItemPassive.PiercingAmmo);
            Combat.HitEnemy(enemy, weapon, damage, direction, mult);
            hitCount++;

            if (explosiveChance > 0f && Random.value < explosiveChance)
                Combat.Explode(pos, 1.5f * size, damage * 0.5f, weapon);

            if (pierceLeft <= 0) return false;
            pierceLeft--;
            return true;
        }
    }
}
