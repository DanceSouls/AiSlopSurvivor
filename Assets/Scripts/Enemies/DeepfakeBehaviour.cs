using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Deepfake: copies the player's movements and shoots with a "stolen" gun.</summary>
    public class DeepfakeBehaviour : EnemyBehaviour
    {
        public EnemyProjectile projectilePrefab;
        public float fireCooldown = 2f;
        public float projectileSpeed = 9f;
        public float projectileRange = 12f;
        [Range(0f, 1f)] public float approachWeight = 0.45f;

        float timer;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            timer = Random.Range(1f, fireCooldown + 1f);
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            timer -= dt * GameManager.Instance.Slop.FireRateMultiplier;
            if (timer <= 0.3f && timer + dt > 0.3f && enemy.Flash != null) enemy.Flash.Flash(0.3f, Color.white);
            if (timer <= 0f)
            {
                timer = fireCooldown;
                int n = enemy.Mutation == Mutation.BurstFire ? 3 : 1;
                for (int i = 0; i < n; i++)
                    Shoot(projectilePrefab, Quaternion.Euler(0f, (i - (n - 1) * 0.5f) * 12f, 0f) * toPlayer, projectileSpeed, projectileRange, enemy.CurrentDamage);
            }

            PlayerController p = Player;
            Vector3 mirror = p != null ? Flat(p.Velocity) : Vector3.zero;
            Vector3 approach = toPlayer.magnitude > 5f ? toPlayer.normalized * enemy.CurrentSpeed : Vector3.zero;
            Vector3 v = mirror * (1f - approachWeight) + approach * approachWeight;
            return Vector3.ClampMagnitude(v, enemy.CurrentSpeed * 1.2f);
        }
    }
}
