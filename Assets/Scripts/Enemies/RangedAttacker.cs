using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Keeps its distance and shoots slow projectiles (Chatbot Bavard).</summary>
    public class RangedAttacker : EnemyBehaviour
    {
        public EnemyProjectile projectilePrefab;
        [Tooltip("Distance it tries to keep from the player (m).")]
        public float preferredDistance = 7f;
        [Tooltip("Shoots only when the player is closer than this (m).")]
        public float fireRange = 10f;
        public float fireCooldown = 2.5f;
        [Tooltip("Telegraph flash before each shot.")]
        public float windupTime = 0.35f;
        public float projectileSpeed = 6f;
        public float projectileRange = 12f;
        public Color windupColor = new Color(1f, 1f, 1f);

        float fireTimer;
        float strafeSign = 1f;
        float strafeTimer;
        bool windingUp;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            fireTimer = Random.Range(1f, fireCooldown + 1f);
            windingUp = false;
            strafeSign = Random.value < 0.5f ? -1f : 1f;
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            float dist = toPlayer.magnitude;
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.forward;

            // Shooting
            if (dist <= fireRange)
            {
                fireTimer -= dt;
                if (!windingUp && fireTimer <= windupTime)
                {
                    windingUp = true;
                    if (enemy.Flash != null) enemy.Flash.Flash(windupTime, windupColor);
                }
                if (fireTimer <= 0f)
                {
                    Shoot(dir);
                    fireTimer = fireCooldown;
                    windingUp = false;
                }
            }

            // Movement: approach, flee or strafe
            strafeTimer -= dt;
            if (strafeTimer <= 0f)
            {
                strafeTimer = Random.Range(1.5f, 3f);
                if (Random.value < 0.4f) strafeSign = -strafeSign;
            }

            if (dist > preferredDistance + 1f) return dir * enemy.Speed;
            if (dist < preferredDistance - 1f) return -dir * enemy.Speed;
            Vector3 side = new Vector3(-dir.z, 0f, dir.x) * strafeSign;
            return side * enemy.Speed * 0.5f;
        }

        void Shoot(Vector3 dir)
        {
            if (projectilePrefab == null) return;
            Vector3 origin = transform.position + dir * (enemy.radius + 0.2f);
            origin.y = GameManager.Instance.config.projectileHeight;
            EnemyProjectile p = PoolManager.Spawn(projectilePrefab, origin, Quaternion.LookRotation(dir));
            p.Launch(origin, dir, projectileSpeed, projectileRange, enemy.Damage);
        }
    }
}
