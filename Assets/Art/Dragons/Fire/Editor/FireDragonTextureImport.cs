using System;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon.Editor
{
    /// <summary>
    /// Enforces deterministic, lossless texture import settings for FIRE-RIG-001 modular parts
    /// following game-asset-pipeline standards (no compression banding, no mipmap blur, clean alpha).
    /// </summary>
    public sealed class FireDragonTextureImport : AssetPostprocessor
    {
        const string TextureRoot = "Assets/Art/Dragons/Fire/Textures/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TextureRoot, StringComparison.Ordinal) ||
                !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;

            const string platform = "Standalone";
            if (importer.GetPlatformTextureSettings(platform).overridden)
                importer.ClearPlatformTextureSettings(platform);
        }
    }
}
