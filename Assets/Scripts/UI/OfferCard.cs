using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>One shop offer: rarity frame, icon, description, price, Buy and Lock buttons.</summary>
    public class OfferCard : MonoBehaviour, IPointerEnterHandler
    {
        public Image frame;
        [Tooltip("Fallback color square, shown only when the offer has no icon.")]
        public Image swatch;
        public Image icon;
        [Tooltip("Rounded plate behind the icon, tinted with the rarity color.")]
        public Image iconBackdrop;
        public Text nameText;
        public Text typeText;
        public Text descriptionText;
        public Text priceText;
        public Button buyButton;
        public Button lockButton;
        public Text lockText;
        public GameObject soldOverlay;

        ShopOffer offer;
        ShopPanel panel;

        public void Bind(ShopOffer o, ShopPanel owner, int coins)
        {
            offer = o;
            panel = owner;
            Color rc = RarityInfo.Color(o.Rarity);
            if (frame != null) frame.color = o.locked ? new Color(1f, 0.85f, 0.3f) : rc;
            Sprite sprite = o.Icon;
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
            if (iconBackdrop != null) iconBackdrop.color = Color.Lerp(new Color(0.16f, 0.15f, 0.22f), rc, 0.55f);
            if (swatch != null)
            {
                swatch.color = o.Color;
                swatch.gameObject.SetActive(sprite == null || icon == null);
            }
            if (nameText != null) nameText.text = o.Name;
            if (typeText != null)
                typeText.text = (o.IsWeapon ? "Weapon · " + TextFormat.TypeLabel(o.weapon.type) : "Item") + " · " +
                                "<color=" + TextFormat.Hex(rc) + ">" + RarityInfo.Label(o.Rarity) + "</color>";
            if (descriptionText != null) descriptionText.text = o.IsWeapon ? TextFormat.Weapon(o.weapon) : TextFormat.Item(o.item);
            if (priceText != null)
            {
                priceText.text = o.sold ? "Sold" : o.price + " coins";
                priceText.color = o.sold || coins >= o.price ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.4f, 0.4f);
            }
            if (soldOverlay != null) soldOverlay.SetActive(o.sold);
            if (buyButton != null)
            {
                buyButton.interactable = !o.sold;
                buyButton.onClick.RemoveAllListeners();
                buyButton.onClick.AddListener(() => panel.Buy(offer));
                SelectRelay relay = buyButton.GetComponent<SelectRelay>();
                if (relay != null) relay.onHover = () => panel.ShowOffer(offer);
            }
            if (lockButton != null)
            {
                lockButton.interactable = !o.sold;
                lockButton.onClick.RemoveAllListeners();
                lockButton.onClick.AddListener(() => panel.ToggleLock(offer));
            }
            if (lockText != null) lockText.text = o.locked ? "Locked" : "Lock";
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (panel != null && offer != null) panel.ShowOffer(offer);
        }
    }
}
