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
        public bool unlocked;

        [Header("Start")]
        public WeaponDefinition startingWeapon;
        [Tooltip("Shown on the selection card (the weapon asset may not exist yet).")]
        public string startingWeaponName;
        public List<StatModifier> statModifiers = new List<StatModifier>();
    }
}
