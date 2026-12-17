using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 用程式砌 UI 嘅小工具。全部座標以 1080×1920 設計空間、由左上角起計。
/// 唔用 EventSystem／Button：輸入由 GameApp 自己 hit-test，
/// 避免 Unity 新舊輸入系統切換時 UI 靜靜雞失效。
/// </summary>
public static class UIKit
{
    private static Sprite _circle;
    private static Font _font;

    public static Font Font
    {
        get
        {
            // 中文模式用圓體（jf open 粉圓 subset）
            if (Loc.IsZh)
            {
                var zh = Loc.ZhFont;
                if (zh != null) return zh;
            }
            if (_font == null)
            {
                // 圓潤粗體（Baloo 2，OFL 授權）—— 內建 Arial 太「文書」
                _font = Resources.Load<Font>("Fonts/Baloo2-Bold");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (_font == null) Debug.LogError("[UIKit] 搵唔到內建字型，UI 文字會空白");
            }
            return _font;
        }
    }

    public static Sprite Circle()
    {
        if (_circle != null) return _circle;

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float r = size * 0.5f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - r + 0.5f, dy = y - r + 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _circle;
    }

    public static RectTransform Place(Transform parent, float x, float y, float w, float h, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static Image Rect(Transform parent, float x, float y, float w, float h, Color color, string name)
    {
        var rt = Place(parent, x, y, w, h, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text Label(Transform parent, float x, float y, float w, float h,
                             string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        var rt = Place(parent, x, y, w, h, "Label");
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        t.color = color;
        t.text = text;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
