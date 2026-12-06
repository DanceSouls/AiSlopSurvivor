using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse.EditorTools
{
    public static partial class SlopocalypseBuilder
    {
        static StatModifier M(StatType t, float v) => new StatModifier(t, v);

        // ------------------------------------------------------------------ Items (GDD 7.2)

        static Dictionary<string, ItemDefinition> BuildItems()
        {
            var all = new Dictionary<string, ItemDefinition>();
            void Add(ItemDefinition d) => all[d.id] = d;

            // Survival
            Add(I("Potager", "potager", "Garden", Rarity.Common, 10, "5FB04A", "Real vegetables.", null,
                M(StatType.MaxHp, 3), M(StatType.HpRegen, 1)));
            Add(I("Antidouleurs", "antidouleurs", "Painkillers", Rarity.Common, 10, "F2F2F2", "It'll be fine, it'll be fine.", null,
                M(StatType.MaxHp, 4), M(StatType.Damage, -3)));
            Add(I("Bandages", "bandages", "Bandages", Rarity.Common, 11, "E6D8C3", "Handmade, no AI.", null,
                M(StatType.HpRegen, 2), M(StatType.Armor, 1)));
            Add(I("Conserves", "conserves", "Canned Food", Rarity.Common, 10, "A6A6B3", "Expiration date: before AI.", null,
                M(StatType.MaxHp, 6), M(StatType.Speed, -4)));
            Add(I("CafeFort", "cafe_fort", "Strong Coffee", Rarity.Common, 11, "6B4226", "Roasted by a human.", null,
                M(StatType.Speed, 8), M(StatType.AttackSpeed, 5), M(StatType.MaxHp, -1)));
            Add(I("FermeArtisanale", "ferme", "Homemade Farm", Rarity.Rare, 13, "7FBF3F", "Organic, local, authentic.", d =>
                {
                    d.passive = ItemPassive.FarmHarvest;
                    d.passiveText = "end of wave: harvest (+3 coins per wave elapsed, capped) and heal 5% HP.";
                }, M(StatType.MaxHp, 5), M(StatType.Speed, -5)));
            Add(I("KitDePremiersSecours", "kit_secours", "First Aid Kit", Rarity.Rare, 13, "E63946", "", d =>
                {
                    d.passive = ItemPassive.FirstAidKit;
                    d.passiveText = "below 30% HP: heals 25% (once per wave).";
                }, M(StatType.HpRegen, 3)));
            Add(I("ChatDeGouttiere", "chat_gouttiere", "Alley Cat", Rarity.Epic, 15, "E88A2E", "It has never seen a screen.", d =>
                {
                    d.passive = ItemPassive.AlleyCat;
                    d.passiveText = "companion that hunts small enemies (spam, Six-Fingered Hands).";
                }, M(StatType.Dodge, 5)));

            // Defense
            Add(I("CasqueDeChantier", "casque", "Hard Hat", Rarity.Common, 10, "F2C230", "", null,
                M(StatType.Armor, 2), M(StatType.MaxHp, 2)));
            Add(I("GiletPareBalles", "gilet", "Bulletproof Vest", Rarity.Common, 11, "4D5940", "", null,
                M(StatType.Armor, 4), M(StatType.Speed, -5)));
            Add(I("ChaussuresDeCourse", "chaussures", "Running Shoes", Rarity.Common, 11, "FF5A5F", "", null,
                M(StatType.Speed, 10), M(StatType.Dodge, 3), M(StatType.MaxHp, -3)));
            Add(I("PareFeu", "pare_feu", "Firewall", Rarity.Rare, 13, "FF6B35", "", d =>
                {
                    d.passive = ItemPassive.Firewall;
                    d.passiveText = "blocks the first hit received each wave.";
                }, M(StatType.Armor, 5)));
            Add(I("BouclierAntiPrompt", "bouclier_anti_prompt", "Anti-Prompt Shield", Rarity.Rare, 13, "5DADE2", "", d =>
                {
                    d.passive = ItemPassive.AntiPromptShield;
                    d.passiveText = "chatbot “text” attacks have a 25% chance to be canceled.";
                }, M(StatType.Dodge, 8)));
            Add(I("CageDeFaraday", "cage_faraday", "Faraday Cage", Rarity.Epic, 15, "B87333", "", d =>
                {
                    d.passive = ItemPassive.FaradayCage;
                    d.passiveText = "ranged enemies deal −20% damage.";
                }, M(StatType.Armor, 10), M(StatType.TokenGain, -30)));

            // Offense
            Add(I("Aiguiseur", "aiguiseur", "Sharpener", Rarity.Common, 11, "9EA7B3", "", null, M(StatType.Damage, 8)));
            Add(I("ViseurLaser", "viseur_laser", "Laser Sight", Rarity.Common, 11, "FF2E2E", "", null,
                M(StatType.CritChance, 10), M(StatType.Range, 15)));
            Add(I("Loupe", "loupe", "Magnifying Glass", Rarity.Common, 10, "A7D3F2", "", null,
                M(StatType.ProjectileSize, 10), M(StatType.Range, 10)));
            Add(I("GantsDeBoxe", "gants_boxe", "Boxing Gloves", Rarity.Common, 10, "D62828", "", null,
                M(StatType.Knockback, 3), M(StatType.AttackSpeed, 5)));
            Add(I("PocheDeSang", "poche_sang", "Blood Bag", Rarity.Common, 11, "8B0000", "", null,
                M(StatType.LifeSteal, 2), M(StatType.MaxHp, -2)));
            Add(I("MunitionsPerforantes", "munitions_perforantes", "Piercing Ammo", Rarity.Rare, 13, "C0C0C0", "", d =>
                {
                    d.passive = ItemPassive.PiercingAmmo;
                    d.passiveText = "piercing projectiles gain +5% damage per enemy pierced.";
                }, M(StatType.Pierce, 1), M(StatType.Damage, -5)));
            Add(I("ChargeurEtendu", "chargeur_etendu", "Extended Magazine", Rarity.Rare, 13, "3D3D4D", "", d =>
                {
                    d.passive = ItemPassive.ExtendedMag;
                    d.passiveText = "ranged weapons have +10% reload time.";
                }, M(StatType.ProjectileCount, 1), M(StatType.Damage, -8)));
            Add(I("FiligraneInverse", "filigrane", "Inverted Watermark", Rarity.Rare, 13, "C77DFF", "", d =>
                {
                    d.passive = ItemPassive.InvertedWatermark;
                    d.passiveText = "marks enemies hit: they take +10% damage.";
                }, M(StatType.CritChance, 5)));

            // Engineering
            Add(I("MinesCaptcha", "mines_captcha", "CAPTCHA Mines", Rarity.Common, 12, "2B2B33", "Check the box to explode.", d =>
                {
                    d.structure = StructureKind.CaptchaMine; d.structureCount = 2;
                }));
            Add(I("PiegeAOurs", "piege_ours", "Bear Trap", Rarity.Common, 11, "6E6E78", "", d =>
                {
                    d.structure = StructureKind.BearTrap; d.structureCount = 1;
                    d.passiveText = "immobilizes for 2 s.";
                }));
            Add(I("MurDeSacsDeSable", "sacs_sable", "Sandbag Wall", Rarity.Common, 10, "C2A878", "", d =>
                {
                    d.structure = StructureKind.SandbagWall; d.structureCount = 1;
                }, M(StatType.Armor, 1)));
            Add(I("TourelleAntiBot", "tourelle", "Anti-Bot Turret", Rarity.Rare, 14, "7CFFB0", "", d =>
                {
                    d.structure = StructureKind.Turret; d.structureCount = 1;
                    d.passive = ItemPassive.TurretBoost;
                    d.passiveText = "turrets gain 50% of your global damage.";
                }));
            Add(I("GenerateurDeSecours", "generateur", "Backup Generator", Rarity.Rare, 13, "F2A93B", "", d =>
                {
                    d.passive = ItemPassive.BackupGenerator;
                    d.passiveText = "structures: +20% fire rate.";
                }, M(StatType.HpRegen, 1)));
            Add(I("DroneRebelle", "drone_rebelle", "Rebel Drone", Rarity.Epic, 15, "38E0A0", "", d =>
                {
                    d.passive = ItemPassive.RebelDrone;
                    d.passiveText = "reprogrammed allied drone: shoots the nearest enemy and collects coins.";
                }, M(StatType.Engineering, 1)));

            // Economy & Tokens
            Add(I("TrefleAQuatreFeuilles", "trefle", "Four-Leaf Clover", Rarity.Common, 10, "3CB371", "", null, M(StatType.Luck, 8)));
            Add(I("Tirelire", "tirelire", "Piggy Bank", Rarity.Common, 10, "FF9EBB", "", null,
                M(StatType.MoneyGain, 10), M(StatType.Damage, -3)));
            Add(I("Aimant", "aimant", "Magnet", Rarity.Common, 9, "D7263D", "", null, M(StatType.PickupRange, 50)));
            Add(I("VieuxLivrePapier", "vieux_livre", "Old Paper Book", Rarity.Common, 10, "C9A66B", "No hallucinations inside.", null,
                M(StatType.Luck, 5), M(StatType.TokenGain, -10)));
            Add(I("CarteDeFidelite", "carte_fidelite", "Loyalty Card", Rarity.Rare, 12, "FFD700", "", d =>
                {
                    d.passive = ItemPassive.LoyaltyCard;
                    d.passiveText = "the first reroll in each shop is free.";
                }, M(StatType.ShopDiscount, 10)));
            Add(I("CarteGraphiqueVolee", "carte_graphique", "Stolen Graphics Card", Rarity.Epic, 16, "76B900", "", d =>
                {
                    d.passive = ItemPassive.StolenGpu;
                    d.passiveText = "boost residue increases from 40% to 60%, but Slop level rises 2× faster.";
                }, M(StatType.TokenCapacity, 40), M(StatType.Damage, 15)));
            Add(I("CleUSBInfectee", "cle_usb", "Infected USB Drive", Rarity.Epic, 15, "39FF14", "", d =>
                {
                    d.passive = ItemPassive.InfectedUsb;
                    d.passiveText = "each enemy killed has a 15% chance to infect nearby enemies (virus).";
                }, M(StatType.ElementalDamage, 10)));

            // Legendaries (limited)
            Add(I("CertificatDHumanite", "certificat", "Humanity Certificate", Rarity.Legendary, 18, "FFF5CC", "", d =>
                {
                    d.limited = true;
                    d.passive = ItemPassive.HumanityCertificate;
                    d.passiveText = "while Slop level is 0: +30% damage. For builds without Tokens.";
                }, M(StatType.MaxHp, 10), M(StatType.Damage, 15)));
            Add(I("CtrlZ", "ctrl_z", "Ctrl+Z", Rarity.Legendary, 18, "4A90E2", "", d =>
                {
                    d.limited = true;
                    d.passive = ItemPassive.CtrlZ;
                    d.passiveText = "once per run: undo your death, restore 50% HP, and erase enemy projectiles.";
                }));
            Add(I("AltF4", "alt_f4", "Alt+F4", Rarity.Legendary, 18, "E94F37", "", d =>
                {
                    d.limited = true;
                    d.passive = ItemPassive.AltF4;
                    d.passiveText = "once per wave, below 35% HP: destroys all basic enemies on screen (except elites and bosses).";
                }, M(StatType.MaxHpPercent, -20)));

            return all;
        }

        static ItemDefinition I(string file, string id, string displayName, Rarity rarity, int price, string colorHex, string description,
            System.Action<ItemDefinition> extra, params StatModifier[] mods)
        {
            return Asset<ItemDefinition>(DataDir + "/Items/" + file + ".asset", d =>
            {
                d.id = id;
                d.displayName = displayName;
                d.description = description;
                d.rarity = rarity;
                d.basePrice = price;
                d.inShop = true;
                d.limited = false;
                d.color = Hex(colorHex);
                d.modifiers = new List<StatModifier>(mods);
                d.passive = ItemPassive.None;
                d.passiveText = "";
                d.structure = StructureKind.None;
                d.structureCount = 1;
                extra?.Invoke(d);
            });
        }

        // ------------------------------------------------------------------ Characters (GDD 10 / 14)

        static CharacterDefinition[] BuildCharacters(Dictionary<string, WeaponDefinition> w, Dictionary<string, ItemDefinition> items)
        {
            string dir = DataDir + "/Characters/";
            CharacterDefinition Make(string file, string id, string displayName, string bonus, string malus, string colorHex,
                UnlockCondition condition, int value, string weapon, string[] startItems, System.Action<CharacterDefinition> extra,
                params StatModifier[] mods)
            {
                return Asset<CharacterDefinition>(dir + file + ".asset", c =>
                {
                    c.id = id;
                    c.displayName = displayName;
                    c.bonusText = bonus;
                    c.malusText = malus;
                    c.color = Hex(colorHex);
                    c.unlockCondition = condition;
                    c.unlockValue = value;
                    c.startingWeapon = w[weapon];
                    c.startingItems = new List<ItemDefinition>();
                    foreach (string it in startItems) c.startingItems.Add(items[it]);
                    c.statModifiers = new List<StatModifier>(mods);
                    c.tokensForbidden = false;
                    c.freeRerollsPerShop = 0;
                    extra?.Invoke(c);
                });
            }

            return new[]
            {
                Make("01_Survivant", "survivant", "The Survivor", "Balanced, no bonuses", "No penalties", "408CFF",
                    UnlockCondition.None, 0, "pistolet", new string[0], null),
                Make("02_Fermiere", "fermiere", "The Farmer", "Coin gain, regeneration, starts with a Garden", "-10% damage", "66CC4D",
                    UnlockCondition.ReachWave, 5, "fourche", new[] { "potager" }, null,
                    M(StatType.MoneyGain, 20), M(StatType.HpRegen, 2), M(StatType.Damage, -10)),
                Make("03_DevRepenti", "dev_repenti", "The Repentant Developer", "Token capacity, engineering, 1 free turret", "-5 Max HP", "4DD9D9",
                    UnlockCondition.PromptCount, 10, "disquettes", new[] { "tourelle" }, null,
                    M(StatType.TokenCapacity, 25), M(StatType.Engineering, 2), M(StatType.MaxHp, -5)),
                Make("04_Luddite", "luddite", "The Luddite", "Armor, melee damage; Tokens forbidden", "-Attack speed", "A6734D",
                    UnlockCondition.WaveWithoutTokens, 10, "batte", new string[0], c => c.tokensForbidden = true,
                    M(StatType.Armor, 3), M(StatType.MeleeDamage, 20), M(StatType.AttackSpeed, -10)),
                Make("05_Artiste", "artiste", "The Artist", "Crit chance, dodge", "-8 Max HP", "F280BF",
                    UnlockCondition.TotalKills, 500, "couteau_palette", new string[0], null,
                    M(StatType.CritChance, 10), M(StatType.Dodge, 5), M(StatType.MaxHp, -8)),
                Make("06_Hacker", "hacker", "The Hacker", "Luck, one free shop reroll", "-Armor", "66FF66",
                    UnlockCondition.ScraperKills, 100, "brouilleur_wifi", new string[0], c => c.freeRerollsPerShop = 1,
                    M(StatType.Luck, 10), M(StatType.Armor, -2)),
            };
        }

        static ShopCatalog BuildCatalog(Dictionary<string, WeaponDefinition> weapons, Dictionary<string, ItemDefinition> items, CharacterDefinition[] characters)
        {
            return Asset<ShopCatalog>(DataDir + "/ShopCatalog.asset", c =>
            {
                c.weapons = new List<WeaponDefinition>(weapons.Values).ToArray();
                c.items = new List<ItemDefinition>(items.Values).ToArray();
                c.characters = characters;
                c.offerCount = 4;
                c.weaponChance = 0.35f;
                c.sellRatio = 0.4f;
                c.pricePerWave = 0.08f;
            });
        }
    }
}
