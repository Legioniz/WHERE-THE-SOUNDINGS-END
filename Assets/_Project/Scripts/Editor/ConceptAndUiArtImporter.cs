using UnityEditor;
using UnityEngine;

namespace WhereTheSoundingsEnd.Editor
{
    /// <summary>
    /// Automatically applies crisp UI/reference import settings to PNG art placed under
    /// Assets/_Project/Art/ConceptAndUI/ and Assets/_Project/Resources/Art/.
    /// </summary>
    public sealed class ConceptAndUiArtImporter : AssetPostprocessor
    {
        private const string ConceptFolder = "Assets/_Project/Art/ConceptAndUI/";
        private const string RuntimeFolder = "Assets/_Project/Resources/Art/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            bool isConceptArt = assetPath.StartsWith(ConceptFolder);
            bool isRuntimeUiArt = assetPath.StartsWith(RuntimeFolder);
            if (!isConceptArt && !isRuntimeUiArt) return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = isRuntimeUiArt ? 1024 : 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
