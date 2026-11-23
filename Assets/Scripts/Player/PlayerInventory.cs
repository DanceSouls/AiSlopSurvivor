using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Items owned by the player (GDD 7). Their stat modifiers are applied to PlayerStats.</summary>
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerInventory : MonoBehaviour
    {
        public class OwnedItem
        {
            public ItemDefinition definition;
            public int price;
        }

        readonly List<OwnedItem> items = new List<OwnedItem>();
        PlayerStats stats;

        public IReadOnlyList<OwnedItem> Items => items;
        public event Action Changed;

        void Awake() => stats = GetComponent<PlayerStats>();

        public void AddItem(ItemDefinition def, int price)
        {
            if (def == null) return;
            if (stats == null) stats = GetComponent<PlayerStats>();
            items.Add(new OwnedItem { definition = def, price = price });
            stats.AddModifiers(def.modifiers);
            Changed?.Invoke();
        }

        public void RemoveItem(OwnedItem item)
        {
            if (!items.Remove(item)) return;
            foreach (StatModifier m in item.definition.modifiers) stats.RemoveModifier(m);
            Changed?.Invoke();
        }

        public int Count(ItemDefinition def)
        {
            int n = 0;
            foreach (OwnedItem i in items)
                if (i.definition == def) n++;
            return n;
        }

        public int Count(ItemPassive passive)
        {
            if (passive == ItemPassive.None) return 0;
            int n = 0;
            foreach (OwnedItem i in items)
                if (i.definition.passive == passive) n++;
            return n;
        }

        public bool Has(ItemPassive passive) => Count(passive) > 0;

        public int CountStructures(StructureKind kind)
        {
            int n = 0;
            foreach (OwnedItem i in items)
                if (i.definition.structure == kind) n += Mathf.Max(1, i.definition.structureCount);
            return n;
        }
    }
}
