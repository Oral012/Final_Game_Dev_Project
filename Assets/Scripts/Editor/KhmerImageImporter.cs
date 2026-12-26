using UnityEditor;

// NEW EDITOR SCRIPT: keeps the Khmer text pictures sharp.
// Any picture put in Assets/Resources/KunKhmer is imported without compression (it would blur the thin
// Khmer letters) and, since 2026-12-25, with mipmaps so it shrinks smoothly to small text sizes.
// Changed (2026-12-26): the order maps in KunKhmer/order get their own settings, see below.
public class KhmerImageImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/KunKhmer/"))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
        // Added (2026-12-26): the order maps in KunKhmer/order are data, not pictures: the game reads their
        // pixels (red = which letter) to colour each typed letter gold, so they must stay exact and readable.
        if (assetPath.Replace('\\', '/').Contains("/Resources/KunKhmer/order/"))
        {
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = true;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.filterMode = UnityEngine.FilterMode.Point;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            return;
        }
        importer.textureType = TextureImporterType.Default;
        // Changed (2026-12-25): mipmaps on, so the big pictures shrink smoothly to small text sizes
        // (without them thin Khmer strokes break up and look jagged). Slight negative bias keeps them sharp.
        importer.mipmapEnabled = true;
        importer.filterMode = UnityEngine.FilterMode.Trilinear;
        importer.mipMapBias = -0.5f;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    }
}
