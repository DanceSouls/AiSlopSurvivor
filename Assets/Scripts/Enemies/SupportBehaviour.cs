using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Assistant Collant: follows other enemies and "offers its help": +20 % speed and damage around it.</summary>
    public class SupportBehaviour : EnemyBehaviour
    {
        public float buffRadius = 3.5f;
        public float followDistance = 1.5f;
        public float tickInterval = 0.5f;

        static readonly List<Enemy> nearby = new List<Enemy>();
        float timer;

        public override bool UsesPathfinding => false; // follows other enemies

        public override Vector3 DesiredVelocity(Vector3 toPlayer, float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = tickInterval;
                Combat.EnemiesInRadius(transform.position, buffRadius, nearby, enemy);
                foreach (Enemy e in nearby) e.Buff(tickInterval + 0.2f);
                if (nearby.Count > 0 && Random.value < 0.1f)
                    DamagePopup.SpawnText(transform.position, "Je peux vous aider ?", new Color(1f, 0.95f, 0.5f), 1.2f);
            }

            Enemy friend = FindFriend();
            if (friend == null) return -toPlayer.normalized * enemy.CurrentSpeed * 0.5f;
            Vector3 to = Flat(friend.transform.position - transform.position);
            if (to.magnitude <= followDistance) return Vector3.zero;
            return to.normalized * enemy.CurrentSpeed;
        }

        Enemy FindFriend()
        {
            Enemy best = null;
            float bestSqr = float.MaxValue;
            foreach (Enemy e in EnemyRegistry.Active)
            {
                if (e == enemy || e == null || !e.IsAlive || e.IsDecoy || e.GetComponent<SupportBehaviour>() != null) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = e;
                }
            }
            return best;
        }
    }
}
