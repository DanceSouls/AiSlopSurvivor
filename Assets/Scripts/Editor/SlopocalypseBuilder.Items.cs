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
            Add(I("Potager", "potager", "Potager", Rarity.Common, 10, "5FB04A", "Des légumes, des vrais.", null,
                M(StatType.MaxHp, 3), M(StatType.HpRegen, 1)));
            Add(I("Antidouleurs", "antidouleurs", "Antidouleurs", Rarity.Common, 10, "F2F2F2", "Ça passe, ça passe.", null,
                M(StatType.MaxHp, 4), M(StatType.Damage, -3)));
            Add(I("Bandages", "bandages", "Bandages", Rarity.Common, 11, "E6D8C3", "Fait main, sans IA.", null,
                M(StatType.HpRegen, 2), M(StatType.Armor, 1)));
            Add(I("Conserves", "conserves", "Conserves", Rarity.Common, 10, "A6A6B3", "Date de péremption : avant l'IA.", null,
                M(StatType.MaxHp, 6), M(StatType.Speed, -4)));
            Add(I("CafeFort", "cafe_fort", "Café fort", Rarity.Common, 11, "6B4226", "Torréfié par un humain.", null,
                M(StatType.Speed, 8), M(StatType.AttackSpeed, 5), M(StatType.MaxHp, -1)));
            Add(I("FermeArtisanale", "ferme", "Ferme Artisanale", Rarity.Rare, 13, "7FBF3F", "Bio, locale, authentique.", d =>
                {
                    d.passive = ItemPassive.FarmHarvest;
                    d.passiveText = "fin de vague : récolte (+3 sous par vague écoulée, plafonné) et soin de 5 % des PV.";
                }, M(StatType.MaxHp, 5), M(StatType.Speed, -5)));
            Add(I("KitDePremiersSecours", "kit_secours", "Kit de Premiers Secours", Rarity.Rare, 13, "E63946", "", d =>
                {
                    d.passive = ItemPassive.FirstAidKit;
                    d.passiveText = "sous 30 % de PV : soigne 25 % (une fois par vague).";
                }, M(StatType.HpRegen, 3)));
            Add(I("ChatDeGouttiere", "chat_gouttiere", "Chat de Gouttière", Rarity.Epic, 15, "E88A2E", "Il n'a jamais vu d'écran.", d =>
                {
                    d.passive = ItemPassive.AlleyCat;
                    d.passiveText = "compagnon qui chasse les petits ennemis (spams, Mains à Six Doigts).";
                }, M(StatType.Dodge, 5)));

            // Defense
            Add(I("CasqueDeChantier", "casque", "Casque de Chantier", Rarity.Common, 10, "F2C230", "", null,
                M(StatType.Armor, 2), M(StatType.MaxHp, 2)));
            Add(I("GiletPareBalles", "gilet", "Gilet Pare-Balles", Rarity.Common, 11, "4D5940", "", null,
                M(StatType.Armor, 4), M(StatType.Speed, -5)));
            Add(I("ChaussuresDeCourse", "chaussures", "Chaussures de Course", Rarity.Common, 11, "FF5A5F", "", null,
                M(StatType.Speed, 10), M(StatType.Dodge, 3), M(StatType.MaxHp, -3)));
            Add(I("PareFeu", "pare_feu", "Pare-feu", Rarity.Rare, 13, "FF6B35", "", d =>
                {
                    d.passive = ItemPassive.Firewall;
                    d.passiveText = "bloque le premier coup reçu de chaque vague.";
                }, M(StatType.Armor, 5)));
            Add(I("BouclierAntiPrompt", "bouclier_anti_prompt", "Bouclier Anti-Prompt", Rarity.Rare, 13, "5DADE2", "", d =>
                {
                    d.passive = ItemPassive.AntiPromptShield;
                    d.passiveText = "les attaques « texte » des chatbots ont 25 % de chance d'être annulées.";
                }, M(StatType.Dodge, 8)));
            Add(I("CageDeFaraday", "cage_faraday", "Cage de Faraday", Rarity.Epic, 15, "B87333", "", d =>
                {
                    d.passive = ItemPassive.FaradayCage;
                    d.passiveText = "les ennemis à distance infligent −20 % de dégâts.";
                }, M(StatType.Armor, 10), M(StatType.TokenGain, -30)));

            // Offense
            Add(I("Aiguiseur", "aiguiseur", "Aiguiseur", Rarity.Common, 11, "9EA7B3", "", null, M(StatType.Damage, 8)));
            Add(I("ViseurLaser", "viseur_laser", "Viseur Laser", Rarity.Common, 11, "FF2E2E", "", null,
                M(StatType.CritChance, 10), M(StatType.Range, 15)));
            Add(I("Loupe", "loupe", "Loupe", Rarity.Common, 10, "A7D3F2", "", null,
                M(StatType.ProjectileSize, 10), M(StatType.Range, 10)));
            Add(I("GantsDeBoxe", "gants_boxe", "Gants de Boxe", Rarity.Common, 10, "D62828", "", null,
                M(StatType.Knockback, 3), M(StatType.AttackSpeed, 5)));
            Add(I("PocheDeSang", "poche_sang", "Poche de Sang", Rarity.Common, 11, "8B0000", "", null,
                M(StatType.LifeSteal, 2), M(StatType.MaxHp, -2)));
            Add(I("MunitionsPerforantes", "munitions_perforantes", "Munitions Perforantes", Rarity.Rare, 13, "C0C0C0", "", d =>
                {
                    d.passive = ItemPassive.PiercingAmmo;
                    d.passiveText = "les projectiles transperçants gagnent +5 % de dégâts par ennemi traversé.";
                }, M(StatType.Pierce, 1), M(StatType.Damage, -5)));
            Add(I("ChargeurEtendu", "chargeur_etendu", "Chargeur Étendu", Rarity.Rare, 13, "3D3D4D", "", d =>
                {
                    d.passive = ItemPassive.ExtendedMag;
                    d.passiveText = "les armes à distance ont +10 % de temps de rechargement.";
                }, M(StatType.ProjectileCount, 1), M(StatType.Damage, -8)));
            Add(I("FiligraneInverse", "filigrane", "Filigrane Inversé", Rarity.Rare, 13, "C77DFF", "", d =>
                {
                    d.passive = ItemPassive.InvertedWatermark;
                    d.passiveText = "marque les ennemis touchés : +10 % dégâts subis.";
                }, M(StatType.CritChance, 5)));

            // Engineering
            Add(I("MinesCaptcha", "mines_captcha", "Mines Captcha", Rarity.Common, 12, "2B2B33", "Cochez la case pour exploser.", d =>
                {
                    d.structure = StructureKind.CaptchaMine; d.structureCount = 2;
                }));
            Add(I("PiegeAOurs", "piege_ours", "Piège à Ours", Rarity.Common, 11, "6E6E78", "", d =>
                {
                    d.structure = StructureKind.BearTrap; d.structureCount = 1;
                    d.passiveText = "immobilise 2 s.";
                }));
            Add(I("MurDeSacsDeSable", "sacs_sable", "Mur de Sacs de Sable", Rarity.Common, 10, "C2A878", "", d =>
                {
                    d.structure = StructureKind.SandbagWall; d.structureCount = 1;
                }, M(StatType.Armor, 1)));
            Add(I("TourelleAntiBot", "tourelle", "Tourelle Anti-Bot", Rarity.Rare, 14, "7CFFB0", "", d =>
                {
                    d.structure = StructureKind.Turret; d.structureCount = 1;
                    d.passive = ItemPassive.TurretBoost;
                    d.passiveText = "les tourelles bénéficient de 50 % de vos dégâts globaux.";
                }));
            Add(I("GenerateurDeSecours", "generateur", "Générateur de Secours", Rarity.Rare, 13, "F2A93B", "", d =>
                {
                    d.passive = ItemPassive.BackupGenerator;
                    d.passiveText = "structures : +20 % de cadence.";
                }, M(StatType.HpRegen, 1)));
            Add(I("DroneRebelle", "drone_rebelle", "Drone Rebelle", Rarity.Epic, 15, "38E0A0", "", d =>
                {
                    d.passive = ItemPassive.RebelDrone;
                    d.passiveText = "drone allié reprogrammé : tire sur l'ennemi le plus proche et ramasse les sous.";
                }, M(StatType.Engineering, 1)));

            // Economy & Tokens
            Add(I("TrefleAQuatreFeuilles", "trefle", "Trèfle à Quatre Feuilles", Rarity.Common, 10, "3CB371", "", null, M(StatType.Luck, 8)));
            Add(I("Tirelire", "tirelire", "Tirelire", Rarity.Common, 10, "FF9EBB", "", null,
                M(StatType.MoneyGain, 10), M(StatType.Damage, -3)));
            Add(I("Aimant", "aimant", "Aimant", Rarity.Common, 9, "D7263D", "", null, M(StatType.PickupRange, 50)));
            Add(I("VieuxLivrePapier", "vieux_livre", "Vieux Livre Papier", Rarity.Common, 10, "C9A66B", "Aucune hallucination dedans.", null,
                M(StatType.Luck, 5), M(StatType.TokenGain, -10)));
            Add(I("CarteDeFidelite", "carte_fidelite", "Carte de Fidélité", Rarity.Rare, 12, "FFD700", "", d =>
                {
                    d.passive = ItemPassive.LoyaltyCard;
                    d.passiveText = "la première relance de chaque boutique est gratuite.";
                }, M(StatType.ShopDiscount, 10)));
            Add(I("CarteGraphiqueVolee", "carte_graphique", "Carte Graphique Volée", Rarity.Epic, 16, "76B900", "", d =>
                {
                    d.passive = ItemPassive.StolenGpu;
                    d.passiveText = "le résidu permanent des boosts passe de 40 % à 60 %, mais le Niveau de Slop monte 2× plus vite.";
                }, M(StatType.TokenCapacity, 40), M(StatType.Damage, 15)));
            Add(I("CleUSBInfectee", "cle_usb", "Clé USB Infectée", Rarity.Epic, 15, "39FF14", "", d =>
                {
                    d.passive = ItemPassive.InfectedUsb;
                    d.passiveText = "chaque ennemi tué a 15 % de chance de contaminer ceux autour de lui (virus).";
                }, M(StatType.ElementalDamage, 10)));

            // Legendaries (limited)
            Add(I("CertificatDHumanite", "certificat", "Certificat d'Humanité", Rarity.Legendary, 18, "FFF5CC", "", d =>
                {
                    d.limited = true;
                    d.passive = ItemPassive.HumanityCertificate;
                    d.passiveText = "tant que le Niveau de Slop est à 0 : +30 % dégâts. Pour les builds sans Tokens.";
                }, M(StatType.MaxHp, 10), M(StatType.Damage, 15)));
            Add(I("CtrlZ", "ctrl_z", "Ctrl+Z", Rarity.Legendary, 18, "4A90E2", "", d =>
                {
                    d.limited = true;
                    d.passive = ItemPassive.CtrlZ;
                    d.passiveText = "une fois par run : annule votre mort, rend 50 % des PV et efface les projectiles ennemis.";
                }));
            Add(I("AltF4", "alt_f4", "Alt+F4", Rarity.Legendary, 18, "E94F37", "", d =>
                {
                    d.limited = true;
                    d.passive = ItemPassive.AltF4;
                    d.passiveText = "une fois par vague, sous 35 % de PV : détruit tous les ennemis basiques à l'écran (hors élites et boss).";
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
                Make("01_Survivant", "survivant", "Le Survivant", "Équilibré, aucun bonus", "Aucun malus", "408CFF",
                    UnlockCondition.None, 0, "pistolet", new string[0], null),
                Make("02_Fermiere", "fermiere", "La Fermière", "Gain de sous, régénération, démarre avec un Potager", "−10 % dégâts", "66CC4D",
                    UnlockCondition.ReachWave, 5, "fourche", new[] { "potager" }, null,
                    M(StatType.MoneyGain, 20), M(StatType.HpRegen, 2), M(StatType.Damage, -10)),
                Make("03_DevRepenti", "dev_repenti", "Le Dev Repenti", "Capacité de Tokens, ingénierie, 1 tourelle gratuite", "−5 PV max", "4DD9D9",
                    UnlockCondition.PromptCount, 10, "disquettes", new[] { "tourelle" }, null,
                    M(StatType.TokenCapacity, 25), M(StatType.Engineering, 2), M(StatType.MaxHp, -5)),
                Make("04_Luddite", "luddite", "Le Luddite", "Armure, dégâts de mêlée ; Tokens interdits", "−Vitesse d'attaque", "A6734D",
                    UnlockCondition.WaveWithoutTokens, 10, "batte", new string[0], c => c.tokensForbidden = true,
                    M(StatType.Armor, 3), M(StatType.MeleeDamage, 20), M(StatType.AttackSpeed, -10)),
                Make("05_Artiste", "artiste", "L'Artiste", "Chance de crit, évasion", "−8 PV max", "F280BF",
                    UnlockCondition.TotalKills, 500, "couteau_palette", new string[0], null,
                    M(StatType.CritChance, 10), M(StatType.Dodge, 5), M(StatType.MaxHp, -8)),
                Make("06_Hacker", "hacker", "Le Hacker", "Chance, relance gratuite par boutique", "−Armure", "66FF66",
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
