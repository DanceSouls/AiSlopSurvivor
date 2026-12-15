using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Slopocalypse.EditorTools
{
    /// <summary>
    /// 3D models (Assets/Art/Models/*.obj + .mtl): URP materials from the MTL files, the model of each enemy, boss
    /// and playable character, and the character portraits rendered from those models.
    /// Enemy prefabs edited by hand (root mesh replaced, extra children) are never touched.
    /// </summary>
    public static partial class SlopocalypseBuilder
    {
        const string ModelMaterialDir = MaterialDir + "/Models";
        const string PlayerModelDir = PrefabDir + "/Player/Models";
        const string PlayerPrefabPath = PrefabDir + "/Player/Player.prefab";
        const string CharacterIconDir = SlopocalypseArtImporter.IconDir + "/Characters";

        struct EnemyModel
        {
            public string prefab, model;
            public float bob, bobSpeed, squash, sway, scale;
            public ModelAnimator.Facing facing;

            public EnemyModel(string prefab, string model, float bob, float bobSpeed, float squash, ModelAnimator.Facing facing,
                float sway = 0f, float scale = 1f)
            {
                this.prefab = prefab;
                this.model = model;
                this.bob = bob;
                this.bobSpeed = bobSpeed;
                this.squash = squash;
                this.facing = facing;
                this.sway = sway;
                this.scale = scale;
            }
        }

        /// <summary>Generated enemies that get a model. Enemies whose root turns by itself (ChaseMovement) use Facing.None.</summary>
        static readonly EnemyModel[] EnemyModels =
        {
            new EnemyModel("Enemies/MainASixDoigts", "SixFingeredHand", 0.02f, 16f, 0.06f, ModelAnimator.Facing.None),
            new EnemyModel("Enemies/Scraper", "Scraper", 0.012f, 22f, 0.03f, ModelAnimator.Facing.Movement),
            new EnemyModel("Enemies/PondeurDeSpam", "SpamSpawner", 0.015f, 3f, 0.08f, ModelAnimator.Facing.Player),
            new EnemyModel("Enemies/Spam", "Spam", 0.05f, 14f, 0.1f, ModelAnimator.Facing.None, 0f, 1.25f),
            new EnemyModel("Enemies/Hallucination", "Hallucination", 0.12f, 2.2f, 0.05f, ModelAnimator.Facing.Player, 6f),
            new EnemyModel("Enemies/Deepfake", "Deepfake", 0.03f, 9f, 0.02f, ModelAnimator.Facing.Player),
            new EnemyModel("Enemies/GenerateurDImages", "ImageGenerator", 0.01f, 7f, 0.06f, ModelAnimator.Facing.Player),
            new EnemyModel("Enemies/ModeleSurentraine", "OvertrainedModel", 0.008f, 10f, 0.015f, ModelAnimator.Facing.Movement, 0f, 1.1f),
            new EnemyModel("Bosses/DataCenterAmbulant", "WalkingDataCenter", 0.04f, 3f, 0.02f, ModelAnimator.Facing.Player),
            new EnemyModel("Bosses/FauxHumain", "FakeHuman", 0.03f, 6f, 0.02f, ModelAnimator.Facing.Player),
            new EnemyModel("Bosses/EntiteSlop", "SlopEntity", 0.12f, 1.6f, 0.06f, ModelAnimator.Facing.Player, 3f),
        };

        /// <summary>Character asset file → model name.</summary>
        static readonly Dictionary<string, string> CharacterModels = new Dictionary<string, string>
        {
            { "01_Survivant", "Survivor" },
            { "02_Fermiere", "Farmer" },
            { "03_DevRepenti", "Developer" },
            { "04_Luddite", "Luddite" },
            { "05_Artiste", "Artist" },
            { "06_Hacker", "Hacker" },
        };

        /// <summary>Player model prefabs, enemy models, the player prefab's model and the characters' model field.</summary>
        static void ApplyModels()
        {
            AssetDatabase.Refresh();
            Dictionary<string, GameObject> playerModels = BuildPlayerModelPrefabs();
            AssignCharacterModels(playerModels);
            playerModels.TryGetValue("Survivor", out GameObject defaultModel);
            ApplyPlayerModel(defaultModel);

            int count = 0;
            foreach (EnemyModel spec in EnemyModels)
                if (ApplyEnemyModel(spec)) count++;
            AssetDatabase.SaveAssets();
            Debug.Log("[Slopocalypse] Models: " + playerModels.Count + " characters, " + count + " enemies updated.");
        }

        // ------------------------------------------------------------------ Model loading

        class MtlEntry
        {
            public Color diffuse = new Color(0.6f, 0.6f, 0.6f);
            public float shininess = 300f;
            public float metallic;
            public Color emission = Color.black;
        }

        static List<KeyValuePair<string, MtlEntry>> ParseMtl(string path)
        {
            var list = new List<KeyValuePair<string, MtlEntry>>();
            if (!File.Exists(path)) return list;
            MtlEntry current = null;
            foreach (string raw in File.ReadAllLines(path))
            {
                string[] p = raw.Trim().Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 2) continue;
                float F(int i) => i < p.Length ? float.Parse(p[i], CultureInfo.InvariantCulture) : 0f;
                switch (p[0])
                {
                    case "newmtl":
                        current = new MtlEntry();
                        list.Add(new KeyValuePair<string, MtlEntry>(p[1], current));
                        break;
                    case "Kd" when current != null: current.diffuse = new Color(F(1), F(2), F(3)); break;
                    case "Ns" when current != null: current.shininess = F(1); break;
                    case "Pm" when current != null: current.metallic = F(1); break;
                    case "Ke" when current != null: current.emission = new Color(F(1), F(2), F(3)); break;
                }
            }
            return list;
        }

        static Material ModelMaterial(string model, string mtlName, MtlEntry e)
        {
            string name = "Models/" + model + "_" + mtlName;
            if (mats.TryGetValue(name, out Material cached)) return cached;
            Material m = LitMaterial(name, out bool isNew);
            if (!isNew && !overwrite)
            {
                mats[name] = m;
                return m;
            }
            m.SetColor("_BaseColor", e.diffuse);
            if (m.HasProperty("_Color")) m.SetColor("_Color", e.diffuse);
            m.SetTexture("_BaseMap", null);
            m.SetFloat("_Smoothness", Mathf.Clamp01(e.shininess / 1000f));
            m.SetFloat("_Metallic", Mathf.Clamp01(e.metallic));
            if (e.emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", e.emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            return SaveMaterial(name, m, isNew);
        }

        /// <summary>The model's mesh and one URP material per submesh (matched by the imported material names).</summary>
        static bool LoadModel(string model, out Mesh mesh, out Material[] materials)
        {
            mesh = null;
            materials = null;
            string objPath = SlopocalypseArtImporter.ModelDir + "/" + model + ".obj";
            GameObject imported = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            MeshFilter filter = imported != null ? imported.GetComponentInChildren<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null)
            {
                Debug.LogWarning("[Slopocalypse] Missing model " + objPath);
                return false;
            }
            mesh = filter.sharedMesh;
            MeshRenderer importedRenderer = filter.GetComponent<MeshRenderer>();
            Material[] importedMats = importedRenderer != null ? importedRenderer.sharedMaterials : new Material[0];

            List<KeyValuePair<string, MtlEntry>> mtl = ParseMtl(SlopocalypseArtImporter.ModelDir + "/" + model + ".mtl");
            var byName = new Dictionary<string, MtlEntry>();
            foreach (var kv in mtl) byName[kv.Key] = kv.Value;

            materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++)
            {
                string name = i < importedMats.Length && importedMats[i] != null ? importedMats[i].name : null;
                if (name == null || !byName.ContainsKey(name))
                {
                    string fallback = i < mtl.Count ? mtl[i].Key : null;
                    Debug.LogWarning("[Slopocalypse] " + model + ": submesh " + i + " material '" + name + "' not in the MTL, using '" + fallback + "'.");
                    name = fallback;
                }
                materials[i] = name != null
                    ? ModelMaterial(model, name, byName[name])
                    : ModelMaterial(model, "Default", new MtlEntry());
            }
            return true;
        }

        static GameObject ModelObject(string name, Mesh mesh, Material[] materials, Transform parent, int layer)
        {
            GameObject go = new GameObject(name);
            go.layer = layer;
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        static bool IsGeneratedModelMesh(Mesh mesh) =>
            mesh != null && AssetDatabase.GetAssetPath(mesh).StartsWith(SlopocalypseArtImporter.ModelDir + "/");

        // ------------------------------------------------------------------ Enemies

        /// <summary>
        /// Replaces the primitive of a generated enemy by its model (child "Model", feet on the ground).
        /// The root scale is baked into the collider so the hitbox is unchanged and the model can turn without shearing.
        /// </summary>
        static bool ApplyEnemyModel(EnemyModel spec)
        {
            string path = PrefabDir + "/" + spec.prefab + ".prefab";
            if (!File.Exists(path)) return false;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MeshFilter rootFilter = root.GetComponent<MeshFilter>();
                bool primitive = rootFilter != null && rootFilter.sharedMesh != null &&
                                 AssetDatabase.GetAssetPath(rootFilter.sharedMesh).StartsWith("Library/");
                Transform old = root.transform.Find("Model");
                MeshFilter oldFilter = old != null ? old.GetComponent<MeshFilter>() : null;
                bool ours = oldFilter != null && IsGeneratedModelMesh(oldFilter.sharedMesh);
                bool otherChildren = root.transform.childCount > (old != null ? 1 : 0);
                if (otherChildren || !(primitive && old == null || ours && overwrite))
                {
                    if (!ours) Debug.Log("[Slopocalypse] " + spec.prefab + " was edited by hand: model not applied.");
                    return false;
                }

                Enemy enemy = root.GetComponent<Enemy>();
                if (enemy == null || !LoadModel(spec.model, out Mesh mesh, out Material[] materials)) return false;

                BakeScaleIntoCollider(root.transform);
                if (rootFilter != null) Object.DestroyImmediate(rootFilter);
                MeshRenderer rootRenderer = root.GetComponent<MeshRenderer>();
                if (rootRenderer != null) Object.DestroyImmediate(rootRenderer);
                if (old != null) Object.DestroyImmediate(old.gameObject);

                GameObject go = ModelObject("Model", mesh, materials, root.transform, root.layer);
                go.transform.localPosition = new Vector3(0f, -enemy.height, 0f);
                go.transform.localScale = Vector3.one * spec.scale;
                ModelAnimator anim = go.AddComponent<ModelAnimator>();
                anim.bobHeight = spec.bob;
                anim.bobSpeed = spec.bobSpeed;
                anim.squash = spec.squash;
                anim.sway = spec.sway;
                anim.facing = spec.facing;

                HitFlash flash = root.GetComponent<HitFlash>();
                if (flash != null) flash.renderers = new Renderer[] { go.GetComponent<MeshRenderer>() };

                PrefabUtility.SaveAsPrefabAsset(root, path);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void BakeScaleIntoCollider(Transform root)
        {
            Vector3 s = root.localScale;
            if (s == Vector3.one) return;
            foreach (Collider c in root.GetComponents<Collider>())
            {
                switch (c)
                {
                    case BoxCollider box:
                        box.center = Vector3.Scale(box.center, s);
                        box.size = Vector3.Scale(box.size, s);
                        break;
                    case SphereCollider sphere:
                        sphere.center = Vector3.Scale(sphere.center, s);
                        sphere.radius *= Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                        break;
                    case CapsuleCollider capsule:
                        capsule.center = Vector3.Scale(capsule.center, s);
                        int axis = capsule.direction;
                        float along = Mathf.Abs(s[axis]);
                        float across = Mathf.Max(Mathf.Abs(s[(axis + 1) % 3]), Mathf.Abs(s[(axis + 2) % 3]));
                        capsule.radius *= across;
                        capsule.height *= along;
                        break;
                }
            }
            root.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ Player

        /// <summary>One prefab per character model (Prefabs/Player/Models), feet at the origin, facing +Z.</summary>
        static Dictionary<string, GameObject> BuildPlayerModelPrefabs()
        {
            var result = new Dictionary<string, GameObject>();
            foreach (string model in CharacterModels.Values)
            {
                string path = PlayerModelDir + "/" + model + ".prefab";
                if (!ShouldWrite(path))
                {
                    GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (existing != null) result[model] = existing;
                    continue;
                }
                if (!LoadModel(model, out Mesh mesh, out Material[] materials)) continue;
                GameObject go = ModelObject(model, mesh, materials, null, 0);
                GameObject prefab = SavePrefab(go, path);
                if (prefab != null) result[model] = prefab;
            }
            return result;
        }

        /// <summary>Fills CharacterDefinition.model when empty (models set by hand are kept).</summary>
        static void AssignCharacterModels(Dictionary<string, GameObject> playerModels)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterDefinition", new[] { DataDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                CharacterDefinition d = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
                if (d == null || d.model != null) continue;
                if (!CharacterModels.TryGetValue(Path.GetFileNameWithoutExtension(path), out string model)) continue;
                if (!playerModels.TryGetValue(model, out GameObject prefab)) continue;
                d.model = prefab;
                EditorUtility.SetDirty(d);
            }
        }

        /// <summary>Replaces the player's capsule by a model holder (PlayerModel swaps in the chosen character's model).</summary>
        static void ApplyPlayerModel(GameObject defaultModel)
        {
            if (defaultModel == null || !File.Exists(PlayerPrefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Transform holder = root.transform.Find("ModelRoot");
                if (holder != null && !overwrite) return;
                Transform body = root.transform.Find("Body");
                if (body != null) Object.DestroyImmediate(body.gameObject);
                if (holder != null) Object.DestroyImmediate(holder.gameObject);

                CapsuleCollider col = root.GetComponent<CapsuleCollider>();
                float feet = col != null ? col.center.y - col.height * 0.5f : -0.8f;
                holder = new GameObject("ModelRoot").transform;
                holder.gameObject.layer = root.layer;
                holder.SetParent(root.transform, false);
                holder.localPosition = new Vector3(0f, feet, 0f);

                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(defaultModel, holder);
                foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.layer;

                PlayerModel pm = root.GetComponent<PlayerModel>();
                if (pm == null) pm = root.AddComponent<PlayerModel>();
                pm.modelRoot = holder;
                HitFlash flash = root.GetComponent<HitFlash>();
                if (flash != null) flash.renderers = model.GetComponentsInChildren<Renderer>();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------------ Character portraits

        /// <summary>
        /// Renders a head-and-shoulders portrait of every character model into Assets/Art/Icons/Characters/&lt;asset&gt;.png
        /// (transparent background). Opens a new empty scene: call it before the scenes are built.
        /// </summary>
        static void RenderCharacterIcons()
        {
            if (!Directory.Exists(CharacterIconDir)) Directory.CreateDirectory(CharacterIconDir);
            var todo = new List<KeyValuePair<string, GameObject>>();
            foreach (var kv in CharacterModels)
            {
                string png = CharacterIconDir + "/" + kv.Key + ".png";
                if (!overwrite && File.Exists(png)) continue;
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelDir + "/" + kv.Value + ".prefab");
                if (prefab != null) todo.Add(new KeyValuePair<string, GameObject>(png, prefab));
            }
            if (todo.Count == 0) return;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            Color ambient = new Color(0.42f, 0.42f, 0.5f);
            RenderSettings.ambientLight = ambient;
            SphericalHarmonicsL2 sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(ambient);
            RenderSettings.ambientProbe = sh;

            Light MakeLight(string name, Color color, float intensity, Vector3 euler, bool shadows)
            {
                Light l = new GameObject(name).AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = color;
                l.intensity = intensity;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
                l.transform.rotation = Quaternion.Euler(euler);
                return l;
            }
            MakeLight("Key", new Color(1f, 0.95f, 0.88f), 1.35f, new Vector3(28f, 205f, 0f), false);
            MakeLight("Fill", new Color(0.6f, 0.7f, 1f), 0.45f, new Vector3(10f, 140f, 0f), false);
            MakeLight("Rim", new Color(1f, 0.55f, 0.95f), 0.9f, new Vector3(20f, 15f, 0f), false);

            Camera cam = new GameObject("PortraitCamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 22f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.allowHDR = false;
            cam.enabled = false;

            const int size = 512;
            RenderTexture rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            try
            {
                foreach (var job in todo)
                {
                    GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(job.Value);
                    Bounds b = new Bounds(model.transform.position, Vector3.zero);
                    foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);

                    // Head and shoulders: the top ~0.95 m of the model.
                    const float frame = 0.95f;
                    Vector3 target = new Vector3(b.center.x, b.max.y + 0.05f - frame * 0.5f, b.center.z);
                    Vector3 dir = new Vector3(-0.32f, 0.2f, 1f).normalized;
                    float dist = frame * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    cam.transform.position = target + dir * dist;
                    cam.transform.LookAt(target);

                    Color[] black = RenderPortrait(cam, rt, Color.black);
                    Color[] white = RenderPortrait(cam, rt, Color.white);
                    File.WriteAllBytes(job.Key, Matte(black, white, size).EncodeToPNG());
                    Object.DestroyImmediate(model);
                }
            }
            finally
            {
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            AssetDatabase.Refresh();
            Debug.Log("[Slopocalypse] Rendered " + todo.Count + " character portraits.");
        }

        static Color[] RenderPortrait(Camera cam, RenderTexture rt, Color background)
        {
            cam.backgroundColor = background;
            cam.Render();
            cam.Render(); // the first render after loading can miss materials
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Color[] pixels = tex.GetPixels();
            Object.DestroyImmediate(tex);
            return pixels;
        }

        /// <summary>Alpha from the black/white background difference, then a 2× box downsample.</summary>
        static Texture2D Matte(Color[] black, Color[] white, int size)
        {
            int half = size / 2;
            Texture2D result = new Texture2D(half, half, TextureFormat.RGBA32, false);
            Color[] outPixels = new Color[half * half];
            for (int y = 0; y < half; y++)
            for (int x = 0; x < half; x++)
            {
                float r = 0f, g = 0f, bl = 0f, a = 0f;
                for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                {
                    int i = (y * 2 + dy) * size + x * 2 + dx;
                    Color k = black[i], w = white[i];
                    float alpha = Mathf.Clamp01(1f - ((w.r - k.r) + (w.g - k.g) + (w.b - k.b)) / 3f);
                    // Premultiplied color = the render over black.
                    r += k.r;
                    g += k.g;
                    bl += k.b;
                    a += alpha;
                }
                a *= 0.25f;
                Color c = a > 0.001f ? new Color(r * 0.25f / a, g * 0.25f / a, bl * 0.25f / a, a) : Color.clear;
                c.r = Mathf.Clamp01(c.r);
                c.g = Mathf.Clamp01(c.g);
                c.b = Mathf.Clamp01(c.b);
                outPixels[y * half + x] = c;
            }
            result.SetPixels(outPixels);
            result.Apply();
            return result;
        }

        /// <summary>Gives every character without a portrait the one rendered for it.</summary>
        static int AssignCharacterIcons()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterDefinition", new[] { DataDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                CharacterDefinition d = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
                if (d == null || d.icon != null) continue;
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(CharacterIconDir + "/" + Path.GetFileNameWithoutExtension(path) + ".png");
                if (d.icon != null)
                {
                    EditorUtility.SetDirty(d);
                    count++;
                }
            }
            return count;
        }
    }
}
