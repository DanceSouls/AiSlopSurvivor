using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>
    /// Any weapon of the player (GDD 6). Auto-targets the nearest enemy (GDD 3.4).
    /// Behaviour depends on WeaponDefinition.attack.
    /// </summary>
    public class Weapon : MonoBehaviour
    {
        [Tooltip("Where projectiles appear. Defaults to the weapon position.")]
        public Transform muzzle;
        [Tooltip("Visual moved forward on melee hits.")]
        public Transform body;
        [Tooltip("Children activated per fusion level (level 2, 3, 4).")]
        public Transform levelPips;
        [Tooltip("Aura disc / flame cone visual.")]
        public Transform areaVisual;

        public WeaponDefinition Definition { get; private set; }
        public PlayerController Owner { get; private set; }
        public int Level { get; private set; } = 1;
        public int PurchasePrice { get; set; }
        public WeaponBoosts Boosts { get; } = new WeaponBoosts();
        /// <summary>Le Prompteur: 0 default, 1-3 = last Token tier spent.</summary>
        public int PromptMode { get; set; }

        public const int MaxLevel = 4;

        float cooldownTimer, disabledTimer, hasteTimer, areaVisualTimer, lungeTimer;
        int hitCounter;
        Vector3 bodyRest;
        static readonly List<Enemy> scratch = new List<Enemy>();

        public void Init(WeaponDefinition def, PlayerController owner, int price)
        {
            Definition = def;
            Owner = owner;
            PurchasePrice = price;
            cooldownTimer = Random.Range(0f, 0.2f);
            if (body != null) bodyRest = body.localPosition;
            UpdatePips();
            if (areaVisual != null) areaVisual.gameObject.SetActive(def.attack == AttackKind.Aura);
        }

        // ---------------- Derived values ----------------

        public float PassivePower => Level >= 3 ? 1.5f : 1f;
        /// <summary>Fusion levels (GDD 6.5): +30 % base damage per level.</summary>
        public float BaseDamage => Definition.damage * (1f + 0.3f * (Level - 1));
        public float BoostDamageMultiplier => 1f + Boosts.Get(BoostType.Damage) / 100f;
        public float BonusCritChance => 0f;
        public bool IsDisabled => disabledTimer > 0f;
        public bool CanLevelUp => Level < MaxLevel;

        public float RangeMeters
        {
            get
            {
                GameConfig cfg = GameManager.Instance.config;
                float bonus = Owner.Stats.Get(StatType.Range);
                if (Definition.type == WeaponType.Melee) bonus *= 0.5f; // GDD 15: melee gets half
                float units = Definition.range * (1f + 0.1f * (Level - 1)) + bonus;
                return cfg.ToMeters(Mathf.Max(20f, units));
            }
        }

        public float Cooldown
        {
            get
            {
                float c = Definition.cooldown * Mathf.Max(0.2f, 1f - Boosts.Get(BoostType.Cooldown) / 100f);
                if (Definition.type == WeaponType.Ranged) c *= 1f + 0.1f * Owner.Inventory.Count(ItemPassive.ExtendedMag);
                if (hasteTimer > 0f) c /= 1f + 0.5f * PassivePower;
                return Owner.Stats.ComputeCooldown(c);
            }
        }

        public int ProjectileCount => Mathf.Max(1, Definition.projectileCount + Owner.Stats.BonusProjectiles + Mathf.RoundToInt(Boosts.Get(BoostType.Projectiles)));

        public void LevelUp()
        {
            if (!CanLevelUp) return;
            Level++;
            UpdatePips();
        }

        void UpdatePips()
        {
            if (levelPips == null) return;
            for (int i = 0; i < levelPips.childCount; i++)
                levelPips.GetChild(i).gameObject.SetActive(i < Level - 1);
        }

        public void Disable(float seconds) => disabledTimer = Mathf.Max(disabledTimer, seconds);

        public void OnKill(Enemy e)
        {
            if (Definition.passive == WeaponPassive.KillHaste) hasteTimer = 3f;
            else if (Definition.passive == WeaponPassive.LudditeShockwave && Owner != null)
                Combat.Explode(e.transform.position, 2.5f * PassivePower, BaseDamage * 0.4f, this);
        }

        // ---------------- Update ----------------

        void Update()
        {
            if (!GameManager.IsPlaying || Definition == null || Owner == null || Owner.Health.IsDead) return;
            float dt = Time.deltaTime;
            if (hasteTimer > 0f) hasteTimer -= dt;
            AnimateLunge(dt);
            if (areaVisualTimer > 0f)
            {
                areaVisualTimer -= dt;
                if (areaVisualTimer <= 0f && areaVisual != null && Definition.attack != AttackKind.Aura) areaVisual.gameObject.SetActive(false);
            }

            if (disabledTimer > 0f)
            {
                disabledTimer -= dt;
                return;
            }

            cooldownTimer -= dt;
            switch (Definition.attack)
            {
                case AttackKind.Aura:
                    UpdateAura();
                    return;
                case AttackKind.Pulse:
                    if (cooldownTimer <= 0f && EnemyRegistry.FindNearest(Owner.Position, RangeMeters) != null)
                    {
                        Pulse();
                        cooldownTimer = Cooldown;
                    }
                    return;
            }

            Enemy target = EnemyRegistry.FindNearest(Owner.Position, RangeMeters);
            if (target == null) return;
            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
            dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            if (cooldownTimer > 0f) return;
            cooldownTimer = Cooldown;
            switch (Definition.attack)
            {
                case AttackKind.Projectile: Fire(dir); break;
                case AttackKind.Melee: StartCoroutine(MeleeRoutine(dir)); break;
                case AttackKind.Lob: Lob(target); break;
                case AttackKind.Cone: Cone(dir); break;
            }
        }

        Vector3 MuzzlePosition
        {
            get
            {
                Vector3 p = muzzle != null ? muzzle.position : transform.position;
                p.y = GameManager.Instance.config.projectileHeight;
                return p;
            }
        }

        // ---------------- Projectile ----------------

        void Fire(Vector3 dir)
        {
            if (Definition.projectilePrefab == null) return;
            int count = ProjectileCount;
            float dmgMult = 1f, speedMult = 1f;
            int extraPierce = Mathf.RoundToInt(Owner.Stats.Get(StatType.Pierce) + Boosts.Get(BoostType.Pierce));
            bool forceExplosive = false;

            if (Definition.passive == WeaponPassive.PromptModes)
            {
                switch (PromptMode)
                {
                    case 1: count += 2; break;                          // burst
                    case 2: forceExplosive = true; break;               // explosive
                    case 3: extraPierce += 99; speedMult = 2f; dmgMult = 1.3f; break; // laser
                }
            }

            float totalSpread = count > 1 ? Mathf.Max(Definition.spread, 8f * (count - 1)) : Definition.spread;
            Vector3 origin = MuzzlePosition;
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1
                    ? Random.Range(-totalSpread * 0.5f, totalSpread * 0.5f)
                    : Mathf.Lerp(-totalSpread * 0.5f, totalSpread * 0.5f, i / (float)(count - 1)) + Random.Range(-2f, 2f);
                Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * dir;
                PlayerProjectile p = PoolManager.Spawn(Definition.projectilePrefab, origin, Quaternion.LookRotation(shotDir));
                p.Launch(this, origin, shotDir, dmgMult, extraPierce, forceExplosive, speedMult);
            }
        }

        // ---------------- Melee ----------------

        IEnumerator MeleeRoutine(Vector3 dir)
        {
            int strikes = ProjectileCount; // GDD 4.1: extra projectiles = successive hits
            for (int i = 0; i < strikes; i++)
            {
                if (i > 0)
                {
                    yield return new WaitForSeconds(0.1f);
                    if (Owner == null || Owner.Health.IsDead) yield break;
                    Enemy t = EnemyRegistry.FindNearest(Owner.Position, RangeMeters);
                    if (t != null)
                    {
                        dir = t.transform.position - Owner.Position;
                        dir.y = 0f;
                        dir.Normalize();
                    }
                }
                Strike(dir);
            }
        }

        void Strike(Vector3 dir)
        {
            Vector3 origin = Owner.Position;
            origin.y = 0f;
            float range = RangeMeters;
            int hits = Combat.MeleeStrike(this, origin, dir, range, Definition.meleeArc, Definition.meleeWidth, BaseDamage);
            SlashVisual.Spawn(origin, dir, range, Definition.meleeArc, Definition.meleeWidth);
            lungeTimer = 0.15f;

            if (hits > 0 && Definition.passive == WeaponPassive.KatanaWave)
            {
                hitCounter++;
                if (hitCounter >= 5 && Definition.projectilePrefab != null)
                {
                    hitCounter = 0;
                    Vector3 o = origin;
                    o.y = GameManager.Instance.config.projectileHeight;
                    PlayerProjectile wave = PoolManager.Spawn(Definition.projectilePrefab, o, Quaternion.LookRotation(dir));
                    wave.Launch(this, o, dir, 0.8f * PassivePower, 99, false, 1f, range * 3f);
                }
            }
        }

        void AnimateLunge(float dt)
        {
            if (body == null) return;
            if (lungeTimer > 0f)
            {
                lungeTimer -= dt;
                float t = Mathf.Clamp01(lungeTimer / 0.15f);
                body.localPosition = bodyRest + Vector3.forward * Mathf.Sin(t * Mathf.PI) * 0.5f;
            }
            else body.localPosition = bodyRest;
        }

        // ---------------- Lob ----------------

        void Lob(Enemy target)
        {
            if (Definition.lobPrefab == null) return;
            int count = ProjectileCount;
            for (int i = 0; i < count; i++)
            {
                Vector3 to = target.transform.position;
                if (i > 0)
                {
                    Vector2 r = Random.insideUnitCircle * 2f;
                    to += new Vector3(r.x, 0f, r.y);
                }
                to.y = 0.05f;
                LobProjectile lob = PoolManager.Spawn(Definition.lobPrefab, MuzzlePosition, Quaternion.identity);
                lob.Launch(this, MuzzlePosition, to);
            }
        }

        /// <summary>Called by LobProjectile when it lands.</summary>
        public void OnLobLanded(Vector3 pos)
        {
            float size = Owner.Stats.ProjectileSizeMultiplier;
            if (Definition.explosionRadius > 0f) Combat.Explode(pos, Definition.explosionRadius * size, BaseDamage, this);
            if (Definition.areaPrefab != null && Definition.areaDuration > 0f)
            {
                pos.y = 0.03f;
                PoolManager.Spawn(Definition.areaPrefab, pos, Quaternion.identity)
                    .BeginPlayer(this, Definition.areaRadius * size, Definition.areaDuration, 0.4f, BaseDamage);
            }
        }

        // ---------------- Cone ----------------

        void Cone(Vector3 dir)
        {
            Vector3 origin = Owner.Position;
            float range = RangeMeters;
            Combat.EnemiesInRadius(origin, range, scratch);
            foreach (Enemy e in scratch.ToArray())
            {
                Vector3 to = e.transform.position - origin;
                to.y = 0f;
                if (Vector3.Angle(dir, to) > 30f && to.magnitude > e.radius + 0.5f) continue;
                Combat.HitEnemy(e, this, BaseDamage, to);
            }
            if (areaVisual != null)
            {
                areaVisual.gameObject.SetActive(true);
                areaVisual.localScale = new Vector3(range * 0.9f, 0.05f, range);
                areaVisual.localPosition = new Vector3(0f, 0f, range * 0.5f);
                areaVisualTimer = 0.15f;
            }
        }

        // ---------------- Aura / Pulse ----------------

        void UpdateAura()
        {
            float range = RangeMeters;
            if (areaVisual != null)
            {
                areaVisual.position = new Vector3(Owner.Position.x, 0.03f, Owner.Position.z);
                areaVisual.rotation = Quaternion.identity;
                Vector3 s = transform.lossyScale;
                areaVisual.localScale = new Vector3(range * 2f / s.x, 0.02f / s.y, range * 2f / s.z);
            }

            if (Definition.passive == WeaponPassive.DataVacuum) Pickup.AttractInRadius(Owner.Position, range);
            if (cooldownTimer > 0f) return;
            cooldownTimer = Cooldown;

            Vector3 center = Owner.Position;
            Combat.EnemiesInRadius(center, range, scratch);
            foreach (Enemy e in scratch.ToArray())
            {
                Vector3 to = e.transform.position - center;
                to.y = 0f;
                float mult = 1f;
                if (Definition.passive == WeaponPassive.BlockSummons) e.BlockSummons(Cooldown + 0.3f);
                if (Definition.passive == WeaponPassive.DataVacuum)
                {
                    e.AddPull(-to.normalized * 2.5f * PassivePower);
                    if (to.magnitude < 1.5f) mult = 3f;
                }
                Combat.HitEnemy(e, this, BaseDamage, to.sqrMagnitude > 0.01f ? to : Vector3.forward, mult);
            }
        }

        void Pulse()
        {
            Vector3 center = Owner.Position;
            float range = RangeMeters;
            GameConfig cfg = GameManager.Instance.config;
            if (cfg.explosionPrefab != null)
                PoolManager.Spawn(cfg.explosionPrefab, new Vector3(center.x, 0.05f, center.z), Quaternion.identity).Play(range, new Color(0.4f, 0.8f, 1f), true);
            Combat.EnemiesInRadius(center, range, scratch);
            foreach (Enemy e in scratch.ToArray())
            {
                Vector3 to = e.transform.position - center;
                Combat.HitEnemy(e, this, BaseDamage, to.sqrMagnitude > 0.01f ? to : Vector3.forward);
            }
        }
    }
}
