using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Pooled projectile without rigidbody: each frame it sweeps a capsule between its old and new
    /// position, so fast shots never tunnel through enemies.
    /// </summary>
    public abstract class ProjectileBase : MonoBehaviour, IPoolable
    {
        [Tooltip("Hit radius in meters at scale 1 (matches the visual sphere).")]
        public float radius = 0.12f;

        public static readonly List<ProjectileBase> Active = new List<ProjectileBase>();
        static readonly List<ProjectileBase> scratch = new List<ProjectileBase>();
        static readonly Collider[] hitBuffer = new Collider[32];
        static readonly float[] distBuffer = new float[32];

        protected Vector3 direction;
        protected float speed;
        protected float remainingDistance;
        protected float sizeMultiplier = 1f;
        protected int bouncesLeft;
        Vector3 baseScale;
        bool scaleCached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();

        protected abstract int HitMask { get; }

        /// <summary>Return true to keep flying (pierce / ignored collider), false to stop.</summary>
        protected abstract bool OnHit(Collider other);

        protected virtual void OnBounce() { }

        void CacheScale()
        {
            if (scaleCached) return;
            baseScale = transform.localScale;
            scaleCached = true;
        }

        protected void Begin(Vector3 position, Vector3 dir, float speedMeters, float rangeMeters, float size)
        {
            CacheScale();
            direction = dir.normalized;
            speed = speedMeters;
            remainingDistance = rangeMeters;
            bouncesLeft = 0;
            sizeMultiplier = Mathf.Max(0.1f, size);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            transform.localScale = baseScale * sizeMultiplier;
        }

        void Update()
        {
            if (!GameManager.IsPlaying) return;

            float step = speed * Time.deltaTime;
            Vector3 start = transform.position;
            Vector3 end = start + direction * step;

            int n = Physics.OverlapCapsuleNonAlloc(start, end, radius * sizeMultiplier, hitBuffer, HitMask, QueryTriggerInteraction.Collide);
            if (n > 0)
            {
                SortByDistance(n, start);
                for (int i = 0; i < n; i++)
                {
                    if (!OnHit(hitBuffer[i]))
                    {
                        Despawn();
                        return;
                    }
                }
            }

            remainingDistance -= step;
            GameConfig cfg = GameManager.Instance.config;
            if (bouncesLeft > 0 && cfg.IsOutsideArena(end, 0f))
            {
                // Bounce on the arena edge (Disquettes de Combat).
                if (Mathf.Abs(end.x) > cfg.arenaHalfSize.x) direction.x = -direction.x;
                if (Mathf.Abs(end.z) > cfg.arenaHalfSize.y) direction.z = -direction.z;
                end = cfg.ClampToArena(end, 0.05f);
                bouncesLeft--;
                OnBounce();
                transform.rotation = Quaternion.LookRotation(direction);
            }
            transform.position = end;
            if (remainingDistance <= 0f || cfg.IsOutsideArena(end, 1f)) Despawn();
        }

        static void SortByDistance(int n, Vector3 from)
        {
            for (int i = 0; i < n; i++) distBuffer[i] = (hitBuffer[i].transform.position - from).sqrMagnitude;
            for (int i = 1; i < n; i++) // insertion sort (n is small)
            {
                Collider c = hitBuffer[i];
                float d = distBuffer[i];
                int j = i - 1;
                while (j >= 0 && distBuffer[j] > d)
                {
                    hitBuffer[j + 1] = hitBuffer[j];
                    distBuffer[j + 1] = distBuffer[j];
                    j--;
                }
                hitBuffer[j + 1] = c;
                distBuffer[j + 1] = d;
            }
        }

        public void Despawn() => PoolManager.Despawn(gameObject);

        public virtual void OnSpawned()
        {
            CacheScale();
            Active.Add(this);
        }

        public virtual void OnDespawned() => Active.Remove(this);

        public static void DespawnAll()
        {
            scratch.Clear();
            scratch.AddRange(Active);
            foreach (ProjectileBase p in scratch)
                if (p != null) p.Despawn();
            Active.Clear();
        }
    }
}
