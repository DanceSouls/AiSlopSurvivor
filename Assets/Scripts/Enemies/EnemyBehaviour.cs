using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Base class for enemy movement / attack patterns.</summary>
    [RequireComponent(typeof(Enemy))]
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        protected Enemy enemy;

        public virtual void OnInit(Enemy owner) => enemy = owner;

        /// <summary>
        /// True if the enemy should walk around obstacles when heading for the player (see EnemyNavigation).
        /// False for movements that are not about reaching the player (flying, straight charges, chasing coins...).
        /// </summary>
        public virtual bool UsesPathfinding => true;

        /// <summary>Called every physics step while playing and not stunned. toPlayer is flat (y = 0).</summary>
        public abstract Vector3 DesiredVelocity(Vector3 toPlayer, float dt);

        public virtual void OnDamaged(DamageInfo info) { }

        /// <summary>killed = false when removed at the end of a wave.</summary>
        public virtual void OnDeath(bool killed) { }

        protected static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        protected PlayerController Player => GameManager.Instance != null ? GameManager.Instance.Player : null;

        /// <summary>Fires an enemy projectile toward a direction.</summary>
        protected EnemyProjectile Shoot(EnemyProjectile prefab, Vector3 dir, float speed, float range, int damage, float offset = 0.2f)
        {
            if (prefab == null) return null;
            dir = Flat(dir).normalized;
            if (dir == Vector3.zero) dir = Vector3.forward;
            Vector3 origin = transform.position + dir * (enemy.radius + offset);
            origin.y = GameManager.Instance.config.projectileHeight;
            EnemyProjectile p = PoolManager.Spawn(prefab, origin, Quaternion.LookRotation(dir));
            p.Launch(origin, dir, speed, range, damage);
            return p;
        }

        /// <summary>Approach / flee / strafe to keep a distance from the player.</summary>
        protected Vector3 KeepDistance(Vector3 toPlayer, float preferred, ref float strafeSign, float speed)
        {
            float dist = toPlayer.magnitude;
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.forward;
            if (dist > preferred + 1f) return dir * speed;
            if (dist < preferred - 1f) return -dir * speed;
            return new Vector3(-dir.z, 0f, dir.x) * strafeSign * speed * 0.5f;
        }
    }
}
