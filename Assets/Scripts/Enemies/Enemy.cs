using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Common enemy logic: health, wave scaling (GDD 9.4), contact damage, knockback, coin drops.
    /// Movement comes from an EnemyBehaviour on the same object.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Enemy : MonoBehaviour, IPoolable
    {
        [Tooltip("Body radius on the XZ plane (m), used for contact damage.")]
        public float radius = 0.5f;
        [Tooltip("Y position of the object's center when standing on the floor.")]
        public float height = 0.5f;
        [Tooltip("How fast knockback fades (m/s²).")]
        public float knockbackDecay = 25f;

        public EnemyDefinition Definition { get; private set; }
        public int MaxHp { get; private set; }
        public int Hp { get; private set; }
        public int Damage { get; private set; }
        /// <summary>Movement speed in m/s.</summary>
        public float Speed { get; private set; }
        public bool IsAlive { get; private set; }
        public HitFlash Flash => flash;

        Rigidbody body;
        EnemyBehaviour behaviour;
        HitFlash flash;
        Vector3 knockbackVelocity;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            behaviour = GetComponent<EnemyBehaviour>();
            flash = GetComponent<HitFlash>();
        }

        public void Init(EnemyDefinition def, int wave, GameConfig cfg)
        {
            Definition = def;
            int w = Mathf.Max(0, wave - 1);
            MaxHp = Mathf.Max(1, Mathf.RoundToInt(def.maxHp * (1f + cfg.enemyHpPerWave * w)));
            Hp = MaxHp;
            Damage = Mathf.Max(1, Mathf.RoundToInt(def.damage * (1f + cfg.enemyDamagePerWave * w)));
            Speed = cfg.ToMeters(def.speed);
            knockbackVelocity = Vector3.zero;
            IsAlive = true;
            EnemyRegistry.Register(this);
            if (behaviour != null) behaviour.OnInit(this);
        }

        public void OnSpawned()
        {
            knockbackVelocity = Vector3.zero;
            if (body != null) body.linearVelocity = Vector3.zero;
        }

        public void OnDespawned()
        {
            IsAlive = false;
            EnemyRegistry.Unregister(this);
            if (body != null) body.linearVelocity = Vector3.zero;
            if (flash != null) flash.Restore();
        }

        void FixedUpdate()
        {
            if (!IsAlive || !GameManager.IsPlaying) return;
            PlayerController player = GameManager.Instance.Player;
            if (player == null) return;

            float dt = Time.fixedDeltaTime;
            Vector3 toPlayer = player.Position - transform.position;
            toPlayer.y = 0f;

            Vector3 desired = behaviour != null
                ? behaviour.DesiredVelocity(toPlayer, dt)
                : toPlayer.normalized * Speed;

            body.linearVelocity = desired + knockbackVelocity;
            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDecay * dt);

            // Contact damage (distance based: enemies and player don't physically collide).
            float contact = radius + player.radius + 0.05f;
            if (toPlayer.sqrMagnitude <= contact * contact && !player.Health.IsDead)
            {
                if (player.Health.TakeHit(Damage) && Definition.slowOnHit > 0f)
                    player.ApplySlow(Definition.slowOnHit, Definition.slowDuration);
            }
        }

        public void TakeDamage(int amount, bool crit, Vector3 knockback)
        {
            if (!IsAlive) return;
            Hp -= amount;
            DamagePopup.Spawn(transform.position, amount.ToString(), crit ? DamagePopup.CritColor : DamagePopup.DamageColor, crit);
            if (flash != null) flash.Flash(0.08f);

            knockback.y = 0f;
            knockbackVelocity += knockback * (1f - Definition.knockbackResistance);

            if (Hp <= 0) Die(true);
        }

        /// <summary>killed = true: drops coins and counts as a kill. false: silently removed (end of wave).</summary>
        public void Die(bool killed)
        {
            if (!IsAlive) return;
            IsAlive = false;

            if (killed)
            {
                GameManager gm = GameManager.Instance;
                if (gm != null)
                {
                    gm.RegisterKill(this);
                    DropCoins(gm.config);
                }
            }
            PoolManager.Despawn(gameObject);
        }

        void DropCoins(GameConfig cfg)
        {
            if (cfg.coinPrefab == null || Random.value > Definition.coinDropChance) return;
            for (int i = 0; i < Definition.coinDrop; i++)
            {
                Vector2 r = Random.insideUnitCircle * 0.6f;
                Vector3 pos = cfg.ClampToArena(transform.position + new Vector3(r.x, 0f, r.y), 0.3f);
                pos.y = 0.25f;
                Coin c = PoolManager.Spawn(cfg.coinPrefab, pos, Quaternion.identity);
                c.value = 1;
            }
        }
    }
}
