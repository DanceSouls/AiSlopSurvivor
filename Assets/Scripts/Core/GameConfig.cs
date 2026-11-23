using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Global balance values and shared prefabs.</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("Set by the editor builder. Used to know when generated assets must be regenerated.")]
        public int generatedVersion;

        [Header("World")]
        [Tooltip("GDD game units → meters (450 units = 9 m).")]
        public float unitScale = 0.02f;
        [Tooltip("Half size of the playable area (X, Z) in meters.")]
        public Vector2 arenaHalfSize = new Vector2(20f, 20f);
        [Tooltip("Height at which projectiles fly.")]
        public float projectileHeight = 0.6f;

        [Header("Player")]
        [Tooltip("Meters per second at 100 % speed.")]
        public float playerBaseSpeed = 5.5f;
        public float playerInvulnerability = 0.5f;
        [Tooltip("Game units at 100 % pickup range.")]
        public float basePickupRange = 150f;
        public float lifestealCapPerSecond = 10f;

        [Header("Enemies (GDD 9.4)")]
        public float enemyHpPerWave = 0.12f;
        public float enemyDamagePerWave = 0.06f;
        public int maxEnemiesAlive = 120;
        [Tooltip("Seconds the spawn marker is visible before the enemy appears.")]
        public float spawnTelegraph = 1f;
        public float minSpawnDistanceFromPlayer = 4f;
        [Tooltip("Enemies spawn in a ring around the player (m): the map is bigger than the screen.")]
        public float spawnRingMin = 6f;
        public float spawnRingMax = 14f;

        [Header("Shared prefabs")]
        public Coin coinPrefab;
        public DamagePopup damagePopupPrefab;
        public SpawnMarker spawnMarkerPrefab;

        public float ToMeters(float gameUnits) => gameUnits * unitScale;

        public Vector3 ClampToArena(Vector3 p, float margin)
        {
            p.x = Mathf.Clamp(p.x, -arenaHalfSize.x + margin, arenaHalfSize.x - margin);
            p.z = Mathf.Clamp(p.z, -arenaHalfSize.y + margin, arenaHalfSize.y - margin);
            return p;
        }

        public bool IsOutsideArena(Vector3 p, float margin)
        {
            return Mathf.Abs(p.x) > arenaHalfSize.x + margin || Mathf.Abs(p.z) > arenaHalfSize.y + margin;
        }
    }
}
