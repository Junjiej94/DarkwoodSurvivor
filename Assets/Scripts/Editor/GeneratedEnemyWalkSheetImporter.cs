using System;
using UnityEditor;
using UnityEngine;

public class GeneratedEnemyWalkSheetImporter : AssetPostprocessor
{
    const string Root = "Assets/Scripts/Resources/Enemy";
    const string CaveArtRoot = "Assets/Sprites/cave_";

    void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        if (assetPath.StartsWith(CaveArtRoot, StringComparison.Ordinal))
        {
            // Runtime attack scaling measures the opaque cave idle bounds.
            importer.isReadable = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
        if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.isReadable = true;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.wrapMode = TextureWrapMode.Clamp;
    }
}
