using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Wave pacing (GDD 3.2). Waves past the list continue in "infinite" mode.</summary>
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

        [Header("Infinite mode")]
        public float infiniteDuration = 60f;
        [Range(0.5f, 1f)] public float intervalDecayPerWave = 0.97f;
        public float minSpawnInterval = 0.4f;
        public int extraMaxAlivePerWave = 5;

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
