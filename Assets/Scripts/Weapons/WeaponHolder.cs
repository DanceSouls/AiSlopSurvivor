using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Weapon slots around the player (GDD 6.5: 6 slots by default).</summary>
    public class WeaponHolder : MonoBehaviour
    {
        public int maxSlots = 6;
        [Tooltip("Distance of the weapons from the player's center (m). The player root must be unscaled.")]
        public float orbitRadius = 0.8f;
        public float weaponHeight = 0.6f;

        readonly List<RangedWeapon> weapons = new List<RangedWeapon>();
        PlayerController owner;

        public IReadOnlyList<RangedWeapon> Weapons => weapons;
        public bool HasFreeSlot => weapons.Count < maxSlots;

        void Awake() => owner = GetComponent<PlayerController>();

        public RangedWeapon Add(WeaponDefinition def)
        {
            if (def == null || def.prefab == null || !HasFreeSlot) return null;
            RangedWeapon w = Instantiate(def.prefab, transform);
            w.name = def.displayName;
            w.Init(def, owner);
            weapons.Add(w);
            Layout();
            return w;
        }

        public void Remove(RangedWeapon w)
        {
            if (!weapons.Remove(w)) return;
            Destroy(w.gameObject);
            Layout();
        }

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
