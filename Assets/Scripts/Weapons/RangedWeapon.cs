using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Auto-aims at the nearest enemy in range and fires (GDD 3.4).</summary>
    public class RangedWeapon : MonoBehaviour
    {
        [Tooltip("Where projectiles appear. Defaults to the weapon position.")]
        public Transform muzzle;

        public WeaponDefinition Definition { get; private set; }
        public PlayerController Owner { get; private set; }
        public int Level { get; private set; } = 1;

        float cooldownTimer;

        public void Init(WeaponDefinition def, PlayerController owner)
        {
            Definition = def;
            Owner = owner;
            cooldownTimer = Random.Range(0f, 0.2f);
        }

        /// <summary>Fusion levels (GDD 6.5): +30 % base damage and +10 % range per level.</summary>
        public float BaseDamage => Definition.damage * (1f + 0.3f * (Level - 1));

        public float RangeMeters
        {
            get
            {
                GameConfig cfg = GameManager.Instance.config;
                float bonus = Owner.Stats.Get(StatType.Range);
                if (Definition.type == WeaponType.Melee) bonus *= 0.5f; // GDD 15: melee gets half
                float units = Definition.range * (1f + 0.1f * (Level - 1)) + bonus;
                return cfg.ToMeters(Mathf.Max(10f, units));
            }
        }

        void Update()
        {
            if (!GameManager.IsPlaying || Definition == null || Owner == null || Owner.Health.IsDead) return;

            cooldownTimer -= Time.deltaTime;
            Enemy target = EnemyRegistry.FindNearest(Owner.Position, RangeMeters);
            if (target == null) return;

            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
            dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            if (cooldownTimer <= 0f)
            {
                Fire(dir);
                cooldownTimer = Owner.Stats.ComputeCooldown(Definition.cooldown);
            }
        }

        void Fire(Vector3 dir)
        {
            if (Definition.projectilePrefab == null) return;
            GameConfig cfg = GameManager.Instance.config;

            int count = Mathf.Max(1, Definition.projectileCount + Owner.Stats.BonusProjectiles);
            float totalSpread = count > 1 ? Mathf.Max(Definition.spread, 8f * (count - 1)) : Definition.spread;

            Vector3 origin = muzzle != null ? muzzle.position : transform.position;
            origin.y = cfg.projectileHeight;

            for (int i = 0; i < count; i++)
            {
                float angle = count == 1
                    ? Random.Range(-totalSpread * 0.5f, totalSpread * 0.5f)
                    : Mathf.Lerp(-totalSpread * 0.5f, totalSpread * 0.5f, i / (float)(count - 1)) + Random.Range(-2f, 2f);
                Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * dir;

                PlayerProjectile p = PoolManager.Spawn(Definition.projectilePrefab, origin, Quaternion.LookRotation(shotDir));
                p.Launch(this, origin, shotDir);
            }
        }
    }
}
