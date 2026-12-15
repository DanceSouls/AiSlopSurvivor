using System;
using UnityEngine;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>A weapon or item tile in the shop inventory.</summary>
    public class InventorySlot : MonoBehaviour
    {
        public Image frame;
        [Tooltip("Fallback color square, shown only when there is no icon.")]
        public Image swatch;
        public Image icon;
        public Text nameText;
        public Text countText;
        public Button button;

        public void Bind(string label, string count, Color rarityColor, Color itemColor, Sprite iconSprite, bool selected, Action onClick, Action onHover)
        {
            if (frame != null) frame.color = selected ? Color.white : rarityColor;
            if (icon != null)
            {
                icon.sprite = iconSprite;
                icon.enabled = iconSprite != null;
            }
            if (swatch != null)
            {
                swatch.color = itemColor;
                swatch.gameObject.SetActive(iconSprite == null || icon == null);
            }
            if (nameText != null) nameText.text = label;
            if (countText != null) countText.text = count;
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke());
                SelectRelay relay = button.GetComponent<SelectRelay>();
                if (relay != null) relay.onHover = onHover;
            }
        }
    }
}
