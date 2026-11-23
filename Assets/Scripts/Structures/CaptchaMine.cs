using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Mines Captcha: explodes when an enemy steps on it.</summary>
    public class CaptchaMine : Structure
    {
        public float triggerRadius = 0.6f;
        public float explosionRadius = 2.2f;
        public int baseDamage = 12;
        public float damagePerEngineering = 3f;

        void Update()
        {
            if (!GameManager.IsPlaying || owner == null) return;
            if (FindEnemyWithin(triggerRadius) == null) return;
            int dmg = Mathf.Max(1, Mathf.RoundToInt((baseDamage + damagePerEngineering * Engineering) * power));
            Combat.ExplodeFlat(transform.position, explosionRadius, dmg);
            PoolManager.Despawn(gameObject);
        }
    }
}
