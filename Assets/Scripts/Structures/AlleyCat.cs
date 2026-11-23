using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Chat de Gouttière: hunts small enemies (spams, Mains à Six Doigts, review bots).</summary>
    public class AlleyCat : Companion
    {
        public float speed = 7f;
        public float huntRange = 10f;
        public float biteRange = 0.8f;
        public float biteCooldown = 0.5f;
        public int baseDamage = 8;

        float timer;

        void Update()
        {
            if (!GameManager.IsPlaying || owner == null) return;
            float dt = Time.deltaTime;
            timer -= dt;
            Enemy prey = FindPrey();
            Vector3 goal = prey != null ? prey.transform.position : owner.Position + new Vector3(1.2f, 0f, -0.8f);
            Vector3 to = goal - transform.position;
            to.y = 0f;
            float stop = prey != null ? biteRange * 0.7f : 0.8f;
            if (to.magnitude > stop)
            {
                transform.position += to.normalized * Mathf.Min(to.magnitude, speed * dt);
                transform.rotation = Quaternion.LookRotation(to.normalized);
            }
            if (prey != null && to.magnitude <= biteRange && timer <= 0f)
            {
                timer = biteCooldown;
                prey.TakeDamage(new DamageInfo { amount = Mathf.Max(1, Mathf.RoundToInt(baseDamage + 2f * Engineering)), knockback = to.normalized * 2f });
            }
        }

        Enemy FindPrey()
        {
            Enemy best = null;
            float bestSqr = huntRange * huntRange;
            foreach (Enemy e in EnemyRegistry.Active)
            {
                if (e == null || !e.IsAlive || !e.HasTag(EnemyTag.Small)) continue;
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
