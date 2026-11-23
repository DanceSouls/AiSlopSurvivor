using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Flat-damage projectile used by structures and companions (turrets, drone).</summary>
    public class SimpleProjectile : ProjectileBase
    {
        int damage;

        protected override int HitMask => Layers.EnemyMask;

        public void Launch(Vector3 position, Vector3 dir, float speedMeters, float rangeMeters, int dmg)
        {
            damage = dmg;
            Begin(position, dir, speedMeters, rangeMeters, 1f);
        }

        protected override bool OnHit(Collider other)
        {
            Enemy e = other.GetComponentInParent<Enemy>();
            if (e == null || !e.IsAlive) return true;
            e.TakeDamage(new DamageInfo { amount = damage, knockback = direction * 1.5f });
            return false;
        }
    }
}
