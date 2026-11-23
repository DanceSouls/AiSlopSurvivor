using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Projectile fired by the player's weapons: damage, crit, pierce, knockback, life steal.</summary>
    public class PlayerProjectile : ProjectileBase
    {
        readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();
        RangedWeapon weapon;
        int pierceLeft;
        float damage;

        protected override int HitMask => Layers.EnemyMask;

        public void Launch(RangedWeapon source, Vector3 position, Vector3 dir)
        {
            weapon = source;
            WeaponDefinition def = source.Definition;
            GameConfig cfg = GameManager.Instance.config;
            damage = source.BaseDamage;
            pierceLeft = def.pierce;
            alreadyHit.Clear();
            Begin(position, dir, cfg.ToMeters(def.projectileSpeed), source.RangeMeters + 0.5f, source.Owner.Stats.ProjectileSizeMultiplier);
        }

        protected override bool OnHit(Collider other)
        {
            Enemy enemy = other.GetComponentInParent<Enemy>();
            if (enemy == null || !enemy.IsAlive || alreadyHit.Contains(enemy) || weapon == null) return true;
            alreadyHit.Add(enemy);

            WeaponDefinition def = weapon.Definition;
            PlayerController owner = weapon.Owner;
            int dmg = owner.Stats.ComputeWeaponDamage(damage, def.critChance, def.critMultiplier, out bool crit);
            float knock = def.knockback + owner.Stats.Get(StatType.Knockback);
            enemy.TakeDamage(dmg, crit, direction * knock);
            owner.Health.AddLifesteal(dmg);

            if (pierceLeft <= 0) return false;
            pierceLeft--;
            return true;
        }
    }
}
