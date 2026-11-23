using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Ground zone dealing damage over time: player fire puddles (molotov) or hostile hazards
    /// (slop puddles, heat zones). The flat cylinder visual is the hitbox.
    /// </summary>
    public class DamageZone : MonoBehaviour, IPoolable
    {
        static readonly List<DamageZone> active = new List<DamageZone>();
        static readonly List<DamageZone> scratch = new List<DamageZone>();
        static readonly List<Enemy> enemies = new List<Enemy>();

        bool hostile;
        float radius, duration, tickInterval, warmup, elapsed, tickTimer;
        int hostileDamage;
        Weapon weapon;
        float playerDamage;
        float baseHeightScale = 0.02f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        /// <summary>Hurts the player. Warmup = telegraph time before it deals damage.</summary>
        public void BeginHostile(float r, float time, float tick, int damage, float warm)
        {
            hostile = true;
            hostileDamage = damage;
            weapon = null;
            Setup(r, time, tick, warm);
        }

        /// <summary>Hurts enemies with the weapon's on-hit effects.</summary>
        public void BeginPlayer(Weapon source, float r, float time, float tick, float damage)
        {
            hostile = false;
            weapon = source;
            playerDamage = damage;
            Setup(r, time, tick, 0f);
        }

        void Setup(float r, float time, float tick, float warm)
        {
            radius = r;
            duration = time;
            tickInterval = Mathf.Max(0.1f, tick);
            warmup = warm;
            elapsed = 0f;
            tickTimer = 0f;
            UpdateScale();
        }

        void UpdateScale()
        {
            float f = warmup > 0f && elapsed < warmup ? Mathf.Lerp(0.3f, 1f, elapsed / warmup) : 1f;
            transform.localScale = new Vector3(radius * 2f * f, baseHeightScale, radius * 2f * f);
        }

        void Update()
        {
            if (!GameManager.IsPlaying) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            UpdateScale();
            if (elapsed >= warmup)
            {
                tickTimer -= dt;
                if (tickTimer <= 0f)
                {
                    tickTimer = tickInterval;
                    Tick();
                }
            }
            if (elapsed >= warmup + duration) PoolManager.Despawn(gameObject);
        }

        void Tick()
        {
            Vector3 c = transform.position;
            if (hostile)
            {
                PlayerController p = GameManager.Instance.Player;
                if (p == null) return;
                Vector3 d = p.Position - c;
                d.y = 0f;
                if (d.magnitude <= radius + p.radius * 0.5f) p.Health.TakeHit(hostileDamage, HitSource.Hazard);
            }
            else if (weapon != null && weapon.Owner != null)
            {
                Combat.EnemiesInRadius(c, radius, enemies);
                foreach (Enemy e in enemies.ToArray())
                    Combat.HitEnemy(e, weapon, playerDamage, e.transform.position - c, 1f, false);
            }
        }

        public void OnSpawned() => active.Add(this);
        public void OnDespawned() => active.Remove(this);

        public static void ClearAll()
        {
            scratch.Clear();
            scratch.AddRange(active);
            foreach (DamageZone z in scratch)
                if (z != null) PoolManager.Despawn(z.gameObject);
            active.Clear();
        }
    }
}
