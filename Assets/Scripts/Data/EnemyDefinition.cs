using UnityEngine;

namespace Slopocalypse
{
    /// <summary>An enemy type (GDD 9.1). Base values are scaled per wave (GDD 9.4).</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Enemy", fileName = "Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        public string id = "enemy";
        public string displayName = "Ennemi";
        [TextArea] public string description;
        public Enemy prefab;
        public EnemyTag tags;
        public bool isBoss;

        [Header("Stats (wave 1)")]
        public int maxHp = 10;
        public int damage = 1;
        [Tooltip("Game units per second (×0.02 = m/s).")]
        public float speed = 150f;
        [Range(0f, 1f)] public float knockbackResistance;
        public bool contactDamage = true;

        [Header("On hit")]
        [Range(0f, 1f)] public float slowOnHit;
        public float slowDuration = 1f;

        [Header("Rewards")]
        public int coinDrop = 1;
        [Range(0f, 1f)] public float coinDropChance = 1f;

        [Header("Spawning")]
        public int firstWave = 1;
        public float spawnWeight = 1f;
        [Tooltip("0 = use the wave's group size.")]
        public int groupMin;
        public int groupMax;
        [Tooltip("Can become an elite / get mutations.")]
        public bool canBeElite = true;
    }
}
