using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Weapon slots around the player (GDD 6.5: 6 slots by default) and fusion.</summary>
    public class WeaponHolder : MonoBehaviour
    {
        public int maxSlots = 6;
        [Tooltip("Distance of the weapons from the player's center (m). The player root must be unscaled.")]
        public float orbitRadius = 0.8f;
        public float weaponHeight = 0.45f;

        readonly List<Weapon> weapons = new List<Weapon>();
        PlayerController owner;

        public IReadOnlyList<Weapon> Weapons => weapons;
        public bool HasFreeSlot => weapons.Count < maxSlots;
        public event System.Action Changed;

        void Awake() => owner = GetComponent<PlayerController>();

        public Weapon Add(WeaponDefinition def, int price)
        {
            if (def == null || def.prefab == null || !HasFreeSlot) return null;
            if (owner == null) owner = GetComponent<PlayerController>();
            Weapon w = Instantiate(def.prefab, transform);
            w.name = def.displayName;
            w.Init(def, owner, price);
            weapons.Add(w);
            Layout();
            Changed?.Invoke();
            return w;
        }

        public void Remove(Weapon w)
        {
            if (!weapons.Remove(w)) return;
            Destroy(w.gameObject);
            Layout();
            Changed?.Invoke();
        }

        /// <summary>Another weapon with the same name and level that can be fused with w (GDD 6.5).</summary>
        public Weapon FindFusionPartner(Weapon w)
        {
            if (w == null || !w.CanLevelUp) return null;
            foreach (Weapon other in weapons)
                if (other != w && other.Definition == w.Definition && other.Level == w.Level) return other;
            return null;
        }

        /// <summary>A level-1 weapon of this type that a new purchase could fuse into.</summary>
        public Weapon FindFusionTargetForPurchase(WeaponDefinition def)
        {
            foreach (Weapon w in weapons)
                if (w.Definition == def && w.Level == 1) return w;
            return null;
        }

        /// <summary>Fuses w with its partner: the partner disappears, w levels up.</summary>
        public bool Fuse(Weapon w)
        {
            Weapon partner = FindFusionPartner(w);
            if (partner == null) return false;
            w.PurchasePrice += partner.PurchasePrice;
            Remove(partner);
            w.LevelUp();
            Changed?.Invoke();
            return true;
        }

        public void NotifyChanged() => Changed?.Invoke();

        void Layout()
        {
            int n = weapons.Count;
            for (int i = 0; i < n; i++)
            {
                float angle = (90f + 360f * i / n) * Mathf.Deg2Rad;
                Vector3 offset = n == 1 ? new Vector3(orbitRadius, 0f, 0f) : new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * orbitRadius;
                offset.y = weaponHeight - transform.position.y;
                weapons[i].transform.localPosition = offset;
            }
        }
    }
}
