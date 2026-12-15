namespace Slopocalypse
{
    /// <summary>One slot of the shop: a weapon or an item.</summary>
    public class ShopOffer
    {
        public WeaponDefinition weapon;
        public ItemDefinition item;
        public bool locked;
        public bool sold;
        public int price;

        public bool IsWeapon => weapon != null;
        public Rarity Rarity => weapon != null ? weapon.rarity : item.rarity;
        public string Name => weapon != null ? weapon.displayName : item.displayName;
        public int BasePrice => weapon != null ? weapon.basePrice : item.basePrice;
        public UnityEngine.Color Color => weapon != null ? weapon.color : item.color;
        public UnityEngine.Sprite Icon => weapon != null ? weapon.icon : item.icon;
    }
}
