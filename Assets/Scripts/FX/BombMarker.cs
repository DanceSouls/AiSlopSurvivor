using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Telegraphed explosion: a growing red disc, then a blast that hurts the player.</summary>
    public class BombMarker : MonoBehaviour, IPoolable
    {
        static readonly List<BombMarker> active = new List<BombMarker>();
        static readonly List<BombMarker> scratch = new List<BombMarker>();

        float radius, delay, elapsed;
        int damage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        public static void Spawn(Vector3 pos, float radius, float delay, int damage)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.config.bombMarkerPrefab == null)
            {
                Combat.HostileExplosion(pos, radius, damage);
                return;
            }
            pos.y = 0.04f;
            BombMarker m = PoolManager.Spawn(gm.config.bombMarkerPrefab, pos, Quaternion.identity);
            m.radius = radius;
            m.delay = delay;
            m.damage = damage;
            m.elapsed = 0f;
            m.transform.localScale = new Vector3(0.1f, 0.02f, 0.1f);
        }

        void Update()
        {
            if (!GameManager.IsPlaying) return;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, delay));
            float d = radius * 2f * t;
            transform.localScale = new Vector3(d, 0.02f, d);
            if (elapsed >= delay)
            {
                Vector3 p = transform.position;
                PoolManager.Despawn(gameObject);
                Combat.HostileExplosion(new Vector3(p.x, 0.5f, p.z), radius, damage);
            }
        }

        public void OnSpawned() => active.Add(this);
        public void OnDespawned() => active.Remove(this);

        public static void ClearAll()
        {
            scratch.Clear();
            scratch.AddRange(active);
            foreach (BombMarker b in scratch)
                if (b != null) PoolManager.Despawn(b.gameObject);
            active.Clear();
        }
    }
}
