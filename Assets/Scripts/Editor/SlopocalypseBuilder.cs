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
    /// Generates every material, prefab, data asset and scene of the game.
    /// Menu: Slopocalypse > Build Prefabs &amp; Scenes (only creates what is missing)
    ///       Slopocalypse > Rebuild Everything (overwrite)
    /// After that, everything can be edited by hand in the editor.
    /// Split in partial files: .Content (gameplay prefabs), .Weapons, .Items, .Enemies, .UI.
    /// </summary>
    public static partial class SlopocalypseBuilder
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
        const string ShopPrefabPath = PrefabDir + "/UI/ShopPanel.prefab";
        const string GameOverPrefabPath = PrefabDir + "/UI/GameOverPanel.prefab";
        const string PausePrefabPath = PrefabDir + "/UI/PausePanel.prefab";
        const string StatsOverlayPrefabPath = PrefabDir + "/UI/StatsOverlay.prefab";

        /// <summary>Bump when generated content changes: the auto-setup then regenerates everything once.</summary>
        public const int Version = 3;

        /// <summary>
        /// Bump when only the arena, the shop UI, the camera, the models or the game scene lighting change: the auto-setup
        /// then regenerates those alone (<see cref="RebuildVisuals"/>), keeping hand-edited enemy prefabs and data.
        /// </summary>
        public const int VisualsVersion = 3;
        const int UILayer = 5;

        static bool overwrite;
        static Font font;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static readonly string[] ObsoleteAssets =
        {
            PrefabDir + "/UI/WaveEndPanel.prefab",
            MaterialDir + "/WeaponPistol.mat", MaterialDir + "/WeaponShotgun.mat", MaterialDir + "/WeaponSMG.mat",
            MaterialDir + "/BulletPistol.mat", MaterialDir + "/BulletShotgun.mat", MaterialDir + "/BulletSMG.mat",
            MaterialDir + "/Bubble.mat", MaterialDir + "/Blob.mat", MaterialDir + "/SixFingers.mat", MaterialDir + "/Chatbot.mat",
        };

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

        [MenuItem("Slopocalypse/Rebuild Visuals (arena, UI, models)", priority = 2)]
        static void RebuildVisualsMenu() => RebuildVisuals();

        /// <summary>
        /// Regenerates the arena, the shop UI, the character cards, the game camera, the game scene, the 3D models of the
        /// generated enemies and of the player, the character portraits, and fills missing icons.
        /// Gameplay assets (weapons, data...) and enemy prefabs edited by hand are left untouched.
        /// </summary>
        public static void RebuildVisuals()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Slopocalypse] Stop Play mode before building.");
                return;
            }
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null)
            {
                Run(false);
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            overwrite = true;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mats.Clear();
            try
            {
                Progress("Art & icons", 0.05f);
                EnsureFolders();
                EnsureArtImported();
                AssignIcons();

                Progress("Models", 0.15f);
                ApplyModels();
                UpgradeAuraVisuals();

                Progress("Arena", 0.35f);
                BuildArena(config);

                Progress("Camera & UI", 0.6f);
                BuildGameCamera();
                BuildShopUI();
                RelinkMenuCard(BuildCharacterCard());

                Progress("Character portraits", 0.75f);
                config.generatedVisualsVersion = VisualsVersion;
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
                RenderCharacterIcons();
                EnsureArtImported();
                AssignIcons();

                Progress("Game scene", 0.85f);
                BuildGameScene();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorSceneManager.OpenScene(MenuScenePath);
                Debug.Log("[Slopocalypse] Visuals rebuilt (arena, UI, models, portraits, game scene).");
            }
            finally
            {
                overwrite = false;
                EditorUtility.ClearProgressBar();
            }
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
                Progress("Folders & layers", 0.02f);
                EnsureFolders();
                SetupLayers();
                if (force) DeleteObsolete();
                EnsureArtImported();

                Progress("Shared prefabs", 0.1f);
                SharedPrefabs shared = BuildSharedPrefabs();

                Progress("Weapons", 0.25f);
                Dictionary<string, WeaponDefinition> weapons = BuildWeapons(shared);

                Progress("Items", 0.35f);
                Dictionary<string, ItemDefinition> items = BuildItems();
                AssetDatabase.SaveAssets();
                AssignIcons();
                UpgradeAuraVisuals();

                Progress("Enemies", 0.45f);
                EnemySet enemies = BuildEnemies(shared);

                Progress("Characters & data", 0.55f);
                CharacterDefinition[] characters = BuildCharacters(weapons, items);
                ShopCatalog catalog = BuildCatalog(weapons, items, characters);
                WaveTable waves = BuildWaveTable(enemies);
                GameConfig config = BuildConfig(shared, catalog);

                Progress("Player, models, arena & systems", 0.62f);
                BuildPlayer();
                ApplyModels();
                PlayerController player = AssetDatabase.LoadAssetAtPath<PlayerController>(PlayerPrefabPath);
                BuildArena(config);
                BuildGameSystems(config, waves, characters[0], player, enemies.spam);
                BuildGameCamera();

                Progress("UI", 0.72f);
                BuildHUD();
                BuildShopUI();
                BuildGameOverPanel();
                BuildPausePanel();
                BuildStatsOverlay();
                CharacterCard card = BuildCharacterCard();
                BuildMainMenu(card, characters);

                Progress("Scenes", 0.88f);
                config.generatedVersion = Version;
                config.generatedVisualsVersion = VisualsVersion;
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
                // Prefab references die when a new scene is opened: from here on, everything is re-loaded by path.
                RenderCharacterIcons();
                EnsureArtImported();
                AssignIcons();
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
                PrefabDir + "/Player", PrefabDir + "/Enemies", PrefabDir + "/Bosses", PrefabDir + "/Weapons", PrefabDir + "/Projectiles",
                PrefabDir + "/Pickups", PrefabDir + "/FX", PrefabDir + "/Hazards", PrefabDir + "/Arena", PrefabDir + "/UI",
                PrefabDir + "/Systems", PrefabDir + "/Structures", PrefabDir + "/Player/Models", MaterialDir + "/Models",
                DataDir + "/Characters", DataDir + "/Weapons", DataDir + "/Items", DataDir + "/Enemies", DataDir + "/Waves",
            };
            foreach (string f in folders)
            {
                if (AssetDatabase.IsValidFolder(f)) continue;
                string parent = Path.GetDirectoryName(f).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(f));
            }
        }

        static void DeleteObsolete()
        {
            foreach (string path in ObsoleteAssets)
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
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

        // ------------------------------------------------------------------ Asset helpers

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

        /// <summary>URP Lit material, created once per name.</summary>
        static Material Mat(string name, Color color, bool emissive = false)
        {
            if (mats.TryGetValue(name, out Material cached)) return cached;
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
            else m.DisableKeyword("_EMISSION");

            if (isNew) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            mats[name] = m;
            return m;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color c);
            return c;
        }

        // ------------------------------------------------------------------ Shape helpers

        /// <summary>A primitive used only as a visual (collider removed).</summary>
        static GameObject Visual(PrimitiveType type, string name, Material material, Transform parent, Vector3 localPos, Vector3 localScale, bool castShadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (parent != null) go.layer = parent.gameObject.layer;
            return go;
        }

        /// <summary>A root primitive whose renderer is the whole visual (no collider).</summary>
        static GameObject Shape(PrimitiveType type, string name, Material material, Vector3 scale, bool castShadows = false)
        {
            return Visual(type, name, material, null, Vector3.zero, scale, castShadows);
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

            // Zone 0 values; ArenaTheme updates ambient, fog and sky when the zone changes.
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = OfficeAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = OfficeSky;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 80f;

            InstantiateAt(CameraPrefabPath, null);
            InstantiateAt(ArenaPrefabPath, null); // also holds the sun
            AddGlobalVolume(BuildVolumeProfile());

            GameObject spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(0f, 0.8f, 0f);

            Canvas canvas = CreateCanvas();
            InstantiateAt(HudPrefabPath, canvas.transform);
            StatsOverlay stats = InstantiateAt(StatsOverlayPrefabPath, canvas.transform).GetComponent<StatsOverlay>();
            ShopPanel shopPanel = InstantiateAt(ShopPrefabPath, canvas.transform).GetComponent<ShopPanel>();
            PausePanel pause = InstantiateAt(PausePrefabPath, canvas.transform).GetComponent<PausePanel>();
            GameOverPanel gameOver = InstantiateAt(GameOverPrefabPath, canvas.transform).GetComponent<GameOverPanel>();
            CreateEventSystem();

            GameManager gm = InstantiateAt(SystemsPrefabPath, null).GetComponent<GameManager>();
            gm.playerSpawn = spawn.transform;
            gm.shopPanel = shopPanel;
            gm.gameOverPanel = gameOver;
            gm.pausePanel = pause;
            gm.statsOverlay = stats;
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
