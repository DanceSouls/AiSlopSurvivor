using System;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>HP, dodge, armor, regeneration and life steal (GDD 4.1 / 15).</summary>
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
        float invulnTimer;
        float regenTimer;
        float lifestealAccumulator;
        float lifestealHealedThisSecond;
        float lifestealWindow;
        int lastMax;

        void Awake()
        {
            stats = GetComponent<PlayerStats>();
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
            Current = Mathf.Min(Current, max);
            lastMax = max;
            Changed?.Invoke();
        }

        void Update()
        {
            if (!GameManager.IsPlaying || IsDead) return;
            float dt = Time.deltaTime;
            if (invulnTimer > 0f) invulnTimer -= dt;

            // Regeneration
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

            // Life steal cap window
            lifestealWindow += dt;
            if (lifestealWindow >= 1f)
            {
                lifestealWindow = 0f;
                lifestealHealedThisSecond = 0f;
            }
        }

        /// <summary>Applies an enemy hit. Returns true if damage was dealt.</summary>
        public bool TakeHit(int rawDamage)
        {
            if (IsDead || invulnTimer > 0f || rawDamage <= 0) return false;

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
                Current = 0;
                IsDead = true;
                Changed?.Invoke();
                Died?.Invoke();
                return true;
            }
            Changed?.Invoke();
            return true;
        }

        public void Heal(int amount, bool showPopup = true)
        {
            if (IsDead || amount <= 0 || Current >= Max) return;
            int healed = Mathf.Min(amount, Max - Current);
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
