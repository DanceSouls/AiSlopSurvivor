using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// A weapon's data (GDD 6.1 / 6.3 / 6.4). Distances use GDD "game units" (×0.02 = meters).
    /// </summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Weapon", fileName = "Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string id = "weapon";
        public string displayName = "Weapon";
        [TextArea] public string description;
        public WeaponType type = WeaponType.Ranged;
        public AttackKind attack = AttackKind.Projectile;
        public Rarity rarity = Rarity.Common;
        public int basePrice = 12;
        public bool inShop = true;
        public string[] tags;
        public Color color = Color.white;
        [Tooltip("Shop / inventory icon (Assets/Art/Icons/Weapons, assigned by the builder).")]
        public Sprite icon;

        [Header("Stats")]
        public float damage = 10f;
        [Tooltip("Seconds between two attacks (divided by attack speed). For auras/cones: seconds between damage ticks.")]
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

        [Header("Melee")]
        [Tooltip("Sweep angle in degrees. 0 = straight thrust.")]
        public float meleeArc = 100f;
        [Tooltip("Width of a thrust (m).")]
        public float meleeWidth = 0.7f;

        [Header("Special")]
        [Tooltip("Projectile bounces on the arena walls.")]
        public int bounces;
        [Tooltip("Explosion radius on impact/landing (m). 0 = none.")]
        public float explosionRadius;
        [Tooltip("Lob: radius of the zone left on the ground (m).")]
        public float areaRadius = 1.5f;
        public float areaDuration;

        [Header("On hit")]
        [Range(0f, 1f)] public float slowPercent;
        public float slowDuration;
        public float stunDuration;
        [Tooltip("Burn damage per second.")]
        public float burnDps;
        public float burnDuration;
        public EnemyTag bonusVsTag;
        public float bonusVsTagMultiplier = 1f;

        [Header("Passive (Rare and above)")]
        public WeaponPassive passive;
        [TextArea] public string passiveText;

        [Header("Prefabs")]
        public Weapon prefab;
        public PlayerProjectile projectilePrefab;
        public LobProjectile lobPrefab;
        public DamageZone areaPrefab;
    }
}
