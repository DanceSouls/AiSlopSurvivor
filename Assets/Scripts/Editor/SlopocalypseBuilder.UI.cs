using UnityEngine;
using UnityEngine.UI;

namespace Slopocalypse.EditorTools
{
    public static partial class SlopocalypseBuilder
    {
        static readonly Color PanelDim = new Color(0f, 0f, 0f, 0.65f);
        static readonly Color PanelBox = new Color(0.12f, 0.11f, 0.17f, 0.97f);
        static readonly Color Accent = new Color(0.3f, 0.95f, 0.85f);
        static readonly Color Muted = new Color(0.7f, 0.7f, 0.78f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.1f);
        static readonly Color TokenPurple = new Color(0.62f, 0.4f, 1f);

        // ------------------------------------------------------------------ UI helpers

        static GameObject UIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static RectTransform Place(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Stretch(GameObject go, float inset = 0f)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        static Image Img(Transform parent, string name, Color color, bool raycast = false)
        {
            Image img = UIObject(name, parent).AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static Text Txt(Transform parent, string name, string text, int size, TextAnchor anchor, Color color, FontStyle style = FontStyle.Normal)
        {
            Text t = UIObject(name, parent).AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = color;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button Btn(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize = 28)
        {
            Image img = Img(parent, name, Color.white, true);
            Place(img.gameObject, anchor, pivot, pos, size);
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = new Color(0.42f, 0.3f, 0.95f);
            cb.highlightedColor = new Color(0.56f, 0.46f, 1f);
            cb.selectedColor = new Color(0.56f, 0.46f, 1f);
            cb.pressedColor = new Color(0.3f, 0.2f, 0.7f);
            cb.disabledColor = new Color(0.3f, 0.3f, 0.35f);
            cb.colorMultiplier = 1f;
            b.colors = cb;
            Text t = Txt(img.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Stretch(t.gameObject);
            return b;
        }

        static Text ButtonLabel(Button b) => b.GetComponentInChildren<Text>();

        /// <summary>Button whose target graphic is a colored frame: hover only brightens it.</summary>
        static Button TintButton(GameObject go, Image target)
        {
            Button b = go.AddComponent<Button>();
            b.targetGraphic = target;
            ColorBlock cb = b.colors;
            cb.normalColor = new Color(0.8f, 0.8f, 0.8f);
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.6f, 0.6f, 0.6f);
            cb.disabledColor = new Color(0.4f, 0.4f, 0.4f);
            b.colors = cb;
            return b;
        }

        /// <summary>Full-screen dim + centered box. Returns the box.</summary>
        static Transform PanelFrame(GameObject root, Vector2 boxSize)
        {
            Stretch(root);
            Image dim = root.AddComponent<Image>();
            dim.color = PanelDim;
            dim.raycastTarget = true; // blocks clicks to the game
            Image box = Img(root.transform, "Box", PanelBox);
            Place(box.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
            Image border = Img(box.transform, "TopBar", Accent);
            Place(border.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(boxSize.x, 6f));
            return box.transform;
        }

        /// <summary>Background + fill bar (fill is driven through RectTransform.anchorMax.x).</summary>
        static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color fillColor, out Image back)
        {
            back = Img(parent, name, new Color(0f, 0f, 0f, 0.7f));
            Place(back.gameObject, anchor, pivot, pos, size);
            GameObject area = UIObject("FillArea", back.transform);
            Stretch(area, 3f);
            Image fill = Img(area.transform, "Fill", fillColor);
            Stretch(fill.gameObject);
            return (RectTransform)fill.transform;
        }

        // ------------------------------------------------------------------ HUD

        static void BuildHUD()
        {
            GameObject root = UIObject("HUD", null);
            Stretch(root);
            HUD hud = root.AddComponent<HUD>();

            hud.hpFill = Bar(root.transform, "HpBar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(420f, 42f), new Color(0.9f, 0.2f, 0.3f), out Image hpBack);
            hud.hpText = Txt(hpBack.transform, "HpText", "20 / 20", 26, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Stretch(hud.hpText.gameObject);

            hud.coinsText = Txt(root.transform, "CoinsText", "Sous : 0", 30, TextAnchor.MiddleLeft, Gold, FontStyle.Bold);
            Place(hud.coinsText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -82f), new Vector2(420f, 40f));

            hud.waveText = Txt(root.transform, "WaveText", "VAGUE 1", 40, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(hud.waveText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(500f, 50f));
            hud.timerText = Txt(root.transform, "TimerText", "20", 60, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Place(hud.timerText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(300f, 75f));

            hud.killsText = Txt(root.transform, "KillsText", "Ennemis tués : 0", 28, TextAnchor.MiddleRight, Muted);
            Place(hud.killsText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(420f, 40f));

            // Boss bar
            GameObject boss = UIObject("BossBar", root.transform);
            Place(boss, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(820f, 70f));
            hud.bossName = Txt(boss.transform, "BossName", "BOSS", 26, TextAnchor.MiddleCenter, new Color(1f, 0.45f, 0.55f), FontStyle.Bold);
            Place(hud.bossName.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(820f, 30f));
            hud.bossFill = Bar(boss.transform, "Bar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(820f, 32f), new Color(0.75f, 0.2f, 0.9f), out _);
            hud.bossRoot = boss;
            boss.SetActive(false);

            // Tokens (bottom left)
            GameObject tokens = UIObject("Tokens", root.transform);
            Place(tokens, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 55f), new Vector2(620f, 110f));
            hud.tokenFill = Bar(tokens.transform, "TokenBar", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(420f, 32f), TokenPurple, out Image tokenBack);
            hud.tokenText = Txt(tokenBack.transform, "TokenText", "Tokens 0 / 100", 20, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Stretch(hud.tokenText.gameObject);
            hud.tierText = Txt(tokens.transform, "TierText", "Palier : 25", 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.7f, 1f));
            Place(hud.tierText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -38f), new Vector2(620f, 28f));
            hud.tokenRoot = tokens;
            hud.slopText = Txt(root.transform, "SlopText", "Niveau de Slop : 0", 18, TextAnchor.MiddleLeft, Muted);
            Place(hud.slopText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 40f), new Vector2(1100f, 26f));

            // Toasts
            GameObject toastGo = UIObject("Toasts", root.transform);
            Place(toastGo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(1300f, 220f));
            ToastUI toast = toastGo.AddComponent<ToastUI>();
            toast.text = Txt(toastGo.transform, "Text", "", 30, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);
            Stretch(toast.text.gameObject);

            Text help = Txt(root.transform, "ControlsHint",
                "Déplacement : ZQSD / WASD / flèches / stick   ·   Prompter : Espace / A   ·   Palier : 1 2 3 / molette / LB RB   ·   Stats : Tab   ·   Pause : Échap",
                18, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.4f));
            Place(help.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(1700f, 26f));

            SavePrefab(root, HudPrefabPath);
        }

        // ------------------------------------------------------------------ Stats

        static StatRow BuildStatRow()
        {
            GameObject root = UIObject("StatRow", null);
            ((RectTransform)root.transform).sizeDelta = new Vector2(350f, 29f);
            LayoutElement le = root.AddComponent<LayoutElement>();
            le.preferredHeight = 29f;
            le.minHeight = 29f;
            StatRow row = root.AddComponent<StatRow>();
            row.label = Txt(root.transform, "Label", "Stat", 18, TextAnchor.MiddleLeft, Muted);
            Place(row.label.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(200f, 28f));
            row.value = Txt(root.transform, "Value", "0", 18, TextAnchor.MiddleRight, Color.white, FontStyle.Bold);
            Place(row.value.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(160f, 28f));
            return SavePrefab<StatRow>(root, PrefabDir + "/UI/StatRow.prefab");
        }

        static StatsView AddStatsView(Transform parent, StatRow rowPrefab, Vector2 pos, Vector2 size)
        {
            GameObject go = UIObject("StatsView", parent);
            Place(go, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, size);
            VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
            v.childControlHeight = true;
            v.childControlWidth = true;
            v.childForceExpandHeight = false;
            v.childForceExpandWidth = true;
            v.spacing = 1f;
            StatsView sv = go.AddComponent<StatsView>();
            sv.rowPrefab = rowPrefab;
            sv.container = go.transform;
            return sv;
        }

        static void BuildStatsOverlay()
        {
            StatRow row = BuildStatRow();
            GameObject root = UIObject("StatsOverlay", null);
            Stretch(root);
            StatsOverlay overlay = root.AddComponent<StatsOverlay>();
            Image box = Img(root.transform, "Box", new Color(0.08f, 0.07f, 0.12f, 0.92f));
            Place(box.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(390f, 880f));
            Text title = Txt(box.transform, "Title", "Statistiques  (Tab)", 26, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(370f, 40f));
            overlay.statsView = AddStatsView(box.transform, row, new Vector2(0f, -55f), new Vector2(360f, 810f));
            SavePrefab(root, StatsOverlayPrefabPath);
        }

        // ------------------------------------------------------------------ Shop

        static OfferCard BuildOfferCard()
        {
            GameObject root = UIObject("OfferCard", null);
            ((RectTransform)root.transform).sizeDelta = new Vector2(255f, 440f);
            OfferCard card = root.AddComponent<OfferCard>();
            card.frame = root.AddComponent<Image>();
            card.frame.raycastTarget = true;
            Image bg = Img(root.transform, "Background", new Color(0.11f, 0.1f, 0.16f));
            Stretch(bg.gameObject, 4f);

            card.swatch = Img(root.transform, "Swatch", Color.white);
            Place(card.swatch.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(36f, 36f));
            card.nameText = Txt(root.transform, "Name", "Offre", 21, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            Place(card.nameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -10f), new Vector2(185f, 44f));
            card.typeText = Txt(root.transform, "Type", "", 15, TextAnchor.MiddleLeft, Muted);
            Place(card.typeText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -58f), new Vector2(227f, 24f));
            card.descriptionText = Txt(root.transform, "Description", "", 15, TextAnchor.UpperLeft, new Color(0.88f, 0.88f, 0.92f));
            Place(card.descriptionText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -88f), new Vector2(227f, 230f));

            card.priceText = Txt(root.transform, "Price", "10 sous", 24, TextAnchor.MiddleCenter, Gold, FontStyle.Bold);
            Place(card.priceText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(230f, 32f));
            card.buyButton = Btn(root.transform, "BuyButton", "Acheter", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(180f, 44f), 22);
            card.buyButton.gameObject.AddComponent<SelectRelay>();
            card.lockButton = Btn(root.transform, "LockButton", "Verrouiller", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(180f, 28f), 16);
            ColorBlock cb = card.lockButton.colors;
            cb.normalColor = new Color(0.25f, 0.24f, 0.32f);
            cb.highlightedColor = new Color(0.4f, 0.38f, 0.5f);
            cb.selectedColor = new Color(0.4f, 0.38f, 0.5f);
            card.lockButton.colors = cb;
            card.lockText = ButtonLabel(card.lockButton);

            Image sold = Img(root.transform, "SoldOverlay", new Color(0f, 0f, 0f, 0.65f));
            Stretch(sold.gameObject, 4f);
            Text soldText = Txt(sold.transform, "Text", "VENDU", 36, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f), FontStyle.Bold);
            Stretch(soldText.gameObject);
            card.soldOverlay = sold.gameObject;
            sold.gameObject.SetActive(false);

            return SavePrefab<OfferCard>(root, PrefabDir + "/UI/OfferCard.prefab");
        }

