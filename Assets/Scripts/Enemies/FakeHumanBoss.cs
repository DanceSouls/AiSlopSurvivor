using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Le Faux Humain (wave 20): a double of the player that copies its arsenal.</summary>
    public class FakeHumanBoss : BossBehaviour
    {
        public EnemyProjectile projectilePrefab;
        public float fireCooldown = 1.2f;
        public float projectileSpeed = 9f;
        public float projectileRange = 14f;
        public float dashInterval = 5f;
        public float dashWindup = 0.6f;
        public float dashDuration = 0.4f;
        public float dashSpeedMultiplier = 4f;

        float fireTimer, dashTimer, stateTimer, strafeSign = 1f;
        int dashState; // 0 normal, 1 windup, 2 dash
        Vector3 dashDir;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            fireTimer = 1.5f;
            dashTimer = dashInterval;
            dashState = 0;
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            int p = ComputePhase();
            PlayerController pl = Player;
            int weaponCount = pl != null ? pl.Weapons.Weapons.Count : 1;

            fireTimer -= dt * (1f + 0.3f * p);
            if (fireTimer <= 0f && dashState == 0)
            {
                fireTimer = fireCooldown;
                int count = Mathf.Clamp(weaponCount * 2 + p, 3, 14);
                float spread = 50f + 10f * p;
                for (int i = 0; i < count; i++)
                {
                    float a = Mathf.Lerp(-spread * 0.5f, spread * 0.5f, count == 1 ? 0.5f : i / (float)(count - 1));
                    Shoot(projectilePrefab, Quaternion.Euler(0f, a, 0f) * toPlayer, projectileSpeed, projectileRange, enemy.CurrentDamage);
                }
            }

            switch (dashState)
            {
                case 1:
                    stateTimer -= dt;
                    dashDir = toPlayer.normalized;
                    if (stateTimer <= 0f)
                    {
                        dashState = 2;
                        stateTimer = dashDuration;
                    }
                    return Vector3.zero;
                case 2:
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        dashState = 0;
                        dashTimer = dashInterval - p;
                    }
                    return dashDir * enemy.CurrentSpeed * dashSpeedMultiplier;
                default:
                    dashTimer -= dt;
                    if (dashTimer <= 0f)
                    {
                        dashState = 1;
                        stateTimer = dashWindup;
                        if (enemy.Flash != null) enemy.Flash.Flash(dashWindup, Color.white);
                    }
                    if (Random.value < dt * 0.4f) strafeSign = -strafeSign;
                    return KeepDistance(toPlayer, 7f, ref strafeSign, enemy.CurrentSpeed);
            }
        }
    }
}
