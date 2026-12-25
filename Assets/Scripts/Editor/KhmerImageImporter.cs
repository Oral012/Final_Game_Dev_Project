using UnityEditor;

// NEW EDITOR SCRIPT: keeps the Khmer text pictures sharp.
// Any picture put in Assets/Resources/KunKhmer is imported without compression (it would blur the thin
// Khmer letters) and, since 2026-12-25, with mipmaps so it shrinks smoothly to small text sizes.
public class KhmerImageImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/KunKhmer/"))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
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
