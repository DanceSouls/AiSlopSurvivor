using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Slow projectile fired by ranged enemies (Chatbot Bavard's "Bien sûr !" bubbles).</summary>
    public class EnemyProjectile : ProjectileBase
    {
        int damage;

        protected override int HitMask => Layers.PlayerMask;

        public void Launch(Vector3 position, Vector3 dir, float speedMeters, float rangeMeters, int dmg)
        {
            damage = dmg;
            Begin(position, dir, speedMeters, rangeMeters, 1f);
        }

        protected override bool OnHit(Collider other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return true;
            health.TakeHit(damage);
            return false;
        }
    }
}
