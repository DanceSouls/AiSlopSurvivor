using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse.EditorTools
{
    public static partial class SlopocalypseBuilder
    {
        class EnemySet
        {
            public EnemyDefinition[] regular;
            public EnemyDefinition spam;
            public EnemyDefinition[] bosses;
        }

        // ------------------------------------------------------------------ Enemies (GDD 9)

        static EnemySet BuildEnemies(SharedPrefabs s)
        {
            var set = new EnemySet();
            var regular = new List<EnemyDefinition>();

            // Slop Blob
            Enemy blob = EnemyPrefab("BlobDeSlop", PrimitiveType.Sphere, Vector3.one, "8C40D9", 0.5f, 0.5f, go => go.AddComponent<ChaseMovement>());
            EnemyDefinition blobDef = E("BlobDeSlop", "blob", "Slop Blob", "Slowly charges at the player; numerous, low HP.", blob,
                10, 1, 150f, 1, 1, 10f, EnemyTag.None, null);
            regular.Add(blobDef);

            // Six-Fingered Hand
            Enemy hand = EnemyPrefab("MainASixDoigts", PrimitiveType.Cube, Vector3.one * 0.7f, "FF73B3", 0.35f, 0.35f, go =>
            {
                ChaseMovement c = go.AddComponent<ChaseMovement>();
                c.canLunge = true;
            });
            regular.Add(E("MainASixDoigts", "six_fingers", "Six-Fingered Hand", "Lunges at the player and can slow them by grabbing on.", hand,
                6, 2, 220f, 1, 2, 6f, EnemyTag.SixFingers | EnemyTag.Small, d =>
                {
                    d.slowOnHit = 0.4f;
                    d.slowDuration = 1f;
                }));

            // Chatterbox Chatbot
            Enemy chatbot = EnemyPrefab("ChatbotBavard", PrimitiveType.Cylinder, new Vector3(0.9f, 0.6f, 0.9f), "26BFBF", 0.45f, 0.6f, go =>
                go.AddComponent<RangedAttacker>().projectilePrefab = s.chatBubble);
            regular.Add(E("ChatbotBavard", "chatbot", "Chatterbox Chatbot", "Shoots speech bubbles (“Of course!”) while keeping its distance.", chatbot,
                14, 1, 125f, 2, 3, 4f, EnemyTag.Mechanical, null));

            // Scraper Voleur
            Enemy scraper = EnemyPrefab("Scraper", PrimitiveType.Cube, new Vector3(0.6f, 0.7f, 0.9f), "2E8B57", 0.4f, 0.35f, go => go.AddComponent<ScraperBehaviour>());
            regular.Add(E("Scraper", "scraper", "Scraper", "Steals coins from the ground, then flees; kill it to get them back.", scraper,
                12, 1, 260f, 2, 4, 3f, EnemyTag.Mechanical, null));

            // Spam Spawner + Spam minion
            Enemy pondeur = EnemyPrefab("PondeurDeSpam", PrimitiveType.Cylinder, new Vector3(1.2f, 0.5f, 1.2f), "B36B2E", 0.6f, 0.5f, go => go.AddComponent<SummonerBehaviour>());
            regular.Add(E("PondeurDeSpam", "pondeur", "Spam Spawner", "Continuously spawns small spam as long as it lives.", pondeur,
                30, 1, 100f, 3, 5, 2f, EnemyTag.Summoner, null));

            Enemy spam = EnemyPrefab("Spam", PrimitiveType.Sphere, Vector3.one * 0.45f, "D9B3FF", 0.225f, 0.225f, go => go.AddComponent<ChaseMovement>().wobble = 0.4f);
            set.spam = E("Spam", "spam", "Spam", "Unwanted message.", spam, 3, 1, 280f, 1, 1, 0f, EnemyTag.Small, d =>
            {
                d.coinDropChance = 0.3f;
                d.canBeElite = false;
            });

            // Review Bot (swarm)
            Enemy review = EnemyPrefab("BotDeReview", PrimitiveType.Cube, Vector3.one * 0.45f, "FFE14D", 0.225f, 0.225f, go => go.AddComponent<ChaseMovement>().wobble = 0.15f);
            regular.Add(E("BotDeReview", "review_bot", "Review Bot", "Arrives in very fast, very fragile groups. ★★★★★", review,
                3, 1, 350f, 1, 6, 3f, EnemyTag.Small, d =>
                {
                    d.coinDropChance = 0.6f;
                    d.groupMin = 6;
                    d.groupMax = 10;
                }));

            // Hallucination (decoys)
            Enemy hallu = EnemyPrefab("Hallucination", PrimitiveType.Capsule, Vector3.one * 0.7f, "BFD9FF", 0.35f, 0.7f, go => go.AddComponent<HallucinationBehaviour>());
            regular.Add(E("Hallucination", "hallucination", "Hallucination", "Appears and disappears; some copies are harmless, only one is real.", hallu,
                16, 2, 170f, 2, 6, 2f, EnemyTag.Hallucination, null));

            // Deepfake
            Enemy deepfake = EnemyPrefab("Deepfake", PrimitiveType.Capsule, Vector3.one * 0.8f, "992E2E", 0.4f, 0.8f, go =>
                go.AddComponent<DeepfakeBehaviour>().projectilePrefab = s.enemyBullet);
            regular.Add(E("Deepfake", "deepfake", "Deepfake", "Copies the player's movement and shoots with a stolen weapon.", deepfake,
                24, 2, 200f, 3, 7, 2f, EnemyTag.None, null));

            // Image Generator
            Enemy imageGen = EnemyPrefab("GenerateurDImages", PrimitiveType.Cube, new Vector3(1.2f, 1f, 1.2f), "E040E0", 0.6f, 0.5f, go =>
                go.AddComponent<ImageGeneratorBehaviour>().puddlePrefab = s.slopPuddle);
            regular.Add(E("GenerateurDImages", "image_gen", "Image Generator", "Creates pools of Slop on the ground that deal damage.", imageGen,
                35, 2, 90f, 3, 8, 2f, EnemyTag.Mechanical, null));

            // Delivery Drone (flies through walls: trigger collider)
            Enemy droneE = EnemyPrefab("DroneLivreur", PrimitiveType.Sphere, new Vector3(1.2f, 0.4f, 1.2f), "C8CCD4", 0.6f, 0.6f, go => go.AddComponent<DeliveryDroneBehaviour>(), true);
            EnemyDefinition droneDef = E("DroneLivreur", "drone_livreur", "Delivery Drone", "Flies over the arena and drops packages (crates or bombs).", droneE,
                15, 1, 250f, 2, 9, 1.5f, EnemyTag.Flying | EnemyTag.Mechanical, d =>
                {
                    d.contactDamage = false;
                    d.canBeElite = false;
                    d.groupMin = 1;
                    d.groupMax = 1;
                });
            regular.Add(droneDef);

            // Overtrained Model
            Enemy tank = EnemyPrefab("ModeleSurentraine", PrimitiveType.Cube, Vector3.one * 1.6f, "3D4B5C", 0.8f, 0.8f, go => go.AddComponent<ChargerBehaviour>(), false, 5f);
            regular.Add(E("ModeleSurentraine", "surentraine", "Overtrained Model", "Very slow, enormous HP pool, charges in a straight line.", tank,
                150, 4, 80f, 8, 10, 1f, EnemyTag.Mechanical | EnemyTag.Armored, d =>
                {
                    d.knockbackResistance = 0.9f;
                    d.groupMin = 1;
                    d.groupMax = 1;
                }));

            // Clingy Assistant
            Enemy assistant = EnemyPrefab("AssistantCollant", PrimitiveType.Cylinder, new Vector3(0.6f, 0.5f, 0.6f), "FFF066", 0.3f, 0.5f, go => go.AddComponent<SupportBehaviour>());
            regular.Add(E("AssistantCollant", "assistant", "Clingy Assistant", "Follows other enemies and “offers to help”: +20% speed and damage.", assistant,
                20, 1, 180f, 2, 12, 1.5f, EnemyTag.None, d =>
                {
                    d.groupMin = 1;
                    d.groupMax = 2;
                }));

            // ---------- Bosses (GDD 9.3) ----------
            Enemy dc = EnemyPrefab("DataCenterAmbulant", PrimitiveType.Cube, new Vector3(3.5f, 2.5f, 3.5f), "4D6680", 1.75f, 1.25f, go =>
            {
                DataCenterBoss b = go.AddComponent<DataCenterBoss>();
                b.heatZonePrefab = s.heatZone;
                b.droneDefinition = droneDef;
                b.phaseLines = new[] { "The Data Center is overheating!", "Critical cooling!" };
            }, false, 50f, "Bosses");
            EnemyDefinition dcDef = E("DataCenterAmbulant", "boss_datacenter", "The Walking Data Center",
                "Huge machine that unleashes waves of drones and spam, with heat zones on the ground.", dc,
                1200, 4, 60f, 40, 10, 0f, EnemyTag.Mechanical, BossSettings);

            Enemy fake = EnemyPrefab("FauxHumain", PrimitiveType.Capsule, Vector3.one * 1.3f, "CC3344", 0.65f, 1.3f, go =>
            {
                FakeHumanBoss b = go.AddComponent<FakeHumanBoss>();
                b.projectilePrefab = s.enemyBullet;
                b.phaseLines = new[] { "« Je suis plus humain que toi. »", "« Ton build m'appartient. »" };
            }, false, 50f, "Bosses");
            EnemyDefinition fakeDef = E("FauxHumain", "boss_faux_humain", "The Fake Human",
                "A perfect double of the player that uses similar weapons.", fake,
                2600, 5, 200f, 60, 20, 0f, EnemyTag.None, BossSettings);

            Enemy entity = EnemyPrefab("EntiteSlop", PrimitiveType.Sphere, Vector3.one * 4f, "6A0DAD", 2f, 2f, go =>
            {
                SlopEntityBoss b = go.AddComponent<SlopEntityBoss>();
                b.projectilePrefab = s.bossOrb;
                b.puddlePrefab = s.slopPuddle;
                b.minionDefinition = blobDef;
                b.phaseLines = new[] { "The Slop Entity is multiplying...", "FINAL PHASE: everything is contained." };
            }, false, 80f, "Bosses");
            EnemyDefinition entityDef = E("EntiteSlop", "boss_entite", "The Slop Entity",
                "Multi-phase final boss; the run continues in endless mode afterward.", entity,
                5200, 6, 100f, 100, 30, 0f, EnemyTag.None, BossSettings);

            set.regular = regular.ToArray();
            set.bosses = new[] { dcDef, fakeDef, entityDef };
            return set;
        }

        static void BossSettings(EnemyDefinition d)
        {
            d.isBoss = true;
            d.canBeElite = false;
            d.knockbackResistance = 1f;
        }

        /// <summary>Enemy root = the primitive itself, so the visible shape is the hitbox.</summary>
        static Enemy EnemyPrefab(string file, PrimitiveType shape, Vector3 scale, string colorHex, float radius, float height,
            System.Action<GameObject> addBehaviour, bool trigger = false, float mass = 1f, string folder = "Enemies")
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            go.name = file;
            go.layer = Mathf.Max(0, Layers.Enemy);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat("E_" + file, Hex(colorHex));
            if (trigger) go.GetComponent<Collider>().isTrigger = true;
            ConfigureBody(go.AddComponent<Rigidbody>(), mass);
            go.AddComponent<HitFlash>();
            Enemy e = go.AddComponent<Enemy>();
            e.radius = radius;
            e.height = height;
            addBehaviour?.Invoke(go);
            return SavePrefab<Enemy>(go, PrefabDir + "/" + folder + "/" + file + ".prefab");
        }

        static EnemyDefinition E(string file, string id, string displayName, string description, Enemy prefab,
            int hp, int damage, float speed, int coins, int firstWave, float weight, EnemyTag tags, System.Action<EnemyDefinition> extra)
        {
            return Asset<EnemyDefinition>(DataDir + "/Enemies/" + file + ".asset", d =>
            {
                d.id = id;
                d.displayName = displayName;
                d.description = description;
                d.prefab = prefab;
                d.tags = tags;
                d.isBoss = false;
                d.maxHp = hp;
                d.damage = damage;
                d.speed = speed;
                d.knockbackResistance = 0f;
                d.contactDamage = true;
                d.slowOnHit = 0f;
                d.slowDuration = 1f;
                d.coinDrop = coins;
                d.coinDropChance = 1f;
                d.firstWave = firstWave;
                d.spawnWeight = weight;
                d.groupMin = 0;
                d.groupMax = 0;
                d.canBeElite = true;
                extra?.Invoke(d);
            });
        }

        // ------------------------------------------------------------------ Waves (GDD 3.2)

        static WaveTable BuildWaveTable(EnemySet enemies)
        {
            return Asset<WaveTable>(DataDir + "/Waves/WaveTable.asset", t =>
            {
                WaveTable.WaveSettings W(float duration, float interval, int min, int max, int alive) =>
                    new WaveTable.WaveSettings { duration = duration, spawnInterval = interval, minGroup = min, maxGroup = max, maxAlive = alive };
                t.waves = new List<WaveTable.WaveSettings>
                {
                    // 1-5: 20-30 s, low intensity
                    W(20f, 1.6f, 2, 3, 25), W(22f, 1.5f, 2, 4, 32), W(25f, 1.4f, 3, 4, 40), W(27f, 1.35f, 3, 5, 48), W(30f, 1.3f, 3, 5, 55),
                    // 6-10: 35-45 s, medium (wave 10 = boss)
                    W(35f, 1.25f, 4, 6, 65), W(37f, 1.2f, 4, 6, 72), W(40f, 1.15f, 4, 7, 80), W(42f, 1.1f, 5, 7, 88), W(45f, 1.1f, 5, 7, 90),
                    // 11-20: 45-60 s, strong (wave 20 = boss)
                    W(45f, 1.05f, 5, 8, 95), W(47f, 1f, 5, 8, 100), W(49f, 0.97f, 6, 8, 104), W(51f, 0.94f, 6, 9, 108), W(53f, 0.9f, 6, 9, 112),
                    W(55f, 0.87f, 6, 9, 115), W(57f, 0.84f, 7, 10, 118), W(58f, 0.8f, 7, 10, 120), W(59f, 0.77f, 7, 10, 120), W(60f, 0.75f, 7, 10, 120),
                };
                t.enemies = enemies.regular;
                t.bosses = enemies.bosses;
                t.bossEvery = 10;
                t.bossWaveIntervalMultiplier = 2f;
                t.infiniteDuration = 60f;
                t.intervalDecayPerWave = 0.98f;
                t.minSpawnInterval = 0.35f;
                t.extraMaxAlivePerWave = 3;
            });
        }
    }
}
