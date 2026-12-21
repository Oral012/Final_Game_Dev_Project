using UnityEditor;

// NEW EDITOR SCRIPT: keeps the Khmer text pictures sharp.
// Any picture put in Assets/Resources/KunKhmer is imported without compression or mipmaps,
// otherwise Unity would blur the thin Khmer letters.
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
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    }
}
