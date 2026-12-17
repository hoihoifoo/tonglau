using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 《唐樓管理員》app 層（phase 0 骨架）。
/// 版面跟用戶提供嘅 UI 參考圖（1080×1920）：
///   頂欄 0–100（第 N 晚 / 時鐘 / 安全度盾 / 時間條）
///   場景 100–1310（背景 hall → 訪客 → 綠色鐵閘 → 木枱面 counter）
///   木枱面以下（1310–1920）係深木底：四個工具格 1340–1585、兩個大掣 1620–1870
/// 玩法邏輯將放喺 Assets/Core（零引擎依賴，可 headless 測）。
/// </summary>
public class TongLauApp : MonoBehaviour
{
    public const float DesignW = 1080f;
    public const float DesignH = 1920f;

    Canvas _canvas;
    RectTransform _root;

    RectTransform _titleScreen, _nightScreen;
    RectTransform _scene;          // 鐵閘場景區（有 RectMask2D）
    Image _timeFill;
    Text _toast;
    Text _dialogue;

    // 版面（1080×1920）
    const float TopH = 100f;
    const float SceneY = 100f, SceneH = 1210f;
    const float SceneImgH = 1440f, SceneImgCrop = 0f;     // 背景 3:4 拉到 1080 闊 = 1440 高，裁走上面 110
    const float CounterY = 1110f, CounterH = 200f;
    const float PanelY = 1310f;
    const float ToolY = 1340f, ToolH = 245f, ToolW = 245f, ToolGap = 20f, ToolX0 = 20f;
    const float BtnY = 1620f, BtnH = 250f, BtnW = 480f, BtnLX = 30f, BtnRX = 540f;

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

