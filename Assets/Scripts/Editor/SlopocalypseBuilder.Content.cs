using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Slopocalypse.EditorTools
{
    public static partial class SlopocalypseBuilder
    {
        /// <summary>Prefabs shared by several systems.</summary>
        class SharedPrefabs
        {
            public Pickup coin, crate, token;
            public DamagePopup popup;
            public SpawnMarker spawnMarker;
            public Explosion explosion, hostileExplosion;
            public BombMarker bombMarker;
            public SlashVisual slash;
            public SimpleProjectile structureBullet;
            public EnemyProjectile chatBubble, enemyBullet, bossOrb;
            public DamageZone fireZone, slopPuddle, heatZone;
            public Structure mine, trap, wall, turret;
            public Companion drone, cat;
        }

        static SharedPrefabs BuildSharedPrefabs()
        {
            var s = new SharedPrefabs();
            string fx = PrefabDir + "/FX/";
            string hz = PrefabDir + "/Hazards/";
            string pj = PrefabDir + "/Projectiles/";
            string st = PrefabDir + "/Structures/";

            s.coin = BuildPickup("Coin", PickupKind.Coin, PrimitiveType.Cylinder, new Vector3(0.35f, 0.03f, 0.35f), Mat("Coin", Hex("FFD11A"), true), true, 0.25f);
            s.crate = BuildPickup("Crate", PickupKind.Crate, PrimitiveType.Cube, new Vector3(0.5f, 0.5f, 0.5f), Mat("Crate", Hex("9C6B3A")), false, 0.25f);
            s.token = BuildPickup("TokenPickup", PickupKind.Token, PrimitiveType.Sphere, Vector3.one * 0.35f, Mat("Token", Hex("B57BFF"), true), false, 0.35f);

            s.popup = BuildDamagePopup(fx + "DamagePopup.prefab");

            GameObject marker = Shape(PrimitiveType.Cylinder, "SpawnMarker", Mat("SpawnMarker", Hex("E61F33"), true), new Vector3(1.1f, 0.01f, 1.1f));
            marker.AddComponent<SpawnMarker>();
            s.spawnMarker = SavePrefab<SpawnMarker>(marker, fx + "SpawnMarker.prefab");

            GameObject expl = Shape(PrimitiveType.Sphere, "Explosion", Mat("Explosion", Hex("FFA033"), true), Vector3.one);
            expl.AddComponent<Explosion>();
            s.explosion = SavePrefab<Explosion>(expl, fx + "Explosion.prefab");

            GameObject hexpl = Shape(PrimitiveType.Sphere, "HostileExplosion", Mat("HostileExplosion", Hex("FF3030"), true), Vector3.one);
            hexpl.AddComponent<Explosion>();
            s.hostileExplosion = SavePrefab<Explosion>(hexpl, fx + "HostileExplosion.prefab");

            GameObject bomb = Shape(PrimitiveType.Cylinder, "BombMarker", Mat("BombMarker", Hex("B3141F"), true), new Vector3(1f, 0.02f, 1f));
            bomb.AddComponent<BombMarker>();
            s.bombMarker = SavePrefab<BombMarker>(bomb, hz + "BombMarker.prefab");

            GameObject slash = Shape(PrimitiveType.Cube, "Slash", Mat("Slash", Hex("F2F2FF"), true), new Vector3(1f, 0.04f, 1f));
            slash.AddComponent<SlashVisual>();
            s.slash = SavePrefab<SlashVisual>(slash, fx + "SlashVisual.prefab");

            GameObject sb = Shape(PrimitiveType.Sphere, "StructureBullet", Mat("StructureBullet", Hex("7CFFB0"), true), Vector3.one * 0.16f);
            sb.AddComponent<SimpleProjectile>().radius = 0.08f;
            s.structureBullet = SavePrefab<SimpleProjectile>(sb, pj + "StructureBullet.prefab");

            s.chatBubble = BuildEnemyProjectile(pj + "ChatBubble.prefab", "ChatBubble", Mat("ChatBubble", Hex("D9FFFF"), true), 0.4f, true);
            s.enemyBullet = BuildEnemyProjectile(pj + "EnemyBullet.prefab", "EnemyBullet", Mat("EnemyBullet", Hex("FF4D4D"), true), 0.25f, false);
            s.bossOrb = BuildEnemyProjectile(pj + "BossOrb.prefab", "BossOrb", Mat("BossOrb", Hex("C04DFF"), true), 0.45f, false);

            s.fireZone = BuildZone(hz + "FireZone.prefab", "FireZone", Mat("FireZone", Hex("FF7A1A"), true));
            s.slopPuddle = BuildZone(hz + "SlopPuddle.prefab", "SlopPuddle", Mat("SlopPuddle", Hex("8A2BE2"), true));
            s.heatZone = BuildZone(hz + "HeatZone.prefab", "HeatZone", Mat("HeatZone", Hex("D9381E"), true));

            BuildStructures(s, st);
            return s;
        }

        static Pickup BuildPickup(string name, PickupKind kind, PrimitiveType shape, Vector3 scale, Material mat, bool standing, float groundHeight)
        {
            GameObject root = new GameObject(name);
            GameObject v = Visual(shape, "Visual", mat, root.transform, Vector3.zero, scale, false);
            if (standing) v.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Pickup p = root.AddComponent<Pickup>();
            p.kind = kind;
            p.groundHeight = groundHeight;
            if (kind == PickupKind.Crate) p.spinSpeed = 60f;
            return SavePrefab<Pickup>(root, PrefabDir + "/Pickups/" + name + ".prefab");
        }

        static DamagePopup BuildDamagePopup(string path)
        {
            GameObject go = new GameObject("DamagePopup");
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.text = "0";
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = font.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            DamagePopup p = go.AddComponent<DamagePopup>();
            p.text = tm;
            return SavePrefab<DamagePopup>(go, path);
        }

        static EnemyProjectile BuildEnemyProjectile(string path, string name, Material mat, float diameter, bool isText)
        {
            GameObject go = Shape(PrimitiveType.Sphere, name, mat, Vector3.one * diameter);
            EnemyProjectile p = go.AddComponent<EnemyProjectile>();
            p.radius = diameter * 0.5f;
            p.isText = isText;
            return SavePrefab<EnemyProjectile>(go, path);
        }

        static PlayerProjectile BuildPlayerProjectile(string name, PrimitiveType shape, Vector3 scale, Material mat, float radius)
        {
            GameObject go = Shape(shape, name, mat, scale);
            go.AddComponent<PlayerProjectile>().radius = radius;
            return SavePrefab<PlayerProjectile>(go, PrefabDir + "/Projectiles/" + name + ".prefab");
        }

        static DamageZone BuildZone(string path, string name, Material mat)
        {
            GameObject go = Shape(PrimitiveType.Cylinder, name, mat, new Vector3(1f, 0.02f, 1f));
            go.AddComponent<DamageZone>();
            return SavePrefab<DamageZone>(go, path);
        }

        static void BuildStructures(SharedPrefabs s, string dir)
        {
            // Captcha mine: flat disc with a lighter center
            GameObject mine = new GameObject("CaptchaMine");
            Visual(PrimitiveType.Cylinder, "Body", Mat("Mine", Hex("2B2B33")), mine.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.05f, 0.7f));
            Visual(PrimitiveType.Cylinder, "Light", Mat("MineLight", Hex("FF3B3B"), true), mine.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.25f, 0.03f, 0.25f), false);
            mine.AddComponent<CaptchaMine>();
            s.mine = SavePrefab<Structure>(mine, dir + "CaptchaMine.prefab");

            // Bear trap: plate + jaws
            GameObject trap = new GameObject("BearTrap");
            Visual(PrimitiveType.Cylinder, "Plate", Mat("Trap", Hex("6E6E78")), trap.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.8f, 0.03f, 0.8f));
            GameObject jaws = new GameObject("Jaws");
            jaws.transform.SetParent(trap.transform, false);
            Visual(PrimitiveType.Cube, "JawA", Mat("TrapJaw", Hex("B0B0BA")), jaws.transform, new Vector3(0f, 0.12f, 0.3f), new Vector3(0.8f, 0.18f, 0.05f));
            Visual(PrimitiveType.Cube, "JawB", Mat("TrapJaw", Hex("B0B0BA")), jaws.transform, new Vector3(0f, 0.12f, -0.3f), new Vector3(0.8f, 0.18f, 0.05f));
            BearTrap bt = trap.AddComponent<BearTrap>();
            bt.jaws = jaws.transform;
            s.trap = SavePrefab<Structure>(trap, dir + "BearTrap.prefab");

            // Sandbag wall: solid obstacle (Default layer) – the cube is the collider
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "SandbagWall";
            wall.transform.localScale = new Vector3(2.2f, 0.9f, 0.6f);
            wall.GetComponent<MeshRenderer>().sharedMaterial = Mat("Sandbag", Hex("C2A878"));
            GameObject wallRoot = new GameObject("SandbagWall");
            wall.transform.SetParent(wallRoot.transform, false);
            wall.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            wall.name = "Bags";
            wallRoot.AddComponent<SandbagWall>();
            s.wall = SavePrefab<Structure>(wallRoot, dir + "SandbagWall.prefab");

            // Turret: base + rotating head + barrel
            GameObject turret = new GameObject("Turret");
            Visual(PrimitiveType.Cylinder, "Base", Mat("TurretBase", Hex("4A5560")), turret.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.3f, 0.7f));
            GameObject head = new GameObject("Head");
            head.transform.SetParent(turret.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            Visual(PrimitiveType.Cube, "HeadBox", Mat("TurretHead", Hex("7CFFB0")), head.transform, Vector3.zero, new Vector3(0.45f, 0.3f, 0.45f));
            Visual(PrimitiveType.Cube, "Barrel", Mat("TurretBase", Hex("4A5560")), head.transform, new Vector3(0f, 0f, 0.4f), new Vector3(0.12f, 0.12f, 0.5f));
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(head.transform, false);
            muzzle.localPosition = new Vector3(0f, 0f, 0.7f);
            Turret t = turret.AddComponent<Turret>();
            t.head = head.transform;
            t.muzzle = muzzle;
            s.turret = SavePrefab<Structure>(turret, dir + "Turret.prefab");

            // Companions
            GameObject drone = new GameObject("RebelDrone");
            drone.transform.position = new Vector3(0f, 1.6f, 0f);
            Visual(PrimitiveType.Sphere, "Body", Mat("Drone", Hex("38E0A0"), true), drone.transform, Vector3.zero, Vector3.one * 0.4f);
            Visual(PrimitiveType.Cube, "Rotor", Mat("TurretBase", Hex("4A5560")), drone.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.8f, 0.03f, 0.12f));
            drone.AddComponent<RebelDrone>();
            s.drone = SavePrefab<Companion>(drone, dir + "RebelDrone.prefab");

            GameObject cat = new GameObject("AlleyCat");
            cat.transform.position = new Vector3(0f, 0.18f, 0f);
            Visual(PrimitiveType.Cube, "Body", Mat("Cat", Hex("E88A2E")), cat.transform, Vector3.zero, new Vector3(0.3f, 0.3f, 0.55f));
            Visual(PrimitiveType.Cube, "Head", Mat("Cat", Hex("E88A2E")), cat.transform, new Vector3(0f, 0.15f, 0.3f), new Vector3(0.25f, 0.22f, 0.2f));
            cat.AddComponent<AlleyCat>();
            s.cat = SavePrefab<Companion>(cat, dir + "AlleyCat.prefab");
        }

        // ------------------------------------------------------------------ Config

        static GameConfig BuildConfig(SharedPrefabs s, ShopCatalog catalog)
        {
            return Asset<GameConfig>(ConfigPath, c =>
            {
                c.unitScale = 0.02f;
                c.arenaHalfSize = new Vector2(20f, 20f);
                c.projectileHeight = 0.35f; // low enough to hit the smallest enemies (Spam: 0.45 m)
                c.spawnRingMin = 6f;
                c.spawnRingMax = 14f;
                c.catalog = catalog;
                c.coinPrefab = s.coin;
                c.cratePrefab = s.crate;
                c.tokenPickupPrefab = s.token;
                c.damagePopupPrefab = s.popup;
                c.spawnMarkerPrefab = s.spawnMarker;
                c.explosionPrefab = s.explosion;
                c.hostileExplosionPrefab = s.hostileExplosion;
                c.bombMarkerPrefab = s.bombMarker;
                c.slashPrefab = s.slash;
                c.structureBulletPrefab = s.structureBullet;
                c.enemyBulletPrefab = s.enemyBullet;
                c.captchaMinePrefab = s.mine;
                c.bearTrapPrefab = s.trap;
                c.sandbagWallPrefab = s.wall;
                c.turretPrefab = s.turret;
                c.rebelDronePrefab = s.drone;
                c.alleyCatPrefab = s.cat;
            });
        }

        // ------------------------------------------------------------------ Player

        static PlayerController BuildPlayer()
        {
            GameObject root = new GameObject("Player");
            root.layer = Mathf.Max(0, Layers.Player);

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 1.6f;
            ConfigureBody(root.AddComponent<Rigidbody>(), 1f);

            GameObject body = Visual(PrimitiveType.Capsule, "Body", Mat("Player", Hex("408CFF")), root.transform, Vector3.zero, Vector3.one * 0.8f);

            // PlayerController first: its RequireComponent attributes add every player component exactly once.
            PlayerController pc = root.AddComponent<PlayerController>();
            pc.radius = 0.4f;

            HitFlash flash = root.AddComponent<HitFlash>();
            flash.renderers = new Renderer[] { body.GetComponent<MeshRenderer>() };
            flash.flashColor = new Color(1f, 0.3f, 0.3f);
            root.GetComponent<PlayerHealth>().hitFlash = flash;

            return SavePrefab<PlayerController>(root, PrefabDir + "/Player/Player.prefab");
        }

        // ------------------------------------------------------------------ Arena

        static GameObject BuildArena(GameConfig config)
        {
            GameObject floorTemp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorTemp.name = "Floor";
            Object.DestroyImmediate(floorTemp.GetComponent<Collider>()); // gravity is off: nothing stands on it
            floorTemp.GetComponent<MeshRenderer>().sharedMaterial = Mat("Floor", Hex("292633"));
            GameObject floorPrefab = SavePrefab(floorTemp, PrefabDir + "/Arena/Floor.prefab");

            GameObject wallTemp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wallTemp.name = "Wall";
            wallTemp.GetComponent<MeshRenderer>().sharedMaterial = Mat("Wall", Hex("5C5773"));
            GameObject wallPrefab = SavePrefab(wallTemp, PrefabDir + "/Arena/Wall.prefab");

            GameObject desk = Obstacle("Desk", PrimitiveType.Cube, new Vector3(2f, 0.8f, 1f), Mat("Desk", Hex("8C99A6")));
            GameObject rack = Obstacle("ServerRack", PrimitiveType.Cube, new Vector3(1f, 2.2f, 4f), Mat("ServerRack", Hex("1F2933")));
            GameObject billboard = Obstacle("Billboard", PrimitiveType.Cube, new Vector3(3f, 2.5f, 0.3f), Mat("Billboard", Hex("FF4FA3"), true));
            GameObject pillar = Obstacle("Pillar", PrimitiveType.Cylinder, new Vector3(0.8f, 1.2f, 0.8f), Mat("Pillar", Hex("F2C230")));

            if (!ShouldWrite(ArenaPrefabPath)) return AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabPath);

            float hx = config.arenaHalfSize.x, hz = config.arenaHalfSize.y;
            const float wallH = 1.5f;
            GameObject root = new GameObject("Arena");
            ArenaTheme theme = root.AddComponent<ArenaTheme>();

            GameObject floor = (GameObject)PrefabUtility.InstantiatePrefab(floorPrefab, root.transform);
            floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(hx * 2f, 0.2f, hz * 2f);
            theme.floor = floor.GetComponent<Renderer>();

            var walls = new List<Renderer>();
            void Wall(string n, Vector3 pos, Vector3 scale)
            {
                GameObject w = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab, root.transform);
                w.name = n;
                w.transform.localPosition = pos;
                w.transform.localScale = scale;
                walls.Add(w.GetComponent<Renderer>());
            }
            Wall("Wall_North", new Vector3(0f, wallH * 0.5f, hz + 0.5f), new Vector3(hx * 2f + 2f, wallH, 1f));
            Wall("Wall_South", new Vector3(0f, wallH * 0.5f, -hz - 0.5f), new Vector3(hx * 2f + 2f, wallH, 1f));
            Wall("Wall_West", new Vector3(-hx - 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, hz * 2f));
            Wall("Wall_East", new Vector3(hx + 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, hz * 2f));
            theme.walls = walls.ToArray();

            Transform lines = new GameObject("GridLines").transform;
            lines.SetParent(root.transform, false);
            Material lineMat = Mat("FloorLine", Hex("36333F"));
            for (float x = -hx + 4f; x < hx; x += 4f)
                Visual(PrimitiveType.Cube, "LineX", lineMat, lines, new Vector3(x, 0.005f, 0f), new Vector3(0.06f, 0.01f, hz * 2f), false);
            for (float z = -hz + 4f; z < hz; z += 4f)
                Visual(PrimitiveType.Cube, "LineZ", lineMat, lines, new Vector3(0f, 0.005f, z), new Vector3(hx * 2f, 0.01f, 0.06f), false);

            // Zones (GDD 2.3): décor changes every 10 waves.
            GameObject Group(string name, params (GameObject prefab, Vector3 pos, float rotY)[] items)
            {
                GameObject g = new GameObject(name);
                g.transform.SetParent(root.transform, false);
                foreach (var it in items)
                {
                    GameObject o = (GameObject)PrefabUtility.InstantiatePrefab(it.prefab, g.transform);
                    o.transform.localPosition = new Vector3(it.pos.x, o.transform.localPosition.y, it.pos.z);
                    o.transform.localRotation = Quaternion.Euler(0f, it.rotY, 0f);
                }
                return g;
            }

            GameObject office = Group("Obstacles_OpenSpace",
                (desk, new Vector3(-8f, 0f, -8f), 0f), (desk, new Vector3(8f, 0f, -8f), 0f),
                (desk, new Vector3(-8f, 0f, 8f), 0f), (desk, new Vector3(8f, 0f, 8f), 0f),
                (desk, new Vector3(-14f, 0f, 0f), 90f), (desk, new Vector3(14f, 0f, 0f), 90f),
                (desk, new Vector3(0f, 0f, -14f), 0f), (desk, new Vector3(0f, 0f, 14f), 0f));
            GameObject datacenter = Group("Obstacles_DataCenter",
                (rack, new Vector3(-12f, 0f, -8f), 0f), (rack, new Vector3(12f, 0f, -8f), 0f),
                (rack, new Vector3(-12f, 0f, 8f), 0f), (rack, new Vector3(12f, 0f, 8f), 0f),
                (rack, new Vector3(-4f, 0f, 14f), 90f), (rack, new Vector3(4f, 0f, -14f), 90f));
            GameObject city = Group("Obstacles_City",
                (billboard, new Vector3(-10f, 0f, 12f), 0f), (billboard, new Vector3(10f, 0f, -12f), 0f),
                (billboard, new Vector3(-15f, 0f, -4f), 90f), (billboard, new Vector3(15f, 0f, 4f), 90f),
                (pillar, new Vector3(-6f, 0f, -6f), 0f), (pillar, new Vector3(6f, 0f, 6f), 0f),
                (pillar, new Vector3(6f, 0f, -15f), 0f), (pillar, new Vector3(-6f, 0f, 15f), 0f));

            theme.zones = new[]
            {
                new ArenaTheme.Zone { name = "Ancien open space", floorColor = Hex("292633"), wallColor = Hex("5C5773"), obstacles = office },
                new ArenaTheme.Zone { name = "Centre de données", floorColor = Hex("17202B"), wallColor = Hex("2E4A66"), obstacles = datacenter },
                new ArenaTheme.Zone { name = "Ville saturée de pubs", floorColor = Hex("2B1F29"), wallColor = Hex("6E3A5C"), obstacles = city },
            };
            datacenter.SetActive(false);
            city.SetActive(false);

            return SavePrefab(root, ArenaPrefabPath);
        }

        /// <summary>Solid obstacle (Default layer): the collider is the visible shape, standing on the floor.</summary>
        static GameObject Obstacle(string name, PrimitiveType shape, Vector3 size, Material mat)
        {
            GameObject root = new GameObject(name);
            GameObject body = GameObject.CreatePrimitive(shape);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            float h = shape == PrimitiveType.Cylinder ? size.y * 2f : size.y;
            body.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            body.transform.localScale = size;
            body.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return SavePrefab(root, PrefabDir + "/Arena/" + name + ".prefab");
        }

        // ------------------------------------------------------------------ Systems

        static GameObject BuildGameSystems(GameConfig config, WaveTable waves, CharacterDefinition defaultCharacter, PlayerController player, EnemyDefinition spam)
        {
            GameObject go = new GameObject("GameSystems");
            WaveSpawner spawner = go.AddComponent<WaveSpawner>();
            spawner.waveTable = waves;
            spawner.summonDefinition = spam;
            ShopSystem shop = go.AddComponent<ShopSystem>();
            StructureManager structures = go.AddComponent<StructureManager>();
            GameManager gm = go.AddComponent<GameManager>();
            gm.config = config;
            gm.waveTable = waves;
            gm.defaultCharacter = defaultCharacter;
            gm.playerPrefab = player;
            gm.spawner = spawner;
            gm.shop = shop;
            gm.structures = structures;
            go.AddComponent<PoolManager>();
            return SavePrefab(go, SystemsPrefabPath);
        }

        static void BuildGameCamera()
        {
            GameObject go = new GameObject("GameCamera");
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.06f, 0.1f);
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            go.AddComponent<AudioListener>();
            CameraFollow follow = go.AddComponent<CameraFollow>();
            follow.offset = new Vector3(0f, 22f, -12f);
            follow.fieldOfView = 55f;
            follow.smoothTime = 0.15f;
            go.transform.position = follow.offset;
            go.transform.rotation = Quaternion.LookRotation(-follow.offset, Vector3.up);
            SavePrefab(go, CameraPrefabPath);
        }
    }
}
