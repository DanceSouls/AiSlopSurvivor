using System;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>HP, dodge, armor, regeneration and life steal (GDD 4.1 / 15), with item hooks.</summary>
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerHealth : MonoBehaviour
    {
        public HitFlash hitFlash;

        public int Current { get; private set; }
        public int Max => stats.MaxHpValue;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable => invulnTimer > 0f;

        public event Action Changed;
        public event Action Died;

        PlayerStats stats;
        ItemEffects effects;
        float invulnTimer;
        float regenTimer;
        float lifestealAccumulator;
        float lifestealHealedThisSecond;
        float lifestealWindow;
        int lastMax;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
            effects = GetComponent<ItemEffects>();
            stats.Changed += OnStatsChanged;
            if (hitFlash == null) hitFlash = GetComponent<HitFlash>();
        }

        void OnDestroy()
        {
            if (stats != null) stats.Changed -= OnStatsChanged;
        }

        public void ResetToFull()
        {
            lastMax = Max;
            Current = lastMax;
            IsDead = false;
            Changed?.Invoke();
        }

        void OnStatsChanged()
        {
            int max = Max;
            if (max > lastMax) Current += max - lastMax; // gaining max HP also heals that amount
            Current = Mathf.Clamp(Current, IsDead ? 0 : 1, max);
            lastMax = max;
            Changed?.Invoke();
        }

        void Update()
        {
            if (!GameManager.IsPlaying || IsDead) return;
            float dt = Time.deltaTime;
            if (invulnTimer > 0f) invulnTimer -= dt;

            float interval = stats.RegenInterval;
            if (!float.IsInfinity(interval) && Current < Max)
            {
                regenTimer += dt;
                if (regenTimer >= interval)
                {
                    regenTimer -= interval;
                    Heal(1);
                }
            }
            else regenTimer = 0f;

            lifestealWindow += dt;
            if (lifestealWindow >= 1f)
            {
                lifestealWindow = 0f;
                lifestealHealedThisSecond = 0f;
            }
        }

        public void SetInvulnerable(float seconds) => invulnTimer = Mathf.Max(invulnTimer, seconds);

        /// <summary>Applies an enemy hit. Returns true if damage was dealt.</summary>
        public bool TakeHit(int rawDamage, HitSource source = HitSource.Contact)
        {
            if (IsDead || invulnTimer > 0f || rawDamage <= 0) return false;

            if (effects != null && effects.TryBlockHit(source, ref rawDamage)) return false;

            if (stats.RollDodge())
            {
                DamagePopup.Spawn(transform.position, "Esquive", DamagePopup.DodgeColor);
                return false;
            }

            int dmg = stats.ComputeDamageTaken(rawDamage);
            Current -= dmg;
            GameManager gm = GameManager.Instance;
            invulnTimer = gm != null && gm.config != null ? gm.config.playerInvulnerability : 0.5f;
            DamagePopup.Spawn(transform.position, "-" + dmg, DamagePopup.PlayerHitColor);
            if (hitFlash) hitFlash.Flash(0.15f);

            if (Current <= 0)
            {
                if (effects != null && effects.TryPreventDeath())
                {
                    Changed?.Invoke();
                    return true;
                }
                Current = 0;
                IsDead = true;
                Changed?.Invoke();
                Died?.Invoke();
                return true;
            }
            Changed?.Invoke();
            if (effects != null) effects.AfterHit();
            return true;
        }

        /// <summary>Sets HP directly (revives).</summary>
        public void SetHp(int hp)
        {
            Current = Mathf.Clamp(hp, 1, Max);
            IsDead = false;
            Changed?.Invoke();
        }

        public void Heal(int amount, bool showPopup = true)
        {
            if (IsDead || amount <= 0 || Current >= Max) return;
            int scaled = Mathf.Max(1, Mathf.RoundToInt(amount * stats.HealingMultiplier));
            if (stats.HealingMultiplier <= 0f) return;
            int healed = Mathf.Min(scaled, Max - Current);
            Current += healed;
            if (showPopup) DamagePopup.Spawn(transform.position, "+" + healed, DamagePopup.HealColor);
            Changed?.Invoke();
        }

        /// <summary>Life steal: fractions accumulate, capped per second (GDD 15).</summary>
        public void AddLifesteal(int damageDealt)
        {
            float ratio = stats.Get(StatType.LifeSteal) / 100f;
            if (ratio <= 0f || IsDead) return;
            lifestealAccumulator += damageDealt * ratio;
            int heal = Mathf.FloorToInt(lifestealAccumulator);
            if (heal <= 0) return;
            lifestealAccumulator -= heal;

            GameManager gm = GameManager.Instance;
            float cap = gm != null && gm.config != null ? gm.config.lifestealCapPerSecond : 10f;
            heal = Mathf.Min(heal, Mathf.FloorToInt(cap - lifestealHealedThisSecond));
            if (heal <= 0) return;
            lifestealHealedThisSecond += heal;
            Heal(heal);
        }
    }
}
