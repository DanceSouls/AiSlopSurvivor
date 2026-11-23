using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Everything the shop and crates can offer.</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Shop Catalog", fileName = "ShopCatalog")]
    public class ShopCatalog : ScriptableObject
    {
        public WeaponDefinition[] weapons;
        public ItemDefinition[] items;
        public CharacterDefinition[] characters;

        [Header("Shop (GDD 8.2)")]
        public int offerCount = 4;
        [Range(0f, 1f)] public float weaponChance = 0.35f;
        [Range(0f, 1f)] public float sellRatio = 0.4f;
        public float pricePerWave = 0.08f;

        /// <summary>Rarity weights per wave (GDD 6.2), before Luck.</summary>
        public static float[] RarityWeights(int wave)
        {
            if (wave <= 3) return new[] { 85f, 15f, 0f, 0f };
            if (wave <= 7) return new[] { 60f, 32f, 7f, 1f };
            if (wave <= 12) return new[] { 40f, 38f, 17f, 5f };
            if (wave <= 20) return new[] { 25f, 38f, 26f, 11f };
            return new[] { 15f, 33f, 32f, 20f };
        }

        /// <summary>Luck shifts weights toward higher rarities.</summary>
        public static Rarity RollRarity(int wave, float luck)
        {
            float[] w = RarityWeights(wave);
            float boost = Mathf.Max(0f, 1f + luck / 100f);
            for (int i = 1; i < w.Length; i++) w[i] *= boost;
            float total = 0f;
            foreach (float x in w) total += x;
            float roll = Random.value * total;
            for (int i = 0; i < w.Length; i++)
            {
                roll -= w[i];
                if (roll <= 0f) return (Rarity)i;
            }
            return Rarity.Common;
        }

        public List<ItemDefinition> ItemsOfRarity(Rarity r)
        {
            var list = new List<ItemDefinition>();
            if (items == null) return list;
            foreach (ItemDefinition i in items)
                if (i != null && i.inShop && i.rarity == r) list.Add(i);
            return list;
        }

        public List<WeaponDefinition> WeaponsOfRarity(Rarity r)
        {
            var list = new List<WeaponDefinition>();
            if (weapons == null) return list;
            foreach (WeaponDefinition w in weapons)
                if (w != null && w.inShop && w.rarity == r) list.Add(w);
            return list;
        }
    }
}
