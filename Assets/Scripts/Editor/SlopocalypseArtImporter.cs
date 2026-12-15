using UnityEditor;
using UnityEngine;

namespace Slopocalypse.EditorTools
{
    /// <summary>
    /// Import settings for the art under Assets/Art: icons and UI images become sprites,
    /// arena textures are tiled with mipmaps. Applied on first import only, so later manual tweaks are kept
    /// (the builder re-applies them through <see cref="Configure"/> when a setting is missing).
    /// </summary>
    public class SlopocalypseArtImporter : AssetPostprocessor
    {
        public const string ArtDir = "Assets/Art";
        public const string IconDir = ArtDir + "/Icons";
        public const string UIDir = ArtDir + "/UI";
        public const string TextureDir = ArtDir + "/Textures";
        public const string ModelDir = ArtDir + "/Models";

        /// <summary>Border (px) of the 9-sliced rounded panel.</summary>
        const float PanelBorder = 24f;

        void OnPreprocessTexture()
        {
            if (!assetImporter.importSettingsMissing) return;
            Configure((TextureImporter)assetImporter, assetPath);
        }

        /// <summary>Generated OBJ models: static meshes only, real-world scale, materials named after the MTL entries.</summary>
        void OnPreprocessModel()
        {
            if (!assetImporter.importSettingsMissing) return;
            if (!assetPath.Replace('\\', '/').StartsWith(ModelDir + "/")) return;
            ModelImporter mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.isReadable = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.None;
            mi.addCollider = false;
        }

        /// <summary>Applies the expected settings. Returns true if something changed (the asset must be reimported).</summary>
        public static bool Configure(TextureImporter ti, string path)
        {
            path = path.Replace('\\', '/');
            bool sprite = path.StartsWith(IconDir + "/") || path.StartsWith(UIDir + "/");
            bool texture = path.StartsWith(TextureDir + "/");
            if (!sprite && !texture) return false;

            bool changed = false;
            void Set<T>(T current, T wanted, System.Action<T> apply)
            {
                if (Equals(current, wanted)) return;
                apply(wanted);
                changed = true;
            }

            if (sprite)
            {
                Set(ti.textureType, TextureImporterType.Sprite, v => ti.textureType = v);
                Set(ti.spriteImportMode, SpriteImportMode.Single, v => ti.spriteImportMode = v);
                Set(ti.alphaIsTransparency, true, v => ti.alphaIsTransparency = v);
                Set(ti.mipmapEnabled, false, v => ti.mipmapEnabled = v);
                Set(ti.wrapMode, TextureWrapMode.Clamp, v => ti.wrapMode = v);
                Set(ti.maxTextureSize, 256, v => ti.maxTextureSize = v);
                Set(ti.textureCompression, TextureImporterCompression.CompressedHQ, v => ti.textureCompression = v);
                Vector4 border = path.EndsWith("/RoundedPanel.png") ? Vector4.one * PanelBorder : Vector4.zero;
                Set(ti.spriteBorder, border, v => ti.spriteBorder = v);
            }
            else
            {
                Set(ti.textureType, TextureImporterType.Default, v => ti.textureType = v);
                Set(ti.mipmapEnabled, true, v => ti.mipmapEnabled = v);
                Set(ti.sRGBTexture, true, v => ti.sRGBTexture = v);
                bool clamp = System.IO.Path.GetFileName(path).StartsWith("Ad_");
                Set(ti.wrapMode, clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, v => ti.wrapMode = v);
                Set(ti.filterMode, FilterMode.Trilinear, v => ti.filterMode = v);
                Set(ti.anisoLevel, 8, v => ti.anisoLevel = v);
                Set(ti.maxTextureSize, 512, v => ti.maxTextureSize = v);
                Set(ti.textureCompression, TextureImporterCompression.CompressedHQ, v => ti.textureCompression = v);
            }
            return changed;
        }
    }
}