        static InventorySlot BuildInventorySlot(string name, Vector2 size, int nameSize)
        {
            GameObject root = UIObject(name, null);
            ((RectTransform)root.transform).sizeDelta = size;
            InventorySlot slot = root.AddComponent<InventorySlot>();
            slot.frame = root.AddComponent<Image>();
            slot.frame.raycastTarget = true;
            Image bg = Img(root.transform, "Background", new Color(0.11f, 0.1f, 0.16f));
            Stretch(bg.gameObject, 3f);
            slot.swatch = Img(root.transform, "Swatch", Color.white);
            Place(slot.swatch.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(16f, 16f));
            slot.nameText = Txt(root.transform, "Name", "", nameSize, TextAnchor.MiddleLeft, Color.white);
            Place(slot.nameText.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 4f), new Vector2(size.x - 70f, size.y - 6f));
            slot.countText = Txt(root.transform, "Count", "", nameSize - 1, TextAnchor.MiddleRight, Gold, FontStyle.Bold);
            Place(slot.countText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(56f, size.y - 6f));
            slot.button = TintButton(root, slot.frame);
            root.AddComponent<SelectRelay>();
            return SavePrefab<InventorySlot>(root, PrefabDir + "/UI/" + name + ".prefab");
        }

        static void BuildShopUI()
        {
            StatRow row = BuildStatRow();
            OfferCard card = BuildOfferCard();
            InventorySlot weaponSlot = BuildInventorySlot("WeaponSlot", new Vector2(172f, 60f), 15);
            InventorySlot itemSlot = BuildInventorySlot("ItemSlot", new Vector2(172f, 40f), 14);

            GameObject root = UIObject("ShopPanel", null);
            Stretch(root);
            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.05f, 0.09f, 0.97f);
            bg.raycastTarget = true;
            ShopPanel shop = root.AddComponent<ShopPanel>();

