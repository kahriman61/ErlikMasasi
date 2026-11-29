using UnityEditor;
using UnityEngine;

namespace ErlikMasasi.EditorTools
{
    /// <summary>Resources/Art altındaki her PNG'yi keskin pikselli, sıkıştırmasız içe aktarır (Zar Hanı ile aynı).</summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/Resources/Art/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.maxTextureSize = 4096;
        }
    }
}
