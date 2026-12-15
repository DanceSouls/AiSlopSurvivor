using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Scraper Voleur: steals coins on the ground, then runs away. Kill it to get them back.</summary>
    public class ScraperBehaviour : EnemyBehaviour
    {
        public float searchRadius = 15f;
        public int maxStolen = 5;
        public float fleeSpeedMultiplier = 1.15f;

        int stolen;
        Pickup target;

        public override void OnInit(Enemy owner)
        {
            base.OnInit(owner);
            stolen = 0;
            target = null;
        }

        public override bool UsesPathfinding => false; // goes for coins, not for the player

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            if (stolen < maxStolen)
            {
                if (target == null || !target.IsAvailable) target = Pickup.FindNearestCoin(transform.position, searchRadius);
                if (target != null)
                {
                    Vector3 to = Flat(target.transform.position - transform.position);
                    if (to.magnitude < enemy.radius + 0.4f)
                    {
                        stolen += target.value;
                        target.Steal();
                        target = null;
                        DamagePopup.SpawnText(transform.position, "Data vacuumed", new Color(0.5f, 1f, 0.6f), 0.6f);
                    }
                    else return to.normalized * enemy.CurrentSpeed;
                }
            }
            // Flee from the player when carrying loot (or nothing to steal).
            Vector3 away = -toPlayer.normalized;
            if (toPlayer.magnitude > 12f && stolen == 0) away = toPlayer.normalized * 0.3f;
            Vector3 v = away * enemy.CurrentSpeed * fleeSpeedMultiplier;
            // Slide along arena edges instead of pinning in a corner.
            GameConfig cfg = GameManager.Instance.config;
            Vector3 next = transform.position + v * 0.5f;
            if (cfg.IsOutsideArena(next, -1.5f)) v = new Vector3(-v.z, 0f, v.x);
            return v;
        }

        public override void OnDeath(bool killed)
        {
            if (killed && stolen > 0) Pickup.SpawnCoins(transform.position, stolen);
            stolen = 0;
        }
    }
}
