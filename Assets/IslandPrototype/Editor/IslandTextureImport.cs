using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn
{
    public sealed class IslandTextureImport : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/IslandPrototype";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "/", StringComparison.Ordinal) ||
                !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            bool environmentData = assetPath.StartsWith(Folder + "/Environment/", StringComparison.Ordinal) &&
                (assetPath.EndsWith("/WaterMask.png", StringComparison.Ordinal) ||
                 assetPath.EndsWith("/ForegroundMask.png", StringComparison.Ordinal) ||
                 assetPath.EndsWith("/ShoreData.png", StringComparison.Ordinal) ||
                 assetPath.EndsWith("/WaveDetail.png", StringComparison.Ordinal));
            if (environmentData)
            {
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
            }
            importer.alphaIsTransparency = !environmentData &&
                !assetPath.EndsWith("/Island.png", StringComparison.Ordinal);

            // Old projects may have applied an explicit PC override to this texture.
            const string platform = "Standalone";
            if (importer.GetPlatformTextureSettings(platform).overridden)
                importer.ClearPlatformTextureSettings(platform);
        }

        [MenuItem("Dragon Island/Nhập lại texture Đảo 1 (giữ chất lượng gốc)")]
        public static void Reimport()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { Folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            foreach (string path in paths)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            int mismatched = 0;
            foreach (string path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (importer == null || texture == null)
                {
                    mismatched++;
                    continue;
                }
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                if (texture.width == width && texture.height == height &&
                    importer.textureCompression == TextureImporterCompression.Uncompressed &&
                    texture.mipmapCount == 1)
                    continue;

                mismatched++;
                Debug.LogWarning($"Texture Đảo 1: {path} · nguồn {width} × {height} · nhập {texture.width} × {texture.height} · {texture.format}");
            }

            if (paths.Length > 0 && mismatched == 0)
                Debug.Log($"Đảo 1: đã kiểm tra {paths.Length} texture. Giữ kích thước gốc, tắt nén và mipmap.");
            else
                Debug.LogWarning($"Đảo 1: {mismatched} / {paths.Length} texture cần kiểm tra, hoặc thư mục chưa có ảnh.");
        }
    }
}
