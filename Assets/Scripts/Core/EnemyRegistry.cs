using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Tracks living enemies for targeting (nearest enemy) and wave cleanup.</summary>
    public static class EnemyRegistry
    {
        static readonly List<Enemy> active = new List<Enemy>();
        static readonly List<Enemy> scratch = new List<Enemy>();

        public static IReadOnlyList<Enemy> Active => active;
        public static int Count => active.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => active.Clear();

        public static void Register(Enemy e)
        {
            if (!active.Contains(e)) active.Add(e);
        }

        public static void Unregister(Enemy e) => active.Remove(e);

        /// <summary>Nearest living enemy on the XZ plane within maxRange (meters), or null.</summary>
        public static Enemy FindNearest(Vector3 from, float maxRange)
        {
            Enemy best = null;
            float bestSqr = maxRange * maxRange;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy e = active[i];
                if (e == null || !e.IsAlive) continue;
                Vector3 d = e.transform.position - from;
                d.y = 0f;
                float sqr = d.sqrMagnitude - e.radius * e.radius;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = e;
                }
            }
            return best;
        }

        /// <summary>Removes every enemy without rewards (end of wave).</summary>
        public static void DespawnAll()
        {
            scratch.Clear();
            scratch.AddRange(active);
            foreach (Enemy e in scratch)
                if (e != null) e.Die(false);
            active.Clear();
        }
    }
}
