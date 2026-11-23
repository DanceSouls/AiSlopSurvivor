using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>An item (GDD 7). Stats always apply; passives are handled by ItemEffects.</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Item", fileName = "Item")]
    public class ItemDefinition : ScriptableObject
    {
        public string id = "item";
        public string displayName = "Objet";
        [TextArea] public string description;
        public Rarity rarity = Rarity.Common;
        public int basePrice = 12;
        public bool inShop = true;
        [Tooltip("Can only be owned once (legendaries).")]
        public bool limited;
        public Color color = Color.white;

        public List<StatModifier> modifiers = new List<StatModifier>();

        [Header("Passive")]
        public ItemPassive passive;
        [TextArea] public string passiveText;

        [Header("Structure placed each wave")]
        public StructureKind structure;
        public int structureCount = 1;
    }
}
