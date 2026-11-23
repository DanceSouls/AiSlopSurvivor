using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Drone Rebelle: hovers around the player, shoots the nearest enemy and grabs coins.</summary>
    public class RebelDrone : Companion
    {
        public float orbitRadius = 1.8f;
        public float hoverHeight = 1.6f;
        public float range = 7f;
        public float cooldown = 0.8f;
        public int baseDamage = 5;
        public float projectileSpeed = 18f;
        public float collectRadius = 2.5f;

        float timer, angle;

        void Update()
        {
            if (!GameManager.IsPlaying || owner == null) return;
            float dt = Time.deltaTime;
            angle += dt * 1.5f;
            Vector3 goal = owner.Position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * orbitRadius;
            goal.y = hoverHeight;
            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-6f * dt));
            Pickup.AttractInRadius(transform.position, collectRadius);

            timer -= dt;
            if (timer > 0f) return;
            Enemy target = EnemyRegistry.FindNearest(transform.position, range);
            if (target == null) return;
            timer = cooldown / (1f + 0.2f * owner.Inventory.Count(ItemPassive.BackupGenerator));
            GameConfig cfg = GameManager.Instance.config;
            if (cfg.structureBulletPrefab == null) return;
            Vector3 origin = transform.position;
            origin.y = cfg.projectileHeight;
            Vector3 dir = target.transform.position - origin;
            dir.y = 0f;
            dir.Normalize();
            SimpleProjectile p = PoolManager.Spawn(cfg.structureBulletPrefab, origin, Quaternion.LookRotation(dir));
            p.Launch(origin, dir, projectileSpeed, range + 1f, Mathf.Max(1, Mathf.RoundToInt(baseDamage + 1.5f * Engineering)));
        }
    }
}
