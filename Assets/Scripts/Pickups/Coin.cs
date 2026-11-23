using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>"Sous" dropped by enemies, magnetized toward the player (GDD 8.1).</summary>
    public class Coin : MonoBehaviour, IPoolable
    {
        public int value = 1;
        public float spinSpeed = 180f;
        public float startAttractSpeed = 4f;
        public float attractAcceleration = 40f;
        public float collectDistance = 0.5f;

        public static readonly List<Coin> Active = new List<Coin>();
        static readonly List<Coin> scratch = new List<Coin>();

        bool attracted;
        float attractSpeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();

        void Update()
        {
            if (!GameManager.IsPlaying) return;
            GameManager gm = GameManager.Instance;
            PlayerController player = gm.Player;
            if (player == null || player.Health.IsDead) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, spinSpeed * dt, 0f, Space.World);

            Vector3 to = player.Position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;

            if (!attracted)
            {
                float range = gm.config.ToMeters(gm.config.basePickupRange) * player.Stats.Get(StatType.PickupRange) / 100f;
                if (dist <= range) attracted = true;
            }

            if (attracted)
            {
                attractSpeed += attractAcceleration * dt;
                transform.position += to.normalized * Mathf.Min(dist, attractSpeed * dt);
                if (dist <= collectDistance) Collect(player.Wallet, true);
            }
        }

        public void Collect(PlayerWallet wallet, bool withBonus)
        {
            if (wallet != null)
            {
                if (withBonus) wallet.AddFromPickup(value);
                else wallet.AddRaw(value);
            }
            PoolManager.Despawn(gameObject);
        }

        /// <summary>End of wave: uncollected coins go to the player without bonus (GDD 8.1).</summary>
        public static void CollectAll(PlayerWallet wallet)
        {
            scratch.Clear();
            scratch.AddRange(Active);
            foreach (Coin c in scratch)
                if (c != null) c.Collect(wallet, false);
            Active.Clear();
        }

        public void OnSpawned()
        {
            attracted = false;
            attractSpeed = startAttractSpeed;
            Active.Add(this);
        }

        public void OnDespawned() => Active.Remove(this);
    }
}