            // Left: stats
            Image left = Img(root.transform, "StatsColumn", new Color(0.1f, 0.09f, 0.14f));
            RectTransform lrt = (RectTransform)left.transform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 0.5f);
            lrt.offsetMin = new Vector2(20f, 20f);
            lrt.offsetMax = new Vector2(400f, -20f);
            Text statsTitle = Txt(left.transform, "Title", "Statistiques", 26, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(statsTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(360f, 40f));
            shop.statsView = AddStatsView(left.transform, row, new Vector2(0f, -55f), new Vector2(360f, 960f));

            // Right: details
            Image right = Img(root.transform, "DetailColumn", new Color(0.1f, 0.09f, 0.14f));
            RectTransform rrt = (RectTransform)right.transform;
            rrt.anchorMin = new Vector2(1f, 0f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.pivot = new Vector2(1f, 0.5f);
            rrt.offsetMin = new Vector2(-420f, 20f);
            rrt.offsetMax = new Vector2(-20f, -20f);
            shop.detailTitle = Txt(right.transform, "Title", "", 26, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            Place(shop.detailTitle.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(364f, 60f));
            shop.detailBody = Txt(right.transform, "Body", "", 19, TextAnchor.UpperLeft, new Color(0.88f, 0.88f, 0.92f));
            Place(shop.detailBody.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -84f), new Vector2(364f, 700f));
            shop.sellButton = Btn(right.transform, "SellButton", "Vendre", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(340f, 52f), 22);
            shop.sellText = ButtonLabel(shop.sellButton);
            shop.fuseButton = Btn(right.transform, "FuseButton", "Fusionner", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(340f, 52f), 22);
            shop.fuseText = ButtonLabel(shop.fuseButton);

            // Center (between the two columns): center x offset = (400 - 420) / 2
            const float cx = -10f;
            shop.titleText = Txt(root.transform, "Title", "BOUTIQUE", 34, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(shop.titleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -24f), new Vector2(1060f, 46f));
            shop.coinsText = Txt(root.transform, "Coins", "0 sous", 38, TextAnchor.MiddleCenter, Gold, FontStyle.Bold);
            Place(shop.coinsText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -74f), new Vector2(600f, 46f));
            shop.slopText = Txt(root.transform, "Slop", "", 17, TextAnchor.MiddleCenter, new Color(1f, 0.55f, 0.6f));
            Place(shop.slopText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -112f), new Vector2(1060f, 26f));

            GameObject offers = UIObject("Offers", root.transform);
            Place(offers, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -140f), new Vector2(1065f, 440f));
            HorizontalLayoutGroup h = offers.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 15f;
            h.childAlignment = TextAnchor.UpperCenter;
            h.childControlWidth = false;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            shop.offersContainer = offers.transform;
            shop.offerCardPrefab = card;

            shop.rerollButton = Btn(root.transform, "RerollButton", "Relancer", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx - 180f, -598f), new Vector2(340f, 58f), 24);
            shop.rerollText = ButtonLabel(shop.rerollButton);
            shop.nextWaveButton = Btn(root.transform, "NextWaveButton", "Vague suivante ▶", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx + 180f, -598f), new Vector2(340f, 58f), 24);
            shop.firstSelected = shop.nextWaveButton;

            shop.weaponsLabel = Txt(root.transform, "WeaponsLabel", "Armes", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            Place(shop.weaponsLabel.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -672f), new Vector2(1065f, 30f));
            GameObject weapons = UIObject("Weapons", root.transform);
            Place(weapons, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -704f), new Vector2(1065f, 62f));
            HorizontalLayoutGroup wh = weapons.AddComponent<HorizontalLayoutGroup>();
            wh.spacing = 6f;
            wh.childAlignment = TextAnchor.MiddleLeft;
            wh.childControlWidth = false;
            wh.childControlHeight = false;
            wh.childForceExpandWidth = false;
            wh.childForceExpandHeight = false;
            shop.weaponsContainer = weapons.transform;
            shop.weaponSlotPrefab = weaponSlot;

            Text itemsLabel = Txt(root.transform, "ItemsLabel", "Objets", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            Place(itemsLabel.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -778f), new Vector2(1065f, 30f));
            GameObject items = UIObject("Items", root.transform);
            Place(items, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -810f), new Vector2(1065f, 250f));
            GridLayoutGroup g = items.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(172f, 40f);
            g.spacing = new Vector2(6f, 6f);
            g.startCorner = GridLayoutGroup.Corner.UpperLeft;
            g.childAlignment = TextAnchor.UpperLeft;
            shop.itemsContainer = items.transform;
            shop.itemSlotPrefab = itemSlot;

            SavePrefab(root, ShopPrefabPath);
        }

        // ------------------------------------------------------------------ Panels

        static void BuildGameOverPanel()
        {
            GameObject root = UIObject("GameOverPanel", null);
            Transform box = PanelFrame(root, new Vector2(1100f, 800f));
            GameOverPanel p = root.AddComponent<GameOverPanel>();

            p.titleText = Txt(box, "Title", "Submergé par le Slop…", 50, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.45f), FontStyle.Bold);
            Place(p.titleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(1040f, 70f));
            p.statsText = Txt(box, "Stats", "", 26, TextAnchor.UpperCenter, Color.white);
            Place(p.statsText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1040f, 330f));
            p.buildText = Txt(box, "Build", "", 20, TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f));
            Place(p.buildText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -460f), new Vector2(1000f, 200f));
            p.retryButton = Btn(box, "RetryButton", "Rejouer", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-175f, 36f), new Vector2(300f, 66f));
            p.menuButton = Btn(box, "MenuButton", "Menu", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(175f, 36f), new Vector2(300f, 66f));
            p.firstSelected = p.retryButton;

            SavePrefab(root, GameOverPrefabPath);
        }

        static void BuildPausePanel()
        {
            GameObject root = UIObject("PausePanel", null);
            Transform box = PanelFrame(root, new Vector2(560f, 400f));
            PausePanel p = root.AddComponent<PausePanel>();

            Text title = Txt(box, "Title", "PAUSE", 56, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(500f, 80f));
            p.resumeButton = Btn(box, "ResumeButton", "Reprendre", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(340f, 72f));
            p.menuButton = Btn(box, "MenuButton", "Menu principal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(340f, 72f));
            p.firstSelected = p.resumeButton;

            SavePrefab(root, PausePrefabPath);
        }

        // ------------------------------------------------------------------ Menu

        static CharacterCard BuildCharacterCard()
        {
            GameObject root = UIObject("CharacterCard", null);
            ((RectTransform)root.transform).sizeDelta = new Vector2(380f, 250f);
            CharacterCard card = root.AddComponent<CharacterCard>();

            card.frame = root.AddComponent<Image>();
            card.frame.color = RecordTier.Get(0).color;
            card.frame.raycastTarget = true;

            card.background = Img(root.transform, "Background", new Color(0.13f, 0.12f, 0.19f));
            Stretch(card.background.gameObject, 6f);

            card.colorSwatch = Img(root.transform, "ColorSwatch", Color.white);
            Place(card.colorSwatch.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -22f), new Vector2(46f, 46f));
            card.nameText = Txt(root.transform, "Name", "Personnage", 30, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            Place(card.nameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -20f), new Vector2(280f, 50f));
            card.infoText = Txt(root.transform, "Info", "", 19, TextAnchor.UpperLeft, Muted);
            Place(card.infoText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -82f), new Vector2(336f, 110f));
            card.recordText = Txt(root.transform, "Record", "I  Gris  ·  Record : 0", 18, TextAnchor.MiddleLeft, Color.white);
            Place(card.recordText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 14f), new Vector2(336f, 28f));

            Image lockImg = Img(root.transform, "LockOverlay", new Color(0f, 0f, 0f, 0.72f));
            Stretch(lockImg.gameObject, 6f);
            card.lockText = Txt(lockImg.transform, "LockText", "VERROUILLÉ", 30, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.85f), FontStyle.Bold);
            Stretch(card.lockText.gameObject, 10f);
            card.lockOverlay = lockImg.gameObject;

            Image highlight = Img(root.transform, "Highlight", Color.white);
            Stretch(highlight.gameObject, 6f);
            Button button = root.AddComponent<Button>();
            button.targetGraphic = highlight;
            ColorBlock cb = button.colors;
            cb.normalColor = new Color(1f, 1f, 1f, 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.1f);
            cb.selectedColor = new Color(1f, 1f, 1f, 0.14f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.25f);
            cb.disabledColor = new Color(1f, 1f, 1f, 0f);
            button.colors = cb;
            card.button = button;

            return SavePrefab<CharacterCard>(root, PrefabDir + "/UI/CharacterCard.prefab");
        }

        static void BuildMainMenu(CharacterCard cardPrefab, CharacterDefinition[] characters)
        {
            GameObject root = UIObject("MainMenu", null);
            Stretch(root);
            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.07f, 0.11f);
            MainMenuUI menu = root.AddComponent<MainMenuUI>();
            menu.characters = characters;
            menu.cardPrefab = cardPrefab;

            Text title = Txt(root.transform, "Title", "SLOPOCALYPSE", 110, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1400f, 140f));
            Text subtitle = Txt(root.transform, "Subtitle", "Un humain. Un déluge de contenu généré. Survivez aux vagues d'IA Slop.",
                30, TextAnchor.MiddleCenter, Muted);
            Place(subtitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1400f, 44f));
            Text choose = Txt(root.transform, "ChooseLabel", "Choisissez votre personnage", 38, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Place(choose.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -255f), new Vector2(1000f, 50f));

            GameObject grid = UIObject("CharacterGrid", root.transform);
            Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(3f * 380f + 2f * 24f, 2f * 250f + 24f));
            GridLayoutGroup layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(380f, 250f);
            layout.spacing = new Vector2(24f, 24f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.MiddleCenter;
            menu.cardContainer = grid.transform;

            // Température (GDD 14)
            menu.temperatureMinus = Btn(root.transform, "TemperatureMinus", "−", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-400f, 140f), new Vector2(56f, 48f), 32);
            menu.temperaturePlus = Btn(root.transform, "TemperaturePlus", "+", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(400f, 140f), new Vector2(56f, 48f), 32);
            menu.temperatureText = Txt(root.transform, "TemperatureText", "Température : 0", 28, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.4f), FontStyle.Bold);
            Place(menu.temperatureText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(720f, 48f));

            menu.detailText = Txt(root.transform, "DetailText", "", 28, TextAnchor.MiddleCenter, Color.white);
            Place(menu.detailText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1100f, 44f));

            menu.scoresText = Txt(root.transform, "ScoresText", "", 19, TextAnchor.LowerLeft, Muted);
            Place(menu.scoresText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(440f, 190f));

            menu.quitButton = Btn(root.transform, "QuitButton", "Quitter", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(220f, 64f));

            SavePrefab(root, MenuPrefabPath);
        }
    }
}
