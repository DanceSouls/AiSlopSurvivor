using UnityEngine;

namespace Slopocalypse
{
    /// <summary>L'Entité Slop (wave 30): multi-phase final boss.</summary>
    public class SlopEntityBoss : BossBehaviour
    {
        public EnemyProjectile projectilePrefab;
        public DamageZone puddlePrefab;
        public EnemyDefinition minionDefinition;
        public float projectileSpeed = 6f;
        public float projectileRange = 18f;

        float ringTimer, puddleTimer, summonTimer, spin;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            ringTimer = 2f;
            puddleTimer = 4f;
            summonTimer = 6f;
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            int p = ComputePhase();
            spin += dt * 30f;

            ringTimer -= dt;
            if (ringTimer <= 0f)
            {
                ringTimer = p == 0 ? 2.5f : p == 1 ? 2f : 1.4f;
                Ring(projectilePrefab, 12 + 3 * p, projectileSpeed + p, projectileRange, enemy.CurrentDamage, spin);
            }
            if (p >= 1)
            {
                puddleTimer -= dt;
                if (puddleTimer <= 0f)
                {
                    puddleTimer = 5f - p;
                    PlayerController pl = Player;
                    if (pl != null) HazardAt(puddlePrefab, pl.Position, 2.2f, 6f, enemy.CurrentDamage, 1f);
                }
                summonTimer -= dt;
                if (summonTimer <= 0f)
                {
                    summonTimer = 7f - p;
                    if (minionDefinition != null)
                        for (int i = 0; i < 3 + p; i++)
                        {
                            Vector2 r = Random.insideUnitCircle.normalized * (enemy.radius + 1f);
                            GameManager.Instance.spawner.SpawnImmediate(minionDefinition, transform.position + new Vector3(r.x, 0f, r.y), default);
                        }
                }
            }
            return toPlayer.normalized * enemy.CurrentSpeed * (p == 2 ? 1.6f : 1f);
        }
    }
}