        UIKit.Rect(_root, 0, 0, DesignW, DesignH, new Color(0.06f, 0.05f, 0.04f), "BG");
    }

    // ---------- 標題畫面 ----------
    void BuildTitle()
    {
        _titleScreen = UIKit.Place(_root, 0, 0, DesignW, DesignH, "TitleScreen");

        var hall = UIKit.Rect(_titleScreen, 0, 0, DesignW, DesignH, Color.white, "TitleBg");
        var hallSpr = LoadSprite("theme/bg_gate");
        if (hallSpr != null) { hall.sprite = hallSpr; hall.color = new Color(0.55f, 0.55f, 0.55f); }
        else hall.color = new Color(0.07f, 0.06f, 0.05f);

        var veil = UIKit.Rect(_titleScreen, 0, 0, DesignW, DesignH, new Color(0.03f, 0.03f, 0.04f, 0.58f), "Veil");

        UIKit.Label(_titleScreen, 0, 470, DesignW, 160, "唐樓管理員", 116, Paper).fontStyle = FontStyle.Bold;
        UIKit.Label(_titleScreen, 0, 650, DesignW, 60, "TONG LAU KEEPER", 34, new Color(0.78f, 0.72f, 0.60f));

        UIKit.Label(_titleScreen, 80, 800, DesignW - 160, 150,
            "油麻地忠安樓 · 夜更 11:00pm – 5:00am\n有人撳門鐘，你要決定：佢真係住喺度？", 36,
            new Color(0.86f, 0.82f, 0.74f));

        var btn = UIKit.Rect(_titleScreen, 150, 1130, 780, 260, Color.white, "StartBtn");
        var btnSpr = LoadSprite("theme/btn_open");
        if (btnSpr != null) { btn.sprite = btnSpr; btn.preserveAspect = true; }
        else { btn.color = Paper; btn.sprite = StyleKit.Round(36); btn.type = Image.Type.Sliced; }
        UIKit.Label(_titleScreen, 150, 1180, 780, 90, "開 始 夜 更", 62, Paper).fontStyle = FontStyle.Bold;
        UIKit.Label(_titleScreen, 0, 1440, DesignW, 60, "v0.4 · 骨架階段", 30, new Color(0.62f, 0.58f, 0.50f));
    }

    // ---------- 夜更畫面 ----------
    void BuildNightShell()
    {
        _nightScreen = UIKit.Place(_root, 0, 0, DesignW, DesignH, "NightScreen");

        // 場景（先建，因為要喺頂欄下面）
        _scene = UIKit.Place(_nightScreen, 0, SceneY, DesignW, SceneH, "Scene");
        _scene.gameObject.AddComponent<RectMask2D>();      // 背景 1440 高，要裁

        // 1) 走廊背景
        var bg = UIKit.Rect(_scene, 0, -SceneImgCrop, DesignW, SceneImgH, new Color(0.12f, 0.14f, 0.13f), "SceneBg");
        var bgSpr = LoadSprite("theme/bg_gate");
        if (bgSpr != null) { bg.sprite = bgSpr; bg.color = Color.white; }

        // 2) 訪客立繪（喺鐵閘後面）
        var vis = UIKit.Rect(_scene, 400, 240, 420, 1000, new Color(1f, 1f, 1f, 0f), "Visitor");
        var visSpr = LoadSprite("theme/visitor_test");
        if (visSpr != null) { vis.sprite = visSpr; vis.color = Color.white; vis.preserveAspect = true; }

        // 3) 綠色鐵閘（喺訪客前面）
        var gate = UIKit.Rect(_scene, 0, -SceneImgCrop, DesignW, SceneImgH, Color.white, "Gate");
        var gateSpr = LoadSprite("theme/gate");
        if (gateSpr != null) { gate.sprite = gateSpr; gate.color = Color.white; }
        else gate.color = new Color(1f, 1f, 1f, 0f);

        // 4) 木枱面（counter，壓喺場景底部）
        var counter = UIKit.Rect(_nightScreen, 0, CounterY, DesignW, CounterH, Color.white, "Counter");
        var cSpr = LoadSprite("theme/counter");
        if (cSpr != null) { counter.sprite = cSpr; counter.color = Color.white; counter.preserveAspect = false; }
        else counter.color = new Color(0.20f, 0.13f, 0.08f);

        // 木枱面以下：深木底（用同一塊木紋壓暗）
        var panel = UIKit.Rect(_nightScreen, 0, PanelY, DesignW, DesignH - PanelY, Color.white, "WoodPanel");
        if (cSpr != null) { panel.sprite = cSpr; panel.color = new Color(0.42f, 0.36f, 0.30f); }

        // 對白（浮喺場景底部、枱面上方）
        var box = UIKit.Rect(_nightScreen, 40, 960, DesignW - 80, 110, new Color(0.04f, 0.04f, 0.05f, 0.62f), "DialogueBox");
        box.sprite = StyleKit.Round(22); box.type = Image.Type.Sliced;
        _dialogue = UIKit.Label(box.transform, 26, 0, DesignW - 132, 110, "「我係 5B 梁太，開門啦。」", 42, Paper, TextAnchor.MiddleLeft);
        _dialogue.fontStyle = FontStyle.Bold;

        // 頂欄（放最後，蓋住場景頂）
        UIKit.Rect(_nightScreen, 0, 0, DesignW, TopH, new Color(0.04f, 0.04f, 0.05f, 0.94f), "TopBar");
        UIKit.Label(_nightScreen, 28, 0, 300, TopH, "第 1 晚", 44, Paper, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
        UIKit.Label(_nightScreen, 340, 0, 400, TopH, "01:23 AM", 46, Paper).fontStyle = FontStyle.Bold;

        for (int i = 0; i < 3; i++)
        {
            var sh = UIKit.Rect(_nightScreen, 700 + i * 50, 24, 50, 50, new Color(0.72f, 0.14f, 0.12f), "Shield" + i);
            sh.sprite = UIKit.Circle();
            UIKit.Label(sh.transform, 0, 0, 50, 50, "♥", 26, Paper);
        }

        var barBg = UIKit.Rect(_nightScreen, 868, 36, 180, 26, new Color(0.22f, 0.21f, 0.20f), "TimeBar");
        barBg.sprite = StyleKit.Round(13); barBg.type = Image.Type.Sliced;
        _timeFill = UIKit.Rect(barBg.transform, 0, 0, 90, 26, Amber, "TimeFill");
        _timeFill.sprite = StyleKit.Round(13); _timeFill.type = Image.Type.Sliced;

        // 工具列：4 個格
        var tools = new[] { "登記簿", "守則", "手電筒", "對講機" };
        var keys = new[] { "theme/tool_book", "theme/tool_rules", "theme/tool_torch", "theme/tool_intercom" };
        for (int i = 0; i < tools.Length; i++)
        {
            float x = ToolX0 + i * (ToolW + ToolGap);
            var outer = UIKit.Rect(_nightScreen, x - 2, ToolY - 2, ToolW + 4, ToolH + 4, new Color(0.50f, 0.44f, 0.34f, 0.9f), "ToolBorder" + i);
            outer.sprite = StyleKit.Round(36); outer.type = Image.Type.Sliced;
            var cell = UIKit.Rect(_nightScreen, x, ToolY, ToolW, ToolH, new Color(0.13f, 0.11f, 0.09f), "Tool" + i);
            cell.sprite = StyleKit.Round(32); cell.type = Image.Type.Sliced;
            var icon = UIKit.Rect(cell.transform, 8, 8, ToolW - 16, ToolH - 16, Color.white, "Icon");
            var spr = LoadSprite(keys[i]);
            if (spr != null) { icon.sprite = spr; icon.preserveAspect = true; }
            else { icon.color = new Color(1f, 1f, 1f, 0f); UIKit.Label(cell.transform, 0, 0, ToolW, ToolH, tools[i], 34, new Color(0.85f, 0.80f, 0.70f)); }
        }

        // 兩個大掣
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

        _toast = UIKit.Label(_nightScreen, 0, 1875, DesignW, 45, "", 30, Amber);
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
        float sx = (w.x - _root.position.x) / _root.localScale.x + DesignW * 0.5f;
        float sy = DesignH * 0.5f - (w.y - _root.position.y) / _root.localScale.y;
        Tap(sx, sy);
    }

    void Tap(float x, float y)
    {
        if (_titleScreen.gameObject.activeSelf)
        {
            if (y >= 1100 && y <= 1440) ShowNight();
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
        float w = _timeFill.rectTransform.sizeDelta.x + 180f / 12f;
        _timeFill.rectTransform.sizeDelta = new Vector2(Mathf.Min(180f, w), _timeFill.rectTransform.sizeDelta.y);
    }

    void Toast(string msg)
    {
        if (_toast != null) _toast.text = msg;
    }
}
