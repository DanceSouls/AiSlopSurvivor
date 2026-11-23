using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    public enum PickupKind { Coin, Crate, Token }

    /// <summary>
    /// Things on the ground, magnetized toward the player (GDD 8.1 / 8.3 / 5.1):
    /// coins ("sous"), supply crates (free item) and rare Tokens.
    /// </summary>
    public class Pickup : MonoBehaviour, IPoolable
    {
        public PickupKind kind = PickupKind.Coin;
        public int value = 1;
        public float spinSpeed = 180f;
        public float startAttractSpeed = 4f;
        public float attractAcceleration = 40f;
        public float collectDistance = 0.5f;
        public float groundHeight = 0.25f;

        public static readonly List<Pickup> Active = new List<Pickup>();
        static readonly List<Pickup> scratch = new List<Pickup>();

        bool attracted;
        bool taken;
        float attractSpeed;

        public bool IsAvailable => !taken && gameObject.activeInHierarchy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();

        public static Pickup Spawn(PickupKind kind, Vector3 pos, int value)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return null;
            GameConfig cfg = gm.config;
            Pickup prefab = kind == PickupKind.Coin ? cfg.coinPrefab : kind == PickupKind.Crate ? cfg.cratePrefab : cfg.tokenPickupPrefab;
            if (prefab == null) return null;
            Vector2 r = Random.insideUnitCircle * 0.6f;
            Vector3 p = cfg.ClampToArena(pos + new Vector3(r.x, 0f, r.y), 0.4f);
            p.y = prefab.groundHeight;
            Pickup pk = PoolManager.Spawn(prefab, p, Quaternion.identity);
            pk.value = value;
            return pk;
        }

        /// <summary>Spawns a number of coins (merged into at most 8 pickups).</summary>
        public static void SpawnCoins(Vector3 pos, int total)
        {
            if (total <= 0) return;
            int pieces = Mathf.Min(total, 8);
            int each = total / pieces;
            int rest = total - each * pieces;
            for (int i = 0; i < pieces; i++) Spawn(PickupKind.Coin, pos, each + (i < rest ? 1 : 0));
        }

        void Update()
        {
            if (!GameManager.IsPlaying || taken) return;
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
                if (dist <= collectDistance) Collect(player, true);
            }
        }

        public void Attract() => attracted = true;

        public void Collect(PlayerController player, bool withBonus)
        {
            if (taken) return;
            taken = true;
            if (player != null)
            {
                switch (kind)
                {
                    case PickupKind.Coin:
                        if (withBonus) player.Wallet.AddFromPickup(value);
                        else player.Wallet.AddRaw(value);
                        break;
                    case PickupKind.Crate:
                        GameManager gm = GameManager.Instance;
                        if (gm != null && gm.shop != null) gm.shop.OpenCrate(player);
                        break;
                    case PickupKind.Token:
                        player.Tokens.AddTokens(value);
                        DamagePopup.SpawnText(player.Position, "+" + value + " Tokens", new Color(0.75f, 0.55f, 1f), 0.8f);
                        break;
                }
            }
            PoolManager.Despawn(gameObject);
        }

        /// <summary>Taken by a Scraper.</summary>
        public void Steal()
        {
            if (taken) return;
            taken = true;
            PoolManager.Despawn(gameObject);
        }

        public static Pickup FindNearestCoin(Vector3 from, float maxDistance)
        {
            Pickup best = null;
            float bestSqr = maxDistance * maxDistance;
            foreach (Pickup p in Active)
            {
                if (p == null || p.kind != PickupKind.Coin || !p.IsAvailable || p.attracted) continue;
                float d = (p.transform.position - from).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = p;
                }
            }
            return best;
        }

        /// <summary>Data vacuum / drone: pull every pickup in the circle to the player.</summary>
        public static void AttractInRadius(Vector3 center, float radius)
        {
            float sqr = radius * radius;
            foreach (Pickup p in Active)
            {
                if (p == null || p.attracted) continue;
                Vector3 d = p.transform.position - center;
                d.y = 0f;
                if (d.sqrMagnitude <= sqr) p.attracted = true;
            }
        }

        /// <summary>End of wave: everything goes to the player, coins without bonus (GDD 8.1).</summary>
        public static void CollectAll(PlayerController player)
        {
            scratch.Clear();
            scratch.AddRange(Active);
            foreach (Pickup p in scratch)
                if (p != null) p.Collect(player, false);
            Active.Clear();
        }

        public void OnSpawned()
        {
            attracted = false;
            taken = false;
            attractSpeed = startAttractSpeed;
            Active.Add(this);
        }

        public void OnDespawned() => Active.Remove(this);
    }
}
