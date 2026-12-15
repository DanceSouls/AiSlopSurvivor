using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Slopocalypse.EditorTools
{
    /// <summary>
    /// Arena (GDD 2.3): shared perimeter walls re-colored per zone, and one décor root per zone
    /// (textured floor, solid obstacles, small props, outside scenery, lights). Props are prefabs in Prefabs/Arena.
    /// Obstacles keep the same footprints and positions as before, so the gameplay is unchanged.
    /// </summary>
    public static partial class SlopocalypseBuilder
    {
        const string ArenaPropDir = PrefabDir + "/Arena/";

        /// <summary>Assets of the previous (flat) arena, deleted once the new one is built.</summary>
        static readonly string[] ObsoleteArenaAssets =
        {
            PrefabDir + "/Arena/Floor.prefab", PrefabDir + "/Arena/Wall.prefab", PrefabDir + "/Arena/Pillar.prefab",
            MaterialDir + "/Floor.mat", MaterialDir + "/FloorLine.mat", MaterialDir + "/Desk.mat", MaterialDir + "/ServerRack.mat",
            MaterialDir + "/Billboard.mat", MaterialDir + "/Pillar.mat",
        };

        // Zone palettes (also the default colors of the shared materials, so the editor shows zone 0).
        static readonly Color OfficeWall = new Color(0.48f, 0.45f, 0.56f), OfficeTrim = new Color(0.23f, 0.21f, 0.29f);
        static readonly Color OfficeNeon = new Color(1f, 0.79f, 0.54f) * 2.2f, OfficeSky = new Color(0.08f, 0.07f, 0.11f);
        static readonly Color OfficeAmbient = new Color(0.5f, 0.48f, 0.58f), OfficeSun = new Color(1f, 0.94f, 0.86f);
        const float OfficeSunIntensity = 1.15f;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ------------------------------------------------------------------ Building blocks

        static GameObject Part(Transform parent, PrimitiveType type, string name, Material m, Vector3 pos, Vector3 scale, Vector3 euler, bool shadows = true)
        {
            GameObject go = Visual(type, name, m, parent, pos, scale, shadows);
            go.transform.localRotation = Quaternion.Euler(euler);
            return go;
        }

        static GameObject Box(Transform p, string n, Material m, Vector3 pos, Vector3 size, float rotY = 0f, bool shadows = true) =>
            Part(p, PrimitiveType.Cube, n, m, pos, size, V(0f, rotY, 0f), shadows);

        /// <summary>Upright cylinder centered on pos.</summary>
        static GameObject Cyl(Transform p, string n, Material m, Vector3 pos, float diameter, float height, bool shadows = true) =>
            Part(p, PrimitiveType.Cylinder, n, m, pos, V(diameter, height * 0.5f, diameter), Vector3.zero, shadows);

        static GameObject Ball(Transform p, string n, Material m, Vector3 pos, float diameter, bool shadows = true) =>
            Part(p, PrimitiveType.Sphere, n, m, pos, Vector3.one * diameter, Vector3.zero, shadows);

        static GameObject Group(Transform parent, string name)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            return g;
        }

        static Light PointLight(Transform parent, string name, Vector3 pos, Color color, float range, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        static void MarkStatic(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.GetComponent<Renderer>() != null || t.GetComponent<Collider>() != null)
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Prop prefab. With a collider size, the prop is a solid obstacle (Default layer) for the player and enemies.</summary>
        static GameObject Prop(string name, System.Action<Transform> build, Vector3 colliderSize = default, Vector3 colliderCenter = default, bool round = false)
        {
            string path = ArenaPropDir + name + ".prefab";
            if (!ShouldWrite(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            GameObject root = new GameObject(name);
            build(root.transform);
            if (colliderSize != Vector3.zero)
            {
                if (round)
                {
                    CapsuleCollider c = root.AddComponent<CapsuleCollider>();
                    c.radius = colliderSize.x * 0.5f;
                    c.height = colliderSize.y;
                    c.center = colliderCenter;
                }
                else
                {
                    BoxCollider b = root.AddComponent<BoxCollider>();
                    b.size = colliderSize;
                    b.center = colliderCenter;
                }
            }
            MarkStatic(root);
            return SavePrefab(root, path);
        }

        static GameObject Put(GameObject prefab, Transform parent, float x, float z, float rotY = 0f)
        {
            GameObject o = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            o.transform.localPosition = V(x, 0f, z);
            o.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            return o;
        }

        /// <summary>Flat, shadowless strip lying on the floor (paint, tape...).</summary>
        static void Decal(Transform p, string n, Material m, float x, float z, float sx, float sz, float rotY = 0f) =>
            Box(p, n, m, V(x, 0.006f, z), V(sx, 0.012f, sz), rotY, false);

        /// <summary>Floor and outer ground of a zone.</summary>
        static void Ground(Transform zone, Material floor, Material outer, float hx, float hz)
        {
            Box(zone, "Floor", floor, V(0f, -0.1f, 0f), V(hx * 2f, 0.2f, hz * 2f), 0f, false);
            Box(zone, "OuterGround", outer, V(0f, -0.13f, 0f), V(160f, 0.2f, 160f), 0f, false);
        }

        /// <summary>Grid positions around the arena (outside scenery), skipping the arena itself.</summary>
        static IEnumerable<Vector2> Ring(float start, float step, float extent, float keepOut)
        {
            for (float x = -extent + start; x <= extent; x += step)
                for (float z = -extent + start; z <= extent; z += step)
                    if (Mathf.Abs(x) >= keepOut || Mathf.Abs(z) >= keepOut)
                        yield return new Vector2(x, z);
        }

        // ------------------------------------------------------------------ Arena

        static GameObject BuildArena(GameConfig config)
        {
            float hx = config.arenaHalfSize.x, hz = config.arenaHalfSize.y;
            OfficeProps office = BuildOfficeProps();
            DataCenterProps dc = BuildDataCenterProps();
            CityProps city = BuildCityProps();

            if (!ShouldWrite(ArenaPrefabPath)) return AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabPath);

            GameObject root = new GameObject("Arena");
            ArenaTheme theme = root.AddComponent<ArenaTheme>();

            GameObject sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root.transform, false);
            sunGo.transform.localRotation = Quaternion.Euler(55f, -30f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.color = OfficeSun;
            sun.intensity = OfficeSunIntensity;
            theme.sun = sun;

            BuildPerimeter(root.transform, theme, hx, hz);
            GameObject officeZone = BuildOfficeZone(root.transform, office, hx, hz);
            GameObject dcZone = BuildDataCenterZone(root.transform, dc, hx, hz);
            GameObject cityZone = BuildCityZone(root.transform, city, hx, hz);

            theme.zones = new[]
            {
                new ArenaTheme.Zone
                {
                    name = "Old Office", root = officeZone, wallColor = OfficeWall, trimColor = OfficeTrim, neonColor = OfficeNeon,
                    ambientColor = OfficeAmbient, sunColor = OfficeSun, sunIntensity = OfficeSunIntensity, skyColor = OfficeSky,
                },
                new ArenaTheme.Zone
                {
                    name = "Data Center", root = dcZone, wallColor = new Color(0.3f, 0.37f, 0.46f), trimColor = new Color(0.12f, 0.15f, 0.19f),
                    neonColor = new Color(0.22f, 0.91f, 1f) * 3f, ambientColor = new Color(0.3f, 0.36f, 0.46f),
                    sunColor = new Color(0.8f, 0.89f, 1f), sunIntensity = 0.85f, skyColor = new Color(0.04f, 0.06f, 0.09f),
                },
                new ArenaTheme.Zone
                {
                    name = "Ad-Saturated City", root = cityZone, wallColor = new Color(0.5f, 0.47f, 0.53f), trimColor = new Color(0.16f, 0.14f, 0.19f),
                    neonColor = new Color(1f, 0.25f, 0.7f) * 3f, ambientColor = new Color(0.38f, 0.32f, 0.44f),
                    sunColor = new Color(0.78f, 0.72f, 1f), sunIntensity = 0.75f, skyColor = new Color(0.08f, 0.05f, 0.11f),
                },
            };
            dcZone.SetActive(false);
            cityZone.SetActive(false);

            GameObject prefab = SavePrefab(root, ArenaPrefabPath);
            foreach (string path in ObsoleteArenaAssets)
                if (System.IO.File.Exists(path)) AssetDatabase.DeleteAsset(path);
            return prefab;
        }

        // ------------------------------------------------------------------ Perimeter (shared by every zone)

        static void BuildPerimeter(Transform root, ArenaTheme theme, float hx, float hz)
        {
            Transform per = Group(root, "Perimeter").transform;
            Material wallMat = TexMat("Wall", "Wall_Panel", OfficeWall, V(21f, 1f, 0f), 0.25f);
            Material trimMat = Surface("WallTrim", OfficeTrim, 0.5f, 0.3f);
            Material neonMat = Glow("WallNeon", OfficeNeon / 2.2f, 2.2f);
            Material postMat = Surface("WallPost", Hex("24212C"), 0.45f, 0.4f);
            const float h = 1.4f;
            var walls = new List<Renderer>();
            var trims = new List<Renderer>();
            var neons = new List<Renderer>();

            Renderer R(GameObject go) => go.GetComponent<Renderer>();

            void Wall(string n, Vector3 center, Vector3 size, Vector3 inward)
            {
                // Real cube with its BoxCollider: blocks the player and enemies.
                GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.name = n;
                w.transform.SetParent(per, false);
                w.transform.localPosition = center;
                w.transform.localScale = size;
                MeshRenderer r = w.GetComponent<MeshRenderer>();
                r.sharedMaterial = wallMat;
                walls.Add(r);

                trims.Add(R(Box(per, n + "_Cap", trimMat, V(center.x, h + 0.06f, center.z), V(size.x + 0.2f, 0.12f, size.z + 0.2f))));
                bool alongX = size.x > size.z;
                Vector3 edge = V(center.x, 0f, center.z) + inward * 0.5f;
                Vector3 len = alongX ? V(size.x - 2f, 0f, 0f) : V(0f, 0f, size.z - 2f);
                Vector3 thin = alongX ? V(0f, 0f, 1f) : V(1f, 0f, 0f);
                // Neon on top of the cap (seen from the camera) and a glowing baseboard at the foot of the wall.
                neons.Add(R(Box(per, n + "_Neon", neonMat, edge + V(0f, h + 0.135f, 0f) - inward * 0.05f, len + V(0f, 0.05f, 0f) + thin * 0.1f, 0f, false)));
                neons.Add(R(Box(per, n + "_Baseboard", neonMat, edge + V(0f, 0.08f, 0f) + inward * 0.02f, len + V(0f, 0.05f, 0f) + thin * 0.04f, 0f, false)));
            }

            Wall("Wall_North", V(0f, h * 0.5f, hz + 0.5f), V(hx * 2f + 2f, h, 1f), V(0f, 0f, -1f));
            Wall("Wall_South", V(0f, h * 0.5f, -hz - 0.5f), V(hx * 2f + 2f, h, 1f), V(0f, 0f, 1f));
            Wall("Wall_West", V(-hx - 0.5f, h * 0.5f, 0f), V(1f, h, hz * 2f), V(1f, 0f, 0f));
            Wall("Wall_East", V(hx + 0.5f, h * 0.5f, 0f), V(1f, h, hz * 2f), V(-1f, 0f, 0f));

            void Post(Vector3 pos, float size, float height)
            {
                Box(per, "Post", postMat, V(pos.x, height * 0.5f, pos.z), V(size, height, size));
                trims.Add(R(Box(per, "PostCap", trimMat, V(pos.x, height + 0.04f, pos.z), V(size + 0.1f, 0.08f, size + 0.1f))));
                neons.Add(R(Box(per, "PostLight", neonMat, V(pos.x, height + 0.11f, pos.z), V(size * 0.45f, 0.06f, size * 0.45f), 0f, false)));
            }

            for (float t = -16f; t <= 16f; t += 8f)
            {
                Post(V(t, 0f, hz + 0.5f), 1.3f, h + 0.45f);
                Post(V(t, 0f, -hz - 0.5f), 1.3f, h + 0.45f);
                Post(V(-hx - 0.5f, 0f, t), 1.3f, h + 0.45f);
                Post(V(hx + 0.5f, 0f, t), 1.3f, h + 0.45f);
            }
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    Post(V(sx * (hx + 0.5f), 0f, sz * (hz + 0.5f)), 1.8f, h + 0.8f);

            MarkStatic(per.gameObject);
            theme.walls = walls.ToArray();
            theme.trims = trims.ToArray();
            theme.neons = neons.ToArray();
        }

        // ------------------------------------------------------------------ Zone 1: Old Office

        class OfficeProps
        {
            public GameObject desk, pod, plant, cooler, cabinet, boxes;
        }

        static OfficeProps BuildOfficeProps()
        {
            Material top = Surface("DeskTop", Hex("C8C0B4"), 0.45f);
            Material frame = Surface("DeskFrame", Hex("4A4F5C"), 0.5f, 0.5f);
            Material monitor = Surface("Monitor", Hex("1D1F26"), 0.7f);
            Material screen = Glow("Screen", Hex("7CC8FF"), 1.8f);
            Material keyboard = Surface("Keyboard", Hex("2B2D36"), 0.4f);
            Material paper = Surface("Paper", Hex("CFCAC0"), 0.1f);
            Material mug = Surface("Mug", Hex("D9483A"), 0.6f);
            Material chairFrame = Surface("ChairFrame", Hex("2C2F3A"), 0.5f, 0.3f);
            Material fabric = Surface("ChairFabric", Hex("3D5FD1"), 0.15f);
            Material pot = Surface("Pot", Hex("B5653A"), 0.2f);
            Material leaves = Surface("Leaves", Hex("3F8F4A"), 0.3f);
            Material leavesLight = Surface("LeavesLight", Hex("5DB060"), 0.3f);
            Material cabinet = Surface("Cabinet", Hex("8C8A96"), 0.5f, 0.3f);
            Material coolerBody = Surface("CoolerBody", Hex("D7DAE0"), 0.4f);
            Material water = Glow("CoolerWater", Hex("6FC8FF"), 0.6f);
            Material partition = Surface("Partition", Hex("5B5670"), 0.1f);
            Material cardboard = Surface("Cardboard", Hex("A47A4C"), 0.1f);

            void Chair(Transform t, Vector3 at, float rotY)
            {
                GameObject c = Group(t, "Chair");
                c.transform.localPosition = at;
                c.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
                Cyl(c.transform, "Base", chairFrame, V(0f, 0.03f, 0f), 0.5f, 0.05f);
                Cyl(c.transform, "Post", chairFrame, V(0f, 0.25f, 0f), 0.06f, 0.4f);
                Box(c.transform, "Seat", fabric, V(0f, 0.48f, 0f), V(0.5f, 0.08f, 0.48f));
                Box(c.transform, "Back", fabric, V(0f, 0.8f, -0.24f), V(0.48f, 0.55f, 0.07f));
            }

            void MonitorOn(Transform t, Vector3 at)
            {
                Box(t, "MonitorFoot", monitor, at + V(0f, 0.01f, 0.02f), V(0.22f, 0.02f, 0.16f));
                Box(t, "MonitorNeck", monitor, at + V(0f, 0.13f, 0.04f), V(0.05f, 0.24f, 0.05f));
                Box(t, "Monitor", monitor, at + V(0f, 0.36f, 0f), V(0.78f, 0.46f, 0.05f));
                Box(t, "Screen", screen, at + V(0f, 0.36f, -0.028f), V(0.72f, 0.4f, 0.01f), 0f, false);
            }

            var p = new OfficeProps();
            p.desk = Prop("Desk", t =>
            {
                Box(t, "Top", top, V(0f, 0.76f, 0f), V(2f, 0.06f, 1f));
                Box(t, "LegL", frame, V(-0.95f, 0.37f, 0f), V(0.06f, 0.74f, 0.92f));
                Box(t, "LegR", frame, V(0.95f, 0.37f, 0f), V(0.06f, 0.74f, 0.92f));
                Box(t, "Modesty", frame, V(0f, 0.5f, 0.42f), V(1.84f, 0.4f, 0.03f));
                MonitorOn(t, V(0.15f, 0.79f, 0.27f));
                Box(t, "Keyboard", keyboard, V(0.15f, 0.8f, -0.12f), V(0.46f, 0.02f, 0.15f));
                Box(t, "Papers", paper, V(-0.6f, 0.795f, 0.02f), V(0.24f, 0.012f, 0.32f), 12f, false);
                Cyl(t, "Mug", mug, V(0.72f, 0.845f, 0.05f), 0.09f, 0.11f);
                Chair(t, V(0.15f, 0f, -0.78f), 0f);
            }, V(2f, 0.8f, 1.75f), V(0f, 0.4f, -0.37f));

            // Four desks back to back with a partition: outside scenery only.
            p.pod = Prop("DeskPod", t =>
            {
                Box(t, "Partition", partition, V(0f, 0.62f, 0f), V(4.3f, 1.24f, 0.06f));
                foreach (float sx in new[] { -1.05f, 1.05f })
                    foreach (float sz in new[] { -1f, 1f })
                    {
                        Box(t, "Top", top, V(sx, 0.76f, sz * 0.52f), V(2f, 0.06f, 1f));
                        Box(t, "Monitor", monitor, V(sx, 1.12f, sz * 0.2f), V(0.7f, 0.42f, 0.05f));
                        Box(t, "Screen", screen, V(sx, 1.12f, sz * 0.2f - sz * 0.028f), V(0.64f, 0.36f, 0.01f), 0f, false);
                        Box(t, "Chair", fabric, V(sx, 0.5f, sz * 1.35f), V(0.5f, 0.5f, 0.5f));
                    }
            });

            p.plant = Prop("Plant", t =>
            {
                Cyl(t, "Pot", pot, V(0f, 0.25f, 0f), 0.55f, 0.5f);
                Cyl(t, "Soil", cardboard, V(0f, 0.5f, 0f), 0.48f, 0.02f);
                Ball(t, "Leaves", leaves, V(0f, 0.95f, 0f), 0.95f);
                Ball(t, "LeavesA", leavesLight, V(0.18f, 1.25f, -0.1f), 0.6f);
                Ball(t, "LeavesB", leaves, V(-0.2f, 1.2f, 0.15f), 0.55f);
            }, V(0.7f, 1.5f, 0f), V(0f, 0.75f, 0f), true);

            p.cooler = Prop("WaterCooler", t =>
            {
                Box(t, "Body", coolerBody, V(0f, 0.5f, 0f), V(0.42f, 1f, 0.42f));
                Box(t, "Tap", keyboard, V(0f, 0.75f, -0.22f), V(0.16f, 0.1f, 0.04f));
                Cyl(t, "Bottle", water, V(0f, 1.2f, 0f), 0.32f, 0.42f);
            }, V(0.45f, 1.4f, 0.45f), V(0f, 0.7f, 0f));

            p.cabinet = Prop("FilingCabinet", t =>
            {
                Box(t, "Body", cabinet, V(0f, 0.65f, 0f), V(0.5f, 1.3f, 0.6f));
                for (int i = 0; i < 3; i++)
                {
                    Box(t, "Drawer", frame, V(0f, 0.25f + i * 0.42f, -0.302f), V(0.44f, 0.02f, 0.01f), 0f, false);
                    Box(t, "Handle", keyboard, V(0f, 0.42f + i * 0.42f, -0.31f), V(0.14f, 0.03f, 0.02f), 0f, false);
                }
            }, V(0.5f, 1.3f, 0.6f), V(0f, 0.65f, 0f));

            p.boxes = Prop("CardboardBoxes", t =>
            {
                Box(t, "BoxA", cardboard, V(0f, 0.25f, 0f), V(0.6f, 0.5f, 0.5f));
                Box(t, "BoxB", cardboard, V(0.55f, 0.2f, 0.1f), V(0.45f, 0.4f, 0.45f), 18f);
                Box(t, "BoxC", cardboard, V(0.1f, 0.68f, 0.02f), V(0.45f, 0.36f, 0.4f), -10f);
                Box(t, "Tape", paper, V(0f, 0.505f, 0f), V(0.6f, 0.01f, 0.08f), 0f, false);
            });

            return p;
        }

        static GameObject BuildOfficeZone(Transform root, OfficeProps p, float hx, float hz)
        {
            GameObject zone = Group(root, "Zone_OldOffice");
            Transform z = zone.transform;
            Ground(z, TexMat("Floor_Office", "Floor_Office", Color.white, V(10f, 10f, 0f), 0.05f),
                TexMat("Ground_Office", "Floor_Office", Hex("8E88A2"), V(40f, 40f, 0f), 0.05f), hx, hz);

            // Obstacles: same footprints/positions as the original desks.
            Transform obstacles = Group(z, "Obstacles").transform;
            Put(p.desk, obstacles, -8f, -8f);
            Put(p.desk, obstacles, 8f, -8f);
            Put(p.desk, obstacles, -8f, 8f);
            Put(p.desk, obstacles, 8f, 8f);
            Put(p.desk, obstacles, -14f, 0f, -90f); // screens face the center
            Put(p.desk, obstacles, 14f, 0f, 90f);
            Put(p.desk, obstacles, 0f, -14f);
            Put(p.desk, obstacles, 0f, 14f);

            // Small props along the walls.
            Transform props = Group(z, "Props").transform;
            foreach (Vector2 c in new[] { V2(-18.6f, -18.6f), V2(18.6f, -18.6f), V2(-18.6f, 18.6f), V2(18.6f, 18.6f), V2(-18.6f, 6f), V2(18.6f, -5f), V2(4f, 18.6f) })
                Put(p.plant, props, c.x, c.y);
            Put(p.cooler, props, 18.55f, -12f, -90f);
            Put(p.cooler, props, -18.55f, 12f, 90f);
            Put(p.cabinet, props, -11f, 18.6f, 180f);
            Put(p.cabinet, props, -10.45f, 18.6f, 180f);
            Put(p.cabinet, props, 12f, -18.6f);
            Put(p.cabinet, props, -18.6f, -6f, 90f);
            Put(p.boxes, props, 17.8f, 17.6f, 30f);
            Put(p.boxes, props, -17.5f, -16.5f, -20f);

            // Papers scattered on the carpet.
            Material paper = Surface("Paper", Hex("CFCAC0"), 0.1f);
            var rng = new System.Random(12);
            for (int i = 0; i < 26; i++)
                Box(props, "Paper", paper, V(Rand(rng, -18f, 18f), 0.004f, Rand(rng, -18f, 18f)), V(0.24f, 0.008f, 0.32f), Rand(rng, 0f, 360f), false);

            // Outside: the rest of the abandoned open space.
            Transform outside = Group(z, "Outside").transform;
            foreach (Vector2 c in Ring(4f, 8f, 40f, 25f))
            {
                int pick = rng.Next(10);
                if (pick < 6) Put(p.pod, outside, c.x, c.y, rng.Next(2) * 90f);
                else if (pick < 8) Put(p.boxes, outside, c.x + Rand(rng, -2f, 2f), c.y + Rand(rng, -2f, 2f), Rand(rng, 0f, 360f));
                else Put(p.plant, outside, c.x, c.y);
            }
            // Clutter just behind the north, east and west walls (the south side stays clear: the camera looks over it).
            GameObject[] clutter = { p.plant, p.cabinet, p.boxes, p.cooler };
            int k = 0;
            for (float t = -16f; t <= 16f; t += 8f, k++)
            {
                Put(clutter[k % clutter.Length], outside, t + 2f, hz + 2.5f, 180f);
                Put(clutter[(k + 1) % clutter.Length], outside, hx + 2.5f, t - 2f, -90f);
                Put(clutter[(k + 2) % clutter.Length], outside, -hx - 2.5f, t + 1f, 90f);
            }

            Transform lights = Group(z, "Lights").transform;
            Color warm = Hex("FFD7A0");
            foreach (Vector2 c in new[] { V2(-8f, -8f), V2(8f, -8f), V2(-8f, 8f), V2(8f, 8f) })
                PointLight(lights, "DeskLamp", V(c.x, 2.6f, c.y), warm, 8f, 1.4f);
            foreach (Vector2 c in new[] { V2(-30f, 10f), V2(30f, -12f), V2(-14f, 31f), V2(16f, 31f), V2(-31f, -20f), V2(31f, 22f) })
                PointLight(lights, "OfficeLight", V(c.x, 3f, c.y), Hex("CFD8FF"), 12f, 1.6f);
            MarkStatic(props.gameObject);
            MarkStatic(z.Find("Floor").gameObject);
            MarkStatic(z.Find("OuterGround").gameObject);
            return zone;
        }

        // ------------------------------------------------------------------ Zone 2: Data Center

        class DataCenterProps
        {
            public GameObject rack, rackRow, cooling, ups;
        }

        static DataCenterProps BuildDataCenterProps()
        {
            Material body = Surface("RackBody", Hex("161B22"), 0.55f, 0.5f);
            Material face = TexMat("RackFace", "Rack_Face", Color.white, V(1f, 1f, 0f), 0.5f, "Rack_Face_Emission", Color.white * 2.2f);
            Material faceRow = TexMat("RackFaceRow", "Rack_Face", Color.white, V(4f, 1f, 0f), 0.5f, "Rack_Face_Emission", Color.white * 2.2f);
            Material tray = Surface("CableTray", Hex("3A414C"), 0.5f, 0.6f);
            Material yellow = Surface("CableYellow", Hex("F2C230"), 0.4f);
            Material blue = Surface("CableBlue", Hex("3D7BFF"), 0.4f);
            Material red = Surface("CableRed", Hex("E0413A"), 0.4f);
            Material vent = Surface("Vent", Hex("0C0F13"), 0.3f);
            Material strip = Glow("RackLight", Hex("38E8FF"), 3f);
            Material crac = Surface("CoolingUnit", Hex("A3ACB8"), 0.45f, 0.3f);
            Material grille = Surface("FanGrille", Hex("1A1E24"), 0.4f, 0.4f);
            Material status = Glow("StatusScreen", Hex("3CFF8A"), 2f);

            void RackTop(Transform t, float length, float y)
            {
                Box(t, "Tray", tray, V(0f, y + 0.06f, 0f), V(0.42f, 0.06f, length));
                Box(t, "CableY", yellow, V(-0.11f, y + 0.11f, 0f), V(0.07f, 0.05f, length), 0f, false);
                Box(t, "CableB", blue, V(0.01f, y + 0.11f, 0f), V(0.07f, 0.05f, length), 0f, false);
                Box(t, "CableR", red, V(0.12f, y + 0.11f, 0f), V(0.05f, 0.05f, length), 0f, false);
                Box(t, "LightA", strip, V(0.46f, y + 0.015f, 0f), V(0.05f, 0.03f, length - 0.1f), 0f, false);
                Box(t, "LightB", strip, V(-0.46f, y + 0.015f, 0f), V(0.05f, 0.03f, length - 0.1f), 0f, false);
            }

            var p = new DataCenterProps();
            p.rack = Prop("ServerRack", t =>
            {
                Box(t, "Body", body, V(0f, 1.1f, 0f), V(1f, 2.2f, 4f));
                Box(t, "FaceA", face, V(0.505f, 1.08f, 0f), V(0.01f, 2f, 3.9f), 0f, false);
                Box(t, "FaceB", face, V(-0.505f, 1.08f, 0f), V(0.01f, 2f, 3.9f), 0f, false);
                for (int i = 0; i < 4; i++)
                {
                    Box(t, "VentA", vent, V(0.31f, 2.205f, -1.5f + i), V(0.2f, 0.01f, 0.7f), 0f, false);
                    Box(t, "VentB", vent, V(-0.31f, 2.205f, -1.5f + i), V(0.2f, 0.01f, 0.7f), 0f, false);
                }
                RackTop(t, 4f, 2.2f);
            }, V(1f, 2.2f, 4f), V(0f, 1.1f, 0f));

            p.rackRow = Prop("ServerRackRow", t =>
            {
                Box(t, "Body", body, V(0f, 1.1f, 0f), V(1f, 2.2f, 16f));
                Box(t, "FaceA", faceRow, V(0.505f, 1.08f, 0f), V(0.01f, 2f, 15.9f), 0f, false);
                Box(t, "FaceB", faceRow, V(-0.505f, 1.08f, 0f), V(0.01f, 2f, 15.9f), 0f, false);
                RackTop(t, 16f, 2.2f);
            });

            p.cooling = Prop("CoolingUnit", t =>
            {
                Box(t, "Body", crac, V(0f, 0.95f, 0f), V(1.4f, 1.9f, 0.9f));
                Cyl(t, "Fan", grille, V(0f, 1.91f, 0f), 0.78f, 0.04f);
                Cyl(t, "Hub", crac, V(0f, 1.94f, 0f), 0.2f, 0.04f);
                Box(t, "Display", status, V(0.4f, 1.5f, -0.455f), V(0.32f, 0.16f, 0.01f), 0f, false);
                for (int i = 0; i < 5; i++)
                    Box(t, "Slat", grille, V(0f, 0.25f + i * 0.14f, -0.455f), V(1.2f, 0.04f, 0.01f), 0f, false);
            }, V(1.4f, 1.9f, 0.9f), V(0f, 0.95f, 0f));

            p.ups = Prop("UpsBattery", t =>
            {
                Box(t, "Body", body, V(0f, 0.45f, 0f), V(0.8f, 0.9f, 0.7f));
                Box(t, "Display", status, V(0f, 0.7f, -0.355f), V(0.3f, 0.08f, 0.01f), 0f, false);
                Box(t, "Stripe", yellow, V(0f, 0.905f, 0f), V(0.8f, 0.01f, 0.12f), 0f, false);
            }, V(0.8f, 0.9f, 0.7f), V(0f, 0.45f, 0f));
            return p;
        }

        static GameObject BuildDataCenterZone(Transform root, DataCenterProps p, float hx, float hz)
        {
            GameObject zone = Group(root, "Zone_DataCenter");
            Transform z = zone.transform;
            Ground(z, TexMat("Floor_DataCenter", "Floor_DataCenter", Color.white, V(20f, 20f, 0f), 0.55f, null, default, 0.2f),
                TexMat("Ground_DataCenter", "Floor_DataCenter", Hex("707A8A"), V(80f, 80f, 0f), 0.5f), hx, hz);

            Transform obstacles = Group(z, "Obstacles").transform;
            Put(p.rack, obstacles, -12f, -8f);
            Put(p.rack, obstacles, 12f, -8f);
            Put(p.rack, obstacles, -12f, 8f);
            Put(p.rack, obstacles, 12f, 8f);
            Put(p.rack, obstacles, -4f, 14f, 90f);
            Put(p.rack, obstacles, 4f, -14f, 90f);

            Transform props = Group(z, "Props").transform;
            Put(p.cooling, props, -18.5f, -13f, 90f);
            Put(p.cooling, props, 18.5f, 13f, -90f);
            Put(p.cooling, props, -9f, 18.5f, 180f);
            Put(p.ups, props, 18.6f, -3f, -90f);
            Put(p.ups, props, 18.6f, -4.1f, -90f);
            Put(p.ups, props, -18.6f, 4f, 90f);
            Put(p.ups, props, 10f, -18.6f);

            // Yellow safety lines and floor cable runs.
            Material hazard = Surface("HazardYellow", Hex("D9B23A"), 0.3f);
            Material cable = Surface("CableBlue", Hex("3D7BFF"), 0.4f);
            Decal(props, "SafetyN", hazard, 0f, 17f, 34f, 0.14f);
            Decal(props, "SafetyS", hazard, 0f, -17f, 34f, 0.14f);
            Decal(props, "SafetyW", hazard, -17f, 0f, 0.14f, 34f);
            Decal(props, "SafetyE", hazard, 17f, 0f, 0.14f, 34f);
            // Rubber cable covers on the floor between racks.
            Material cover = Surface("CableCover", Hex("1E232B"), 0.25f);
            Decal(props, "CableCoverA", cover, -12f, 14f, 0.45f, 8f);
            Decal(props, "CableCoverB", cover, 12f, -13.5f, 0.45f, 7f);
            Decal(props, "CableCoverC", cover, -4f, 8f, 16f, 0.45f);
            Box(props, "CableCoverA_Stripe", cable, V(-12f, 0.013f, 14f), V(0.06f, 0.002f, 8f), 0f, false);
            Box(props, "CableCoverB_Stripe", cable, V(12f, 0.013f, -13.5f), V(0.06f, 0.002f, 7f), 0f, false);
            Box(props, "CableCoverC_Stripe", cable, V(-4f, 0.013f, 8f), V(16f, 0.002f, 0.06f), 0f, false);

            Transform outside = Group(z, "Outside").transform;
            foreach (float x in new[] { -34f, -29f, -24.5f, 24.5f, 29f, 34f })
                for (float zz = -32f; zz <= 32f; zz += 16f)
                    Put(p.rackRow, outside, x, zz);
            foreach (float zz in new[] { -33f, -28f, 24.5f, 29f, 34f })
                foreach (float x in new[] { -10f, 8f })
                    Put(p.rackRow, outside, x, zz, 90f);
            Put(p.cooling, outside, -26.5f, 26f, 45f);
            Put(p.cooling, outside, 26.5f, -26f, 45f);

            Transform lights = Group(z, "Lights").transform;
            Color cyan = Hex("3CD8FF");
            foreach (Vector2 c in new[] { V2(-12f, -8f), V2(12f, -8f), V2(-12f, 8f), V2(12f, 8f), V2(-4f, 14f), V2(4f, -14f) })
                PointLight(lights, "RackGlow", V(c.x, 2.9f, c.y), cyan, 6.5f, 1.6f);
            foreach (Vector2 c in new[] { V2(-29f, -16f), V2(-29f, 16f), V2(29f, -16f), V2(29f, 16f), V2(0f, 29f), V2(-1f, -30f) })
                PointLight(lights, "AisleLight", V(c.x, 3.2f, c.y), Hex("5CFFB0"), 10f, 1.5f);
            MarkStatic(props.gameObject);
            MarkStatic(z.Find("Floor").gameObject);
            MarkStatic(z.Find("OuterGround").gameObject);
            return zone;
        }

        // ------------------------------------------------------------------ Zone 3: Ad-Saturated City

        class CityProps
        {
            public GameObject billboardA, billboardB, column, lamp, bin, cone, manhole;
            public GameObject[] cars, buildings, tallBuildings;
        }

        static CityProps BuildCityProps()
        {
            Material metal = Surface("MetalDark", Hex("22202A"), 0.5f, 0.6f);
            Material ad1 = TexMat("Ad_1", "Ad_1", Color.white, Vector3.one, 0.6f, "Ad_1", Color.white * 1.5f);
            Material ad2 = TexMat("Ad_2", "Ad_2", Color.white, Vector3.one, 0.6f, "Ad_2", Color.white * 1.5f);
            Material ad3 = TexMat("Ad_3", "Ad_3", Color.white, Vector3.one, 0.6f, "Ad_3", Color.white * 1.2f);
            Material pink = Glow("NeonPink", Hex("FF3FB4"), 3.5f);
            Material cyan = Glow("NeonCyan", Hex("38E8FF"), 3.5f);
            Material column = Surface("ColumnBody", Hex("2A2733"), 0.4f);
            Material lampLight = Glow("LampLight", Hex("FFC27A"), 3f);
            Material bin = Surface("TrashBin", Hex("3E5248"), 0.4f, 0.3f);
            Material orange = Surface("ConeOrange", Hex("FF6A1A"), 0.4f);
            Material white = Surface("ConeWhite", Hex("D0D0D0"), 0.4f);
            Material manhole = Surface("Manhole", Hex("2E2C33"), 0.55f, 0.6f);
            Material glass = Surface("CarGlass", Hex("1A2130"), 0.92f, 0.2f);
            Material tire = Surface("Tire", Hex("16161A"), 0.2f);
            Material head = Glow("Headlight", Hex("FFF4D6"), 2.5f);
            Material tail = Glow("Taillight", Hex("FF2A2A"), 2.5f);
            Material roof = Surface("Roof", Hex("26242E"), 0.2f);
            Material roofUnit = Surface("RoofUnit", Hex("6E6C78"), 0.4f, 0.3f);
            Material beacon = Glow("Beacon", Hex("FF3030"), 4f);

            GameObject Billboard(string name, Material front, Material back, Material light) => Prop(name, t =>
            {
                Box(t, "PostL", metal, V(-1.2f, 0.6f, 0f), V(0.14f, 1.2f, 0.14f));
                Box(t, "PostR", metal, V(1.2f, 0.6f, 0f), V(0.14f, 1.2f, 0.14f));
                Box(t, "Frame", metal, V(0f, 1.95f, 0f), V(3.1f, 1.62f, 0.28f));
                // Quads, not cubes: a cube shows the texture upside down on some faces.
                Part(t, PrimitiveType.Quad, "ScreenFront", front, V(0f, 1.95f, -0.145f), V(2.92f, 1.44f, 1f), Vector3.zero, false);
                Part(t, PrimitiveType.Quad, "ScreenBack", back, V(0f, 1.95f, 0.145f), V(2.92f, 1.44f, 1f), V(0f, 180f, 0f), false);
                Box(t, "Light", light, V(0f, 2.79f, 0f), V(3.1f, 0.05f, 0.1f), 0f, false);
            }, V(3f, 2.5f, 0.3f), V(0f, 1.25f, 0f));

            var p = new CityProps();
            p.billboardA = Billboard("Billboard", ad1, ad2, pink);
            p.billboardB = Billboard("Billboard_B", ad3, ad1, cyan);

            p.column = Prop("NeonColumn", t =>
            {
                Cyl(t, "Body", column, V(0f, 1.2f, 0f), 0.8f, 2.4f);
                Cyl(t, "RingLow", cyan, V(0f, 0.55f, 0f), 0.86f, 0.05f, false);
                Cyl(t, "Poster", ad3, V(0f, 1.42f, 0f), 0.83f, 0.75f);
                Cyl(t, "RingHigh", pink, V(0f, 1.9f, 0f), 0.86f, 0.05f, false);
                Cyl(t, "Cap", metal, V(0f, 2.45f, 0f), 1f, 0.1f);
                Ball(t, "Dome", metal, V(0f, 2.5f, 0f), 0.6f);
            }, V(0.84f, 2.4f, 0f), V(0f, 1.2f, 0f), true);

            p.lamp = Prop("StreetLamp", t =>
            {
                Cyl(t, "Base", metal, V(0f, 0.15f, 0f), 0.35f, 0.3f);
                Cyl(t, "Post", metal, V(0f, 2.5f, 0f), 0.14f, 5f);
                Box(t, "Arm", metal, V(0f, 4.95f, 0.6f), V(0.1f, 0.1f, 1.4f));
                Box(t, "Head", metal, V(0f, 4.88f, 1.25f), V(0.5f, 0.14f, 0.32f));
                Box(t, "Bulb", lampLight, V(0f, 4.8f, 1.25f), V(0.4f, 0.04f, 0.24f), 0f, false);
                PointLight(t, "Light", V(0f, 4.4f, 1.3f), Hex("FFB56B"), 11f, 2.2f);
            });

            p.bin = Prop("TrashBin", t =>
            {
                Cyl(t, "Body", bin, V(0f, 0.45f, 0f), 0.6f, 0.9f);
                Cyl(t, "Lid", metal, V(0f, 0.93f, 0f), 0.66f, 0.06f);
            }, V(0.62f, 0.95f, 0f), V(0f, 0.475f, 0f), true);

            p.cone = Prop("TrafficCone", t =>
            {
                Box(t, "Foot", orange, V(0f, 0.02f, 0f), V(0.4f, 0.04f, 0.4f));
                Cyl(t, "Low", orange, V(0f, 0.17f, 0f), 0.28f, 0.26f);
                Cyl(t, "Band", white, V(0f, 0.34f, 0f), 0.22f, 0.1f);
                Cyl(t, "Tip", orange, V(0f, 0.46f, 0f), 0.15f, 0.16f);
            });

            p.manhole = Prop("Manhole", t =>
            {
                Cyl(t, "Ring", metal, V(0f, 0.005f, 0f), 1.1f, 0.01f, false);
                Cyl(t, "Cover", manhole, V(0f, 0.009f, 0f), 0.95f, 0.01f, false);
            });

            GameObject Car(string name, Color paint) => Prop(name, t =>
            {
                Material body = Surface(name, paint, 0.75f, 0.3f);
                Box(t, "Body", body, V(0f, 0.58f, 0f), V(1.8f, 0.62f, 4.2f));
                Box(t, "Cabin", glass, V(0f, 1.15f, -0.2f), V(1.62f, 0.55f, 2.2f));
                Box(t, "Roof", body, V(0f, 1.44f, -0.2f), V(1.55f, 0.06f, 2f));
                foreach (float sx in new[] { -0.85f, 0.85f })
                    foreach (float sz in new[] { -1.35f, 1.35f })
                        Part(t, PrimitiveType.Cylinder, "Wheel", tire, V(sx, 0.34f, sz), V(0.68f, 0.11f, 0.68f), V(0f, 0f, 90f));
                foreach (float sx in new[] { -0.55f, 0.55f })
                {
                    Box(t, "Headlight", head, V(sx, 0.68f, 2.105f), V(0.4f, 0.12f, 0.02f), 0f, false);
                    Box(t, "Taillight", tail, V(sx, 0.7f, -2.105f), V(0.4f, 0.1f, 0.02f), 0f, false);
                }
            });
            p.cars = new[] { Car("CarRed", Hex("C8323C")), Car("CarTeal", Hex("2A9D8F")), Car("CarYellow", Hex("E9B949")) };

            GameObject Building(string name, float height, Material sign, float signSide)
            {
                // The facade texture covers 8 m × 16 m: one material per height keeps the windows square.
                Material facade = TexMat("Facade" + Mathf.RoundToInt(height), "Facade", Color.white, V(1f, height / 16f, 0f), 0.35f,
                    "Facade_Emission", Color.white * 1.8f);
                return Prop(name, t =>
                {
                    Box(t, "Body", facade, V(0f, height * 0.5f, 0f), V(8f, height, 8f));
                    Box(t, "Roof", roof, V(0f, height + 0.15f, 0f), V(8.3f, 0.3f, 8.3f));
                    Box(t, "AcA", roofUnit, V(-1.8f, height + 0.75f, 1.5f), V(1.6f, 0.9f, 1.2f));
                    Box(t, "AcB", roofUnit, V(2f, height + 0.65f, -2f), V(1.2f, 0.7f, 1.2f));
                    Cyl(t, "Tank", roofUnit, V(2.2f, height + 1.1f, 2.2f), 1.6f, 1.6f);
                    Box(t, "Beacon", beacon, V(-3.6f, height + 0.45f, -3.6f), V(0.25f, 0.25f, 0.25f), 0f, false);
                    Box(t, "Sign", sign, V(signSide * 4.08f, height * 0.55f, -2.5f), V(0.15f, height * 0.4f, 0.9f), 0f, false);
                });
            }
            p.buildings = new[] { Building("Building10", 10f, pink, 1f), Building("Building14", 14f, cyan, -1f) };
            p.tallBuildings = new[] { Building("Building20", 20f, cyan, 1f), Building("Building26", 26f, pink, -1f) };
            return p;
        }

        static GameObject BuildCityZone(Transform root, CityProps p, float hx, float hz)
        {
            GameObject zone = Group(root, "Zone_City");
            Transform z = zone.transform;
            Ground(z, TexMat("Floor_City", "Floor_City", Color.white, V(7f, 7f, 0f), 0.25f),
                TexMat("Ground_City", "Floor_City", Hex("8A8494"), V(28f, 28f, 0f), 0.25f), hx, hz);

            Transform obstacles = Group(z, "Obstacles").transform;
            Put(p.billboardA, obstacles, -10f, 12f);
            Put(p.billboardB, obstacles, 10f, -12f);
            Put(p.billboardB, obstacles, -15f, -4f, 90f);
            Put(p.billboardA, obstacles, 15f, 4f, -90f);
            Put(p.column, obstacles, -6f, -6f);
            Put(p.column, obstacles, 6f, 6f);
            Put(p.column, obstacles, 6f, -15f);
            Put(p.column, obstacles, -6f, 15f);

            // Intersection markings.
            Transform marks = Group(z, "RoadMarkings").transform;
            Material paint = Surface("RoadPaint", Hex("C9C4B8"), 0.3f);
            Material yellow = Surface("RoadPaintYellow", Hex("D9B23A"), 0.3f);
            for (float x = -4.5f; x <= 4.5f; x += 1f)
            {
                Decal(marks, "Zebra", paint, x, 7.5f, 0.5f, 3f);
                Decal(marks, "Zebra", paint, x, -7.5f, 0.5f, 3f);
                Decal(marks, "Zebra", paint, 7.5f, x, 3f, 0.5f);
                Decal(marks, "Zebra", paint, -7.5f, x, 3f, 0.5f);
            }
            for (float t = 10.5f; t < 19f; t += 3f)
                foreach (float s in new[] { -1f, 1f })
                {
                    Decal(marks, "Dash", yellow, 0f, s * t, 0.16f, 1.8f);
                    Decal(marks, "Dash", yellow, s * t, 0f, 1.8f, 0.16f);
                }
            foreach (float s in new[] { -1f, 1f })
            {
                Decal(marks, "StopLine", paint, s * 2.5f, s * 9.6f, 5f, 0.3f);
                Decal(marks, "StopLine", paint, -s * 9.6f, s * 2.5f, 0.3f, 5f);
            }

            Transform props = Group(z, "Props").transform;
            Put(p.manhole, props, 3f, -3f);
            Put(p.manhole, props, -12f, -12f);
            Put(p.manhole, props, 12f, 14f);
            Material puddle = Surface("Puddle", Hex("15141C"), 0.95f);
            foreach (Vector3 c in new[] { V(-3f, 1.8f, 11f), V(8.5f, 2.4f, -6.5f), V(-14f, 1.5f, 7f), V(14f, 2f, -16f) })
                Part(props, PrimitiveType.Cylinder, "Puddle", puddle, V(c.x, 0.003f, c.z), V(c.y, 0.003f, c.y * 0.7f), V(0f, c.x * 20f, 0f), false);
            Put(p.cone, props, 17f, -17f);
            Put(p.cone, props, 17.7f, -16.1f, 30f);
            Put(p.cone, props, 16.2f, -17.8f, 60f);
            Put(p.cone, props, -17.2f, 17.4f);
            Put(p.cone, props, -16.4f, 17.9f, 45f);
            Put(p.bin, props, -18.5f, -8f);
            Put(p.bin, props, 18.5f, 9f);
            Put(p.bin, props, 9f, 18.5f);

            // Outside: sidewalks, lamps, parked cars, a skyline of lit buildings (no tall buildings on the camera side).
            Transform outside = Group(z, "Outside").transform;
            Material sidewalk = Surface("Sidewalk", Hex("5E5A66"), 0.2f);
            Material curb = Surface("Curb", Hex("8A8694"), 0.3f);
            float w = hx * 2f + 8f;
            Box(outside, "SidewalkN", sidewalk, V(0f, 0.07f, hz + 2.5f), V(w, 0.14f, 3f), 0f, false);
            Box(outside, "SidewalkS", sidewalk, V(0f, 0.07f, -hz - 2.5f), V(w, 0.14f, 3f), 0f, false);
            Box(outside, "SidewalkW", sidewalk, V(-hx - 2.5f, 0.07f, 0f), V(3f, 0.14f, hz * 2f + 2f), 0f, false);
            Box(outside, "SidewalkE", sidewalk, V(hx + 2.5f, 0.07f, 0f), V(3f, 0.14f, hz * 2f + 2f), 0f, false);
            Box(outside, "CurbN", curb, V(0f, 0.09f, hz + 4f), V(w, 0.18f, 0.18f), 0f, false);
            Box(outside, "CurbS", curb, V(0f, 0.09f, -hz - 4f), V(w, 0.18f, 0.18f), 0f, false);
            Box(outside, "CurbW", curb, V(-hx - 4f, 0.09f, 0f), V(0.18f, 0.18f, w), 0f, false);
            Box(outside, "CurbE", curb, V(hx + 4f, 0.09f, 0f), V(0.18f, 0.18f, w), 0f, false);
            // Two-lane roads between the sidewalks (ends at 24 m) and the buildings (faces at 31 m).
            for (float t = -44f; t <= 44f; t += 4f)
            {
                Decal(outside, "Lane", yellow, t, hz + 8f, 2f, 0.16f);
                Decal(outside, "Lane", yellow, t, -hz - 8f, 2f, 0.16f);
                Decal(outside, "Lane", yellow, hx + 8f, t, 0.16f, 2f);
                Decal(outside, "Lane", yellow, -hx - 8f, t, 0.16f, 2f);
            }

            for (float t = -15f; t <= 15f; t += 10f)
            {
                Put(p.lamp, outside, t, hz + 3.2f, 180f);
                Put(p.lamp, outside, hx + 3.2f, t, -90f);
                Put(p.lamp, outside, -hx - 3.2f, t, 90f);
            }

            Put(p.cars[0], outside, -15f, -hz - 6f, 90f);
            Put(p.cars[1], outside, -2f, -hz - 6f, 90f);
            Put(p.cars[2], outside, 13f, -hz - 10f, -90f);
            Put(p.cars[1], outside, hx + 6f, -12f);
            Put(p.cars[2], outside, hx + 6f, 7f);
            Put(p.cars[0], outside, hx + 10f, 18f, 180f);
            Put(p.cars[2], outside, -hx - 6f, -18f, 180f);
            Put(p.cars[0], outside, -hx - 6f, 2f, 180f);
            Put(p.cars[1], outside, -hx - 10f, 14f);
            Put(p.cars[0], outside, -6f, hz + 6f, -90f);
            Put(p.cars[1], outside, 16f, hz + 10f, 90f);

            var rng = new System.Random(5);
            for (float x = -30f; x <= 30f; x += 10f)
                Put(p.buildings[rng.Next(2)], outside, x, 35f, rng.Next(4) * 90f);
            for (float x = -35f; x <= 45f; x += 10f)
                Put(p.tallBuildings[rng.Next(2)], outside, x, 46f, rng.Next(4) * 90f);
            for (float t = -30f; t <= 20f; t += 10f)
            {
                Put(p.buildings[rng.Next(2)], outside, 35f, t, rng.Next(4) * 90f);
                Put(p.buildings[rng.Next(2)], outside, -35f, t, rng.Next(4) * 90f);
                Put(p.tallBuildings[rng.Next(2)], outside, 46f, t + 5f, rng.Next(4) * 90f);
                Put(p.tallBuildings[rng.Next(2)], outside, -46f, t + 5f, rng.Next(4) * 90f);
            }

            Transform lights = Group(z, "Lights").transform;
            PointLight(lights, "AdGlow", V(-10f, 2f, 11f), Hex("FF4FC8"), 7f, 2.2f);
            PointLight(lights, "AdGlow", V(10f, 2f, -13f), Hex("FFB21F"), 7f, 2f);
            PointLight(lights, "AdGlow", V(-16f, 2f, -4f), Hex("FFB21F"), 7f, 2f);
            PointLight(lights, "AdGlow", V(16f, 2f, 4f), Hex("FF4FC8"), 7f, 2.2f);
            foreach (Vector2 c in new[] { V2(-6f, -6f), V2(6f, 6f), V2(6f, -15f), V2(-6f, 15f) })
                PointLight(lights, "ColumnGlow", V(c.x, 1.6f, c.y), Hex("38E8FF"), 4f, 1.3f);

            MarkStatic(marks.gameObject);
            MarkStatic(props.gameObject);
            MarkStatic(outside.gameObject);
            MarkStatic(z.Find("Floor").gameObject);
            MarkStatic(z.Find("OuterGround").gameObject);
            return zone;
        }

        static Vector2 V2(float x, float y) => new Vector2(x, y);

        static float Rand(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
