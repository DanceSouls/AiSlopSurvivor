using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Spawns telegraphed groups of enemies during a wave (GDD 3.2 / 9).</summary>
    public class WaveSpawner : MonoBehaviour
    {
        public WaveTable waveTable;

        GameConfig config;
        WaveTable.WaveSettings settings;
        int wave;
        bool active;
        float spawnTimer;

        public void BeginWave(int waveNumber, WaveTable.WaveSettings waveSettings, GameConfig cfg)
        {
            wave = waveNumber;
            settings = waveSettings;
            config = cfg;
            active = true;
            spawnTimer = 0.2f;
        }

        public void StopWave()
        {
            active = false;
            SpawnMarker.CancelAll();
        }

        void Update()
        {
            if (!active || !GameManager.IsPlaying) return;
            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;
            spawnTimer = settings.spawnInterval;
            SpawnGroup();
        }

        void SpawnGroup()
        {
            int cap = Mathf.Min(settings.maxAlive, config.maxEnemiesAlive);
            int room = cap - EnemyRegistry.Count - SpawnMarker.Pending;
            if (room <= 0) return;

            int count = Mathf.Min(room, Random.Range(settings.minGroup, settings.maxGroup + 1));
            EnemyDefinition def = PickEnemy();
            if (def == null || def.prefab == null) return;

            Vector3 center = RandomSpawnPoint();
            for (int i = 0; i < count; i++)
            {
                // Mixed groups from wave 3: some members may be another type.
                EnemyDefinition member = i > 0 && wave >= 3 && Random.value < 0.25f ? PickEnemy() : def;
                if (member == null || member.prefab == null) continue;

                Vector2 r = Random.insideUnitCircle * 1.5f;
                Vector3 pos = config.ClampToArena(center + new Vector3(r.x, 0f, r.y), 1f);
                pos.y = 0.02f;

                EnemyDefinition captured = member;
                if (config.spawnMarkerPrefab != null)
                {
                    SpawnMarker marker = PoolManager.Spawn(config.spawnMarkerPrefab, pos, Quaternion.identity);
                    marker.Begin(config.spawnTelegraph, () => SpawnEnemy(captured, pos));
                }
                else SpawnEnemy(captured, pos);
            }
        }

        EnemyDefinition PickEnemy()
        {
            if (waveTable == null || waveTable.enemies == null) return null;
            float total = 0f;
            foreach (EnemyDefinition e in waveTable.enemies)
                if (e != null && e.firstWave <= wave) total += e.spawnWeight;
            if (total <= 0f) return null;

            float roll = Random.value * total;
            foreach (EnemyDefinition e in waveTable.enemies)
            {
                if (e == null || e.firstWave > wave) continue;
                roll -= e.spawnWeight;
                if (roll <= 0f) return e;
            }
            return null;
        }

        /// <summary>Random point in a ring around the player, inside the arena and not too close.</summary>
        Vector3 RandomSpawnPoint()
        {
            PlayerController player = GameManager.Instance.Player;
            Vector3 center = player != null ? player.Position : Vector3.zero;
            center.y = 0f;
            Vector3 p = Vector3.zero;
            for (int attempt = 0; attempt < 15; attempt++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                if (dir == Vector2.zero) dir = Vector2.up;
                float dist = Random.Range(config.spawnRingMin, config.spawnRingMax);
                p = config.ClampToArena(center + new Vector3(dir.x, 0f, dir.y) * dist, 1.5f);
                if (player == null || (p - center).magnitude >= config.minSpawnDistanceFromPlayer) break;
            }
            return p;
        }

        void SpawnEnemy(EnemyDefinition def, Vector3 pos)
        {
            if (!active) return;
            pos.y = def.prefab.height;
            Enemy e = PoolManager.Spawn(def.prefab, pos, Quaternion.identity);
            e.Init(def, wave, config);
        }
    }
}
