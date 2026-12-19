using UnityEditor;
using UnityEngine;

/// <summary>Assets/Resources/theme/ 貼圖匯入：唔好 rescale 成 POT（會拉長圖）。</summary>
public class UiTextureImporter : AssetPostprocessor
{
    private const string Root = "Assets/Resources/theme/";

    // 改咗設定要 force reimport
    public override uint GetVersion() { return 2; }

    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(Root)) return;

        var ti = (TextureImporter)assetImporter;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = true;
        ti.filterMode = FilterMode.Trilinear;
        ti.alphaIsTransparency = true;
        if (assetPath.Replace('\\', '/').Contains("/theme/catposes/"))
        {
            // 貓太郎 13 個姿勢：壓縮，唔好令 WebGL 包大 30MB
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 1024;
            return;
        }
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;
    }
}
