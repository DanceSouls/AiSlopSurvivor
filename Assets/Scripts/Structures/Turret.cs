using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Tourelle Anti-Bot: shoots the nearest enemy.</summary>
    public class Turret : Structure
    {
        public Transform head;
        public Transform muzzle;
        public float range = 8f;
        public float cooldown = 1f;
        public int baseDamage = 6;
        public float damagePerEngineering = 2f;
        public float projectileSpeed = 18f;

        float timer;

        void Update()
        {
            if (!GameManager.IsPlaying || owner == null) return;
            timer -= Time.deltaTime;
            Enemy target = FindEnemyWithin(range);
            if (target == null) return;
            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();
            if (head != null) head.rotation = Quaternion.LookRotation(dir);
            if (timer > 0f) return;
            timer = cooldown / RateMultiplier;

            float dmg = (baseDamage + damagePerEngineering * Engineering) * power;
            // Tourelle Anti-Bot passive: turrets get 50 % of the global damage bonus.
            if (owner.Inventory.Has(ItemPassive.TurretBoost)) dmg *= 1f + 0.5f * (owner.Stats.DamageMultiplier - 1f);
            GameConfig cfg = GameManager.Instance.config;
            if (cfg.structureBulletPrefab == null) return;
            Vector3 origin = muzzle != null ? muzzle.position : transform.position;
            origin.y = cfg.projectileHeight;
            SimpleProjectile p = PoolManager.Spawn(cfg.structureBulletPrefab, origin, Quaternion.LookRotation(dir));
            p.Launch(origin, dir, projectileSpeed, range + 1f, Mathf.Max(1, Mathf.RoundToInt(dmg)));
        }
    }
}
