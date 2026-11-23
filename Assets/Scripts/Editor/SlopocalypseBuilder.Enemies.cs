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

            // Blob de Slop
            Enemy blob = EnemyPrefab("BlobDeSlop", PrimitiveType.Sphere, Vector3.one, "8C40D9", 0.5f, 0.5f, go => go.AddComponent<ChaseMovement>());
            EnemyDefinition blobDef = E("BlobDeSlop", "blob", "Blob de Slop", "Fonce lentement sur le joueur ; nombreux, peu de PV.", blob,
                10, 1, 150f, 1, 1, 10f, EnemyTag.None, null);
            regular.Add(blobDef);

            // Main à Six Doigts
            Enemy hand = EnemyPrefab("MainASixDoigts", PrimitiveType.Cube, Vector3.one * 0.7f, "FF73B3", 0.35f, 0.35f, go =>
            {
                ChaseMovement c = go.AddComponent<ChaseMovement>();
                c.canLunge = true;
            });
            regular.Add(E("MainASixDoigts", "six_fingers", "Main à Six Doigts", "Se jette sur le joueur et peut le ralentir en s'agrippant.", hand,
                6, 2, 220f, 1, 2, 6f, EnemyTag.SixFingers | EnemyTag.Small, d =>
                {
                    d.slowOnHit = 0.4f;
                    d.slowDuration = 1f;
                }));

            // Chatbot Bavard
            Enemy chatbot = EnemyPrefab("ChatbotBavard", PrimitiveType.Cylinder, new Vector3(0.9f, 0.6f, 0.9f), "26BFBF", 0.45f, 0.6f, go =>
                go.AddComponent<RangedAttacker>().projectilePrefab = s.chatBubble);
            regular.Add(E("ChatbotBavard", "chatbot", "Chatbot Bavard", "Tire des bulles de texte (« Bien sûr ! ») en gardant ses distances.", chatbot,
                14, 1, 125f, 2, 3, 4f, EnemyTag.Mechanical, null));

            // Scraper Voleur
            Enemy scraper = EnemyPrefab("Scraper", PrimitiveType.Cube, new Vector3(0.6f, 0.7f, 0.9f), "2E8B57", 0.4f, 0.35f, go => go.AddComponent<ScraperBehaviour>());
            regular.Add(E("Scraper", "scraper", "Scraper", "Vole des sous au sol, puis s'enfuit ; tuez-le pour les récupérer.", scraper,
                12, 1, 260f, 2, 4, 3f, EnemyTag.Mechanical, null));

            // Pondeur de Spam + Spam minion
            Enemy pondeur = EnemyPrefab("PondeurDeSpam", PrimitiveType.Cylinder, new Vector3(1.2f, 0.5f, 1.2f), "B36B2E", 0.6f, 0.5f, go => go.AddComponent<SummonerBehaviour>());
            regular.Add(E("PondeurDeSpam", "pondeur", "Pondeur de Spam", "Génère de petits spams en continu tant qu'il vit.", pondeur,
                30, 1, 100f, 3, 5, 2f, EnemyTag.Summoner, null));

            Enemy spam = EnemyPrefab("Spam", PrimitiveType.Sphere, Vector3.one * 0.45f, "D9B3FF", 0.225f, 0.225f, go => go.AddComponent<ChaseMovement>().wobble = 0.4f);
            set.spam = E("Spam", "spam", "Spam", "Message indésirable.", spam, 3, 1, 280f, 1, 1, 0f, EnemyTag.Small, d =>
            {
                d.coinDropChance = 0.3f;
                d.canBeElite = false;
            });

            // Bot de Review (swarm)
            Enemy review = EnemyPrefab("BotDeReview", PrimitiveType.Cube, Vector3.one * 0.45f, "FFE14D", 0.225f, 0.225f, go => go.AddComponent<ChaseMovement>().wobble = 0.15f);
            regular.Add(E("BotDeReview", "review_bot", "Bot de Review", "Arrive en groupes très rapides, très fragiles. ★★★★★", review,
                3, 1, 350f, 1, 6, 3f, EnemyTag.Small, d =>
                {
                    d.coinDropChance = 0.6f;
                    d.groupMin = 6;
                    d.groupMax = 10;
                }));

            // Hallucination (decoys)
            Enemy hallu = EnemyPrefab("Hallucination", PrimitiveType.Capsule, Vector3.one * 0.7f, "BFD9FF", 0.35f, 0.7f, go => go.AddComponent<HallucinationBehaviour>());
            regular.Add(E("Hallucination", "hallucination", "Hallucination", "Apparaît et disparaît ; certaines copies sont inoffensives, une seule est réelle.", hallu,
                16, 2, 170f, 2, 6, 2f, EnemyTag.Hallucination, null));

            // Deepfake
            Enemy deepfake = EnemyPrefab("Deepfake", PrimitiveType.Capsule, Vector3.one * 0.8f, "992E2E", 0.4f, 0.8f, go =>
                go.AddComponent<DeepfakeBehaviour>().projectilePrefab = s.enemyBullet);
            regular.Add(E("Deepfake", "deepfake", "Deepfake", "Copie les déplacements du joueur et tire avec une arme volée.", deepfake,
                24, 2, 200f, 3, 7, 2f, EnemyTag.None, null));

            // Générateur d'Images
            Enemy imageGen = EnemyPrefab("GenerateurDImages", PrimitiveType.Cube, new Vector3(1.2f, 1f, 1.2f), "E040E0", 0.6f, 0.5f, go =>
                go.AddComponent<ImageGeneratorBehaviour>().puddlePrefab = s.slopPuddle);
            regular.Add(E("GenerateurDImages", "image_gen", "Générateur d'Images", "Crée des flaques de slop au sol qui infligent des dégâts.", imageGen,
                35, 2, 90f, 3, 8, 2f, EnemyTag.Mechanical, null));

            // Drone Livreur (flies through walls: trigger collider)
            Enemy droneE = EnemyPrefab("DroneLivreur", PrimitiveType.Sphere, new Vector3(1.2f, 0.4f, 1.2f), "C8CCD4", 0.6f, 0.6f, go => go.AddComponent<DeliveryDroneBehaviour>(), true);
            EnemyDefinition droneDef = E("DroneLivreur", "drone_livreur", "Drone Livreur", "Survole l'arène et largue des colis (caisses ou bombes).", droneE,
                15, 1, 250f, 2, 9, 1.5f, EnemyTag.Flying | EnemyTag.Mechanical, d =>
                {
                    d.contactDamage = false;
                    d.canBeElite = false;
                    d.groupMin = 1;
                    d.groupMax = 1;
                });
            regular.Add(droneDef);

            // Modèle Surentraîné
            Enemy tank = EnemyPrefab("ModeleSurentraine", PrimitiveType.Cube, Vector3.one * 1.6f, "3D4B5C", 0.8f, 0.8f, go => go.AddComponent<ChargerBehaviour>(), false, 5f);
            regular.Add(E("ModeleSurentraine", "surentraine", "Modèle Surentraîné", "Très lent, énorme réserve de PV, charge en ligne droite.", tank,
                150, 4, 80f, 8, 10, 1f, EnemyTag.Mechanical | EnemyTag.Armored, d =>
                {
                    d.knockbackResistance = 0.9f;
                    d.groupMin = 1;
                    d.groupMax = 1;
                }));

            // Assistant Collant
            Enemy assistant = EnemyPrefab("AssistantCollant", PrimitiveType.Cylinder, new Vector3(0.6f, 0.5f, 0.6f), "FFF066", 0.3f, 0.5f, go => go.AddComponent<SupportBehaviour>());
            regular.Add(E("AssistantCollant", "assistant", "Assistant Collant", "Suit les autres ennemis et leur « propose son aide » : +20 % vitesse et dégâts.", assistant,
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
                b.phaseLines = new[] { "Le Data Center surchauffe !", "Refroidissement critique !" };
            }, false, 50f, "Bosses");
            EnemyDefinition dcDef = E("DataCenterAmbulant", "boss_datacenter", "Le Data Center Ambulant",
                "Immense machine qui libère des vagues de drones et de spams, avec des zones de chaleur au sol.", dc,
                1200, 4, 60f, 40, 10, 0f, EnemyTag.Mechanical, BossSettings);

            Enemy fake = EnemyPrefab("FauxHumain", PrimitiveType.Capsule, Vector3.one * 1.3f, "CC3344", 0.65f, 1.3f, go =>
            {
                FakeHumanBoss b = go.AddComponent<FakeHumanBoss>();
                b.projectilePrefab = s.enemyBullet;
                b.phaseLines = new[] { "« Je suis plus humain que toi. »", "« Ton build m'appartient. »" };
            }, false, 50f, "Bosses");
            EnemyDefinition fakeDef = E("FauxHumain", "boss_faux_humain", "Le Faux Humain",
                "Un double parfait du joueur qui utilise des armes similaires aux siennes.", fake,
                2600, 5, 200f, 60, 20, 0f, EnemyTag.None, BossSettings);

            Enemy entity = EnemyPrefab("EntiteSlop", PrimitiveType.Sphere, Vector3.one * 4f, "6A0DAD", 2f, 2f, go =>
            {
                SlopEntityBoss b = go.AddComponent<SlopEntityBoss>();
                b.projectilePrefab = s.bossOrb;
                b.puddlePrefab = s.slopPuddle;
                b.minionDefinition = blobDef;
                b.phaseLines = new[] { "L'Entité Slop se démultiplie…", "PHASE FINALE : tout est contenu." };
            }, false, 80f, "Bosses");
            EnemyDefinition entityDef = E("EntiteSlop", "boss_entite", "L'Entité Slop",
                "Boss final en plusieurs phases ; la run continue ensuite en mode infini.", entity,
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
