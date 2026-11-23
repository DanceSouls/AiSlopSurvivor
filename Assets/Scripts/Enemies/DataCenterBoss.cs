using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Le Data Center Ambulant (wave 10): releases drones and spams, heat zones on the ground.</summary>
    public class DataCenterBoss : BossBehaviour
    {
        public DamageZone heatZonePrefab;
        public EnemyDefinition droneDefinition;
        public float summonInterval = 6f;
        public float heatInterval = 4f;

        float summonTimer, heatTimer;
        bool droneTurn;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            summonTimer = 3f;
            heatTimer = 2f;
        }

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            int p = ComputePhase();
            float speedUp = 1f + 0.35f * p;
            summonTimer -= dt * speedUp;
            heatTimer -= dt * speedUp;

            if (summonTimer <= 0f)
            {
                summonTimer = summonInterval;
                WaveSpawner sp = GameManager.Instance.spawner;
                if (droneTurn && droneDefinition != null)
                    for (int i = 0; i < 1 + p; i++) sp.SpawnImmediate(droneDefinition, transform.position + Random.onUnitSphere * 2f, default);
                else sp.SpawnSummon(transform.position, 4 + 2 * p);
                droneTurn = !droneTurn;
            }
            if (heatTimer <= 0f)
            {
                heatTimer = heatInterval;
                PlayerController pl = Player;
                if (pl != null)
                    for (int i = 0; i <= p; i++)
                    {
                        Vector2 r = Random.insideUnitCircle * (i == 0 ? 0.5f : 4f);
                        HazardAt(heatZonePrefab, pl.Position + new Vector3(r.x, 0f, r.y), 2.5f, 4f, enemy.CurrentDamage, 1.2f);
                    }
            }
            return toPlayer.normalized * enemy.CurrentSpeed * speedUp;
        }
    }
}
