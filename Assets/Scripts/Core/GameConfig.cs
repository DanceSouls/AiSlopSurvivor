using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Global balance values and shared prefabs.</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("Set by the editor builder. Used to know when generated assets must be regenerated.")]
        public int generatedVersion;
        [Tooltip("Set by the editor builder. Arena, shop UI and scene lighting are regenerated alone when it is outdated.")]
        public int generatedVisualsVersion;

        [Header("World")]
        [Tooltip("GDD game units → meters (450 units = 9 m).")]
        public float unitScale = 0.02f;
        [Tooltip("Half size of the playable area (X, Z) in meters.")]
        public Vector2 arenaHalfSize = new Vector2(20f, 20f);
        [Tooltip("Height at which projectiles fly.")]
        public float projectileHeight = 0.35f;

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

        [Header("Elites & mutations (GDD 9.2)")]
        public int eliteFirstWave = 6;
        public float eliteBaseChance = 0.03f;
        public float eliteChancePerWave = 0.004f;
        public float eliteHpMultiplier = 3f;
        public float eliteScale = 1.4f;
        public int mutationFirstWave = 11;
        public float mutationBaseChance = 0.05f;
        public float mutationChancePerWave = 0.01f;

        [Header("Difficulty (Temperature, GDD 14)")]
        public float temperatureStatPerLevel = 0.1f;
        public float temperatureSpawnPerLevel = 0.06f;

        [Header("Economy & drops")]
        public float coinDropPerWave = 0.05f;
        public float crateBaseChance = 0.01f;
        public float tokenPickupChance = 0.02f;
        public int tokenPickupValue = 10;
        public float tokensPerKill = 1f;

        [Header("Catalog")]
        public ShopCatalog catalog;

        [Header("Shared prefabs")]
        public Pickup coinPrefab;
        public Pickup cratePrefab;
        public Pickup tokenPickupPrefab;
        public DamagePopup damagePopupPrefab;
        public SpawnMarker spawnMarkerPrefab;
        public Explosion explosionPrefab;
        public Explosion hostileExplosionPrefab;
        public BombMarker bombMarkerPrefab;
        public SlashVisual slashPrefab;
        public SimpleProjectile structureBulletPrefab;
        public EnemyProjectile enemyBulletPrefab;

        [Header("Structures & companions")]
        public Structure captchaMinePrefab;
        public Structure bearTrapPrefab;
        public Structure sandbagWallPrefab;
        public Structure turretPrefab;
        public Companion rebelDronePrefab;
        public Companion alleyCatPrefab;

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

        public Structure GetStructurePrefab(StructureKind kind)
        {
            switch (kind)
            {
                case StructureKind.CaptchaMine: return captchaMinePrefab;
                case StructureKind.BearTrap: return bearTrapPrefab;
                case StructureKind.SandbagWall: return sandbagWallPrefab;
                case StructureKind.Turret: return turretPrefab;
                default: return null;
            }
        }
    }
}
