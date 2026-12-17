using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 《唐樓管理員》app 層（phase 0 骨架）。
/// 版面跟用戶提供嘅 UI 參考圖：
///   頂欄（第 N 晚 / 時鐘 / 安全度盾 / 時間條）→ 鐵閘場景 → 四個工具格 → 開閘·唔開兩個大掣
/// 玩法邏輯將放喺 Assets/Core（零引擎依賴，可 headless 測）。
/// </summary>
public class TongLauApp : MonoBehaviour
{
    public const float DesignW = 1080f;
    public const float DesignH = 1920f;

    Canvas _canvas;
    RectTransform _root;

    RectTransform _titleScreen, _nightScreen;
    RectTransform _scene;          // 鐵閘場景圖區
    Image _timeFill;
    Text _toast;

    // 版面（1080×1920）
    const float TopH = 84f;
    const float SceneY = 84f, SceneH = 1016f;
    const float ToolY = 1120f, ToolH = 222f, ToolW = 222f, ToolGap = 22f, ToolX0 = 63f;
    const float BtnY = 1392f, BtnH = 236f, BtnW = 492f, BtnLX = 40f, BtnRX = 548f;

    static readonly Color Ink = new Color(0.09f, 0.09f, 0.11f);
    static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);
    static readonly Color Blood = new Color(0.55f, 0.10f, 0.09f);
    static readonly Color Moss = new Color(0.20f, 0.42f, 0.24f);
    static readonly Color Amber = new Color(0.95f, 0.78f, 0.32f);

    void Start()
    {
        BuildCanvas();
        BuildTitle();
        BuildNightShell();
        ShowTitle();
    }

    // ---------- canvas ----------
    void BuildCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        _canvas = go.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(DesignW, DesignH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var rootGo = new GameObject("Root", typeof(RectTransform));
        _root = rootGo.GetComponent<RectTransform>();
        _root.SetParent(go.transform, false);
        _root.anchorMin = new Vector2(0.5f, 1f);
        _root.anchorMax = new Vector2(0.5f, 1f);
        _root.pivot = new Vector2(0.5f, 1f);
        _root.sizeDelta = new Vector2(DesignW, DesignH);
        _root.anchoredPosition = Vector2.zero;

        UIKit.Rect(_root, 0, 0, DesignW, DesignH, new Color(0.07f, 0.06f, 0.05f), "BG");
    }

    // ---------- 標題畫面 ----------
    void BuildTitle()
    {
        _titleScreen = UIKit.Place(_root, 0, 0, DesignW, DesignH, "TitleScreen");

        var lamp = UIKit.Rect(_titleScreen, 390, 330, 300, 300, new Color(0.95f, 0.80f, 0.42f, 0.16f), "Lamp");
        lamp.sprite = UIKit.Circle();

        UIKit.Label(_titleScreen, 0, 520, DesignW, 150, "唐樓管理員", 108, Paper).fontStyle = FontStyle.Bold;
        UIKit.Label(_titleScreen, 0, 690, DesignW, 60, "TONG LAU KEEPER", 34, new Color(0.72f, 0.66f, 0.55f));

        UIKit.Label(_titleScreen, 90, 830, DesignW - 180, 150,
            "油麻地忠安樓 · 夜更 11:00pm – 5:00am\n有人撳門鐘，你要決定：佢真係住喺度？", 36,
            new Color(0.80f, 0.76f, 0.68f)).fontStyle = FontStyle.Normal;

        var btn = UIKit.Rect(_titleScreen, 190, 1130, 700, 150, Paper, "StartBtn");
        btn.sprite = StyleKit.Round(36); btn.type = Image.Type.Sliced;
        UIKit.Label(btn.transform, 0, 0, 700, 150, "開 始 夜 更", 56, Ink).fontStyle = FontStyle.Bold;
        UIKit.Label(_titleScreen, 0, 1330, DesignW, 60, "v0.1 · 骨架階段", 30, new Color(0.45f, 0.42f, 0.38f));
    }

    // ---------- 夜更畫面 ----------
    void BuildNightShell()
    {
        _nightScreen = UIKit.Place(_root, 0, 0, DesignW, DesignH, "NightScreen");

        // 頂欄
        UIKit.Rect(_nightScreen, 0, 0, DesignW, TopH, new Color(0.06f, 0.06f, 0.07f), "TopBar");
        UIKit.Label(_nightScreen, 28, 0, 300, TopH, "第 1 晚", 42, Paper, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
        UIKit.Label(_nightScreen, 340, 0, 400, TopH, "01:23 AM", 44, Paper).fontStyle = FontStyle.Bold;

        // 安全度：3 個盾（暫時畫紅圈）
        for (int i = 0; i < 3; i++)
        {
            var sh = UIKit.Rect(_nightScreen, 700 + i * 50, 18, 48, 48, new Color(0.72f, 0.14f, 0.12f), "Shield" + i);
            sh.sprite = UIKit.Circle();
            UIKit.Label(sh.transform, 0, 0, 48, 48, "♥", 26, Paper);
        }

        // 時間條（由 11:00pm 到 5:00am）
        var barBg = UIKit.Rect(_nightScreen, 868, 30, 180, 26, new Color(0.22f, 0.21f, 0.20f), "TimeBar");
        barBg.sprite = StyleKit.Round(13); barBg.type = Image.Type.Sliced;
        _timeFill = UIKit.Rect(barBg.transform, 0, 0, 90, 26, Amber, "TimeFill");
        _timeFill.sprite = StyleKit.Round(13); _timeFill.type = Image.Type.Sliced;

        // 鐵閘場景
        _scene = UIKit.Place(_nightScreen, 0, SceneY, DesignW, SceneH, "Scene");
        var bg = UIKit.Rect(_scene, 0, 0, DesignW, SceneH, new Color(0.14f, 0.17f, 0.16f), "SceneBg");
        var bgSpr = LoadSprite("theme/bg_gate");
        if (bgSpr != null) { bg.sprite = bgSpr; bg.type = Image.Type.Simple; bg.color = Color.white; }
        // 訪客立繪（未接：之後跟 Core 換）
        var vis = UIKit.Rect(_scene, 430, 180, 430, 800, new Color(1f, 1f, 1f, 0f), "Visitor");
        var visSpr = LoadSprite("theme/visitor_test");
        if (visSpr != null) { vis.sprite = visSpr; vis.color = Color.white; vis.preserveAspect = true; }

        // 對白（浮喺場景底）
        var box = UIKit.Rect(_nightScreen, 40, 960, DesignW - 80, 120, new Color(0.05f, 0.05f, 0.06f, 0.72f), "DialogueBox");
        box.sprite = StyleKit.Round(24); box.type = Image.Type.Sliced;
        UIKit.Label(box.transform, 24, 0, DesignW - 128, 120, "「我係 5B 梁太，開門啦。」", 42, Paper, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;

        // 工具列：4 個格（跟參考圖：無文字，圖示為主）
        var tools = new[] { "登記簿", "守則", "手電筒", "對講機" };
        var keys = new[] { "theme/tool_book", "theme/tool_rules", "theme/tool_torch", "theme/tool_intercom" };
        for (int i = 0; i < tools.Length; i++)
        {
            float x = ToolX0 + i * (ToolW + ToolGap);
            var outer = UIKit.Rect(_nightScreen, x - 4, ToolY - 4, ToolW + 8, ToolH + 8, new Color(0.62f, 0.55f, 0.42f, 0.85f), "ToolBorder" + i);
            outer.sprite = StyleKit.Round(34); outer.type = Image.Type.Sliced;
            var cell = UIKit.Rect(_nightScreen, x, ToolY, ToolW, ToolH, new Color(0.15f, 0.13f, 0.11f), "Tool" + i);
            cell.sprite = StyleKit.Round(30); cell.type = Image.Type.Sliced;
            var icon = UIKit.Rect(cell.transform, 0, 0, ToolW, ToolH, Color.white, "Icon");
            var spr = LoadSprite(keys[i]);
            if (spr != null) { icon.sprite = spr; icon.preserveAspect = true; }
            else { icon.color = new Color(1f, 1f, 1f, 0f); UIKit.Label(cell.transform, 0, 0, ToolW, ToolH, tools[i], 34, new Color(0.85f, 0.80f, 0.70f)); }
        }

        // 兩個大掣（用用戶提供嘅按鈕美術；冇圖就退返色塊+文字）
        var open = UIKit.Rect(_nightScreen, BtnLX, BtnY, BtnW, BtnH, Color.white, "OpenBtn");
        var openSpr = LoadSprite("theme/btn_open");
        if (openSpr != null) { open.sprite = openSpr; open.preserveAspect = true; }
        else
        {
            open.color = Moss; open.sprite = StyleKit.Round(40); open.type = Image.Type.Sliced;
            UIKit.Label(open.transform, 0, 0, BtnW, BtnH, "開 閘", 96, Paper).fontStyle = FontStyle.Bold;
        }

        var deny = UIKit.Rect(_nightScreen, BtnRX, BtnY, BtnW, BtnH, Color.white, "DenyBtn");
        var denySpr = LoadSprite("theme/btn_deny");
        if (denySpr != null) { deny.sprite = denySpr; deny.preserveAspect = true; }
        else
        {
            deny.color = Blood; deny.sprite = StyleKit.Round(40); deny.type = Image.Type.Sliced;
            UIKit.Label(deny.transform, 0, 0, BtnW, BtnH, "唔 開", 96, Paper).fontStyle = FontStyle.Bold;
        }

        _toast = UIKit.Label(_nightScreen, 0, 1700, DesignW, 70, "", 38, Amber);
    }

    static Sprite LoadSprite(string resPath)
    {
        var tex = Resources.Load<Texture2D>(resPath);
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }

    void ShowTitle()
    {
        _titleScreen.gameObject.SetActive(true);
        _nightScreen.gameObject.SetActive(false);
    }

    void ShowNight()
    {
        _titleScreen.gameObject.SetActive(false);
        _nightScreen.gameObject.SetActive(true);
    }

    // ---------- 輸入（hit-test，唔用 EventSystem） ----------
    void Update()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 w = cam.ScreenToWorldPoint(Input.mousePosition);
        // 轉去 1080×1920 設計座標（左上角計）
        float sx = (w.x - _root.position.x) / _root.localScale.x + DesignW * 0.5f;
        float sy = DesignH * 0.5f - (w.y - _root.position.y) / _root.localScale.y;
        Tap(sx, sy);
    }

    void Tap(float x, float y)
    {
        if (_titleScreen.gameObject.activeSelf)
        {
            if (x >= 190 && x <= 890 && y >= 1130 && y <= 1280) ShowNight();
            return;
        }

        if (y >= BtnY && y <= BtnY + BtnH)
        {
            if (x >= BtnLX && x <= BtnLX + BtnW) { Toast("（骨架）開閘 · 之後接 Core 判定"); AdvanceClock(); }
            else if (x >= BtnRX && x <= BtnRX + BtnW) { Toast("（骨架）唔開 · 之後接 Core 判定"); AdvanceClock(); }
        }
    }

    void AdvanceClock()
    {
        if (_timeFill == null) return;
        float w = _timeFill.rectTransform.sizeDelta.x + 180f / 12f;   // 6 小時 ÷ 12 個訪客
        _timeFill.rectTransform.sizeDelta = new Vector2(Mathf.Min(180f, w), _timeFill.rectTransform.sizeDelta.y);
    }

    void Toast(string msg)
    {
        if (_toast != null) _toast.text = msg;
    }
}
