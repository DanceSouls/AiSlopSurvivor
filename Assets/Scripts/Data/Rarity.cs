using UnityEngine;

namespace Slopocalypse
{
    public enum Rarity { Common, Rare, Epic, Legendary }

    public enum WeaponType { Melee, Ranged, Area }

    public static class RarityInfo
    {
        public static Color Color(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return new Color(0.25f, 0.55f, 1f);
                case Rarity.Epic: return new Color(0.65f, 0.3f, 0.95f);
                case Rarity.Legendary: return new Color(1f, 0.55f, 0.1f);
                default: return new Color(0.75f, 0.75f, 0.78f);
            }
        }

        /// <summary>Price multiplier per rarity (GDD 6.2).</summary>
        public static float PriceMultiplier(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return 2f;
                case Rarity.Epic: return 3.5f;
                case Rarity.Legendary: return 6f;
                default: return 1f;
            }
        }

        public static string Label(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return "Rare";
                case Rarity.Epic: return "Épique";
                case Rarity.Legendary: return "Légendaire";
                default: return "Commun";
            }
        }
    }
}
