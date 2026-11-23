using UnityEngine;

namespace Slopocalypse
{
    /// <summary>An enemy type (GDD 9.1). Base values are scaled per wave (GDD 9.4).</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Enemy", fileName = "Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        public string displayName = "Ennemi";
        [TextArea] public string description;
        public Enemy prefab;

        [Header("Stats (wave 1)")]
        public int maxHp = 10;
        public int damage = 1;
        [Tooltip("Game units per second (×0.02 = m/s).")]
        public float speed = 150f;
        [Range(0f, 1f)] public float knockbackResistance;

        [Header("On hit")]
        [Tooltip("Slows the player by this fraction when the contact hit lands (Main à Six Doigts).")]
        [Range(0f, 1f)] public float slowOnHit;
        public float slowDuration = 1f;

        [Header("Rewards")]
        public int coinDrop = 1;
        [Range(0f, 1f)] public float coinDropChance = 1f;

        [Header("Spawning")]
        public int firstWave = 1;
        public float spawnWeight = 1f;
    }
}
