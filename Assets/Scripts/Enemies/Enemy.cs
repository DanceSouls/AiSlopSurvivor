using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Spawn-time variations of an enemy (elites, mutations, decoys, splits).</summary>
    public struct SpawnOptions
    {
        public EliteKind elite;
        public Mutation mutation;
        public bool decoy;
        public bool armored;
        public float hpMultiplier;  // 0 = 1
        public float scaleMultiplier; // 0 = 1
    }

    /// <summary>
    /// Common enemy logic: health, wave scaling (GDD 9.4), statuses, contact damage, knockback, rewards,
    /// elites and mutations (GDD 9.2). Movement comes from an EnemyBehaviour on the same object.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Enemy : MonoBehaviour, IPoolable
    {
        [Tooltip("Body radius on the XZ plane (m), used for contact damage and area hits.")]
        public float radius = 0.5f;
        [Tooltip("Y position of the object's center when standing on the floor.")]
        public float height = 0.5f;
        [Tooltip("How fast knockback fades (m/s²).")]
        public float knockbackDecay = 25f;

        public EnemyDefinition Definition { get; private set; }
        public int Wave { get; private set; }
        public int MaxHp { get; private set; }
        public int Hp { get; private set; }
        /// <summary>Base damage after wave scaling.</summary>
        public int Damage { get; private set; }
        /// <summary>Base movement speed in m/s.</summary>
        public float Speed { get; private set; }
        public bool IsAlive { get; private set; }
        public EnemyTag Tags { get; private set; }
        public EliteKind Elite { get; private set; }
        public Mutation Mutation { get; private set; }
        public bool IsDecoy { get; private set; }
        public bool IsElite => Elite != EliteKind.None;
        public bool IsBoss => (Tags & EnemyTag.Boss) != 0;
        public bool IsMarked { get; private set; }
        public bool IsStunned => stunTimer > 0f;
        public bool CanSummon => summonBlockTimer <= 0f && IsAlive && !IsStunned;
        public HitFlash Flash => flash;
        public Rigidbody Body => body;
        /// <summary>Flat direction toward the player along a path around obstacles (straight when in sight).</summary>
        public Vector3 NavDirection { get; private set; }

        const float NavInterval = 0.1f;
        float navTimer;

        /// <summary>Current speed including slows and support buffs.</summary>
        public float CurrentSpeed => IsStunned ? 0f : Speed * (1f - (slowTimer > 0f ? slowAmount : 0f)) * (buffTimer > 0f ? 1.2f : 1f);
        /// <summary>Damage dealt right now (support buffs).</summary>
        public int CurrentDamage => Mathf.Max(1, Mathf.RoundToInt(Damage * (buffTimer > 0f ? 1.2f : 1f)));

        Rigidbody body;
        EnemyBehaviour behaviour;
        HitFlash flash;
        Vector3 knockbackVelocity;
        Vector3 pullVelocity;
        Vector3 baseScale;
        float baseRadius, baseHeight;
        bool baseCached;

        float slowAmount, slowTimer, stunTimer, buffTimer, summonBlockTimer, markTimer;
        float burnDps, burnTimer, burnAccumulator;
        float summonTimer;
        Weapon lastHitWeapon;

        static readonly Color EliteTint = new Color(1f, 0.82f, 0.25f);
        static readonly Color ArmoredTint = new Color(0.55f, 0.6f, 0.68f);
        static readonly Color ExplodeTint = new Color(1f, 0.35f, 0.15f);
        static readonly Color SplitTint = new Color(0.35f, 1f, 0.4f);
        static readonly Color BurstTint = new Color(0.3f, 0.9f, 1f);
        static readonly Color BurnColor = new Color(1f, 0.55f, 0.15f);

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            behaviour = GetComponent<EnemyBehaviour>();
            flash = GetComponent<HitFlash>();
            CacheBase();
        }

        void CacheBase()
        {
            if (baseCached) return;
            baseScale = transform.localScale;
            baseRadius = radius;
            baseHeight = height;
            baseCached = true;
        }

        public bool HasTag(EnemyTag t) => (Tags & t) != 0;

        public void Init(EnemyDefinition def, int wave, SpawnOptions opts)
        {
            CacheBase();
            GameManager gm = GameManager.Instance;
            GameConfig cfg = gm.config;
            Definition = def;
            Wave = wave;
            Elite = def.canBeElite ? opts.elite : EliteKind.None;
            Mutation = def.canBeElite ? opts.mutation : Mutation.None;
            IsDecoy = opts.decoy;
            Tags = def.tags;
            if (IsElite) Tags |= EnemyTag.Elite;
            if (opts.armored || Elite == EliteKind.Armored) Tags |= EnemyTag.Armored;
            if (Elite == EliteKind.Summoner) Tags |= EnemyTag.Summoner;
            if (def.isBoss) Tags |= EnemyTag.Boss;

            int w = Mathf.Max(0, wave - 1);
            float temp = gm.TemperatureMultiplier;
            float hp = def.maxHp * (1f + cfg.enemyHpPerWave * w) * gm.Slop.HpMultiplier * temp;
            if (IsElite) hp *= cfg.eliteHpMultiplier;
            if (opts.hpMultiplier > 0f) hp *= opts.hpMultiplier;
            MaxHp = IsDecoy ? 1 : Mathf.Max(1, Mathf.RoundToInt(hp));
            Hp = MaxHp;
            Damage = Mathf.Max(1, Mathf.RoundToInt(def.damage * (1f + cfg.enemyDamagePerWave * w) * gm.Slop.DamageMultiplier * temp));
            Speed = cfg.ToMeters(def.speed) * gm.Slop.SpeedMultiplier * (Elite == EliteKind.Fast ? 1.4f : 1f);

            float scale = (IsElite ? cfg.eliteScale : 1f) * (opts.scaleMultiplier > 0f ? opts.scaleMultiplier : 1f);
            transform.localScale = baseScale * scale;
            radius = baseRadius * scale;
            height = baseHeight * scale;
            Vector3 p = transform.position;
            p.y = height;
            transform.position = p;
            body.position = p;

            knockbackVelocity = pullVelocity = Vector3.zero;
            NavDirection = Vector3.zero;
            navTimer = Random.value * NavInterval;
            slowTimer = stunTimer = buffTimer = summonBlockTimer = markTimer = burnTimer = 0f;
            burnAccumulator = 0f;
            IsMarked = false;
            lastHitWeapon = null;
            summonTimer = Random.Range(2f, 4f);
            IsAlive = true;
            EnemyRegistry.Register(this);

            if (flash != null)
            {
                if (IsElite) flash.SetTint(EliteTint);
                else if (HasTag(EnemyTag.Armored) && !def.tags.HasFlag(EnemyTag.Armored)) flash.SetTint(ArmoredTint);
                else if (Mutation == Mutation.ExplodeOnDeath) flash.SetTint(ExplodeTint);
                else if (Mutation == Mutation.SplitOnDeath) flash.SetTint(SplitTint);
                else if (Mutation == Mutation.BurstFire) flash.SetTint(BurstTint);
                else flash.SetTint(null);
            }

            if (behaviour != null) behaviour.OnInit(this);
        }

        public void OnSpawned()
        {
            knockbackVelocity = pullVelocity = Vector3.zero;
            if (body != null) body.linearVelocity = Vector3.zero;
        }

        public void OnDespawned()
        {
            IsAlive = false;
            EnemyRegistry.Unregister(this);
            if (body != null) body.linearVelocity = Vector3.zero;
            if (flash != null)
            {
                flash.SetTint(null);
                flash.Restore();
            }
            if (baseCached)
            {
                transform.localScale = baseScale;
                radius = baseRadius;
                height = baseHeight;
            }
        }

        // ---------------- Statuses ----------------

        public void ApplySlow(float amount, float duration)
        {
            if (!IsAlive || duration <= 0f) return;
            if (IsBoss) amount *= 0.5f;
            slowAmount = slowTimer > 0f ? Mathf.Max(slowAmount, amount) : amount;
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyStun(float duration)
        {
            if (!IsAlive || duration <= 0f) return;
            if (IsBoss) duration *= 0.2f;
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public void ApplyBurn(float dps, float duration, Weapon source)
        {
            if (!IsAlive || dps <= 0f || duration <= 0f) return;
            burnDps = Mathf.Max(burnTimer > 0f ? burnDps : 0f, dps);
            burnTimer = Mathf.Max(burnTimer, duration);
            if (source != null) lastHitWeapon = source;
        }

        public void Mark()
        {
            IsMarked = true;
            markTimer = 5f;
        }

        public void BlockSummons(float duration) => summonBlockTimer = Mathf.Max(summonBlockTimer, duration);
        public void Buff(float duration) => buffTimer = Mathf.Max(buffTimer, duration);
        public void AddPull(Vector3 velocity)
        {
            if (!IsBoss) pullVelocity = velocity;
        }

        // ---------------- Update ----------------

        void FixedUpdate()
        {
            if (!IsAlive || !GameManager.IsPlaying) return;
            GameManager gm = GameManager.Instance;
            PlayerController player = gm.Player;
            if (player == null) return;

            float dt = Time.fixedDeltaTime;
            TickStatuses(dt);
            if (!IsAlive) return;

            Vector3 toPlayer = player.Position - transform.position;
            toPlayer.y = 0f;

            bool pathing = !HasTag(EnemyTag.Flying) && (behaviour == null || behaviour.UsesPathfinding);
            UpdateNavigation(toPlayer, pathing, dt);

            Vector3 desired = Vector3.zero;
            if (!IsStunned)
                desired = behaviour != null ? behaviour.DesiredVelocity(toPlayer, dt) : toPlayer.normalized * CurrentSpeed;
            if (!IsAlive) return; // the behaviour may have removed it (drone leaving the arena)
            if (pathing) desired = SteerAroundObstacles(desired, toPlayer);

            body.linearVelocity = desired + knockbackVelocity + pullVelocity;
            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDecay * dt);
            pullVelocity = Vector3.MoveTowards(pullVelocity, Vector3.zero, 20f * dt);

            // Elite summoner
            if (Elite == EliteKind.Summoner && CanSummon)
            {
                summonTimer -= dt;
                if (summonTimer <= 0f)
                {
                    summonTimer = 5f;
                    gm.spawner.SpawnSummon(transform.position, 2);
                }
            }

            // Contact damage (distance based: enemies and player don't physically collide).
            if (Definition.contactDamage && !IsDecoy && !IsStunned && !player.Health.IsDead)
            {
                float contact = radius + player.radius + 0.05f;
                if (toPlayer.sqrMagnitude <= contact * contact)
                {
                    if (player.Health.TakeHit(CurrentDamage, HitSource.Contact) && Definition.slowOnHit > 0f)
                        player.ApplySlow(Definition.slowOnHit, Definition.slowDuration);
                }
            }
        }

        // ---------------- Pathfinding ----------------

        /// <summary>Refreshes NavDirection a few times per second (staggered between enemies).</summary>
        void UpdateNavigation(Vector3 toPlayer, bool pathing, float dt)
        {
            navTimer -= dt;
            if (!pathing)
            {
                NavDirection = toPlayer.sqrMagnitude > 1e-6f ? toPlayer.normalized : NavDirection;
                return;
            }
            if (navTimer > 0f && NavDirection != Vector3.zero) return;
            navTimer = NavInterval;
            NavDirection = EnemyNavigation.Direction(transform.position, toPlayer);
        }

        /// <summary>
        /// Behaviours aim at the player; when an obstacle is in the way, the part of their velocity that heads
        /// for the player is turned toward the path instead (fleeing and strafing are left alone).
        /// </summary>
        Vector3 SteerAroundObstacles(Vector3 desired, Vector3 toPlayer)
        {
            float speed = desired.magnitude;
            if (speed < 1e-3f || toPlayer.sqrMagnitude < 1e-6f || NavDirection == Vector3.zero) return desired;
            Vector3 straight = toPlayer.normalized;
            if (Vector3.Dot(desired / speed, straight) < 0.3f) return desired;
            float angle = Vector3.SignedAngle(straight, NavDirection, Vector3.up);
            if (Mathf.Abs(angle) < 1f) return desired;
            Vector3 v = Quaternion.AngleAxis(angle, Vector3.up) * desired;
            v.y = 0f;
            return v.normalized * speed;
        }

        void TickStatuses(float dt)
        {
            if (slowTimer > 0f) slowTimer -= dt;
            if (stunTimer > 0f) stunTimer -= dt;
            if (buffTimer > 0f) buffTimer -= dt;
            if (summonBlockTimer > 0f) summonBlockTimer -= dt;
            if (markTimer > 0f)
            {
                markTimer -= dt;
                if (markTimer <= 0f) IsMarked = false;
            }
            if (burnTimer > 0f)
            {
                burnTimer -= dt;
                burnAccumulator += burnDps * dt;
                if (burnAccumulator >= 1f)
                {
                    int dmg = Mathf.FloorToInt(burnAccumulator);
                    burnAccumulator -= dmg;
                    TakeDamage(new DamageInfo { amount = dmg, weapon = lastHitWeapon, useColor = true, color = BurnColor });
                }
            }
        }

        // ---------------- Damage & death ----------------

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;

            if (IsDecoy)
            {
                DamagePopup.SpawnText(transform.position, "Hallucination !", new Color(0.7f, 0.8f, 1f), 0.7f);
                Die(false);
                return;
            }

            int amount = info.amount;
            if (HasTag(EnemyTag.Armored) && !(info.weapon != null && info.weapon.Definition.bonusVsTag == EnemyTag.Armored))
                amount = Mathf.Max(1, Mathf.CeilToInt(amount * 0.6f));

            Hp -= amount;
            if (info.weapon != null) lastHitWeapon = info.weapon;
            if (!info.hidePopup)
            {
                Color c = info.useColor ? info.color : (info.crit ? DamagePopup.CritColor : DamagePopup.DamageColor);
                DamagePopup.Spawn(transform.position, amount.ToString(), c, info.crit);
            }
            if (flash != null) flash.Flash(0.08f);

            if (!IsBoss)
            {
                Vector3 kb = info.knockback;
                kb.y = 0f;
                knockbackVelocity += kb * (1f - Definition.knockbackResistance);
            }
            if (behaviour != null) behaviour.OnDamaged(info);

            if (Hp <= 0) Die(true);
        }

        /// <summary>Instant kill (Alt+F4, negative prompt...). Ignored by bosses unless forced.</summary>
        public void Kill(bool force = false)
        {
            if (!IsAlive || (IsBoss && !force)) return;
            Hp = 0;
            Die(true);
        }

        /// <summary>killed = true: rewards, mutations, counts as a kill. false: silently removed (end of wave).</summary>
        public void Die(bool killed)
        {
            if (!IsAlive) return;
            IsAlive = false;
            Vector3 pos = transform.position;
            if (behaviour != null) behaviour.OnDeath(killed);

            GameManager gm = GameManager.Instance;
            if (killed && gm != null)
            {
                if (!IsDecoy)
                {
                    DropRewards(gm);
                    TriggerMutation(gm, pos);
                }
                gm.RegisterKill(this, lastHitWeapon);
            }
            PoolManager.Despawn(gameObject);
        }

        void DropRewards(GameManager gm)
        {
            GameConfig cfg = gm.config;
            if (Random.value <= Definition.coinDropChance)
            {
                float amount = Definition.coinDrop * (1f + cfg.coinDropPerWave * (Wave - 1)) * (IsElite ? 3f : 1f);
                int coins = Mathf.FloorToInt(amount);
                if (Random.value < amount - coins) coins++;
                Pickup.SpawnCoins(transform.position, coins);
            }

            PlayerController p = gm.Player;
            float luck = p != null ? p.Stats.Get(StatType.Luck) : 0f;
            float crateChance = cfg.crateBaseChance * Mathf.Max(0f, 1f + luck / 100f) * (IsElite ? 5f : 1f) * (IsBoss ? 100f : 1f);
            if (Random.value < crateChance) Pickup.Spawn(PickupKind.Crate, transform.position, 1);
            if (Random.value < cfg.tokenPickupChance) Pickup.Spawn(PickupKind.Token, transform.position, cfg.tokenPickupValue);
        }

        void TriggerMutation(GameManager gm, Vector3 pos)
        {
            switch (Mutation)
            {
                case Mutation.ExplodeOnDeath:
                    BombMarker.Spawn(pos, 2f, 0.6f, Mathf.Max(1, Damage * 2));
                    break;
                case Mutation.SplitOnDeath:
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 r = Random.insideUnitCircle.normalized * (radius + 0.3f);
                        gm.spawner.SpawnImmediate(Definition, pos + new Vector3(r.x, 0f, r.y),
                            new SpawnOptions { hpMultiplier = 0.4f, scaleMultiplier = 0.7f });
                    }
                    break;
            }
        }
    }
}
