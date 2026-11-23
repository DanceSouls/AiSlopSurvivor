using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Shop between waves (GDD 8.2): offers, prices, reroll, lock, sell, fusion. Also opens crates (8.3).</summary>
    public class ShopSystem : MonoBehaviour
    {
        public List<ShopOffer> Offers { get; } = new List<ShopOffer>();
        public int Wave { get; private set; }
        public int RerollCount { get; private set; }
        public int FreeRerolls { get; private set; }
        public event Action Changed;

        GameManager GM => GameManager.Instance;
        ShopCatalog Catalog => GM.config.catalog;
        PlayerController Player => GM.Player;

        public void Open(int wave)
        {
            Wave = wave;
            RerollCount = 0;
            CharacterDefinition c = GM.Character;
            FreeRerolls = (c != null ? c.freeRerollsPerShop : 0) + (Player.Inventory.Has(ItemPassive.LoyaltyCard) ? 1 : 0);

            Offers.RemoveAll(o => !o.locked || o.sold);
            foreach (ShopOffer o in Offers) o.price = PriceOf(o);
            while (Offers.Count < Catalog.offerCount)
            {
                ShopOffer o = Roll();
                if (o == null) break;
                Offers.Add(o);
            }
            Changed?.Invoke();
        }

        // ---------------- Prices ----------------

        /// <summary>Price = base × rarity × (1 + 0.08 × wave) × (1 − discount) (GDD 8.2).</summary>
        public int PriceOf(int basePrice, Rarity rarity)
        {
            float discount = Player.Stats.Get(StatType.ShopDiscount) / 100f;
            float p = basePrice * RarityInfo.PriceMultiplier(rarity) * (1f + Catalog.pricePerWave * Wave) * (1f - discount);
            return Mathf.Max(1, Mathf.CeilToInt(p));
        }

        int PriceOf(ShopOffer o) => PriceOf(o.BasePrice, o.Rarity);

        /// <summary>≈ 2 + 0.5 × wave, +50 % per reroll in the same shop (GDD 8.2).</summary>
        public int RerollCost
        {
            get
            {
                if (FreeRerolls > 0) return 0;
                float discount = Player.Stats.Get(StatType.ShopDiscount) / 100f;
                return Mathf.Max(1, Mathf.RoundToInt((2f + 0.5f * Wave) * Mathf.Pow(1.5f, RerollCount) * (1f - discount)));
            }
        }

        public int SellPrice(int paid) => Mathf.RoundToInt(paid * Catalog.sellRatio);

        // ---------------- Actions ----------------

        public bool Reroll()
        {
            int cost = RerollCost;
            if (!Player.Wallet.TrySpend(cost))
            {
                ToastUI.Show("Pas assez de sous pour relancer", Color.gray);
                return false;
            }
            if (FreeRerolls > 0) FreeRerolls--;
            else RerollCount++;

            for (int i = 0; i < Offers.Count; i++)
            {
                if (Offers[i].locked && !Offers[i].sold) continue;
                Offers[i] = null;
            }
            for (int i = 0; i < Offers.Count; i++)
                if (Offers[i] == null) Offers[i] = Roll() ?? new ShopOffer { item = AnyItem(), sold = true };
            Changed?.Invoke();
            return true;
        }

        public void ToggleLock(ShopOffer o)
        {
            if (o == null || o.sold) return;
            o.locked = !o.locked;
            Changed?.Invoke();
        }

        public bool Buy(ShopOffer o)
        {
            if (o == null || o.sold) return false;
            if (Player.Wallet.Coins < o.price)
            {
                ToastUI.Show("Pas assez de sous", Color.gray);
                return false;
            }

            if (o.IsWeapon)
            {
                WeaponHolder holder = Player.Weapons;
                if (holder.HasFreeSlot) holder.Add(o.weapon, o.price);
                else
                {
                    Weapon target = holder.FindFusionTargetForPurchase(o.weapon);
                    if (target == null)
                    {
                        ToastUI.Show("Plus d'emplacement d'arme (vendez ou fusionnez)", Color.gray);
                        return false;
                    }
                    target.LevelUp();
                    target.PurchasePrice += o.price;
                    holder.NotifyChanged();
                    ToastUI.Show(o.weapon.displayName + " fusionné (niveau " + target.Level + ")", new Color(0.6f, 0.9f, 1f));
                }
            }
            else
            {
                if (o.item.limited && Player.Inventory.Count(o.item) > 0)
                {
                    ToastUI.Show("Objet limité : déjà possédé", Color.gray);
                    return false;
                }
                Player.Inventory.AddItem(o.item, o.price);
            }

            Player.Wallet.TrySpend(o.price);
            o.sold = true;
            o.locked = false;
            Changed?.Invoke();
            return true;
        }

        public void SellWeapon(Weapon w)
        {
            if (w == null) return;
            if (Player.Weapons.Weapons.Count <= 1)
            {
                ToastUI.Show("Impossible de vendre votre dernière arme", Color.gray);
                return;
            }
            Player.Wallet.AddRaw(SellPrice(w.PurchasePrice));
            Player.Weapons.Remove(w);
            Changed?.Invoke();
        }

        public void SellItem(PlayerInventory.OwnedItem item)
        {
            if (item == null) return;
            Player.Wallet.AddRaw(SellPrice(item.price));
            Player.Inventory.RemoveItem(item);
            Changed?.Invoke();
        }

        public bool FuseWeapon(Weapon w)
        {
            bool ok = Player.Weapons.Fuse(w);
            if (ok) ToastUI.Show(w.Definition.displayName + " passe au niveau " + w.Level, new Color(0.6f, 0.9f, 1f));
            else ToastUI.Show("Il faut deux armes identiques du même niveau", Color.gray);
            Changed?.Invoke();
            return ok;
        }

        // ---------------- Rolling ----------------

        bool Excluded(ItemDefinition i)
        {
            if (i.limited && Player.Inventory.Count(i) > 0) return true;
            foreach (ShopOffer o in Offers)
                if (o != null && o.item == i) return true;
            return false;
        }

        bool Excluded(WeaponDefinition w)
        {
            foreach (ShopOffer o in Offers)
                if (o != null && o.weapon == w) return true;
            return false;
        }

        ShopOffer Roll()
        {
            float luck = Player.Stats.Get(StatType.Luck);
            Rarity rarity = ShopCatalog.RollRarity(Wave, luck);
            bool wantWeapon = UnityEngine.Random.value < Catalog.weaponChance;

            for (int r = (int)rarity; r >= 0; r--)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    bool weapon = pass == 0 ? wantWeapon : !wantWeapon;
                    if (weapon)
                    {
                        List<WeaponDefinition> list = Catalog.WeaponsOfRarity((Rarity)r);
                        list.RemoveAll(Excluded);
                        if (list.Count > 0)
                        {
                            var o = new ShopOffer { weapon = list[UnityEngine.Random.Range(0, list.Count)] };
                            o.price = PriceOf(o);
                            return o;
                        }
                    }
                    else
                    {
                        List<ItemDefinition> list = Catalog.ItemsOfRarity((Rarity)r);
                        list.RemoveAll(Excluded);
                        if (list.Count > 0)
                        {
                            var o = new ShopOffer { item = list[UnityEngine.Random.Range(0, list.Count)] };
                            o.price = PriceOf(o);
                            return o;
                        }
                    }
                }
            }
            return null;
        }

        ItemDefinition AnyItem() => Catalog.items != null && Catalog.items.Length > 0 ? Catalog.items[0] : null;

        /// <summary>Supply crate (GDD 8.3): a free item whose rarity depends on Luck and the wave.</summary>
        public void OpenCrate(PlayerController player)
        {
            if (Catalog == null) return;
            int wave = Mathf.Max(1, GM.Wave);
            Rarity rarity = ShopCatalog.RollRarity(wave + 2, player.Stats.Get(StatType.Luck));
            for (int r = (int)rarity; r >= 0; r--)
            {
                List<ItemDefinition> list = Catalog.ItemsOfRarity((Rarity)r);
                list.RemoveAll(i => i.limited && player.Inventory.Count(i) > 0);
                if (list.Count == 0) continue;
                ItemDefinition item = list[UnityEngine.Random.Range(0, list.Count)];
                player.Inventory.AddItem(item, 0);
                ToastUI.Show("Caisse : " + item.displayName + " (" + RarityInfo.Label(item.rarity) + ")", RarityInfo.Color(item.rarity));
                return;
            }
        }
    }
}
