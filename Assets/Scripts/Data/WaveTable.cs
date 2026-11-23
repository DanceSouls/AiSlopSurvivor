using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Wave pacing (GDD 3.2) and bosses (GDD 9.3). Waves past the list continue in infinite mode.</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Wave Table", fileName = "WaveTable")]
    public class WaveTable : ScriptableObject
    {
        [Serializable]
        public struct WaveSettings
        {
            [Tooltip("Seconds.")] public float duration;
            [Tooltip("Seconds between two spawn groups.")] public float spawnInterval;
            public int minGroup;
            public int maxGroup;
            public int maxAlive;
        }

        public List<WaveSettings> waves = new List<WaveSettings>();
        public EnemyDefinition[] enemies;

        [Header("Bosses (every 10 waves, cycling)")]
        public EnemyDefinition[] bosses;
        public int bossEvery = 10;
        [Tooltip("Normal spawns are slower during boss waves.")]
        public float bossWaveIntervalMultiplier = 2f;

        [Header("Infinite mode")]
        public float infiniteDuration = 60f;
        [Range(0.5f, 1f)] public float intervalDecayPerWave = 0.97f;
        public float minSpawnInterval = 0.35f;
        public int extraMaxAlivePerWave = 3;

        public bool IsBossWave(int wave) => bossEvery > 0 && wave % bossEvery == 0 && bosses != null && bosses.Length > 0;

        public EnemyDefinition GetBoss(int wave)
        {
            if (!IsBossWave(wave)) return null;
            int index = (wave / bossEvery - 1) % bosses.Length;
            return bosses[index];
        }

        public WaveSettings GetWave(int wave)
        {
            if (waves == null || waves.Count == 0)
                return new WaveSettings { duration = 30f, spawnInterval = 1.5f, minGroup = 2, maxGroup = 4, maxAlive = 40 };

            wave = Mathf.Max(1, wave);
            if (wave <= waves.Count) return waves[wave - 1];

            WaveSettings s = waves[waves.Count - 1];
            int extra = wave - waves.Count;
            s.duration = infiniteDuration;
            s.spawnInterval = Mathf.Max(minSpawnInterval, s.spawnInterval * Mathf.Pow(intervalDecayPerWave, extra));
            s.maxAlive += extraMaxAlivePerWave * extra;
            s.maxGroup += extra / 3;
            return s;
        }
    }
}
