using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>A playable character (GDD 10).</summary>
    [CreateAssetMenu(menuName = "Slopocalypse/Character", fileName = "Character")]
    public class CharacterDefinition : ScriptableObject
    {
        public string id = "character";
        public string displayName = "Personnage";
        [TextArea] public string bonusText;
        [TextArea] public string malusText;
        public Color color = Color.white;

        [Header("Unlock (GDD 14)")]
        public UnlockCondition unlockCondition;
        public int unlockValue;

        [Header("Start")]
        public WeaponDefinition startingWeapon;
        public List<ItemDefinition> startingItems = new List<ItemDefinition>();
        public List<StatModifier> statModifiers = new List<StatModifier>();

        [Header("Rules")]
        public bool tokensForbidden;
        public int freeRerollsPerShop;

        public string StartingWeaponName => startingWeapon != null ? startingWeapon.displayName : "-";
    }
}
