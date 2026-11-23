using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Projectile fired by enemies and bosses.</summary>
    public class EnemyProjectile : ProjectileBase
    {
        [Tooltip("\"Text\" attacks (chatbot bubbles) can be cancelled by the Bouclier Anti-Prompt.")]
        public bool isText;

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
            health.TakeHit(damage, isText ? HitSource.TextProjectile : HitSource.Projectile);
            return false;
        }
    }
}
