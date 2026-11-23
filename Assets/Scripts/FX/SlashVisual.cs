using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Short-lived flat shape showing a melee hit area.</summary>
    public class SlashVisual : MonoBehaviour, IPoolable
    {
        public float lifetime = 0.12f;
        float elapsed;
        Vector3 startScale;

        public static void Spawn(Vector3 origin, Vector3 dir, float range, float arc, float width)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.config.slashPrefab == null) return;
            dir.y = 0f;
            dir.Normalize();
            float w = arc <= 0f ? width : Mathf.Max(width, 2f * range * Mathf.Sin(Mathf.Min(arc, 180f) * 0.5f * Mathf.Deg2Rad));
            Vector3 pos = origin + dir * range * 0.5f;
            pos.y = 0.08f;
            SlashVisual s = PoolManager.Spawn(gm.config.slashPrefab, pos, Quaternion.LookRotation(dir));
            s.startScale = new Vector3(w, 0.04f, range);
            s.transform.localScale = s.startScale;
            s.elapsed = 0f;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / lifetime);
            transform.localScale = new Vector3(startScale.x * (1f - 0.5f * t), startScale.y, startScale.z * (1f - 0.3f * t));
            if (elapsed >= lifetime) PoolManager.Despawn(gameObject);
        }

        public void OnSpawned() => elapsed = 0f;
        public void OnDespawned() { }
    }
}
