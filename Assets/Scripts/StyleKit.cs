using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 休閒遊戲 UI 風格：厚白邊圓角、柔和陰影、暖色填充。
/// 圓角用程式生成 9-slice sprite，唔使外部圖。
/// </summary>
public static class StyleKit
{
    private static readonly Dictionary<int, Sprite> _round = new Dictionary<int, Sprite>();

    /// <summary>白色圓角 9-slice（用 Image.color 上色）。</summary>
    public static Sprite Round(int radius)
    {
        radius = Mathf.Max(2, radius);
        if (_round.TryGetValue(radius, out Sprite cached)) return cached;

        const int pad = 8;
        int size = radius * 2 + pad * 2;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var px = new Color32[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float dy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f)
                                         + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
                float d = Mathf.Min(Mathf.Max(dx, dy), 0f) + outside - radius;
                float a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply();

        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f,
                               0, SpriteMeshType.FullRect,
                               new Vector4(radius, radius, radius, radius));
        _round[radius] = sp;
        return sp;
    }

    public static Image Block(Transform parent, float x, float y, float w, float h,
                              Color color, int radius, string name)
    {
        var rt = UIKit.Place(parent, x, y, w, h, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Round(radius);
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>
    /// 標準卡：柔和陰影 + 白色厚邊 + 內填色。
    /// 回傳最外層 RectTransform，子物件請加落呢個。
    /// </summary>
    public static RectTransform Card(Transform parent, float x, float y, float w, float h,
                                     Color fill, int radius = 44, int border = 8,
                                     bool shadow = true, Color? borderColor = null,
                                     float shadowAlpha = 0.18f)
    {
        if (shadow)
            Block(parent, x + 5, y + 11, w, h,
                  new Color(0.35f, 0.22f, 0.08f, shadowAlpha), radius, "Shadow");

        var outer = Block(parent, x, y, w, h, borderColor ?? Color.white, radius, "Border");
        Block(outer.transform, border, border, w - border * 2f, h - border * 2f,
              fill, Mathf.Max(4, radius - border), "Fill");

        return outer.rectTransform;
    }

    /// <summary>圓形按鈕（例如金幣旁邊嘅「+」）。</summary>
    public static RectTransform CircleButton(Transform parent, float x, float y, float d,
                                             Color fill, string glyph, int fontSize, Color glyphColor)
    {
        var outer = Block(parent, x, y, d, d, Color.white, Mathf.RoundToInt(d * 0.5f), "CircleBtn");
        var inner = Block(outer.transform, 6, 6, d - 12, d - 12, fill, Mathf.RoundToInt((d - 12) * 0.5f), "Inner");
        UIKit.Label(inner.transform, 0, 0, d - 12, d - 12, glyph, fontSize, glyphColor);
        return outer.rectTransform;
    }
}
