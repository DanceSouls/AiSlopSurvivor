using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Floating number (GDD 13.2: distinct colors for crits, dodges and heals).</summary>
    public class DamagePopup : MonoBehaviour, IPoolable
    {
        public static readonly Color DamageColor = Color.white;
        public static readonly Color CritColor = new Color(1f, 0.85f, 0.2f);
        public static readonly Color HealColor = new Color(0.35f, 1f, 0.45f);
        public static readonly Color DodgeColor = new Color(0.7f, 0.7f, 0.75f);
        public static readonly Color PlayerHitColor = new Color(1f, 0.3f, 0.3f);

        public TextMesh text;
        public float lifetime = 0.7f;
        public float riseSpeed = 1.6f;
        public float critScale = 1.4f;

        static Camera cachedCamera;
        float elapsed;
        Color color;
        Vector3 baseScale;
        bool scaleCached;

        public static void Spawn(Vector3 worldPos, string message, Color color, bool big = false)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.config == null || gm.config.damagePopupPrefab == null) return;
            Vector3 jitter = new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.2f, 0.2f));
            DamagePopup p = PoolManager.Spawn(gm.config.damagePopupPrefab, worldPos + Vector3.up * 1.3f + jitter, Quaternion.identity);
            p.Show(message, color, big);
        }

        public void Show(string message, Color c, bool big)
        {
            if (!scaleCached)
            {
                baseScale = transform.localScale;
                scaleCached = true;
            }
            elapsed = 0f;
            color = c;
            transform.localScale = baseScale * (big ? critScale : 1f);
            if (text != null)
            {
                text.text = message;
                text.color = c;
            }
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.timeScale <= 0f) dt = 0f;
            elapsed += dt;
            transform.position += Vector3.up * riseSpeed * dt;

            if (cachedCamera == null) cachedCamera = Camera.main;
            if (cachedCamera != null) transform.rotation = cachedCamera.transform.rotation;

            if (text != null)
            {
                Color c = color;
                c.a = 1f - Mathf.Clamp01((elapsed - lifetime * 0.5f) / (lifetime * 0.5f));
                text.color = c;
            }
            if (elapsed >= lifetime) PoolManager.Despawn(gameObject);
        }

        public void OnSpawned() => elapsed = 0f;
        public void OnDespawned() { }
    }
}
