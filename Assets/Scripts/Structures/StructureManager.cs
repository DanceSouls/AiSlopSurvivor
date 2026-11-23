using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Places structures and companions at the start of each wave and removes them at the end.</summary>
    public class StructureManager : MonoBehaviour
    {
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly List<float> permanentTokenTurrets = new List<float>();
        readonly List<float> temporaryTokenTurrets = new List<float>();

        GameConfig Config => GameManager.Instance.config;

        public void OnWaveStart(PlayerController player)
        {
            PlayerInventory inv = player.Inventory;
            foreach (StructureKind kind in new[] { StructureKind.CaptchaMine, StructureKind.BearTrap, StructureKind.SandbagWall, StructureKind.Turret })
            {
                int count = inv.CountStructures(kind);
                for (int i = 0; i < count; i++) Place(Config.GetStructurePrefab(kind), player, 1f);
            }
            foreach (float p in permanentTokenTurrets) Place(Config.turretPrefab, player, p);

            for (int i = 0; i < inv.Count(ItemPassive.RebelDrone); i++) AddCompanion(Config.rebelDronePrefab, player);
            for (int i = 0; i < inv.Count(ItemPassive.AlleyCat); i++) AddCompanion(Config.alleyCatPrefab, player);
        }

        /// <summary>Token boost "une tourelle en plus": appears now; a 40 % residue stays for the next waves.</summary>
        public void AddTokenTurret(PlayerController player, float power)
        {
            temporaryTokenTurrets.Add(power);
            Place(Config.turretPrefab, player, power);
        }

        public void EndWaveResidues(float ratio)
        {
            foreach (float p in temporaryTokenTurrets)
                if (permanentTokenTurrets.Count < 3) permanentTokenTurrets.Add(p * ratio);
            temporaryTokenTurrets.Clear();
        }

        void Place(Structure prefab, PlayerController player, float power)
        {
            if (prefab == null) return;
            Vector3 pos = FindSpot(player.Position, prefab is SandbagWall ? 1.2f : 0.6f);
            Structure s = PoolManager.Spawn(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            s.Setup(player, power);
            spawned.Add(s.gameObject);
        }

        void AddCompanion(Companion prefab, PlayerController player)
        {
            if (prefab == null) return;
            Vector3 pos = player.Position + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            pos.y = prefab.transform.position.y;
            Companion c = PoolManager.Spawn(prefab, pos, Quaternion.identity);
            c.Setup(player);
            spawned.Add(c.gameObject);
        }

        Vector3 FindSpot(Vector3 around, float clearance)
        {
            Vector3 p = around;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(2f, 7f);
                p = Config.ClampToArena(around + new Vector3(r.x, 0f, r.y), 1.5f);
                if (!Physics.CheckSphere(p + Vector3.up * 0.5f, clearance, 1 << 0, QueryTriggerInteraction.Ignore)) break;
            }
            p.y = 0f;
            return p;
        }

        public void Clear()
        {
            foreach (GameObject go in spawned)
                if (go != null) PoolManager.Despawn(go);
            spawned.Clear();
        }
    }
}
