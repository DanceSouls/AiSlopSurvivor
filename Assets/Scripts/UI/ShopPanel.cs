using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>Shop screen between waves (GDD 8.2 / 12.2 / 13.2).</summary>
    public class ShopPanel : Panel
    {
        [Header("Header")]
        public Text titleText;
        public Text coinsText;
        public Text slopText;

        [Header("Offers")]
        public Transform offersContainer;
        public OfferCard offerCardPrefab;
        public Button rerollButton;
        public Text rerollText;
        public Button nextWaveButton;

        [Header("Inventory")]
        public Text weaponsLabel;
        public Transform weaponsContainer;
        public Transform itemsContainer;
        public InventorySlot weaponSlotPrefab;
        public InventorySlot itemSlotPrefab;

        [Header("Stats & details")]
        public StatsView statsView;
        public Text detailTitle;
        public Text detailBody;
        public Button sellButton;
        public Text sellText;
        public Button fuseButton;
        public Text fuseText;

        ShopSystem shop;
        Weapon selectedWeapon;
        PlayerInventory.OwnedItem selectedItem;
        InputAction rerollAction;
        readonly List<GameObject> spawned = new List<GameObject>();

        GameManager GM => GameManager.Instance;
        PlayerController Player => GM.Player;

        protected override void Wire()
        {
            if (rerollButton != null) rerollButton.onClick.AddListener(() => { if (shop != null) shop.Reroll(); });
            if (nextWaveButton != null) nextWaveButton.onClick.AddListener(() => { if (!JustOpened) GM.ContinueToNextWave(); });
            if (sellButton != null) sellButton.onClick.AddListener(SellSelected);
            if (fuseButton != null) fuseButton.onClick.AddListener(FuseSelected);
            rerollAction = new InputAction("Reroll", InputActionType.Button, "<Keyboard>/r");
            rerollAction.AddBinding("<Gamepad>/buttonNorth");
        }

        void OnEnable() => rerollAction?.Enable();
        void OnDisable() => rerollAction?.Disable();
        void OnDestroy() => rerollAction?.Dispose();

        void Update()
        {
            if (rerollAction != null && rerollAction.WasPressedThisFrame() && shop != null) shop.Reroll();
        }

        public void Open(int wave)
        {
            Show();
            rerollAction?.Enable();
            if (shop == null)
            {
                shop = GM.shop;
                shop.Changed += Refresh;
                Player.Weapons.Changed += Refresh;
                Player.Inventory.Changed += Refresh;
            }
            selectedWeapon = null;
            selectedItem = null;
            if (titleText != null) titleText.text = "BOUTIQUE  ·  Vague " + wave + " terminée";
            shop.Open(wave);
            ShowNothing();
            if (EventSystem.current != null && nextWaveButton != null) EventSystem.current.SetSelectedGameObject(nextWaveButton.gameObject);
        }

        void Refresh()
        {
            if (!gameObject.activeInHierarchy || shop == null) return;
            foreach (GameObject go in spawned)
                if (go != null)
                {
                    go.SetActive(false);
                    Destroy(go);
                }
            spawned.Clear();

            int coins = Player.Wallet.Coins;
            if (coinsText != null) coinsText.text = coins + " sous";
            if (slopText != null) slopText.text = GM.Slop.Describe();
            if (rerollText != null) rerollText.text = shop.RerollCost == 0 ? "Relancer (gratuit)  [R]" : "Relancer (" + shop.RerollCost + ")  [R]";

            foreach (ShopOffer o in shop.Offers)
            {
                OfferCard card = Instantiate(offerCardPrefab, offersContainer);
                card.Bind(o, this, coins);
                spawned.Add(card.gameObject);
            }

            // Weapons
            IReadOnlyList<Weapon> weapons = Player.Weapons.Weapons;
            if (weaponsLabel != null) weaponsLabel.text = "Armes (" + weapons.Count + "/" + Player.Weapons.maxSlots + ")";
            if (selectedWeapon != null && !ContainsWeapon(weapons, selectedWeapon)) selectedWeapon = null;
            foreach (Weapon w in weapons)
            {
                Weapon captured = w;
                InventorySlot slot = Instantiate(weaponSlotPrefab, weaponsContainer);
                slot.Bind(TextFormat.WeaponTitle(w.Definition, w.Level), "Niv. " + w.Level, RarityInfo.Color(w.Definition.rarity),
                    w.Definition.color, w == selectedWeapon, () => SelectWeapon(captured), () => ShowWeapon(captured));
                spawned.Add(slot.gameObject);
            }

            // Items grouped by definition
            var groups = new Dictionary<ItemDefinition, List<PlayerInventory.OwnedItem>>();
            var order = new List<ItemDefinition>();
            foreach (PlayerInventory.OwnedItem it in Player.Inventory.Items)
            {
                if (!groups.TryGetValue(it.definition, out List<PlayerInventory.OwnedItem> list))
                {
                    list = new List<PlayerInventory.OwnedItem>();
                    groups[it.definition] = list;
                    order.Add(it.definition);
                }
                list.Add(it);
            }
            if (selectedItem != null && !groups.ContainsKey(selectedItem.definition)) selectedItem = null;
            foreach (ItemDefinition def in order)
            {
                List<PlayerInventory.OwnedItem> list = groups[def];
                PlayerInventory.OwnedItem last = list[list.Count - 1];
                InventorySlot slot = Instantiate(itemSlotPrefab, itemsContainer);
                slot.Bind(def.displayName, list.Count > 1 ? "×" + list.Count : "", RarityInfo.Color(def.rarity), def.color,
                    selectedItem != null && selectedItem.definition == def, () => SelectItem(last), () => ShowItem(def));
                spawned.Add(slot.gameObject);
            }

            if (statsView != null) statsView.Refresh(Player.Stats);
            RefreshSelectionButtons();
        }

        static bool ContainsWeapon(IReadOnlyList<Weapon> list, Weapon w)
        {
            foreach (Weapon x in list)
                if (x == w) return true;
            return false;
        }

        // ---------------- Details ----------------

        void ShowNothing()
        {
            if (detailTitle != null) detailTitle.text = "Survolez une offre";
            if (detailBody != null) detailBody.text = "Les flèches vertes et rouges à gauche montrent l'effet d'un achat sur vos stats.\n\nCliquez sur une arme ou un objet de votre inventaire pour le vendre (40 %) ou fusionner deux armes identiques.";
            Refresh();
        }

        public void ShowOffer(ShopOffer o)
        {
            if (o == null) return;
            if (detailTitle != null) detailTitle.text = "<color=" + TextFormat.Hex(RarityInfo.Color(o.Rarity)) + ">" + o.Name + "</color>";
            if (detailBody != null)
            {
                string body = o.IsWeapon ? TextFormat.Weapon(o.weapon) : TextFormat.Item(o.item);
                if (o.IsWeapon && !Player.Weapons.HasFreeSlot)
                    body += Player.Weapons.FindFusionTargetForPurchase(o.weapon) != null
                        ? "\n\n<color=#9AD8FF>Emplacements pleins : l'achat fusionnera avec votre exemplaire.</color>"
                        : "\n\n<color=#FF8080>Emplacements pleins.</color>";
                detailBody.text = body;
            }
            if (statsView != null) statsView.Refresh(Player.Stats, o.IsWeapon ? null : o.item.modifiers);
        }

        void ShowWeapon(Weapon w)
        {
            if (w == null) return;
            if (detailTitle != null) detailTitle.text = TextFormat.WeaponTitle(w.Definition, w.Level);
            if (detailBody != null) detailBody.text = TextFormat.Weapon(w.Definition, w.Level, w);
            if (statsView != null) statsView.Refresh(Player.Stats);
        }

        void ShowItem(ItemDefinition def)
        {
            if (def == null) return;
            if (detailTitle != null) detailTitle.text = def.displayName;
            if (detailBody != null) detailBody.text = TextFormat.Item(def);
            if (statsView != null) statsView.Refresh(Player.Stats);
        }

        void SelectWeapon(Weapon w)
        {
            selectedWeapon = w;
            selectedItem = null;
            ShowWeapon(w);
            Refresh();
        }

        void SelectItem(PlayerInventory.OwnedItem item)
        {
            selectedItem = item;
            selectedWeapon = null;
            ShowItem(item.definition);
            Refresh();
        }

        void RefreshSelectionButtons()
        {
            bool hasSel = selectedWeapon != null || selectedItem != null;
            if (sellButton != null) sellButton.gameObject.SetActive(hasSel);
            if (sellText != null && hasSel)
            {
                int paid = selectedWeapon != null ? selectedWeapon.PurchasePrice : selectedItem.price;
                sellText.text = "Vendre (+" + shop.SellPrice(paid) + ")  [V]";
            }
            bool canFuse = selectedWeapon != null && Player.Weapons.FindFusionPartner(selectedWeapon) != null;
            if (fuseButton != null) fuseButton.gameObject.SetActive(selectedWeapon != null);
            if (fuseButton != null) fuseButton.interactable = canFuse;
            if (fuseText != null) fuseText.text = canFuse ? "Fusionner  [F]" : "Fusion : 2 armes identiques";
        }

        void SellSelected()
        {
            if (selectedWeapon != null) shop.SellWeapon(selectedWeapon);
            else if (selectedItem != null) shop.SellItem(selectedItem);
            selectedWeapon = null;
            selectedItem = null;
            ShowNothing();
        }

        void FuseSelected()
        {
            if (selectedWeapon == null) return;
            shop.FuseWeapon(selectedWeapon);
            ShowWeapon(selectedWeapon);
            Refresh();
        }

        public void Buy(ShopOffer o)
        {
            if (shop.Buy(o)) ShowNothing();
        }

        public void ToggleLock(ShopOffer o) => shop.ToggleLock(o);

        void LateUpdate()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.vKey.wasPressedThisFrame && (selectedWeapon != null || selectedItem != null)) SellSelected();
            if (kb.fKey.wasPressedThisFrame && selectedWeapon != null) FuseSelected();
        }
    }
}
