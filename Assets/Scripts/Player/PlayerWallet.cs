using System;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>The player's coins (GDD 8.1).</summary>
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerWallet : MonoBehaviour
    {
        public int Coins { get; private set; }
        public event Action Changed;

        PlayerStats stats;
        float fraction;

        void Awake() => stats = GetComponent<PlayerStats>();

        /// <summary>Coins picked up during the wave benefit from the coin gain stat.</summary>
        public void AddFromPickup(int amount)
        {
            fraction += amount * stats.MoneyMultiplier;
            int whole = Mathf.FloorToInt(fraction);
            fraction -= whole;
            AddRaw(whole);
        }

        /// <summary>No bonus (e.g. coins auto-collected at the end of a wave).</summary>
        public void AddRaw(int amount)
        {
            if (amount <= 0) return;
            Coins += amount;
            Changed?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Coins) return false;
            Coins -= amount;
            Changed?.Invoke();
            return true;
        }
    }
}
