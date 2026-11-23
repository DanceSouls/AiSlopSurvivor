using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Slopocalypse.EditorTools
{
    /// <summary>
    /// Generates every material, prefab, data asset and scene of the prototype.
    /// Menu: Slopocalypse > Build Prefabs &amp; Scenes (only creates what is missing)
    ///       Slopocalypse > Rebuild Everything (overwrite)
    /// After that, everything can be edited by hand in the editor.
    /// </summary>
    public static class SlopocalypseBuilder
    {
        const string MaterialDir = "Assets/Materials";
        const string PrefabDir = "Assets/Prefabs";
        const string DataDir = "Assets/Data";
        const string SceneDir = "Assets/Scenes";
        public const string MenuScenePath = SceneDir + "/MainMenu.unity";
        public const string GameScenePath = SceneDir + "/Game.unity";
        public const string ConfigPath = DataDir + "/GameConfig.asset";
        public const string SystemsPrefabPath = PrefabDir + "/Systems/GameSystems.prefab";
        public const string CameraPrefabPath = PrefabDir + "/Systems/GameCamera.prefab";
        public const string MenuPrefabPath = PrefabDir + "/UI/MainMenu.prefab";
        const string ArenaPrefabPath = PrefabDir + "/Arena/Arena.prefab";
        const string HudPrefabPath = PrefabDir + "/UI/HUD.prefab";
        const string WaveEndPrefabPath = PrefabDir + "/UI/WaveEndPanel.prefab";
        const string GameOverPrefabPath = PrefabDir + "/UI/GameOverPanel.prefab";
        const string PausePrefabPath = PrefabDir + "/UI/PausePanel.prefab";

        /// <summary>Bump when generated content changes: the auto-setup then regenerates everything once.</summary>
        public const int Version = 2;
        const int UILayer = 5;

        static bool overwrite;
        static Font font;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        // ------------------------------------------------------------------ Menu

        [MenuItem("Slopocalypse/Build Prefabs & Scenes", priority = 0)]
        public static void BuildMissing() => Run(false);

        [MenuItem("Slopocalypse/Rebuild Everything (overwrite)", priority = 1)]
        public static void RebuildEverything()
        {
            if (!EditorUtility.DisplayDialog("Slopocalypse",
                    "Overwrite all generated materials, prefabs, data assets and scenes?\nManual edits to those assets will be lost.",
                    "Overwrite", "Cancel")) return;
            Run(true);
        }

        public static void Run(bool force)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Slopocalypse] Stop Play mode before building.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            overwrite = force;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mats.Clear();

            try
            {
                Progress("Folders & layers", 0.05f);
                EnsureFolders();
                SetupLayers();

                Progress("Materials", 0.1f);
                BuildMaterials();

                Progress("Prefabs", 0.25f);
                Coin coin = BuildCoin();
                SpawnMarker marker = BuildSpawnMarker();
                DamagePopup popup = BuildDamagePopup();
                EnemyProjectile bubble = BuildEnemyProjectile("ChatBubble", "Bubble", 0.4f);

                PlayerProjectile pistolBullet = BuildPlayerProjectile("PistolBullet", "BulletPistol", 0.22f);
                PlayerProjectile pellet = BuildPlayerProjectile("ShotgunPellet", "BulletShotgun", 0.16f);
                PlayerProjectile smgBullet = BuildPlayerProjectile("SMGBullet", "BulletSMG", 0.14f);

                RangedWeapon pistolPrefab = BuildWeapon("Pistolet", "WeaponPistol", new Vector3(0.18f, 0.18f, 0.45f));
                RangedWeapon shotgunPrefab = BuildWeapon("FusilAPompe", "WeaponShotgun", new Vector3(0.26f, 0.2f, 0.6f));
                RangedWeapon smgPrefab = BuildWeapon("Mitraillette", "WeaponSMG", new Vector3(0.16f, 0.16f, 0.5f));

                PlayerController player = BuildPlayer();

                Progress("Data", 0.45f);
                WeaponDefinition pistol = BuildWeaponData(pistolPrefab, pistolBullet, shotgunPrefab, pellet, smgPrefab, smgBullet);
                GameConfig config = BuildConfig(coin, popup, marker);

                Enemy blobPrefab = BuildBlob();
                Enemy handPrefab = BuildSixFingers();
                Enemy chatbotPrefab = BuildChatbot(bubble);
                EnemyDefinition[] enemies = BuildEnemyData(blobPrefab, handPrefab, chatbotPrefab);
                WaveTable waves = BuildWaveTable(enemies);
                CharacterDefinition[] characters = BuildCharacters(pistol);

                Progress("Arena", 0.6f);
                BuildArena(config);
                BuildGameSystems(config, waves, characters[0], player);
                BuildGameCamera();

                Progress("UI", 0.7f);
                BuildHUD();
                BuildWaveEndPanel();
                BuildGameOverPanel();
                BuildPausePanel();
                CharacterCard card = BuildCharacterCard();
                BuildMainMenu(card, characters);

                Progress("Scenes", 0.85f);
                config.generatedVersion = Version;
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
                // Prefab references die when a new scene is opened: scenes re-load everything by path.
                BuildGameScene();
                BuildMenuScene();
                RegisterScenes();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorSceneManager.OpenScene(MenuScenePath);
                Debug.Log("[Slopocalypse] Build complete. Press Play in the MainMenu scene.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void Progress(string step, float t) => EditorUtility.DisplayProgressBar("Slopocalypse builder", step, t);

        // ------------------------------------------------------------------ Setup

        static void EnsureFolders()
        {
            string[] folders =
            {
                MaterialDir, PrefabDir, DataDir, SceneDir,
                PrefabDir + "/Player", PrefabDir + "/Enemies", PrefabDir + "/Weapons", PrefabDir + "/Projectiles",
                PrefabDir + "/Pickups", PrefabDir + "/FX", PrefabDir + "/Arena", PrefabDir + "/UI", PrefabDir + "/Systems",
                DataDir + "/Characters", DataDir + "/Weapons", DataDir + "/Enemies", DataDir + "/Waves",
            };
            foreach (string f in folders)
            {
                if (AssetDatabase.IsValidFolder(f)) continue;
                string parent = Path.GetDirectoryName(f).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(f));
            }
        }

        static void SetupLayers()
        {
            Object tagAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            SerializedObject tagManager = new SerializedObject(tagAsset);
            SerializedProperty layers = tagManager.FindProperty("layers");

            foreach (string layerName in new[] { Layers.PlayerName, Layers.EnemyName })
            {
                bool exists = false;
                for (int i = 0; i < layers.arraySize; i++)
                    if (layers.GetArrayElementAtIndex(i).stringValue == layerName) exists = true;
                if (exists) continue;

                for (int i = 8; i < layers.arraySize; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                    slot.stringValue = layerName;
                    break;
                }
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            Layers.ApplyCollisionRules();
        }

        static bool ShouldWrite(string path) => overwrite || !File.Exists(path);

        static T Asset<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null && !overwrite) return asset;
            bool isNew = asset == null;
            if (isNew) asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            if (isNew) AssetDatabase.CreateAsset(asset, path);
            else EditorUtility.SetDirty(asset);
            return asset;
        }

        static GameObject SavePrefab(GameObject temp, string path)
        {
            if (!ShouldWrite(path))
            {
                Object.DestroyImmediate(temp);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        static T SavePrefab<T>(GameObject temp, string path) where T : Component => SavePrefab(temp, path).GetComponent<T>();

        // ------------------------------------------------------------------ Materials

        static void BuildMaterials()
        {
            Mat("Player", new Color(0.25f, 0.55f, 1f));
            Mat("WeaponPistol", new Color(0.85f, 0.85f, 0.9f));
            Mat("WeaponShotgun", new Color(0.6f, 0.38f, 0.2f));
            Mat("WeaponSMG", new Color(0.4f, 0.45f, 0.55f));
            Mat("BulletPistol", new Color(1f, 0.95f, 0.55f), true);
            Mat("BulletShotgun", new Color(1f, 0.6f, 0.2f), true);
            Mat("BulletSMG", new Color(0.6f, 0.9f, 1f), true);
            Mat("Bubble", new Color(0.85f, 1f, 1f), true);
            Mat("Blob", new Color(0.55f, 0.25f, 0.85f));
            Mat("SixFingers", new Color(1f, 0.45f, 0.7f));
            Mat("Chatbot", new Color(0.15f, 0.75f, 0.75f));
            Mat("Coin", new Color(1f, 0.82f, 0.1f), true);
            Mat("SpawnMarker", new Color(0.9f, 0.12f, 0.2f), true);
            Mat("Floor", new Color(0.16f, 0.15f, 0.2f));
            Mat("FloorLine", new Color(0.21f, 0.2f, 0.27f));
            Mat("Wall", new Color(0.36f, 0.34f, 0.45f));
        }

        static Material Mat(string name, Color color, bool emissive = false)
        {
            string path = MaterialDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && !overwrite)
            {
                mats[name] = m;
                return m;
            }

            bool isNew = m == null;
            if (isNew)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                m = new Material(shader);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 0.8f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            if (isNew) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            mats[name] = m;
            return m;
        }

        // ------------------------------------------------------------------ Shape helpers

        /// <summary>A primitive used only as a visual (collider removed).</summary>
        static GameObject Visual(PrimitiveType type, string name, string material, Transform parent, Vector3 localPos, Vector3 localScale, bool castShadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mats[material];
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (parent != null) go.layer = parent.gameObject.layer;
            return go;
        }

        static void ConfigureBody(Rigidbody rb, float mass)
        {
            rb.mass = mass;
            rb.useGravity = false;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        }

        // ------------------------------------------------------------------ Prefabs: gameplay

        static PlayerController BuildPlayer()
        {
            GameObject root = new GameObject("Player");
            root.layer = Mathf.Max(0, Layers.Player);

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 1.6f;
            ConfigureBody(root.AddComponent<Rigidbody>(), 1f);

            GameObject body = Visual(PrimitiveType.Capsule, "Body", "Player", root.transform, Vector3.zero, Vector3.one * 0.8f);

            root.AddComponent<PlayerStats>();
            HitFlash flash = root.AddComponent<HitFlash>();
            flash.renderers = new Renderer[] { body.GetComponent<MeshRenderer>() };
            flash.flashColor = new Color(1f, 0.3f, 0.3f);
            PlayerHealth health = root.AddComponent<PlayerHealth>();
            health.hitFlash = flash;
            root.AddComponent<PlayerWallet>();
            root.AddComponent<WeaponHolder>();
            PlayerController pc = root.AddComponent<PlayerController>();
            pc.radius = 0.4f;

            return SavePrefab<PlayerController>(root, PrefabDir + "/Player/Player.prefab");
        }

        static RangedWeapon BuildWeapon(string name, string material, Vector3 size)
        {
            GameObject root = new GameObject(name);
            Visual(PrimitiveType.Cube, "Body", material, root.transform, new Vector3(0f, 0f, size.z * 0.5f - 0.1f), size, false);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false);
            muzzle.localPosition = new Vector3(0f, 0f, size.z - 0.05f);

            RangedWeapon w = root.AddComponent<RangedWeapon>();
            w.muzzle = muzzle;
            return SavePrefab<RangedWeapon>(root, PrefabDir + "/Weapons/" + name + ".prefab");
        }

        static PlayerProjectile BuildPlayerProjectile(string name, string material, float diameter)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * diameter;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mats[material];
            r.shadowCastingMode = ShadowCastingMode.Off;
            PlayerProjectile p = go.AddComponent<PlayerProjectile>();
            p.radius = diameter * 0.5f;
            return SavePrefab<PlayerProjectile>(go, PrefabDir + "/Projectiles/" + name + ".prefab");
        }

        static EnemyProjectile BuildEnemyProjectile(string name, string material, float diameter)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * diameter;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mats[material];
            r.shadowCastingMode = ShadowCastingMode.Off;
            EnemyProjectile p = go.AddComponent<EnemyProjectile>();
            p.radius = diameter * 0.5f;
            return SavePrefab<EnemyProjectile>(go, PrefabDir + "/Projectiles/" + name + ".prefab");
        }

        /// <summary>Enemy root = the primitive itself, so the visible shape is the hitbox.</summary>
        static GameObject EnemyRoot(PrimitiveType type, string name, string material, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = Mathf.Max(0, Layers.Enemy);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mats[material];
            ConfigureBody(go.AddComponent<Rigidbody>(), 1f);
            go.AddComponent<HitFlash>();
            return go;
        }

        static Enemy BuildBlob()
        {
            GameObject go = EnemyRoot(PrimitiveType.Sphere, "BlobDeSlop", "Blob", Vector3.one);
            Enemy e = go.AddComponent<Enemy>();
            e.radius = 0.5f;
            e.height = 0.5f;
            go.AddComponent<ChaseMovement>();
            return SavePrefab<Enemy>(go, PrefabDir + "/Enemies/BlobDeSlop.prefab");
        }

        static Enemy BuildSixFingers()
        {
            GameObject go = EnemyRoot(PrimitiveType.Cube, "MainASixDoigts", "SixFingers", Vector3.one * 0.7f);
            Enemy e = go.AddComponent<Enemy>();
            e.radius = 0.35f;
            e.height = 0.35f;
            ChaseMovement chase = go.AddComponent<ChaseMovement>();
            chase.canLunge = true;
            chase.lungeTriggerDistance = 4f;
            chase.windupTime = 0.4f;
            chase.lungeDuration = 0.35f;
            chase.lungeSpeedMultiplier = 3f;
            chase.lungeCooldown = 2.5f;
            return SavePrefab<Enemy>(go, PrefabDir + "/Enemies/MainASixDoigts.prefab");
        }

        static Enemy BuildChatbot(EnemyProjectile bubble)
        {
            GameObject go = EnemyRoot(PrimitiveType.Cylinder, "ChatbotBavard", "Chatbot", new Vector3(0.9f, 0.6f, 0.9f));
            Enemy e = go.AddComponent<Enemy>();
            e.radius = 0.45f;
            e.height = 0.6f;
            RangedAttacker ra = go.AddComponent<RangedAttacker>();
            ra.projectilePrefab = bubble;
            ra.preferredDistance = 7f;
            ra.fireRange = 10f;
            ra.fireCooldown = 2.5f;
            ra.projectileSpeed = 6f;
            ra.projectileRange = 12f;
            return SavePrefab<Enemy>(go, PrefabDir + "/Enemies/ChatbotBavard.prefab");
        }

        static Coin BuildCoin()
        {
            GameObject root = new GameObject("Coin");
            // Standing disc so the spin is visible from the top-down camera.
            GameObject disc = Visual(PrimitiveType.Cylinder, "Disc", "Coin", root.transform, Vector3.zero, new Vector3(0.35f, 0.03f, 0.35f), false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            root.AddComponent<Coin>();
            return SavePrefab<Coin>(root, PrefabDir + "/Pickups/Coin.prefab");
        }

        static SpawnMarker BuildSpawnMarker()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SpawnMarker";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(1.1f, 0.01f, 1.1f);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mats["SpawnMarker"];
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<SpawnMarker>();
            return SavePrefab<SpawnMarker>(go, PrefabDir + "/FX/SpawnMarker.prefab");
        }

        static DamagePopup BuildDamagePopup()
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
            r.shadowCastingMode = ShadowCastingMode.Off;
            DamagePopup p = go.AddComponent<DamagePopup>();
            p.text = tm;
            return SavePrefab<DamagePopup>(go, PrefabDir + "/FX/DamagePopup.prefab");
        }

        static GameObject BuildArena(GameConfig config)
        {
            // Floor
            GameObject floorTemp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorTemp.name = "Floor";
            // No collider: gravity is off and Y is frozen, so nothing needs to stand on it (avoids floor friction).
            Object.DestroyImmediate(floorTemp.GetComponent<Collider>());
            floorTemp.GetComponent<MeshRenderer>().sharedMaterial = mats["Floor"];
            GameObject floorPrefab = SavePrefab(floorTemp, PrefabDir + "/Arena/Floor.prefab");

            // Wall (unit cube; each instance is scaled in the arena)
            GameObject wallTemp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wallTemp.name = "Wall";
            wallTemp.GetComponent<MeshRenderer>().sharedMaterial = mats["Wall"];
            GameObject wallPrefab = SavePrefab(wallTemp, PrefabDir + "/Arena/Wall.prefab");

            string arenaPath = ArenaPrefabPath;
            if (!ShouldWrite(arenaPath)) return AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath);

            // Arena = floor + 4 walls (nested prefabs) + grid lines for readability. Size from GameConfig.arenaHalfSize.
            float hx = config.arenaHalfSize.x, hz = config.arenaHalfSize.y;
            const float wallH = 1.5f;
            GameObject root = new GameObject("Arena");

            GameObject floor = (GameObject)PrefabUtility.InstantiatePrefab(floorPrefab, root.transform);
            floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(hx * 2f, 0.2f, hz * 2f);

            void Wall(string n, Vector3 pos, Vector3 scale)
            {
                GameObject w = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab, root.transform);
                w.name = n;
                w.transform.localPosition = pos;
                w.transform.localScale = scale;
            }
            Wall("Wall_North", new Vector3(0f, wallH * 0.5f, hz + 0.5f), new Vector3(hx * 2f + 2f, wallH, 1f));
            Wall("Wall_South", new Vector3(0f, wallH * 0.5f, -hz - 0.5f), new Vector3(hx * 2f + 2f, wallH, 1f));
            Wall("Wall_West", new Vector3(-hx - 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, hz * 2f));
            Wall("Wall_East", new Vector3(hx + 0.5f, wallH * 0.5f, 0f), new Vector3(1f, wallH, hz * 2f));

            Transform lines = new GameObject("GridLines").transform;
            lines.SetParent(root.transform, false);
            for (float x = -hx + 4f; x < hx; x += 4f)
                Visual(PrimitiveType.Cube, "LineX", "FloorLine", lines, new Vector3(x, 0.005f, 0f), new Vector3(0.06f, 0.01f, hz * 2f), false);
            for (float z = -hz + 4f; z < hz; z += 4f)
                Visual(PrimitiveType.Cube, "LineZ", "FloorLine", lines, new Vector3(0f, 0.005f, z), new Vector3(hx * 2f, 0.01f, 0.06f), false);

            return SavePrefab(root, arenaPath);
        }

        static GameObject BuildGameSystems(GameConfig config, WaveTable waves, CharacterDefinition defaultCharacter, PlayerController player)
        {
            GameObject go = new GameObject("GameSystems");
            WaveSpawner spawner = go.AddComponent<WaveSpawner>();
            spawner.waveTable = waves;
            GameManager gm = go.AddComponent<GameManager>();
            gm.config = config;
            gm.waveTable = waves;
            gm.defaultCharacter = defaultCharacter;
            gm.playerPrefab = player;
            gm.spawner = spawner;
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

        // ------------------------------------------------------------------ Data

        static WeaponDefinition BuildWeaponData(RangedWeapon pistolPrefab, PlayerProjectile pistolBullet,
            RangedWeapon shotgunPrefab, PlayerProjectile pellet, RangedWeapon smgPrefab, PlayerProjectile smgBullet)
        {
            string dir = DataDir + "/Weapons/";
            // Values from GDD 6.3.
            WeaponDefinition pistol = Asset<WeaponDefinition>(dir + "Pistolet.asset", w =>
            {
                w.id = "pistolet"; w.displayName = "Pistolet"; w.type = WeaponType.Ranged; w.rarity = Rarity.Common;
                w.description = "Arme de départ fiable. Un projectile, bonne cadence.";
                w.basePrice = 10; w.damage = 12f; w.cooldown = 0.7f; w.range = 450f; w.projectileCount = 1; w.pierce = 0;
                w.critChance = 3f; w.critMultiplier = 2f; w.spread = 4f; w.knockback = 2f; w.projectileSpeed = 1500f;
                w.tags = new[] { "Mécanique" };
                w.prefab = pistolPrefab; w.projectilePrefab = pistolBullet;
            });
            Asset<WeaponDefinition>(dir + "FusilAPompe.asset", w =>
            {
                w.id = "fusil_a_pompe"; w.displayName = "Fusil à pompe"; w.type = WeaponType.Ranged; w.rarity = Rarity.Common;
                w.description = "Plusieurs plombs ; très fort de près.";
                w.basePrice = 15; w.damage = 6f; w.cooldown = 1.3f; w.range = 300f; w.projectileCount = 5; w.pierce = 0;
                w.critChance = 3f; w.critMultiplier = 1.5f; w.spread = 35f; w.knockback = 3f; w.projectileSpeed = 1200f;
                w.tags = new[] { "Mécanique" };
                w.prefab = shotgunPrefab; w.projectilePrefab = pellet;
            });
            Asset<WeaponDefinition>(dir + "Mitraillette.asset", w =>
            {
                w.id = "mitraillette"; w.displayName = "Mitraillette"; w.type = WeaponType.Ranged; w.rarity = Rarity.Common;
                w.description = "Cadence énorme, dégâts faibles, tir dispersé.";
                w.basePrice = 15; w.damage = 4f; w.cooldown = 0.15f; w.range = 400f; w.projectileCount = 1; w.pierce = 0;
                w.critChance = 3f; w.critMultiplier = 1.5f; w.spread = 18f; w.knockback = 0.5f; w.projectileSpeed = 1600f;
                w.tags = new[] { "Mécanique" };
                w.prefab = smgPrefab; w.projectilePrefab = smgBullet;
            });
            return pistol;
        }

        static GameConfig BuildConfig(Coin coin, DamagePopup popup, SpawnMarker marker)
        {
            return Asset<GameConfig>(ConfigPath, c =>
            {
                c.unitScale = 0.02f;
                c.arenaHalfSize = new Vector2(20f, 20f);
                c.spawnRingMin = 6f;
                c.spawnRingMax = 14f;
                c.coinPrefab = coin;
                c.damagePopupPrefab = popup;
                c.spawnMarkerPrefab = marker;
            });
        }

        static EnemyDefinition[] BuildEnemyData(Enemy blob, Enemy hand, Enemy chatbot)
        {
            string dir = DataDir + "/Enemies/";
            EnemyDefinition a = Asset<EnemyDefinition>(dir + "BlobDeSlop.asset", e =>
            {
                e.displayName = "Blob de Slop"; e.description = "Fonce lentement sur le joueur ; nombreux, peu de PV.";
                e.prefab = blob; e.maxHp = 10; e.damage = 1; e.speed = 150f; e.knockbackResistance = 0f;
                e.coinDrop = 1; e.coinDropChance = 1f; e.firstWave = 1; e.spawnWeight = 10f;
                e.slowOnHit = 0f;
            });
            EnemyDefinition b = Asset<EnemyDefinition>(dir + "MainASixDoigts.asset", e =>
            {
                e.displayName = "Main à Six Doigts"; e.description = "Se jette sur le joueur et peut le ralentir en s'agrippant.";
                e.prefab = hand; e.maxHp = 6; e.damage = 2; e.speed = 220f; e.knockbackResistance = 0f;
                e.coinDrop = 1; e.coinDropChance = 1f; e.firstWave = 2; e.spawnWeight = 5f;
                e.slowOnHit = 0.4f; e.slowDuration = 1f;
            });
            EnemyDefinition c = Asset<EnemyDefinition>(dir + "ChatbotBavard.asset", e =>
            {
                e.displayName = "Chatbot Bavard"; e.description = "Tire des bulles de texte (« Bien sûr ! ») en gardant ses distances.";
                e.prefab = chatbot; e.maxHp = 14; e.damage = 1; e.speed = 125f; e.knockbackResistance = 0.3f;
                e.coinDrop = 2; e.coinDropChance = 1f; e.firstWave = 3; e.spawnWeight = 3f;
                e.slowOnHit = 0f;
            });
            return new[] { a, b, c };
        }

        static WaveTable BuildWaveTable(EnemyDefinition[] enemies)
        {
            return Asset<WaveTable>(DataDir + "/Waves/WaveTable.asset", t =>
            {
                // GDD 3.2: waves 1-5 = 20-30 s, 6-10 = 35-45 s, then 60 s (infinite).
                WaveTable.WaveSettings W(float duration, float interval, int min, int max, int alive) =>
                    new WaveTable.WaveSettings { duration = duration, spawnInterval = interval, minGroup = min, maxGroup = max, maxAlive = alive };
                t.waves = new List<WaveTable.WaveSettings>
                {
                    W(20f, 1.6f, 2, 3, 25),
                    W(25f, 1.5f, 2, 4, 35),
                    W(25f, 1.4f, 3, 4, 45),
                    W(30f, 1.3f, 3, 5, 55),
                    W(30f, 1.2f, 3, 5, 65),
                    W(35f, 1.2f, 4, 6, 75),
                    W(40f, 1.1f, 4, 6, 85),
                    W(40f, 1.0f, 4, 7, 95),
                    W(45f, 1.0f, 5, 7, 110),
                    W(45f, 0.9f, 5, 8, 120),
                };
                t.enemies = enemies;
            });
        }

        static CharacterDefinition[] BuildCharacters(WeaponDefinition pistol)
        {
            string dir = DataDir + "/Characters/";
            CharacterDefinition Make(string file, string id, string displayName, string bonus, string malus, string weaponName,
                Color color, bool unlocked, WeaponDefinition weapon, params StatModifier[] mods)
            {
                return Asset<CharacterDefinition>(dir + file + ".asset", c =>
                {
                    c.id = id; c.displayName = displayName; c.bonusText = bonus; c.malusText = malus;
                    c.startingWeaponName = weaponName; c.color = color; c.unlocked = unlocked; c.startingWeapon = weapon;
                    c.statModifiers = new List<StatModifier>(mods);
                });
            }

            // GDD 10: only Le Survivant is playable in the prototype.
            return new[]
            {
                Make("01_Survivant", "survivant", "Le Survivant", "Équilibré, aucun bonus", "Aucun malus", "Pistolet",
                    new Color(0.25f, 0.55f, 1f), true, pistol),
                Make("02_Fermiere", "fermiere", "La Fermière", "Gain de sous, régénération, démarre avec un Potager", "−10 % dégâts",
                    "Fourche du Villageois", new Color(0.4f, 0.8f, 0.3f), false, null,
                    new StatModifier(StatType.MoneyGain, 20f), new StatModifier(StatType.HpRegen, 2f), new StatModifier(StatType.Damage, -10f)),
                Make("03_DevRepenti", "dev_repenti", "Le Dev Repenti", "Capacité de Tokens, ingénierie, 1 tourelle gratuite", "−5 PV max",
                    "Disquettes de Combat", new Color(0.3f, 0.85f, 0.85f), false, null,
                    new StatModifier(StatType.TokenCapacity, 25f), new StatModifier(StatType.Engineering, 2f), new StatModifier(StatType.MaxHp, -5f)),
                Make("04_Luddite", "luddite", "Le Luddite", "Armure, dégâts de mêlée ; Tokens interdits", "−Vitesse d'attaque",
                    "Batte de baseball", new Color(0.65f, 0.45f, 0.3f), false, null,
                    new StatModifier(StatType.Armor, 3f), new StatModifier(StatType.AttackSpeed, -10f)),
                Make("05_Artiste", "artiste", "L'Artiste", "Chance de crit, évasion", "−8 PV max",
                    "Couteau à Palette", new Color(0.95f, 0.5f, 0.75f), false, null,
                    new StatModifier(StatType.CritChance, 10f), new StatModifier(StatType.Dodge, 5f), new StatModifier(StatType.MaxHp, -8f)),
                Make("06_Hacker", "hacker", "Le Hacker", "Chance, relance gratuite par boutique", "−Armure",
                    "Brouilleur Wi-Fi", new Color(0.4f, 1f, 0.4f), false, null,
                    new StatModifier(StatType.Luck, 10f), new StatModifier(StatType.Armor, -2f)),
            };
        }

        // ------------------------------------------------------------------ UI helpers

        static readonly Color PanelDim = new Color(0f, 0f, 0f, 0.65f);
        static readonly Color PanelBox = new Color(0.12f, 0.11f, 0.17f, 0.97f);
        static readonly Color Accent = new Color(0.3f, 0.95f, 0.85f);
        static readonly Color Muted = new Color(0.7f, 0.7f, 0.78f);

        static GameObject UIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static RectTransform Place(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Stretch(GameObject go, float inset = 0f)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        static Image Img(Transform parent, string name, Color color, bool raycast = false)
        {
            Image img = UIObject(name, parent).AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static Text Txt(Transform parent, string name, string text, int size, TextAnchor anchor, Color color, FontStyle style = FontStyle.Normal)
        {
            Text t = UIObject(name, parent).AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button Btn(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            Image img = Img(parent, name, Color.white, true);
            Place(img.gameObject, anchor, pivot, pos, size);
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = new Color(0.42f, 0.3f, 0.95f);
            cb.highlightedColor = new Color(0.56f, 0.46f, 1f);
            cb.selectedColor = new Color(0.56f, 0.46f, 1f);
            cb.pressedColor = new Color(0.3f, 0.2f, 0.7f);
            cb.disabledColor = new Color(0.3f, 0.3f, 0.35f);
            cb.colorMultiplier = 1f;
            b.colors = cb;
            Text t = Txt(img.transform, "Label", label, 30, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Stretch(t.gameObject);
            return b;
        }

        /// <summary>Full-screen dim + centered box. Returns the box.</summary>
        static Transform PanelFrame(GameObject root, Vector2 boxSize)
        {
            Stretch(root);
            Image dim = root.AddComponent<Image>();
            dim.color = PanelDim;
            dim.raycastTarget = true; // blocks clicks to the game
            Image box = Img(root.transform, "Box", PanelBox);
            Place(box.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
            Image border = Img(box.transform, "TopBar", Accent);
            Place(border.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(boxSize.x, 6f));
            return box.transform;
        }

        // ------------------------------------------------------------------ UI prefabs

        static HUD BuildHUD()
        {
            GameObject root = UIObject("HUD", null);
            Stretch(root);
            HUD hud = root.AddComponent<HUD>();

            Image hpBack = Img(root.transform, "HpBar", new Color(0f, 0f, 0f, 0.7f));
            Place(hpBack.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(420f, 42f));
            GameObject fillArea = UIObject("FillArea", hpBack.transform);
            Stretch(fillArea, 4f);
            Image fill = Img(fillArea.transform, "Fill", new Color(0.9f, 0.2f, 0.3f));
            Stretch(fill.gameObject);
            hud.hpFill = (RectTransform)fill.transform;
            hud.hpText = Txt(hpBack.transform, "HpText", "20 / 20", 26, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Stretch(hud.hpText.gameObject);

            hud.coinsText = Txt(root.transform, "CoinsText", "Sous : 0", 30, TextAnchor.MiddleLeft, new Color(1f, 0.82f, 0.1f), FontStyle.Bold);
            Place(hud.coinsText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -82f), new Vector2(420f, 40f));

            hud.waveText = Txt(root.transform, "WaveText", "VAGUE 1", 40, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(hud.waveText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(500f, 50f));

            hud.timerText = Txt(root.transform, "TimerText", "20", 60, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Place(hud.timerText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(300f, 75f));

            hud.killsText = Txt(root.transform, "KillsText", "Ennemis tués : 0", 28, TextAnchor.MiddleRight, Muted);
            Place(hud.killsText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(420f, 40f));

            Text help = Txt(root.transform, "ControlsHint", "Déplacement : ZQSD / WASD / flèches / stick gauche   ·   Pause : Échap / Start",
                20, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.45f));
            Place(help.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 15f), new Vector2(1200f, 30f));

            return SavePrefab<HUD>(root, HudPrefabPath);
        }

        static WaveEndPanel BuildWaveEndPanel()
        {
            GameObject root = UIObject("WaveEndPanel", null);
            Transform box = PanelFrame(root, new Vector2(720f, 440f));
            WaveEndPanel p = root.AddComponent<WaveEndPanel>();

            p.titleText = Txt(box, "Title", "Vague 1 terminée !", 48, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(p.titleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(660f, 70f));
            p.infoText = Txt(box, "Info", "Sous : 0", 30, TextAnchor.MiddleCenter, Color.white);
            Place(p.infoText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(640f, 160f));
            p.continueButton = Btn(box, "ContinueButton", "Vague suivante", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(340f, 72f));
            p.firstSelected = p.continueButton;

            return SavePrefab<WaveEndPanel>(root, WaveEndPrefabPath);
        }

        static GameOverPanel BuildGameOverPanel()
        {
            GameObject root = UIObject("GameOverPanel", null);
            Transform box = PanelFrame(root, new Vector2(760f, 520f));
            GameOverPanel p = root.AddComponent<GameOverPanel>();

            p.titleText = Txt(box, "Title", "Submergé par le Slop…", 50, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.45f), FontStyle.Bold);
            Place(p.titleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 70f));
            p.statsText = Txt(box, "Stats", "", 30, TextAnchor.MiddleCenter, Color.white);
            Place(p.statsText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(680f, 240f));
            p.retryButton = Btn(box, "RetryButton", "Rejouer", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-175f, 40f), new Vector2(300f, 72f));
            p.menuButton = Btn(box, "MenuButton", "Menu", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(175f, 40f), new Vector2(300f, 72f));
            p.firstSelected = p.retryButton;

            return SavePrefab<GameOverPanel>(root, GameOverPrefabPath);
        }

        static PausePanel BuildPausePanel()
        {
            GameObject root = UIObject("PausePanel", null);
            Transform box = PanelFrame(root, new Vector2(560f, 400f));
            PausePanel p = root.AddComponent<PausePanel>();

            Text title = Txt(box, "Title", "PAUSE", 56, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(500f, 80f));
            p.resumeButton = Btn(box, "ResumeButton", "Reprendre", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(340f, 72f));
            p.menuButton = Btn(box, "MenuButton", "Menu principal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(340f, 72f));
            p.firstSelected = p.resumeButton;

            return SavePrefab<PausePanel>(root, PausePrefabPath);
        }

        static CharacterCard BuildCharacterCard()
        {
            GameObject root = UIObject("CharacterCard", null);
            ((RectTransform)root.transform).sizeDelta = new Vector2(380f, 250f);
            CharacterCard card = root.AddComponent<CharacterCard>();

            // Frame = record color (GDD 10.1)
            card.frame = root.AddComponent<Image>();
            card.frame.color = RecordTier.Get(0).color;
            card.frame.raycastTarget = true;

            card.background = Img(root.transform, "Background", new Color(0.13f, 0.12f, 0.19f));
            Stretch(card.background.gameObject, 6f);

            card.colorSwatch = Img(root.transform, "ColorSwatch", Color.white);
            Place(card.colorSwatch.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -22f), new Vector2(46f, 46f));

            card.nameText = Txt(root.transform, "Name", "Personnage", 30, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            Place(card.nameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -20f), new Vector2(280f, 50f));

            card.infoText = Txt(root.transform, "Info", "", 19, TextAnchor.UpperLeft, Muted);
            Place(card.infoText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -82f), new Vector2(336f, 110f));

            card.recordText = Txt(root.transform, "Record", "I  Gris  ·  Record : 0", 18, TextAnchor.MiddleLeft, Color.white);
            Place(card.recordText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 14f), new Vector2(336f, 28f));

            Image lockImg = Img(root.transform, "LockOverlay", new Color(0f, 0f, 0f, 0.6f));
            Stretch(lockImg.gameObject, 6f);
            Text lockText = Txt(lockImg.transform, "LockText", "VERROUILLÉ", 34, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.8f), FontStyle.Bold);
            Stretch(lockText.gameObject);
            card.lockOverlay = lockImg.gameObject;

            // Hover / selection highlight overlay (button target graphic)
            Image highlight = Img(root.transform, "Highlight", Color.white);
            Stretch(highlight.gameObject, 6f);
            Button button = root.AddComponent<Button>();
            button.targetGraphic = highlight;
            ColorBlock cb = button.colors;
            cb.normalColor = new Color(1f, 1f, 1f, 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.1f);
            cb.selectedColor = new Color(1f, 1f, 1f, 0.14f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.25f);
            cb.disabledColor = new Color(1f, 1f, 1f, 0f);
            button.colors = cb;
            card.button = button;

            return SavePrefab<CharacterCard>(root, PrefabDir + "/UI/CharacterCard.prefab");
        }

        static MainMenuUI BuildMainMenu(CharacterCard cardPrefab, CharacterDefinition[] characters)
        {
            GameObject root = UIObject("MainMenu", null);
            Stretch(root);
            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.07f, 0.11f);
            MainMenuUI menu = root.AddComponent<MainMenuUI>();
            menu.characters = characters;
            menu.cardPrefab = cardPrefab;

            Text title = Txt(root.transform, "Title", "SLOPOCALYPSE", 110, TextAnchor.MiddleCenter, Accent, FontStyle.Bold);
            Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1400f, 140f));
            Text subtitle = Txt(root.transform, "Subtitle", "Un humain. Un déluge de contenu généré. Survivez aux vagues d'IA Slop.",
                30, TextAnchor.MiddleCenter, Muted);
            Place(subtitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1400f, 44f));
            Text choose = Txt(root.transform, "ChooseLabel", "Choisissez votre personnage", 38, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Place(choose.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -260f), new Vector2(1000f, 50f));

            GameObject grid = UIObject("CharacterGrid", root.transform);
            Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(3f * 380f + 2f * 24f, 2f * 250f + 24f));
            GridLayoutGroup layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(380f, 250f);
            layout.spacing = new Vector2(24f, 24f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.MiddleCenter;
            menu.cardContainer = grid.transform;

            menu.detailText = Txt(root.transform, "DetailText", "", 30, TextAnchor.MiddleCenter, Color.white);
            Place(menu.detailText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1200f, 44f));

            menu.quitButton = Btn(root.transform, "QuitButton", "Quitter", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(220f, 64f));

            return SavePrefab<MainMenuUI>(root, MenuPrefabPath);
        }

        // ------------------------------------------------------------------ Scenes

        static Camera CreateCamera(Vector3 pos, Vector3 lookAt, Color background)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            go.AddComponent<AudioListener>();
            go.transform.position = pos;
            go.transform.LookAt(lookAt);
            return cam;
        }

        static Canvas CreateCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = UILayer;
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static void CreateEventSystem()
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static GameObject InstantiateAt(string prefabPath, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) throw new System.Exception("[Slopocalypse] Missing prefab: " + prefabPath);
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }

        /// <summary>True if the scene file exists and contains an instance of the given prefab.</summary>
        public static bool SceneIsValid(string scenePath, string requiredPrefabPath)
        {
            if (!File.Exists(scenePath)) return false;
            string guid = AssetDatabase.AssetPathToGUID(requiredPrefabPath);
            return !string.IsNullOrEmpty(guid) && File.ReadAllText(scenePath).Contains(guid);
        }

        static void BuildGameScene()
        {
            if (!overwrite && SceneIsValid(GameScenePath, SystemsPrefabPath)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.43f, 0.52f);

            InstantiateAt(CameraPrefabPath, null);

            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            InstantiateAt(ArenaPrefabPath, null);

            GameObject spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(0f, 0.8f, 0f);

            Canvas canvas = CreateCanvas();
            InstantiateAt(HudPrefabPath, canvas.transform);
            WaveEndPanel waveEnd = InstantiateAt(WaveEndPrefabPath, canvas.transform).GetComponent<WaveEndPanel>();
            GameOverPanel gameOver = InstantiateAt(GameOverPrefabPath, canvas.transform).GetComponent<GameOverPanel>();
            PausePanel pause = InstantiateAt(PausePrefabPath, canvas.transform).GetComponent<PausePanel>();
            CreateEventSystem();

            GameManager gm = InstantiateAt(SystemsPrefabPath, null).GetComponent<GameManager>();
            gm.playerSpawn = spawn.transform;
            gm.waveEndPanel = waveEnd;
            gm.gameOverPanel = gameOver;
            gm.pausePanel = pause;
            PrefabUtility.RecordPrefabInstancePropertyModifications(gm);

            if (!EditorSceneManager.SaveScene(scene, GameScenePath))
                throw new System.Exception("[Slopocalypse] Could not save " + GameScenePath);
        }

        static void BuildMenuScene()
        {
            if (!overwrite && SceneIsValid(MenuScenePath, MenuPrefabPath)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;

            CreateCamera(new Vector3(0f, 1f, -10f), Vector3.zero, new Color(0.08f, 0.07f, 0.11f));
            Canvas canvas = CreateCanvas();
            InstantiateAt(MenuPrefabPath, canvas.transform);
            CreateEventSystem();

            if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
                throw new System.Exception("[Slopocalypse] Could not save " + MenuScenePath);
        }

        static void RegisterScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
            };
        }
    }
}
