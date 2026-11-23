using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Red pulsing disc shown before an enemy appears ("attaques annoncées", GDD 1.2).</summary>
    public class SpawnMarker : MonoBehaviour, IPoolable
    {
        public float pulseSpeed = 12f;

        public static readonly List<SpawnMarker> Active = new List<SpawnMarker>();
        static readonly List<SpawnMarker> scratch = new List<SpawnMarker>();
        public static int Pending => Active.Count;

        Action onDone;
        float duration;
        float elapsed;
        Vector3 baseScale;
        bool scaleCached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();

        float sizeMultiplier = 1f;

        public void Begin(float time, Action done, float size = 1f)
        {
            sizeMultiplier = size;
            duration = time;
            elapsed = 0f;
            onDone = done;
        }

        void Update()
        {
            if (!GameManager.IsPlaying) return;
            elapsed += Time.deltaTime;
            float grow = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float pulse = 0.85f + 0.15f * Mathf.Sin(elapsed * pulseSpeed);
            transform.localScale = new Vector3(baseScale.x * grow * pulse * sizeMultiplier, baseScale.y, baseScale.z * grow * pulse * sizeMultiplier);

            if (elapsed >= duration)
            {
                Action cb = onDone;
                onDone = null;
                PoolManager.Despawn(gameObject);
                cb?.Invoke();
            }
        }

        public void OnSpawned()
        {
            if (!scaleCached)
            {
                baseScale = transform.localScale;
                scaleCached = true;
            }
            Active.Add(this);
        }

        public void OnDespawned()
        {
            Active.Remove(this);
            transform.localScale = baseScale;
        }

        public static void CancelAll()
        {
            scratch.Clear();
            scratch.AddRange(Active);
            foreach (SpawnMarker m in scratch)
            {
                if (m == null) continue;
                m.onDone = null;
                PoolManager.Despawn(m.gameObject);
            }
            Active.Clear();
        }
    }
}
