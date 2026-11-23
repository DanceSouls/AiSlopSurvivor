using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse.EditorTools
{
    public static partial class SlopocalypseBuilder
    {
        // ------------------------------------------------------------------ Weapons (GDD 6.3 / 6.4)

        static Dictionary<string, WeaponDefinition> BuildWeapons(SharedPrefabs s)
        {
            var all = new Dictionary<string, WeaponDefinition>();
            void Add(WeaponDefinition d) => all[d.id] = d;

            // Projectiles
            PlayerProjectile bullet = BuildPlayerProjectile("PistolBullet", PrimitiveType.Sphere, Vector3.one * 0.22f, Mat("P_Bullet", Hex("FFF28C"), true), 0.11f);
            PlayerProjectile pellet = BuildPlayerProjectile("ShotgunPellet", PrimitiveType.Sphere, Vector3.one * 0.16f, Mat("P_Pellet", Hex("FF9933"), true), 0.08f);
            PlayerProjectile smg = BuildPlayerProjectile("SMGBullet", PrimitiveType.Sphere, Vector3.one * 0.14f, Mat("P_SMG", Hex("99E6FF"), true), 0.07f);
            PlayerProjectile bolt = BuildPlayerProjectile("CrossbowBolt", PrimitiveType.Cube, new Vector3(0.08f, 0.08f, 0.5f), Mat("P_Bolt", Hex("D9C29E"), true), 0.12f);
            PlayerProjectile pebble = BuildPlayerProjectile("Pebble", PrimitiveType.Sphere, Vector3.one * 0.2f, Mat("P_Pebble", Hex("9E9E9E")), 0.1f);
            PlayerProjectile nail = BuildPlayerProjectile("Nail", PrimitiveType.Cube, new Vector3(0.06f, 0.06f, 0.3f), Mat("P_Nail", Hex("D0D4DC"), true), 0.08f);
            PlayerProjectile floppy = BuildPlayerProjectile("Floppy", PrimitiveType.Cube, new Vector3(0.35f, 0.05f, 0.35f), Mat("P_Floppy", Hex("3366FF"), true), 0.18f);
            PlayerProjectile water = BuildPlayerProjectile("WaterDrop", PrimitiveType.Sphere, Vector3.one * 0.25f, Mat("P_Water", Hex("4DB8FF"), true), 0.12f);
            PlayerProjectile sniper = BuildPlayerProjectile("SniperRound", PrimitiveType.Cube, new Vector3(0.07f, 0.07f, 0.7f), Mat("P_Sniper", Hex("FFE14D"), true), 0.1f);
            PlayerProjectile antiHal = BuildPlayerProjectile("AntiHallucinationRound", PrimitiveType.Sphere, Vector3.one * 0.2f, Mat("P_AntiHal", Hex("FFFFFF"), true), 0.1f);
            PlayerProjectile negative = BuildPlayerProjectile("NegativePromptRound", PrimitiveType.Sphere, Vector3.one * 0.22f, Mat("P_Negative", Hex("4B0082"), true), 0.11f);
            PlayerProjectile prompt = BuildPlayerProjectile("PrompteurRound", PrimitiveType.Sphere, Vector3.one * 0.24f, Mat("P_Prompt", Hex("FF33CC"), true), 0.12f);
            PlayerProjectile rocket = BuildPlayerProjectile("Rocket", PrimitiveType.Cube, new Vector3(0.15f, 0.15f, 0.45f), Mat("P_Rocket", Hex("E63333"), true), 0.15f);
            PlayerProjectile katanaWave = BuildPlayerProjectile("KatanaWave", PrimitiveType.Cube, new Vector3(1.4f, 0.06f, 0.25f), Mat("P_KatanaWave", Hex("B3F0FF"), true), 0.6f);

            LobProjectile grenade = BuildLob("Grenade", PrimitiveType.Sphere, Vector3.one * 0.3f, Mat("L_Grenade", Hex("3D5C2E")));
            LobProjectile molotov = BuildLob("Molotov", PrimitiveType.Cylinder, new Vector3(0.15f, 0.15f, 0.15f), Mat("L_Molotov", Hex("FF8C1A"), true));

            // ---------- Ranged commons ----------
            Add(W("Pistolet", "pistolet", "Pistolet", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 10, "D9D9E0",
                PrimitiveType.Cube, new Vector3(0.16f, 0.16f, 0.45f), 12f, 0.7f, 450f, bullet, d =>
                {
                    d.description = "Arme de départ fiable. Un projectile, bonne cadence.";
                    d.critMultiplier = 2f; d.spread = 4f; d.knockback = 2f; d.projectileSpeed = 1500f; d.tags = new[] { "Mécanique" };
                }));
            Add(W("FusilAPompe", "fusil_a_pompe", "Fusil à pompe", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 14, "8C5A33",
                PrimitiveType.Cube, new Vector3(0.24f, 0.2f, 0.6f), 6f, 1.3f, 300f, pellet, d =>
                {
                    d.description = "Plusieurs plombs ; très fort de près.";
                    d.projectileCount = 5; d.critMultiplier = 1.5f; d.spread = 35f; d.knockback = 3f; d.projectileSpeed = 1200f;
                }));
            Add(W("Mitraillette", "mitraillette", "Mitraillette", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 14, "66738C",
                PrimitiveType.Cube, new Vector3(0.16f, 0.16f, 0.5f), 4f, 0.15f, 400f, smg, d =>
                {
                    d.description = "Cadence énorme, dégâts faibles, tir dispersé.";
                    d.critMultiplier = 1.5f; d.spread = 18f; d.knockback = 0.5f; d.projectileSpeed = 1600f;
                }));
            Add(W("Arbalete", "arbalete", "Arbalète", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 12, "A67C52",
                PrimitiveType.Cube, new Vector3(0.4f, 0.1f, 0.4f), 20f, 1.2f, 500f, bolt, d =>
                {
                    d.description = "Carreau perforant, lent mais précis.";
                    d.pierce = 2; d.critChance = 5f; d.spread = 0f; d.knockback = 3f; d.projectileSpeed = 1800f;
                }));
            Add(W("LancePierres", "lance_pierres", "Lance-pierres", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 7, "C2A878",
                PrimitiveType.Cube, new Vector3(0.25f, 0.1f, 0.25f), 8f, 0.8f, 380f, pebble, d =>
                {
                    d.description = "Bon marché ; idéal pour débuter un build à projectiles.";
                    d.spread = 6f; d.knockback = 1.5f; d.projectileSpeed = 1300f;
                }));
            Add(W("Cloueuse", "cloueuse", "Cloueuse", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 13, "F2C230",
                PrimitiveType.Cube, new Vector3(0.2f, 0.25f, 0.4f), 5f, 0.6f, 350f, nail, d =>
                {
                    d.description = "Rafales courtes de clous ; bonus de dégâts contre les ennemis blindés.";
                    d.projectileCount = 3; d.spread = 10f; d.critMultiplier = 1.5f; d.knockback = 1f; d.projectileSpeed = 1700f;
                    d.bonusVsTag = EnemyTag.Armored; d.bonusVsTagMultiplier = 1.5f;
                }));
            Add(W("DisquettesDeCombat", "disquettes", "Disquettes de Combat", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 12, "3366FF",
                PrimitiveType.Cube, new Vector3(0.3f, 0.05f, 0.3f), 9f, 0.9f, 500f, floppy, d =>
                {
                    d.description = "Shurikens rétro qui rebondissent sur les bords de l'arène.";
                    d.bounces = 3; d.pierce = 1; d.critMultiplier = 1.5f; d.spread = 8f; d.projectileSpeed = 1000f;
                }));
            Add(W("PistoletAEau", "pistolet_eau", "Pistolet à Eau de Refroidissement", WeaponType.Ranged, AttackKind.Projectile, Rarity.Common, 11, "4DB8FF",
                PrimitiveType.Cube, new Vector3(0.2f, 0.2f, 0.4f), 5f, 0.5f, 380f, water, d =>
                {
                    d.description = "Ralentit les ennemis (les data centers ont soif).";
                    d.slowPercent = 0.3f; d.slowDuration = 1.5f; d.knockback = 1f; d.projectileSpeed = 1100f;
                }));

            // ---------- Melee commons ----------
            Add(W("BatteDeBaseball", "batte", "Batte de baseball", WeaponType.Melee, AttackKind.Melee, Rarity.Common, 12, "B38A5C",
                PrimitiveType.Cylinder, new Vector3(0.12f, 0.12f, 0.9f), 18f, 0.9f, 150f, null, d =>
                {
                    d.description = "Gros recul, balayage large.";
                    d.meleeArc = 120f; d.knockback = 6f; d.critMultiplier = 2f;
                }));
            Add(W("Machette", "machette", "Machette", WeaponType.Melee, AttackKind.Melee, Rarity.Common, 11, "C8CCD4",
                PrimitiveType.Cube, new Vector3(0.06f, 0.03f, 0.6f), 9f, 0.45f, 120f, null, d =>
                {
                    d.description = "Rapide, portée courte.";
                    d.meleeArc = 90f; d.critMultiplier = 1.5f; d.knockback = 2f;
                }));
            Add(W("PoeleAFrire", "poele", "Poêle à frire", WeaponType.Melee, AttackKind.Melee, Rarity.Common, 12, "26262B",
                PrimitiveType.Cylinder, new Vector3(0.4f, 0.4f, 0.04f), 12f, 0.8f, 130f, null, d =>
                {
                    d.description = "Renvoie les petits projectiles ennemis (son « bong » satisfaisant).";
                    d.meleeArc = 110f; d.knockback = 4f; d.passive = WeaponPassive.ReflectProjectiles;
                }));
            Add(W("ClavierMecanique", "clavier", "Clavier Mécanique", WeaponType.Melee, AttackKind.Melee, Rarity.Common, 12, "40404D",
                PrimitiveType.Cube, new Vector3(0.45f, 0.06f, 0.18f), 10f, 0.7f, 130f, null, d =>
                {
                    d.description = "Étourdit brièvement ; recul fort.";
                    d.meleeArc = 0f; d.meleeWidth = 0.9f; d.stunDuration = 0.4f; d.knockback = 5f;
                }));
            Add(W("FourcheDuVillageois", "fourche", "Fourche du Villageois", WeaponType.Melee, AttackKind.Melee, Rarity.Common, 12, "8C6B42",
                PrimitiveType.Cube, new Vector3(0.06f, 0.06f, 1f), 11f, 0.8f, 220f, null, d =>
                {
                    d.description = "Longue portée, perce l'ennemi ; clin d'œil aux Luddites.";
                    d.meleeArc = 0f; d.meleeWidth = 0.6f; d.knockback = 3f; d.tags = new[] { "Humain" };
                }));
            Add(W("CouteauAPalette", "couteau_palette", "Couteau à Palette", WeaponType.Melee, AttackKind.Melee, Rarity.Common, 11, "E6B3CC",
                PrimitiveType.Cube, new Vector3(0.05f, 0.02f, 0.35f), 7f, 0.35f, 110f, null, d =>
                {
                    d.description = "Très rapide, bon taux de critique (arme de l'Artiste).";
                    d.meleeArc = 0f; d.meleeWidth = 0.6f; d.critChance = 20f; d.critMultiplier = 2f; d.knockback = 1f;
                }));

            // ---------- Zone commons ----------
            Add(W("CocktailMolotov", "molotov", "Cocktail Molotov", WeaponType.Area, AttackKind.Lob, Rarity.Common, 13, "FF8C1A",
                PrimitiveType.Cylinder, new Vector3(0.12f, 0.12f, 0.36f), 4f, 2f, 400f, null, d =>
                {
                    d.description = "Crée une flaque enflammée.";
                    d.areaRadius = 1.6f; d.areaDuration = 3f; d.burnDps = 3f; d.burnDuration = 2f; d.knockback = 0f;
                    d.lobPrefab = molotov; d.areaPrefab = s.fireZone; d.tags = new[] { "Feu" };
                }));
            Add(W("Grenade", "grenade", "Grenade", WeaponType.Area, AttackKind.Lob, Rarity.Common, 13, "3D5C2E",
                PrimitiveType.Sphere, new Vector3(0.25f, 0.25f, 0.25f), 20f, 1.6f, 400f, null, d =>
                {
                    d.description = "Explosion après un court délai.";
                    d.explosionRadius = 2f; d.critMultiplier = 1.5f; d.knockback = 4f; d.lobPrefab = grenade;
                }));

            // ---------- Rares ----------
            Add(W("Hache", "hache", "Hache", WeaponType.Melee, AttackKind.Melee, Rarity.Rare, 14, "B33A3A",
                PrimitiveType.Cube, new Vector3(0.25f, 0.05f, 0.6f), 40f, 1.4f, 170f, null, d =>
                {
                    d.description = "Gros dégâts.";
                    d.meleeArc = 100f; d.critChance = 8f; d.knockback = 4f;
                    d.passive = WeaponPassive.AxeCleave; d.passiveText = "un critique fend l'ennemi et blesse ceux derrière lui.";
                }));
            Add(W("FusilDePrecision", "fusil_precision", "Fusil de précision", WeaponType.Ranged, AttackKind.Projectile, Rarity.Rare, 14, "33593D",
                PrimitiveType.Cube, new Vector3(0.12f, 0.12f, 0.9f), 55f, 2f, 900f, sniper, d =>
                {
                    d.description = "Traverse tout.";
                    d.pierce = 3; d.critChance = 10f; d.critMultiplier = 3f; d.spread = 0f; d.knockback = 4f; d.projectileSpeed = 3000f;
                    d.passive = WeaponPassive.SniperPierceBonus; d.passiveText = "+10 % dégâts par ennemi déjà transpercé.";
                }));
            Add(W("LanceFlammes", "lance_flammes", "Lance-flammes", WeaponType.Area, AttackKind.Cone, Rarity.Rare, 14, "CC2E1F",
                PrimitiveType.Cube, new Vector3(0.2f, 0.2f, 0.5f), 3f, 0.12f, 220f, null, d =>
                {
                    d.description = "Cône de feu continu.";
                    d.burnDps = 4f; d.burnDuration = 2f; d.knockback = 0.2f; d.critChance = 0f; d.tags = new[] { "Feu" };
                    d.passive = WeaponPassive.BurnSpread; d.passiveText = "la brûlure se propage aux ennemis proches.";
                }));
            Add(W("CisaillesASixDoigts", "cisailles", "Cisailles à Six Doigts", WeaponType.Melee, AttackKind.Melee, Rarity.Rare, 14, "BFC4CC",
                PrimitiveType.Cube, new Vector3(0.2f, 0.04f, 0.4f), 16f, 0.6f, 140f, null, d =>
                {
                    d.description = "Coupe les « mains en trop ».";
                    d.meleeArc = 80f; d.bonusVsTag = EnemyTag.SixFingers; d.bonusVsTagMultiplier = 1.5f;
                    d.passiveText = "+50 % dégâts contre les Mains à Six Doigts.";
                }));
            Add(W("Debrancheur", "debrancheur", "Débrancheur", WeaponType.Melee, AttackKind.Melee, Rarity.Rare, 14, "1A1A1A",
                PrimitiveType.Cube, new Vector3(0.05f, 0.05f, 0.8f), 14f, 0.8f, 250f, null, d =>
                {
                    d.description = "Fouet à prise électrique.";
                    d.meleeArc = 0f; d.meleeWidth = 0.5f; d.critChance = 12f; d.tags = new[] { "Électrique" };
                    d.passive = WeaponPassive.CritStun; d.passiveText = "un critique étourdit 1 s.";
                }));
            Add(W("MarteauCaptcha", "marteau_captcha", "Marteau Captcha", WeaponType.Melee, AttackKind.Melee, Rarity.Rare, 14, "8CB8FF",
                PrimitiveType.Cube, new Vector3(0.3f, 0.2f, 0.5f), 22f, 1f, 150f, null, d =>
                {
                    d.meleeArc = 90f; d.knockback = 3f;
                    d.passive = WeaponPassive.CaptchaImmobilize; d.passiveText = "« Je ne suis pas un robot » : l'ennemi touché est immobilisé 0,5 s.";
                }));
            Add(W("GommeMagique", "gomme", "Gomme Magique", WeaponType.Melee, AttackKind.Melee, Rarity.Rare, 14, "FF99B3",
                PrimitiveType.Cube, new Vector3(0.3f, 0.15f, 0.4f), 14f, 0.7f, 150f, null, d =>
                {
                    d.meleeArc = 140f;
                    d.passive = WeaponPassive.EraseProjectiles; d.passiveText = "efface les projectiles ennemis dans sa zone.";
                }));
            Add(W("FusilAntiHallucination", "fusil_anti_halluc", "Fusil Anti-Hallucination", WeaponType.Ranged, AttackKind.Projectile, Rarity.Rare, 14, "F2F2F2",
                PrimitiveType.Cube, new Vector3(0.15f, 0.15f, 0.6f), 16f, 0.8f, 600f, antiHal, d =>
                {
                    d.pierce = 1; d.spread = 2f; d.projectileSpeed = 2000f;
                    d.bonusVsTag = EnemyTag.Hallucination; d.bonusVsTagMultiplier = 3f;
                    d.passiveText = "détruit instantanément les leurres et inflige ×3 aux Hallucinations.";
                }));
            Add(W("BrouilleurWiFi", "brouilleur_wifi", "Brouilleur Wi-Fi", WeaponType.Area, AttackKind.Aura, Rarity.Rare, 14, "33CC66",
                PrimitiveType.Cylinder, new Vector3(0.25f, 0.25f, 0.3f), 3f, 0.5f, 250f, null, d =>
                {
                    d.description = "Aura qui ralentit.";
                    d.slowPercent = 0.3f; d.slowDuration = 0.8f; d.knockback = 0f; d.critChance = 0f; d.tags = new[] { "Électrique" };
                    d.passive = WeaponPassive.BlockSummons; d.passiveText = "les ennemis dans l'aura ne peuvent plus invoquer.";
                }));
            Add(W("AspirateurADonnees", "aspirateur", "Aspirateur à Données", WeaponType.Area, AttackKind.Aura, Rarity.Rare, 14, "8040BF",
                PrimitiveType.Cylinder, new Vector3(0.3f, 0.3f, 0.35f), 4f, 0.4f, 300f, null, d =>
                {
                    d.description = "Attire les ennemis et les sous.";
                    d.knockback = 0f; d.critChance = 0f;
                    d.passive = WeaponPassive.DataVacuum; d.passiveText = "dégâts continus triplés au centre.";
                }));

            // ---------- Epics ----------
            Add(W("Tronconneuse", "tronconneuse", "Tronçonneuse", WeaponType.Melee, AttackKind.Melee, Rarity.Epic, 16, "F27A1A",
                PrimitiveType.Cube, new Vector3(0.15f, 0.15f, 0.7f), 6f, 0.12f, 130f, null, d =>
                {
                    d.description = "Dégâts continus au contact.";
                    d.meleeArc = 0f; d.meleeWidth = 0.9f; d.knockback = 0.5f; d.critMultiplier = 1.5f; d.tags = new[] { "Mécanique" };
                    d.passive = WeaponPassive.KillHaste; d.passiveText = "chaque kill augmente la vitesse d'attaque pendant 3 s.";
                }));
            Add(W("Katana", "katana", "Katana", WeaponType.Melee, AttackKind.Melee, Rarity.Epic, 16, "E0E8F0",
                PrimitiveType.Cube, new Vector3(0.04f, 0.04f, 1f), 30f, 0.9f, 200f, katanaWave, d =>
                {
                    d.description = "Taille en ligne.";
                    d.meleeArc = 0f; d.meleeWidth = 0.7f; d.critChance = 10f; d.projectileSpeed = 1400f;
                    d.passive = WeaponPassive.KatanaWave; d.passiveText = "tous les 5 coups, onde tranchante à distance.";
                }));
            Add(W("LanceRoquettes", "lance_roquettes", "Lance-roquettes", WeaponType.Area, AttackKind.Projectile, Rarity.Epic, 16, "6B7A3D",
                PrimitiveType.Cube, new Vector3(0.25f, 0.25f, 0.8f), 40f, 1.8f, 600f, rocket, d =>
                {
                    d.description = "Grande explosion.";
                    d.explosionRadius = 2.5f; d.spread = 2f; d.knockback = 5f; d.projectileSpeed = 900f;
                    d.passive = WeaponPassive.SubMunitions; d.passiveText = "sous-munitions après l'impact.";
                }));
            Add(W("PistoletAPromptNegatif", "pistolet_prompt_negatif", "Pistolet à Prompt Négatif", WeaponType.Ranged, AttackKind.Projectile, Rarity.Epic, 16, "4B0082",
                PrimitiveType.Cube, new Vector3(0.18f, 0.18f, 0.45f), 18f, 0.6f, 500f, negative, d =>
                {
                    d.spread = 3f; d.projectileSpeed = 1700f;
                    d.passive = WeaponPassive.ExecuteLowHp; d.passiveText = "« efface » les ennemis sous 10 % de PV (hors boss).";
                }));
            Add(W("CanonIEM", "canon_iem", "Canon à IEM", WeaponType.Area, AttackKind.Pulse, Rarity.Epic, 16, "4DD2FF",
                PrimitiveType.Cylinder, new Vector3(0.3f, 0.3f, 0.3f), 20f, 2.5f, 300f, null, d =>
                {
                    d.description = "Impulsion électromagnétique.";
                    d.knockback = 3f; d.tags = new[] { "Électrique" };
                    d.passive = WeaponPassive.EmpDisable; d.passiveText = "désactive les ennemis mécaniques 2 s.";
                }));

            // ---------- Legendaries ----------
            Add(W("MarteauDuLuddite", "marteau_luddite", "Marteau du Luddite", WeaponType.Melee, AttackKind.Melee, Rarity.Legendary, 20, "C8963C",
                PrimitiveType.Cube, new Vector3(0.35f, 0.3f, 0.6f), 80f, 1.6f, 200f, null, d =>
                {
                    d.description = "×2 dégâts contre les machines.";
                    d.meleeArc = 120f; d.critMultiplier = 2.5f; d.knockback = 6f; d.tags = new[] { "Humain" };
                    d.bonusVsTag = EnemyTag.Mechanical; d.bonusVsTagMultiplier = 2f;
                    d.passive = WeaponPassive.LudditeShockwave; d.passiveText = "chaque kill déclenche une onde de choc.";
                }));
            Add(W("LePrompteur", "prompteur", "Le Prompteur", WeaponType.Ranged, AttackKind.Projectile, Rarity.Legendary, 20, "FF33CC",
                PrimitiveType.Cube, new Vector3(0.2f, 0.2f, 0.55f), 20f, 0.5f, 550f, prompt, d =>
                {
                    d.spread = 3f; d.projectileSpeed = 1800f;
                    d.passive = WeaponPassive.PromptModes;
                    d.passiveText = "change de mode de tir selon les Tokens dépensés (25 : rafale, 50 : explosif, 100 : laser).";
                }));

            return all;
        }

        static LobProjectile BuildLob(string name, PrimitiveType shape, Vector3 scale, Material mat)
        {
            GameObject go = Shape(shape, name, mat, scale, true);
            go.AddComponent<LobProjectile>();
            return SavePrefab<LobProjectile>(go, PrefabDir + "/Projectiles/" + name + ".prefab");
        }

        /// <summary>Creates a weapon prefab (visual + Weapon component) and its data asset.</summary>
        static WeaponDefinition W(string file, string id, string displayName, WeaponType type, AttackKind attack, Rarity rarity, int price,
            string colorHex, PrimitiveType shape, Vector3 size, float damage, float cooldown, float range,
            PlayerProjectile projectile, System.Action<WeaponDefinition> extra)
        {
            Color color = Hex(colorHex);
            Weapon prefab = BuildWeaponPrefab(file, shape, size, color, attack);
            return Asset<WeaponDefinition>(DataDir + "/Weapons/" + file + ".asset", d =>
            {
                d.id = id;
                d.displayName = displayName;
                d.description = "";
                d.type = type;
                d.attack = attack;
                d.rarity = rarity;
                d.basePrice = price;
                d.inShop = true;
                d.tags = new string[0];
                d.color = color;
                d.damage = damage;
                d.cooldown = cooldown;
                d.range = range;
                d.projectileCount = 1;
                d.pierce = 0;
                d.critChance = 3f;
                d.critMultiplier = 2f;
                d.spread = 4f;
                d.knockback = 2f;
                d.projectileSpeed = 1500f;
                d.meleeArc = 100f;
                d.meleeWidth = 0.7f;
                d.bounces = 0;
                d.explosionRadius = 0f;
                d.areaRadius = 1.5f;
                d.areaDuration = 0f;
                d.slowPercent = 0f;
                d.slowDuration = 0f;
                d.stunDuration = 0f;
                d.burnDps = 0f;
                d.burnDuration = 0f;
                d.bonusVsTag = EnemyTag.None;
                d.bonusVsTagMultiplier = 1f;
                d.passive = WeaponPassive.None;
                d.passiveText = "";
                d.prefab = prefab;
                d.projectilePrefab = projectile;
                d.lobPrefab = null;
                d.areaPrefab = null;
                extra?.Invoke(d);
            });
        }

        static Weapon BuildWeaponPrefab(string file, PrimitiveType shape, Vector3 size, Color color, AttackKind attack)
        {
            GameObject root = new GameObject(file);
            Weapon w = root.AddComponent<Weapon>();

            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            Material mat = Mat("W_" + file, color);
            GameObject vis;
            if (shape == PrimitiveType.Cylinder)
            {
                // Cylinder lying along the aim direction (Z): height = 2 × scale.y.
                vis = Visual(shape, "Shape", mat, body, new Vector3(0f, 0f, size.z * 0.5f - 0.1f), new Vector3(size.x, size.z * 0.5f, size.y), false);
                vis.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            else vis = Visual(shape, "Shape", mat, body, new Vector3(0f, 0f, size.z * 0.5f - 0.1f), size, false);

            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false);
            muzzle.localPosition = new Vector3(0f, 0f, size.z - 0.05f);

            // Fusion level indicator: one pip per level above 1 (GDD 6.5 "+")
            Transform pips = new GameObject("Level").transform;
            pips.SetParent(root.transform, false);
            pips.localPosition = new Vector3(0f, 0.3f, 0f);
            Material pipMat = Mat("LevelPip", Hex("FFE14D"), true);
            for (int i = 0; i < 3; i++)
            {
                GameObject pip = Visual(PrimitiveType.Cube, "Pip" + (i + 2), pipMat, pips, new Vector3((i - 1) * 0.13f, 0f, 0f), Vector3.one * 0.08f, false);
                pip.SetActive(false);
            }

            w.body = body;
            w.muzzle = muzzle;
            w.levelPips = pips;

            if (attack == AttackKind.Aura)
            {
                Color aura = Color.Lerp(Hex("292633"), color, 0.35f);
                GameObject disc = Visual(PrimitiveType.Cylinder, "AuraDisc", Mat("Aura_" + file, aura), root.transform, Vector3.zero, new Vector3(1f, 0.02f, 1f), false);
                disc.SetActive(false);
                w.areaVisual = disc.transform;
            }
            else if (attack == AttackKind.Cone)
            {
                GameObject cone = Visual(PrimitiveType.Cube, "FlameCone", Mat("Flame", Hex("FF8C1A"), true), root.transform, new Vector3(0f, 0f, 1f), new Vector3(1f, 0.05f, 2f), false);
                cone.SetActive(false);
                w.areaVisual = cone.transform;
            }

            return SavePrefab<Weapon>(root, PrefabDir + "/Weapons/" + file + ".prefab");
        }
    }
}
