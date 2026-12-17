using UnityEditor;
using UnityEngine;

/// <summary>Assets/Resources/theme/ 貼圖匯入：唔好 rescale 成 POT（會拉長圖）。</summary>
public class UiTextureImporter : AssetPostprocessor
{
    private const string Root = "Assets/Resources/theme/";

    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(Root)) return;

        var ti = (TextureImporter)assetImporter;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = true;
        ti.filterMode = FilterMode.Trilinear;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 1024;
    }
}
