using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Slopocalypse.EditorTools
{
    /// <summary>Art helpers: imported textures/sprites, textured and glowing materials, icons, post-processing.</summary>
    public static partial class SlopocalypseBuilder
    {
        const string VolumeProfilePath = "Assets/Settings/GameVolumeProfile.asset";

        // ------------------------------------------------------------------ Imported art

        /// <summary>Imports new PNGs and makes sure every file under Assets/Art has the expected import settings.</summary>
        static void EnsureArtImported()
        {
            AssetDatabase.Refresh();
            if (!AssetDatabase.IsValidFolder(SlopocalypseArtImporter.ArtDir)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SlopocalypseArtImporter.ArtDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && SlopocalypseArtImporter.Configure(ti, path))
                    ti.SaveAndReimport();
            }
        }

        static Texture2D ArtTexture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(SlopocalypseArtImporter.TextureDir + "/" + name + ".png");

        static Sprite UISprite(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(SlopocalypseArtImporter.UIDir + "/" + name + ".png");

        /// <summary>
        /// Gives every weapon/item definition without an icon the sprite named like its asset file
        /// (Assets/Art/Icons/Weapons/Pistolet.png for Data/Weapons/Pistolet.asset), and every character its portrait
        /// (Icons/Characters). Icons set by hand are kept.
        /// </summary>
        public static void AssignIcons()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { DataDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                WeaponDefinition d = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
                if (d == null || d.icon != null) continue;
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(SlopocalypseArtImporter.IconDir + "/Weapons/" + Path.GetFileNameWithoutExtension(path) + ".png");
                if (d.icon != null) { EditorUtility.SetDirty(d); count++; }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { DataDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ItemDefinition d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null || d.icon != null) continue;
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(SlopocalypseArtImporter.IconDir + "/Items/" + Path.GetFileNameWithoutExtension(path) + ".png");
                if (d.icon != null) { EditorUtility.SetDirty(d); count++; }
            }
            count += AssignCharacterIcons();
            if (count > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("[Slopocalypse] Assigned " + count + " icons.");
            }
        }

        // ------------------------------------------------------------------ Materials

        static Material LitMaterial(string name, out bool isNew)
        {
            string path = MaterialDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            isNew = m == null;
            if (isNew)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                m = new Material(shader);
            }
            return m;
        }

        static Material SaveMaterial(string name, Material m, bool isNew)
        {
            if (isNew) AssetDatabase.CreateAsset(m, MaterialDir + "/" + name + ".mat");
            else EditorUtility.SetDirty(m);
            mats[name] = m;
            return m;
        }

        /// <summary>URP Lit material with a tiled texture (and optional emission map), created once per name.</summary>
        static Material TexMat(string name, string texture, Color tint, Vector2 tiling, float smoothness = 0.2f,
            string emissionTexture = null, Color emission = default, float metallic = 0f)
        {
            if (mats.TryGetValue(name, out Material cached)) return cached;
            Material m = LitMaterial(name, out bool isNew);
            if (!isNew && !overwrite)
            {
                mats[name] = m;
                return m;
            }

            Texture2D tex = ArtTexture(texture);
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling);
            }
            if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", tex);
                m.SetTextureScale("_MainTex", tiling);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emissionTexture != null || emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                if (emissionTexture != null) m.SetTexture("_EmissionMap", ArtTexture(emissionTexture));
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", null);
                m.SetColor("_EmissionColor", Color.black);
            }
            return SaveMaterial(name, m, isNew);
        }

        /// <summary>Glowing (HDR emissive) material: picked up by bloom.</summary>
        static Material Glow(string name, Color color, float intensity)
        {
            if (mats.TryGetValue(name, out Material cached)) return cached;
            Material m = LitMaterial(name, out bool isNew);
            if (!isNew && !overwrite)
            {
                mats[name] = m;
                return m;
            }
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", 0.6f);
            m.SetTexture("_BaseMap", null);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return SaveMaterial(name, m, isNew);
        }

        /// <summary>Plain URP Lit material with explicit smoothness/metallic.</summary>
        static Material Surface(string name, Color color, float smoothness, float metallic = 0f)
        {
            if (mats.TryGetValue(name, out Material cached)) return cached;
            Material m = LitMaterial(name, out bool isNew);
            if (!isNew && !overwrite)
            {
                mats[name] = m;
                return m;
            }
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetTexture("_BaseMap", null);
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            return SaveMaterial(name, m, isNew);
        }

        // ------------------------------------------------------------------ Post-processing

        /// <summary>Bloom (makes neons and screens glow), neutral tonemapping, a little contrast and a vignette.</summary>
        static VolumeProfile BuildVolumeProfile()
        {
            VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (p != null && !overwrite) return p;
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, VolumeProfilePath);
            }
            else
            {
                foreach (VolumeComponent c in p.components)
                    if (c != null) Object.DestroyImmediate(c, true);
                p.components.Clear();
            }

            T Add<T>() where T : VolumeComponent
            {
                T c = p.Add<T>(true);
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, p);
                return c;
            }

            Bloom bloom = Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);

            Tonemapping tonemapping = Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.Neutral);

            ColorAdjustments color = Add<ColorAdjustments>();
            color.postExposure.Override(0.2f);
            color.contrast.Override(14f);
            color.saturation.Override(14f);

            Vignette vignette = Add<Vignette>();
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.06f, 0.02f, 0.1f));

            EditorUtility.SetDirty(p);
            return p;
        }

        static void AddGlobalVolume(VolumeProfile profile)
        {
            GameObject go = new GameObject("Global Volume");
            Volume v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1f;
            v.sharedProfile = profile;
        }

        static void EnablePostProcessing(Camera cam)
        {
            UniversalAdditionalCameraData data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
        }
    }
}
