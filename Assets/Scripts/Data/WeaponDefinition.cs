using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// A weapon's data (GDD 6.1 / 6.3). Distances use GDD "game units" (converted with GameConfig.unitScale).
    /// </summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Weapon", fileName = "Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string id = "weapon";
        public string displayName = "Arme";
        [TextArea] public string description;
        public WeaponType type = WeaponType.Ranged;
        public Rarity rarity = Rarity.Common;
        public int basePrice = 10;
        public string[] tags;

        [Header("Stats")]
        public float damage = 10f;
        [Tooltip("Seconds between two attacks (divided by the player's attack speed).")]
        public float cooldown = 1f;
        [Tooltip("Game units (×0.02 = meters).")]
        public float range = 400f;
        public int projectileCount = 1;
        public int pierce;
        [Range(0f, 100f)] public float critChance = 3f;
        public float critMultiplier = 2f;
        [Tooltip("Total spread angle in degrees.")]
        public float spread = 4f;
        [Tooltip("Knockback speed applied to the enemy (m/s).")]
        public float knockback = 2f;
        [Tooltip("Game units per second.")]
        public float projectileSpeed = 1500f;

        [Header("Prefabs")]
        public RangedWeapon prefab;
        public PlayerProjectile projectilePrefab;
    }
}
