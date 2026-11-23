using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Spawns telegraphed groups of enemies during a wave (GDD 3.2 / 9), elites, mutations and bosses.</summary>
    public class WaveSpawner : MonoBehaviour
    {
        public WaveTable waveTable;
        [Tooltip("Minion spawned by summoners (Pondeur de Spam, elite summoners, bosses).")]
        public EnemyDefinition summonDefinition;

        GameConfig config;
        WaveTable.WaveSettings settings;
        int wave;
        bool active;
        float spawnTimer;
        float interval;
        EnemyDefinition pendingBoss;
        float bossTimer;
        int scheduledElites;
        float eliteTimer;

        GameManager GM => GameManager.Instance;

        public void BeginWave(int waveNumber, WaveTable.WaveSettings waveSettings, GameConfig cfg, EnemyDefinition boss)
        {
            wave = waveNumber;
            settings = waveSettings;
            config = cfg;
            active = true;
            spawnTimer = 0.3f;

            interval = settings.spawnInterval * Mathf.Max(0.4f, 1f - cfg.temperatureSpawnPerLevel * GM.Temperature);
            if (boss != null) interval *= waveTable.bossWaveIntervalMultiplier;

            pendingBoss = boss;
            bossTimer = 1.5f;
            scheduledElites = Mathf.FloorToInt(GM.Slop.Get(SlopEffect.ExtraElites));
            eliteTimer = Random.Range(3f, 8f);
        }

        /// <summary>Token backlash "une élite en plus": spawns during the current wave.</summary>
        public void AddScheduledElites(int count)
        {
            if (!active) return;
            scheduledElites += count;
            eliteTimer = Mathf.Min(eliteTimer, 2f);
        }

        public void StopWave()
        {
            active = false;
            pendingBoss = null;
            SpawnMarker.CancelAll();
        }

        void Update()
        {
            if (!active || !GameManager.IsPlaying) return;
            float dt = Time.deltaTime;

            if (pendingBoss != null)
            {
                bossTimer -= dt;
                if (bossTimer <= 0f) SpawnBoss();
            }

            if (scheduledElites > 0)
            {
                eliteTimer -= dt;
                if (eliteTimer <= 0f)
                {
                    scheduledElites--;
                    eliteTimer = Random.Range(4f, 10f);
                    EnemyDefinition def = PickEnemy(true);
                    if (def != null) SpawnWithMarker(def, RandomSpawnPoint(), new SpawnOptions { elite = RandomEliteKind() });
                }
            }

            spawnTimer -= dt;
            if (spawnTimer > 0f) return;
            spawnTimer = interval;
            SpawnGroup();
        }

        int Room => Mathf.Min(settings.maxAlive, config.maxEnemiesAlive) - EnemyRegistry.Count - SpawnMarker.Pending;

        void SpawnGroup()
        {
            int room = Room;
            if (room <= 0) return;

            EnemyDefinition def = PickEnemy(false);
            if (def == null || def.prefab == null) return;

            int min = def.groupMin > 0 ? def.groupMin : settings.minGroup;
            int max = def.groupMax > 0 ? def.groupMax : settings.maxGroup;
            int count = Mathf.Min(room, Random.Range(min, max + 1));
            Vector3 center = RandomSpawnPoint();

            // Hallucinations come as a cluster of copies: only one is real.
            if (def.prefab.GetComponent<HallucinationBehaviour>() != null)
            {
                int decoys = 2 + Mathf.FloorToInt(GM.Slop.Get(SlopEffect.ExtraDecoys));
                int real = Random.Range(0, decoys + 1);
                for (int i = 0; i <= decoys; i++)
                    SpawnWithMarker(def, Around(center, 2f), new SpawnOptions { decoy = i != real });
                return;
            }

            for (int i = 0; i < count; i++)
            {
                EnemyDefinition member = i > 0 && wave >= 3 && def.groupMin == 0 && Random.value < 0.25f ? PickEnemy(false) : def;
                if (member == null || member.prefab == null) continue;
                SpawnWithMarker(member, Around(center, 1.5f), RollOptions(member));
            }
        }

        SpawnOptions RollOptions(EnemyDefinition def)
        {
            var o = new SpawnOptions();
            if (!def.canBeElite) return o;

            if (wave >= config.eliteFirstWave)
            {
                float chance = config.eliteBaseChance + config.eliteChancePerWave * (wave - config.eliteFirstWave);
                if (Random.value < chance) o.elite = RandomEliteKind();
            }

            float armored = GM.Slop.Get(SlopEffect.ArmoredChance) / 100f;
            if (Random.value < armored) o.armored = true;

            float mutation = (wave >= config.mutationFirstWave ? config.mutationBaseChance + config.mutationChancePerWave * (wave - config.mutationFirstWave) : 0f)
                             + GM.Slop.Score / 400f;
            if (Random.value < mutation)
            {
                bool ranged = def.prefab.GetComponent<RangedAttacker>() != null || def.prefab.GetComponent<DeepfakeBehaviour>() != null;
                int roll = Random.Range(0, ranged ? 3 : 2);
                o.mutation = roll == 0 ? Mutation.ExplodeOnDeath : roll == 1 ? Mutation.SplitOnDeath : Mutation.BurstFire;
            }
            return o;
        }

        static EliteKind RandomEliteKind() => (EliteKind)Random.Range(1, 4);

        EnemyDefinition PickEnemy(bool eliteCapableOnly)
        {
            if (waveTable == null || waveTable.enemies == null) return null;
            float total = 0f;
            foreach (EnemyDefinition e in waveTable.enemies)
                if (Valid(e, eliteCapableOnly)) total += e.spawnWeight;
            if (total <= 0f) return null;

            float roll = Random.value * total;
            foreach (EnemyDefinition e in waveTable.enemies)
            {
                if (!Valid(e, eliteCapableOnly)) continue;
                roll -= e.spawnWeight;
                if (roll <= 0f) return e;
            }
            return null;
        }

        bool Valid(EnemyDefinition e, bool eliteCapableOnly) =>
            e != null && e.prefab != null && e.firstWave <= wave && e.spawnWeight > 0f && (!eliteCapableOnly || e.canBeElite);

        Vector3 Around(Vector3 center, float radius)
        {
            Vector2 r = Random.insideUnitCircle * radius;
            return config.ClampToArena(center + new Vector3(r.x, 0f, r.y), 1f);
        }

        /// <summary>Random point in a ring around the player, inside the arena, not inside an obstacle.</summary>
        public Vector3 RandomSpawnPoint()
        {
            PlayerController player = GM.Player;
            Vector3 center = player != null ? player.Position : Vector3.zero;
            center.y = 0f;
            Vector3 p = Vector3.zero;
            int obstacleMask = 1 << 0; // Default layer: walls and obstacles
            for (int attempt = 0; attempt < 20; attempt++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                if (dir == Vector2.zero) dir = Vector2.up;
                float dist = Random.Range(config.spawnRingMin, config.spawnRingMax);
                p = config.ClampToArena(center + new Vector3(dir.x, 0f, dir.y) * dist, 1.5f);
                if ((p - center).magnitude < config.minSpawnDistanceFromPlayer) continue;
                if (Physics.CheckSphere(p + Vector3.up * 0.5f, 0.7f, obstacleMask, QueryTriggerInteraction.Ignore)) continue;
                break;
            }
            return p;
        }

        void SpawnWithMarker(EnemyDefinition def, Vector3 pos, SpawnOptions opts)
        {
            pos.y = 0.02f;
            if (config.spawnMarkerPrefab != null)
            {
                SpawnMarker marker = PoolManager.Spawn(config.spawnMarkerPrefab, pos, Quaternion.identity);
                marker.Begin(config.spawnTelegraph, () =>
                {
                    if (active) SpawnImmediate(def, pos, opts);
                });
            }
            else SpawnImmediate(def, pos, opts);
        }

        void SpawnBoss()
        {
            EnemyDefinition boss = pendingBoss;
            pendingBoss = null;
            Vector3 pos = RandomSpawnPoint();
            pos.y = 0.02f;
            if (config.spawnMarkerPrefab != null)
            {
                SpawnMarker marker = PoolManager.Spawn(config.spawnMarkerPrefab, pos, Quaternion.identity);
                marker.Begin(2f, () =>
                {
                    if (active) SpawnImmediate(boss, pos, default);
                }, 3.5f);
            }
            else SpawnImmediate(boss, pos, default);
        }

        /// <summary>Spawns an enemy right now (summons, splits, bosses). Ignores the alive cap except for summons.</summary>
        public Enemy SpawnImmediate(EnemyDefinition def, Vector3 pos, SpawnOptions opts)
        {
            if (def == null || def.prefab == null || GM == null) return null;
            if (config == null) config = GM.config;
            pos = config.ClampToArena(pos, 0.8f);
            pos.y = def.prefab.height;
            Enemy e = PoolManager.Spawn(def.prefab, pos, Quaternion.identity);
            e.Init(def, Mathf.Max(1, wave), opts);
            return e;
        }

        /// <summary>Spawns small minions around a summoner (respects the enemy cap).</summary>
        public void SpawnSummon(Vector3 around, int count)
        {
            if (summonDefinition == null || config == null) return;
            int room = config.maxEnemiesAlive - EnemyRegistry.Count;
            for (int i = 0; i < Mathf.Min(count, room); i++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * 1.2f;
                SpawnImmediate(summonDefinition, around + new Vector3(r.x, 0f, r.y), default);
            }
        }
    }
}
