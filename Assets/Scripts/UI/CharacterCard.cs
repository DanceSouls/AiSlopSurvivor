using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>One character on the selection screen, framed by its record color (GDD 10.1).</summary>
    public class CharacterCard : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Image frame;
        public Image background;
        [Tooltip("Plate behind the portrait, tinted with the character color.")]
        public Image colorSwatch;
        public Image icon;
        public Text nameText;
        public Text infoText;
        public Text recordText;
        public GameObject lockOverlay;
        public Text lockText;
        public Button button;

        public CharacterDefinition Definition { get; private set; }
        Action<CharacterDefinition> onHover;

        public void Setup(CharacterDefinition def, int record, bool unlocked, Action<CharacterDefinition> onClick, Action<CharacterDefinition> hover)
        {
            Definition = def;
            onHover = hover;

            if (nameText != null) nameText.text = def.displayName;
            if (infoText != null)
                infoText.text = "+ " + def.bonusText + "\n- " + def.malusText + "\nWeapon: " + def.StartingWeaponName;

            RecordTier.Tier tier = RecordTier.Get(record);
            if (frame != null) frame.color = tier.color;
            if (recordText != null) recordText.text = tier.symbol + "  " + tier.name + "  ·  Record: " + record;
            if (colorSwatch != null) colorSwatch.color = unlocked ? def.color : def.color * 0.4f;
            if (icon != null)
            {
                icon.sprite = def.icon;
                icon.enabled = def.icon != null;
                icon.color = unlocked ? Color.white : new Color(0.25f, 0.25f, 0.3f);
            }
            if (background != null) background.color = unlocked ? new Color(0.13f, 0.12f, 0.19f) : new Color(0.09f, 0.09f, 0.11f);
            if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
            if (lockText != null) lockText.text = "LOCKED\n<size=18>" + Progress.UnlockText(def) + "</size>";

            if (button != null)
            {
                button.interactable = true; // locked cards stay selectable to read the condition
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke(def));
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => onHover?.Invoke(Definition);
        public void OnSelect(BaseEventData eventData) => onHover?.Invoke(Definition);
    }
}
