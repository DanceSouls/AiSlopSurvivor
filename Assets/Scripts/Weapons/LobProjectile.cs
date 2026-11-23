using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Thrown object (grenade, molotov): flies in an arc and lands on the target point.</summary>
    public class LobProjectile : MonoBehaviour, IPoolable
    {
        public float flightTime = 0.6f;
        public float arcHeight = 2.5f;
        public float spinSpeed = 540f;

        static readonly List<LobProjectile> active = new List<LobProjectile>();
        static readonly List<LobProjectile> scratch = new List<LobProjectile>();

        Weapon weapon;
        Vector3 from, to;
        float t;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        public void Launch(Weapon source, Vector3 start, Vector3 target)
        {
            weapon = source;
            from = start;
            to = target;
            t = 0f;
            transform.position = start;
        }

        void Update()
        {
            if (!GameManager.IsPlaying) return;
            t += Time.deltaTime / Mathf.Max(0.05f, flightTime);
            Vector3 p = Vector3.Lerp(from, to, t);
            p.y += arcHeight * 4f * t * (1f - t);
            transform.position = p;
            transform.Rotate(spinSpeed * Time.deltaTime, 0f, 0f, Space.Self);
            if (t >= 1f)
            {
                if (weapon != null && weapon.Owner != null) weapon.OnLobLanded(to);
                PoolManager.Despawn(gameObject);
            }
        }

        public void OnSpawned() => active.Add(this);
        public void OnDespawned() => active.Remove(this);

        public static void DespawnAll()
        {
            scratch.Clear();
            scratch.AddRange(active);
            foreach (LobProjectile l in scratch)
                if (l != null) PoolManager.Despawn(l.gameObject);
            active.Clear();
        }
    }
}
