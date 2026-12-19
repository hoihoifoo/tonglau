using System.Collections.Generic;
using System.Text;
using TongLau.Core;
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
    RectTransform _startBtn, _openBtn, _denyBtn;
    static Sprite LoadSpriteDummy;

    // 第 1 晚 Core 狀態
    NightState _ns;
    Text _nightLabel, _clockLabel, _visitorLabel;
    readonly List<Image> _shields = new List<Image>();
    readonly List<Image> _toolTiles = new List<Image>();
    readonly List<RectTransform> _toolRects = new List<RectTransform>();
    RectTransform _panelOverlay, _reportOverlay, _reportBack, _reportNext;
    RectTransform _panelVp, _panelContent, _panelX, _reportVp, _reportContent, _reportX;
    RectTransform _vp, _scrollContent;
    RectTransform _rainRoot;
    int _endingMode;   // 0 = 夜更報告，1 = 失守，2 = 完
    float _react;      // 反應句倒數（秒）
    float _idle;       // 訪客出現後過咗幾耐（催促用）
    float _urgeAfter;  // 撳鐘句讀完 + 5 秒先出催
    bool _urged;
    int _storyIdx;
    Image _sceneBg;
    Image _visImg;
    Image _catImg;
    Image _nameBg;
    Image _nameEdge;
    float _catHold;
    RectTransform _introOverlay;
    Text _introPlayHint;
    AudioSource _voice;
    int _voiceToken;
    bool _muted;
    RectTransform _muteBtn;
    Image _muteBar;
    Text _muteLabel;
    readonly List<Text> _introLines = new List<Text>();
    int _introTaps;
    float _contentH, _scrollY, _viewH, _pressScroll;
    Vector2 _pressLocal;
    bool _press;
    bool _panelOpen;

    // 版面（1080 闊；實際高度跟機種，Expand 下 ≥1920）
    float _H = DesignH;                 // 畫布實際高（19.5:9 會去到 2340）
    const float TopH = 100f;
    const float SceneY = 100f;
    float _sceneH = 1210f;
    float _counterY = 1110f;
    const float CounterH = 200f;
    float _panelY = 1310f;
    float _toolY = 1340f, _btnY = 1620f, _toastY = 1875f;
    const float ToolH = 245f, ToolW = 245f, ToolGap = 20f, ToolX0 = 20f;
    const float BtnH = 250f, BtnW = 480f, BtnLX = 30f, BtnRX = 540f;

    static readonly Color Ink = new Color(0.09f, 0.09f, 0.11f);
    static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);
    static readonly Color Blood = new Color(0.55f, 0.10f, 0.09f);
    static readonly Color Moss = new Color(0.20f, 0.42f, 0.24f);
    static readonly Color Amber = new Color(0.95f, 0.78f, 0.32f);

    void Start()
    {
        // 本作繁體中文為主：一定要先轉 ZH，否則 UIKit.Font 會用 Baloo2（冇中文），
        // 編輯器有 OS font fallback 睇唔出，WebGL 就會全部中文變空白。
        Loc.Current = Lang.ZH;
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
        MeasureHeight();
        _root.sizeDelta = new Vector2(DesignW, _H);
        _root.anchoredPosition = Vector2.zero;

        UIKit.Rect(_root, 0, 0, DesignW, _H, new Color(0.06f, 0.05f, 0.04f), "BG");
    }

    /// <summary>量實際畫布高（Expand 模式：1080 闊，高跟螢幕比例）。TL_H 環境變數可覆寫（截圖測 19.5:9 用）。</summary>
    void MeasureHeight()
    {
        float env;
        if (float.TryParse(System.Environment.GetEnvironmentVariable("TL_H"), out env) && env > 0f)
        {
            _H = env;
        }
        else
        {
            float aspect = Screen.height / (float)Mathf.Max(1, Screen.width);
            _H = Mathf.Max(DesignH, DesignW * aspect);
        }

        // 底部三件（大掣／工具列／枱面）由畫布底計，1920 高時同原本數值一樣
        _btnY = _H - 50f - BtnH;
        _toolY = _btnY - 20f - ToolH;
        _counterY = _toolY - 30f - CounterH;
        _panelY = _counterY + CounterH;
        _sceneH = _panelY - SceneY;
        _toastY = _H - 45f;
    }

    // ---------- 標題畫面 ----------
    /// <summary>旋轉容器：以 (cx, cy) 為中心（由左上角計），轉 angle 度（正 = 逆時針）。</summary>
    RectTransform RotBox(Transform parent, float cx, float cy, float w, float h, float angle)
    {
        var rt = UIKit.Place(parent, 0, 0, w, h, "Rot");
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(cx, -cy);
        rt.localEulerAngles = new Vector3(0f, 0f, angle);
        return rt;
    }

    static void DashedLine(Transform t, float x, float y, float w, Color c)
    {
        for (float dx = 0; dx < w; dx += 26f)
            UIKit.Rect(t, x + dx, y, Mathf.Min(14f, w - dx), 3f, c, "Dash");
    }

    // ---------- 標題畫面：招聘街招（跟 mockup title.html） ----------
    void BuildTitle()
    {
        _titleScreen = UIKit.Place(_root, 0, 0, DesignW, _H, "TitleScreen");

        // 背景：後巷暗圖（title_bg）+ 暗罩
        var bg = UIKit.Rect(_titleScreen, 0, 0, DesignW, _H, new Color(0.05f, 0.06f, 0.07f), "TitleBg");
        var bgSpr = LoadSprite("theme/title_bg");
        if (bgSpr != null)
        {
            bg.sprite = bgSpr;
            bg.color = new Color(0.80f, 0.80f, 0.82f);
        }
        UIKit.Rect(_titleScreen, 0, 0, DesignW, _H * 0.45f, new Color(0f, 0f, 0f, 0.18f), "VeilTop");
        UIKit.Rect(_titleScreen, 0, _H * 0.45f, DesignW, _H * 0.55f, new Color(0f, 0f, 0f, 0.42f), "VeilBot");

        var inkDark = new Color(0.122f, 0.094f, 0.071f);   // #1f1812
        var red = new Color(0.639f, 0.149f, 0.114f);       // #a3261d
        var org = new Color(0.357f, 0.290f, 0.212f);       // #5b4a36
        var paper = new Color(0.929f, 0.894f, 0.776f);     // #efe4c6 → #dccb9f 平均

        // 整體垂直置中：內容高 ~1700
        float blockH = 1700f;
        float top = Mathf.Max(60f, (_H - blockH) * 0.5f);

        // 街招（轉 1.6°）
        const float pw = 940f;
        float cx = DesignW * 0.5f, cy = top + 660f;
        var ad = RotBox(_titleScreen, cx, cy, pw, 1320f, 1.6f);

        // 紙（紙身 + 撕紙邊條）
        UIKit.Rect(ad, 0, 0, pw, 1110f, new Color(0.914f, 0.871f, 0.741f), "AdPaper");
        UIKit.Rect(ad, 0, 1110f, pw, 3f, new Color(0.45f, 0.33f, 0.18f, 0.35f), "AdTearLine");

        // 膠紙（左上、右上）
        var tapeCol = new Color(0.902f, 0.863f, 0.706f, 0.55f);
        var t1 = UIKit.Rect(ad, 0, 0, 210f, 64f, tapeCol, "TapeL");
        t1.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        t1.rectTransform.anchoredPosition = new Vector2(40f, -48f);
        t1.rectTransform.localEulerAngles = new Vector3(0f, 0f, 38f);
        var t2 = UIKit.Rect(ad, 0, 0, 210f, 64f, tapeCol, "TapeR");
        t2.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        t2.rectTransform.anchoredPosition = new Vector2(pw - 40f, -48f);
        t2.rectTransform.localEulerAngles = new Vector3(0f, 0f, -38f);

        // 法團名
        UIKit.Label(ad, 60, 46, pw - 120, 46, "油麻地忠安樓業主立案法團", 36, org);
        UIKit.Rect(ad, 60, 104, pw - 120, 2, new Color(0.235f, 0.157f, 0.078f, 0.4f), "OrgRule");

        // 誠聘（紅、明體大字）
        var hire = UIKit.Label(ad, 0, 136, pw, 190, "誠 聘", 170, red, TextAnchor.MiddleCenter);
        hire.font = PanelUi.Serif; hire.fontStyle = FontStyle.Bold;

        // 急聘圓印（雙圈）
        var stamp = RotBox(ad, pw - 140f, 210f, 170f, 170f, -14f);
        var s1 = UIKit.Rect(stamp, 0, 0, 170, 170, red, "StampOuter"); s1.sprite = UIKit.Circle();
        var s2 = UIKit.Rect(stamp, 6, 6, 158, 158, new Color(0.914f, 0.871f, 0.741f), "StampHole"); s2.sprite = UIKit.Circle();
        var s3 = UIKit.Rect(stamp, 12, 12, 146, 146, red, "StampInner"); s3.sprite = UIKit.Circle();
        var s4 = UIKit.Rect(stamp, 18, 18, 134, 134, new Color(0.914f, 0.871f, 0.741f), "StampHole2"); s4.sprite = UIKit.Circle();
        var st = UIKit.Label(stamp, 0, 0, 170, 170, "急聘", 56, red, TextAnchor.MiddleCenter);
        st.font = PanelUi.Serif; st.fontStyle = FontStyle.Bold;

        // 唐樓管理員
        var job = UIKit.Label(ad, 0, 330, pw, 150, "唐樓管理員", 118, inkDark, TextAnchor.MiddleCenter);
        job.font = PanelUi.Serif; job.fontStyle = FontStyle.Bold;

        // 夜更　一名（框）
        float cw = 300f;
        var countBox = UIKit.Rect(ad, (pw - cw) * 0.5f, 496, cw, 74, new Color(0, 0, 0, 0), "CountBox");
        var cb = UIKit.Rect(countBox.transform, 0, 0, cw, 74, inkDark, "CB");
        cb.sprite = StyleKit.Round(6); cb.type = Image.Type.Sliced;
        var cbIn = UIKit.Rect(countBox.transform, 3, 3, cw - 6, 68, new Color(0.914f, 0.871f, 0.741f), "CBIn");
        cbIn.sprite = StyleKit.Round(4); cbIn.type = Image.Type.Sliced;
        UIKit.Label(countBox.transform, 0, 0, cw, 74, "夜更　一名", 40, inkDark).fontStyle = FontStyle.Bold;

        // 表格
        float ty = 606f;
        UIKit.Rect(ad, 56, ty, pw - 112, 4, inkDark, "TblTop");
        string[,] rows = {
            { "時間", "11:00pm – 5:00am，即日上班" },
            { "職責", "有人撳門鐘，你決定開唔開" },
            { "要求", "膽大心細，記性好，<color=#a3261d><b>唔好問點解</b></color>" },
            { "待遇", "日薪現金，包宵夜" },
        };
        for (int i = 0; i < 4; i++)
        {
            float ry = ty + 14 + i * 96f;
            var dt = UIKit.Label(ad, 60, ry, 130, 84, rows[i, 0], 42, red, TextAnchor.MiddleLeft);
            dt.font = PanelUi.Serif; dt.fontStyle = FontStyle.Bold;
            var dd = UIKit.Label(ad, 200, ry, pw - 270, 84, rows[i, 1], 42, inkDark, TextAnchor.MiddleLeft);
            dd.supportRichText = true;
            if (i < 3) DashedLine(ad, 60, ry + 90, pw - 120, new Color(0.235f, 0.157f, 0.078f, 0.35f));
        }
        UIKit.Rect(ad, 56, ty + 4 * 96f + 2, pw - 112, 4, inkDark, "TblBottom");

        // 註
        var note = UIKit.Label(ad, 0, ty + 4 * 96f + 26, pw, 54,
            "前任看更忠伯已離職，<color=#a3261d><b>原因不明</b></color>。", 36, new Color(0.42f, 0.298f, 0.212f));
        note.supportRichText = true;

        // 撕紙邊（7 條，其中 2 條被撕短）
        float stripY = 1113f, sw = pw / 7f;
        bool[] torn = { false, true, false, false, true, false, false };
        for (int i = 0; i < 7; i++)
        {
            float h = torn[i] ? 54f : 210f;
            var sp = UIKit.Rect(ad, i * sw, stripY, sw - 2f, h, new Color(0.871f, 0.812f, 0.647f), "Strip" + i);
            UIKit.Rect(ad, i * sw + sw - 2f, stripY, 2f, 210f, new Color(0.235f, 0.157f, 0.078f, 0.25f), "StripDiv" + i);
            if (!torn[i])
            {
                var vt = UIKit.Label(sp.transform, 0, 14, sw - 2f, 180, "管\n理\n處\n\n急", 30, new Color(0.227f, 0.176f, 0.125f), TextAnchor.UpperCenter);
                vt.lineSpacing = 0.95f;
            }
        }

        // 應徵上班（綠掣）
        float by = top + 1380f;
        var btn = UIKit.Rect(_titleScreen, 70, by, 940, 220, new Color(0.20f, 0.38f, 0.26f), "StartBtn");
        _startBtn = btn.rectTransform;
        btn.sprite = StyleKit.Round(24); btn.type = Image.Type.Sliced;
        var shadow = UIKit.Rect(_titleScreen, 70, by + 14, 940, 220, new Color(0.05f, 0.10f, 0.07f, 0.9f), "BtnShadow");
        shadow.sprite = StyleKit.Round(24); shadow.type = Image.Type.Sliced;
        shadow.transform.SetSiblingIndex(btn.transform.GetSiblingIndex());
        var bl = UIKit.Label(btn.transform, 0, 24, 940, 110, "應 徵 上 班", 74, new Color(0.953f, 0.914f, 0.800f), TextAnchor.MiddleCenter);
        bl.font = PanelUi.Serif; bl.fontStyle = FontStyle.Bold;
        UIKit.Label(btn.transform, 0, 136, 940, 50, "開始第 1 晚夜更", 34, new Color(0.953f, 0.914f, 0.800f, 0.78f), TextAnchor.MiddleCenter);

        UIKit.Label(_titleScreen, 0, by + 250, DesignW, 50, "v" + Application.version + " · 測試版", 28, new Color(0.94f, 0.90f, 0.80f, 0.55f));
    }

    // ---------- 夜更畫面 ----------
    void BuildNightShell()
    {
        _nightScreen = UIKit.Place(_root, 0, 0, DesignW, DesignH, "NightScreen");

        // 場景（先建，因為要喺頂欄下面）
        _scene = UIKit.Place(_nightScreen, 0, SceneY, DesignW, _sceneH, "Scene");
        _scene.gameObject.AddComponent<RectMask2D>();      // 背景係 cover 裁切

        // 背景圖 cover 場景區（3:4 圖；唔夠闊就用 1080 闊、上下裁）
        float imgH = _sceneH, imgW = imgH * 0.75f;
        if (imgW < DesignW) { imgW = DesignW; imgH = imgW / 0.75f; }
        float imgX = (DesignW - imgW) * 0.5f;

        // 1) 走廊背景
        var bg = UIKit.Rect(_scene, imgX, 0, imgW, imgH, new Color(0.12f, 0.14f, 0.13f), "SceneBg");
        _sceneBg = bg;
        var bgSpr = LoadSprite("theme/bg_gate");
        if (bgSpr != null) { bg.sprite = bgSpr; bg.color = Color.white; }

        // 2) 訪客立繪（喺鐵閘後面）；906×1735 直幅，按場景高比例放、企喺走廊中間
        float vk = _sceneH / 1210f;
        float vh = 1015f * vk, vw = vh * 906f / 1735f;
        var vis = UIKit.Rect(_scene, (DesignW - vw) * 0.5f, 222f * vk, vw, vh, new Color(1f, 1f, 1f, 0f), "Visitor");
        vis.preserveAspect = true;
        _visImg = vis;

        // 3) 綠色鐵閘（喺訪客前面）
        var gateSpr = LoadSprite("theme/gate");
        var gate = UIKit.Rect(_scene, imgX, 0, imgW, imgH, Color.white, "Gate");
        if (gateSpr != null)
        {
            // 鐵閘圖同背景闊高比唔一定一樣：按鐵閘自己比例、水平置中（唔好拉闊）
            float gAspect = gateSpr.rect.width / gateSpr.rect.height;
            float gW = imgH * gAspect;
            gate.rectTransform.sizeDelta = new Vector2(gW, imgH);
            gate.rectTransform.anchoredPosition = new Vector2((DesignW - gW) * 0.5f, 0f);
            gate.sprite = gateSpr; gate.color = Color.white;
        }
        else gate.color = new Color(1f, 1f, 1f, 0f);

        // 3.5) 落雨 overlay（第 2 晚先開）
        _rainRoot = UIKit.Place(_scene, 0, 0, DesignW, _sceneH, "Rain");
        UIKit.Rect(_rainRoot, 0, 0, DesignW, _sceneH, new Color(0.05f, 0.08f, 0.12f, 0.22f), "RainTint");
        var rng = new System.Random(7);
        for (int i = 0; i < 110; i++)
        {
            float rx = (float)rng.NextDouble() * DesignW;
            float ry = (float)rng.NextDouble() * _sceneH;
            float len = 60f + (float)rng.NextDouble() * 110f;
            var drop = UIKit.Rect(_rainRoot, rx, ry, 3f, len, new Color(0.78f, 0.85f, 0.92f, 0.18f), "Drop");
            drop.rectTransform.localEulerAngles = new Vector3(0f, 0f, -12f);
        }
        _rainRoot.gameObject.SetActive(false);

        // 4) 木枱面（新圖：枱＋暖水壺＋電話＋簿夾一齊；白底已轉透明）
        var cSpr = LoadSprite("theme/counter");
        float cH = DesignW * (cSpr != null ? cSpr.rect.height / cSpr.rect.width : 0.4234f);
        var counter = UIKit.Rect(_nightScreen, 0, _counterY + CounterH - cH, DesignW, cH, Color.white, "Counter");
        if (cSpr != null) { counter.sprite = cSpr; counter.color = Color.white; }
        else counter.color = new Color(0.20f, 0.13f, 0.08f);

        // 貓太郎坐喺枱面（茶壺同電話之間）；座標跟 counter.png 1280 闊
        var catSpr = LoadSprite("theme/cat_taro");
        if (catSpr != null)
        {
            float kk = DesignW / 1280f;
            // 大 50%（253×312 → 380×468），底邊基準放大；再向下移 100% 身高（312）
            // 再大 5%（456×562 → 479×590）＋向下移 10% 身高（底邊 586 → 645）
            var cat = UIKit.Rect(counter.transform, 91f * kk, 55f * kk, 479f * kk, 590f * kk, Color.white, "CounterCat");
            cat.sprite = catSpr;
            cat.preserveAspect = true;
            cat.color = new Color(0.95f, 0.93f, 0.88f, 1f);
            _catImg = cat;
        }

        // 木枱面以下：深木底（用同一塊木紋壓暗）
        var panel = UIKit.Rect(_nightScreen, 0, _panelY, DesignW, _H - _panelY, new Color(0.10f, 0.07f, 0.05f), "WoodPanel");
        var wSpr = LoadSprite("theme/wood_dark");
        if (wSpr != null) { panel.sprite = wSpr; panel.color = new Color(0.55f, 0.50f, 0.45f); }

        // 對白框（跟 mockup：枱面右邊、深色圓角、金邊、名牌疊喺左上）
        const float dlgX = 408f, dlgW = 636f, dlgH = 206f;
        float dlgY = _counterY - dlgH - 2f;
        var dlgEdge = UIKit.Rect(_nightScreen, dlgX - 3, dlgY - 3, dlgW + 6, dlgH + 6, new Color(0.62f, 0.46f, 0.22f, 0.55f), "DlgEdge");
        dlgEdge.sprite = StyleKit.Round(28); dlgEdge.type = Image.Type.Sliced;
        var box = UIKit.Rect(_nightScreen, dlgX, dlgY, dlgW, dlgH, new Color(0.055f, 0.045f, 0.04f, 0.96f), "DialogueBox");
        box.sprite = StyleKit.Round(26); box.type = Image.Type.Sliced;
        _dialogue = UIKit.Label(box.transform, 30, 16, dlgW - 60, dlgH - 32, "", 44, new Color(0.97f, 0.95f, 0.90f), TextAnchor.MiddleLeft);
        _dialogue.fontStyle = FontStyle.Bold;
        _dialogue.horizontalOverflow = HorizontalWrapMode.Wrap;
        _dialogue.verticalOverflow = VerticalWrapMode.Overflow;
        _dialogue.lineSpacing = 1.16f;

        // 名牌：疊喺對白框左上角
        var pillEdge = UIKit.Rect(_nightScreen, dlgX + 14, dlgY - 42, 320, 68, new Color(0.72f, 0.55f, 0.28f), "NameEdge");
        pillEdge.sprite = StyleKit.Round(34); pillEdge.type = Image.Type.Sliced;
        _nameBg = UIKit.Rect(pillEdge.transform, 3, 3, 314, 62, new Color(0.09f, 0.075f, 0.06f, 0.98f), "NameBg");
        _nameBg.sprite = StyleKit.Round(31); _nameBg.type = Image.Type.Sliced;
        _visitorLabel = UIKit.Label(_nameBg.transform, 0, 0, 314, 62, "", 38, new Color(0.95f, 0.72f, 0.30f), TextAnchor.MiddleCenter);
        _visitorLabel.fontStyle = FontStyle.Bold;
        _nameEdge = pillEdge;

        // 頂欄（放最後，蓋住場景頂）
        UIKit.Rect(_nightScreen, 0, 0, DesignW, TopH, new Color(0.04f, 0.04f, 0.05f, 0.94f), "TopBar");
        _nightLabel = UIKit.Label(_nightScreen, 28, 0, 300, TopH, "第 1 晚", 44, Paper, TextAnchor.MiddleLeft);
        _nightLabel.fontStyle = FontStyle.Bold;
        _clockLabel = UIKit.Label(_nightScreen, 340, 0, 400, TopH, "11:00pm", 46, Paper);
        _clockLabel.fontStyle = FontStyle.Bold;

        for (int i = 0; i < 3; i++)
        {
            var sh = UIKit.Rect(_nightScreen, 700 + i * 50, 24, 50, 50, new Color(0.72f, 0.14f, 0.12f), "Shield" + i);
            sh.sprite = UIKit.Circle();
            _shields.Add(sh);
            UIKit.Label(sh.transform, 0, 0, 50, 50, "♥", 26, Paper);
        }

        var barBg = UIKit.Rect(_nightScreen, 868, 36, 180, 26, new Color(0.22f, 0.21f, 0.20f), "TimeBar");
        barBg.sprite = StyleKit.Round(13); barBg.type = Image.Type.Sliced;
        _timeFill = UIKit.Rect(barBg.transform, 0, 0, 90, 26, Amber, "TimeFill");
        _timeFill.sprite = StyleKit.Round(13); _timeFill.type = Image.Type.Sliced;

        // 靜音掣（頂欄下面、右上角）
        var mb = UIKit.Rect(_nightScreen, DesignW - 112, TopH + 18, 88, 88, new Color(0.04f, 0.04f, 0.05f, 0.72f), "MuteBtn");
        mb.sprite = UIKit.Circle();
        _muteBtn = mb.rectTransform;
        _muteLabel = UIKit.Label(mb.transform, 0, 0, 88, 88, "聲", 40, new Color(0.92f, 0.88f, 0.78f), TextAnchor.MiddleCenter);
        _muteLabel.fontStyle = FontStyle.Bold;
        var mbar = UIKit.Rect(mb.transform, 0, 0, 72, 8, new Color(0.78f, 0.22f, 0.18f), "MuteBar");
        mbar.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        mbar.rectTransform.anchoredPosition = new Vector2(44f, -44f);
        mbar.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
        _muteBar = mbar;

        // 工具列：4 個格（新圖已包含金棕邊框＋深色底，整格就用晒張圖；冇圖才畫框）
        var tools = new[] { "登記簿", "守則", "手電筒", "對講機" };
        var keys = new[] { "theme/tool_book", "theme/tool_rules", "theme/tool_torch", "theme/tool_intercom" };
        for (int i = 0; i < tools.Length; i++)
        {
            float x = ToolX0 + i * (ToolW + ToolGap);
            var spr = LoadSprite(keys[i]);
            if (spr != null)
            {
                var tile = UIKit.Rect(_nightScreen, x, _toolY, ToolW, ToolH, Color.white, "Tool" + i);
                tile.sprite = spr;
                tile.preserveAspect = true;
                _toolTiles.Add(tile);
                _toolRects.Add(tile.rectTransform);
                continue;
            }
            var outer = UIKit.Rect(_nightScreen, x - 2, _toolY - 2, ToolW + 4, ToolH + 4, new Color(0.50f, 0.44f, 0.34f, 0.9f), "ToolBorder" + i);
            outer.sprite = StyleKit.Round(36); outer.type = Image.Type.Sliced;
            var cell = UIKit.Rect(_nightScreen, x, _toolY, ToolW, ToolH, new Color(0.13f, 0.11f, 0.09f), "Tool" + i);
            cell.sprite = StyleKit.Round(32); cell.type = Image.Type.Sliced;
            _toolTiles.Add(cell);
            _toolRects.Add(cell.rectTransform);
            UIKit.Label(cell.transform, 0, 0, ToolW, ToolH, tools[i], 34, new Color(0.85f, 0.80f, 0.70f));
        }

        // 兩個大掣
        var open = UIKit.Rect(_nightScreen, BtnLX, _btnY, BtnW, BtnH, Color.white, "OpenBtn");
        _openBtn = open.rectTransform;
        var openSpr = LoadSprite("theme/btn_open");
        if (openSpr != null) { open.sprite = openSpr; open.preserveAspect = true; }
        else
        {
            open.color = Moss; open.sprite = StyleKit.Round(40); open.type = Image.Type.Sliced;
            UIKit.Label(open.transform, 0, 0, BtnW, BtnH, "開 閘", 96, Paper).fontStyle = FontStyle.Bold;
        }

        var deny = UIKit.Rect(_nightScreen, BtnRX, _btnY, BtnW, BtnH, Color.white, "DenyBtn");
        _denyBtn = deny.rectTransform;
        var denySpr = LoadSprite("theme/btn_deny");
        if (denySpr != null) { deny.sprite = denySpr; deny.preserveAspect = true; }
        else
        {
            deny.color = Blood; deny.sprite = StyleKit.Round(40); deny.type = Image.Type.Sliced;
            UIKit.Label(deny.transform, 0, 0, BtnW, BtnH, "唔 開", 96, Paper).fontStyle = FontStyle.Bold;
        }

        _toast = UIKit.Label(_nightScreen, 0, _toastY, DesignW, 45, "", 30, Amber);

        BuildPanels();
        BuildIntro();
        _voice = gameObject.AddComponent<AudioSource>();
        _voice.playOnAwake = false;
        _voice.loop = false;
        _voice.volume = 0.95f;
        _voice.spatialBlend = 0f;
        _muted = PlayerPrefs.GetInt("tl_muted", 0) == 1;
        AudioListener.volume = _muted ? 0f : 1f;
        // WebGL 解碼係 async：唔預先 load，第一次撳可能冇聲（尤其 intro_12）
        var allClips = Resources.LoadAll<AudioClip>("Audio");
        for (int i = 0; i < allClips.Length; i++) allClips[i].LoadAudioData();
        ApplyMute();
    }

    // ---------- 面板（登記簿／守則）同夜更報告：可上下捲動 + 右上角 ✕ ----------
    RectTransform MakeOverlay(string name, float dim, out RectTransform vp, out RectTransform content, out RectTransform closeX)
    {
        var overlay = UIKit.Place(_nightScreen, 0, 0, DesignW, _H, name);
        UIKit.Rect(overlay, 0, 0, DesignW, _H, new Color(0.03f, 0.04f, 0.035f, dim), "Dim");

        vp = UIKit.Place(overlay, 0, 122, DesignW, _H - 186, "Viewport");
        vp.gameObject.AddComponent<RectMask2D>();
        content = UIKit.Place(vp, 0, 0, DesignW, 100f, "ScrollContent");

        // 關閉掣：放喺紙張右上角「入面」；✕ 用兩條斜線畫（唔靠字型，保證見到）
        var ink = new Color(0.169f, 0.129f, 0.094f);
        var x = UIKit.Rect(overlay, DesignW - 56 - 46 - 92, 122 + 14, 92, 92, new Color(0.953f, 0.914f, 0.800f), "CloseX");
        x.sprite = UIKit.Circle();
        var ring = UIKit.Rect(x.transform, 0, 0, 92, 92, new Color(0.235f, 0.157f, 0.078f, 0.45f), "CloseXEdge");
        ring.sprite = UIKit.Circle();
        var hole = UIKit.Rect(x.transform, 3, 3, 86, 86, new Color(0.953f, 0.914f, 0.800f), "CloseXFill");
        hole.sprite = UIKit.Circle();
        for (int k = 0; k < 2; k++)
        {
            var bar = UIKit.Rect(x.transform, 0, 0, 52, 9, ink, "XBar" + k);
            bar.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bar.rectTransform.anchoredPosition = new Vector2(46f, -46f);
            bar.rectTransform.localEulerAngles = new Vector3(0f, 0f, k == 0 ? 45f : -45f);
        }
        closeX = x.rectTransform;

        overlay.gameObject.SetActive(false);
        return overlay;
    }

    void BuildPanels()
    {
        _panelOverlay = MakeOverlay("PanelOverlay", 0.62f, out _panelVp, out _panelContent, out _panelX);
        _reportOverlay = MakeOverlay("ReportOverlay", 0.72f, out _reportVp, out _reportContent, out _reportX);
    }

    /// <summary>開場：忠伯登場（第一次撳「應徵上班」先出）。</summary>
    void BuildIntro()
    {
        var ov = UIKit.Place(_root, 0, 0, DesignW, _H, "IntroOverlay");
        _introOverlay = ov;
        UIKit.Rect(ov, 0, 0, DesignW, _H, new Color(0.03f, 0.04f, 0.04f, 0.95f), "IntroBg");

        var spr = LoadSprite("visitors/zhongbo");
        float ih = _H * 0.60f, iw = ih * 906f / 1735f;
        var img = UIKit.Rect(ov, (DesignW - iw) * 0.5f, _H * 0.06f, iw, ih,
            spr != null ? new Color(0.60f, 0.64f, 0.70f, 1f) : new Color(0, 0, 0, 0), "ZhongImg");
        if (spr != null) { img.sprite = spr; img.preserveAspect = true; }

        float ty = _H * 0.06f + ih + 30f;
        var ink = new Color(0.86f, 0.84f, 0.76f);
        var l1 = UIKit.Label(ov, 60, ty, DesignW - 120, 66, "「你係新嚟嘅看更？」", 46, ink, TextAnchor.MiddleCenter);
        l1.font = PanelUi.Kai;
        var l2 = UIKit.Label(ov, 60, ty + 70, DesignW - 120, 66, "「我係忠伯。以前守呢度。」", 46, ink, TextAnchor.MiddleCenter);
        l2.font = PanelUi.Kai;
        var l3 = UIKit.Label(ov, 60, ty + 160, DesignW - 120, 74, "「記住——唔好開錯門。」", 54, new Color(0.75f, 0.22f, 0.18f), TextAnchor.MiddleCenter);
        l3.font = PanelUi.Kai;
        _introLines.Clear();
        _introLines.Add(l1); _introLines.Add(l2); _introLines.Add(l3);
        l2.gameObject.SetActive(false);
        l3.gameObject.SetActive(false);
        _introPlayHint = UIKit.Label(ov, 0, _H - 150, DesignW, 50, "撳一下 · 開始第 1 晚", 30, new Color(0.86f, 0.84f, 0.76f, 0.5f), TextAnchor.MiddleCenter);

        ov.gameObject.SetActive(false);
    }

    /// <summary>貓太郎姿勢（01 正面、02 側面、04 拍掌、05 揮手、09 歡呼、10 驚慌、11 沮喪、12 思考）。</summary>
    void CatPose(int n, float hold = 0f)
    {
        if (_catImg == null) return;
        var spr = LoadSprite("theme/catposes/c" + n.ToString("00"));
        if (spr != null) _catImg.sprite = spr;
        if (hold > 0f) _catHold = Time.unscaledTime + hold;
    }

    static readonly int[] CatIdleCycle = { 1, 2, 12, 1, 2, 1, 12, 2, 1, 2 };

    void CatIdle(int idx)
    {
        if (Time.unscaledTime < _catHold) return;
        CatPose(CatIdleCycle[Mathf.Abs(idx) % CatIdleCycle.Length]);
    }

    void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var c = parent.GetChild(i);
            if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject);
        }
    }

    void BeginScroll(RectTransform vp, RectTransform content, float contentH)
    {
        _vp = vp; _scrollContent = content;
        _contentH = contentH;
        _viewH = vp.sizeDelta.y;
        _scrollY = 0f;
        _press = false;
        content.anchoredPosition = Vector2.zero;
    }

    void SetScroll(float v)
    {
        float max = Mathf.Max(0f, _contentH - _viewH);
        _scrollY = Mathf.Clamp(v, 0f, max);
        if (_scrollContent != null) _scrollContent.anchoredPosition = new Vector2(0f, _scrollY);
    }

    /// <summary>名牌文字 + 按字數自動拉闊（跟 mockup 金色膠囊）。</summary>
    void SetNameTag(string txt)
    {
        if (_visitorLabel == null) return;
        _visitorLabel.text = txt;
        float w = Mathf.Clamp(_visitorLabel.preferredWidth + 52f, 150f, 420f);
        float x = 422f;
        if (_nameEdge != null) _nameEdge.rectTransform.anchoredPosition = new Vector2(x, _nameEdge.rectTransform.anchoredPosition.y);
        if (_nameEdge != null) _nameEdge.rectTransform.sizeDelta = new Vector2(w + 6f, 68f);
        if (_nameBg != null) _nameBg.rectTransform.sizeDelta = new Vector2(w, 62f);
        if (_visitorLabel != null) _visitorLabel.rectTransform.sizeDelta = new Vector2(w, 62f);
    }

    void ClosePanels()
    {
        _panelOpen = false;
        _press = false;
        if (_panelOverlay != null) _panelOverlay.gameObject.SetActive(false);
        if (_reportOverlay != null) _reportOverlay.gameObject.SetActive(false);
    }

    // ---------- Core 接駁 ----------
    int _nightNum = 1;

    void StartNight(int n)
    {
        _nightNum = n;
        var ta = Resources.Load<TextAsset>("night" + n);
        if (ta == null) { Toast("仲未有第 " + n + " 晚"); return; }
        var data = JsonUtility.FromJson<NightData>(ta.text);
        _ns = new NightState(data);
        _panelOpen = false;
        if (_panelOverlay != null) _panelOverlay.gameObject.SetActive(false);
        if (_reportOverlay != null) _reportOverlay.gameObject.SetActive(false);
        // 第 2 晚背景圖已經落緊雨，唔使再用 overlay 雨線（保持 false）
        if (_rainRoot != null) _rainRoot.gameObject.SetActive(false);
        CatPose(5, 1.7f);          // 夜晚開始：揮手招呼
        if (_sceneBg != null)
        {
            // 每晩背景：1 = 乾、2 = 落雨、3 = 霧（之後嘅晚預設用乾版）
            string bgName = n == 2 ? "theme/bg_rain" : (n == 3 ? "theme/bg_fog" : "theme/bg_gate");
            var spr = LoadSprite(bgName);
            if (spr == null) spr = LoadSprite("theme/bg_gate");
            if (spr != null) _sceneBg.sprite = spr;
        }
        RefreshNight();
    }

    void RefreshNight()
    {
        if (_ns == null) return;
        _nightLabel.text = "第 " + _ns.Data.night + " 晚";

        for (int i = 0; i < _shields.Count; i++)
            _shields[i].color = i < _ns.Safety ? new Color(0.72f, 0.14f, 0.12f) : new Color(0.24f, 0.23f, 0.24f);

        // 工具解鎖：登記簿、守則 第 1 晚；手電筒 第 2 晚；對講機 第 3 晚；用完就灰
        for (int i = 0; i < _toolTiles.Count; i++)
        {
            bool ok = i < 2 || (i == 2 && _ns.TorchUnlocked && _ns.TorchUses > 0)
                             || (i == 3 && _ns.IntercomUnlocked && _ns.IntercomUses > 0);
            _toolTiles[i].color = ok ? Color.white : new Color(1f, 1f, 1f, 0.25f);
        }

        var v = _ns.Current;
        if (v == null)
        {
            _dialogue.text = "";
            _visitorLabel.text = "";
            _timeFill.rectTransform.sizeDelta = new Vector2(180f, 26f);
            if (_visImg != null) { _visImg.enabled = false; }
            StopVoice();
            ShowReport();
            return;
        }

        _idle = 0f;
        _urged = false;

        // 劇情（忠伯）：冇開閘／唔開掣，撳畫面逐句讀
        if (v.story)
        {
            _storyIdx = 0;
            if (Time.unscaledTime >= _catHold) CatPose(2);      // 忠伯出現：側面望住閘
            _clockLabel.text = v.hour;
            SetNameTag("忠伯");
            _dialogue.text = v.storyLines[0];
            if (_openBtn != null) _openBtn.gameObject.SetActive(false);
            if (_denyBtn != null) _denyBtn.gameObject.SetActive(false);
            StopVoice();
            return;
        }
        if (_openBtn != null) _openBtn.gameObject.SetActive(true);
        if (_denyBtn != null) _denyBtn.gameObject.SetActive(true);

        _clockLabel.text = v.hour;
        _dialogue.text = v.line;
        SetNameTag(string.IsNullOrEmpty(v.unit) ? v.name : v.name + " · " + v.unit);

        if (_visImg != null)
        {
            var vspr = string.IsNullOrEmpty(v.art) ? null : LoadSprite("visitors/" + v.art);
            _visImg.sprite = vspr;
            _visImg.enabled = vspr != null;
            // 夜晚壓暗少少，等佢融入街燈
            _visImg.color = new Color(0.74f, 0.78f, 0.84f, 1f);
        }

        PlayVoice("n" + _ns.Data.night + "_" + _ns.Index);
        // 撳鐘句讀完之後再等 5 秒先出催（唔係一出現就計 8 秒）
        float lineLen = 0f;
        var lc = Resources.Load<AudioClip>("Audio/n" + _ns.Data.night + "_" + _ns.Index);
        if (lc != null && lc.length > 0f) lineLen = lc.length;
        _urgeAfter = Time.unscaledTime + lineLen + 5f;
        CatIdle(_ns.Index);
        _timeFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(18f, 180f * v.progress), 26f);
    }

    void OpenPanel(int which)
    {
        _panelOpen = true;
        ClearChildren(_panelContent);
        float h = which == 0
            ? PanelUi.BuildRegister(_panelContent, _ns.Data)
            : PanelUi.BuildRules(_panelContent, _ns.Data);
        _panelContent.sizeDelta = new Vector2(DesignW, h);
        BeginScroll(_panelVp, _panelContent, h);
        _panelOverlay.gameObject.SetActive(true);
    }

    void OpenTorch()
    {
        if (!_ns.TorchUnlocked) { Toast("手電筒：第 2 晚先有"); return; }
        if (_ns.TorchUses <= 0) { Toast("手電筒冇電喇"); return; }
        var v = _ns.Current;
        if (v == null) return;
        _ns.TorchUses--;

        var lines = new List<string>();
        if (!string.IsNullOrEmpty(v.torch))
            lines.Add(v.torch);
        else
        {
            lines.Add(v.shadow ? "地下有佢個影，會跟住佢郁。" : "**地下冇影**——佢唔係人。");
            if (_ns.Data.isRaining)
                lines.Add(v.wet ? "佢件衫淋到濕晒。" : "雨咁大，佢**身上一滴水都冇**。");
        }
        lines.Add("仲可以用 " + _ns.TorchUses + " 次。");

        _panelOpen = true;
        ClearChildren(_panelContent);
        float h = PanelUi.BuildSimple(_panelContent, "第 " + _ns.Data.night + " 晚 · 手電筒",
            "照一照", "手電筒", lines.ToArray());
        _panelContent.sizeDelta = new Vector2(DesignW, h);
        BeginScroll(_panelVp, _panelContent, h);
        _panelOverlay.gameObject.SetActive(true);
        RefreshNight();
    }

    void OpenIntercom()
    {
        if (!_ns.IntercomUnlocked) { Toast("對講機：第 3 晚先有"); return; }
        if (_ns.IntercomUses <= 0) { Toast("對講機冇反應"); return; }
        var v = _ns.Current;
        if (v == null) return;
        _ns.IntercomUses--;

        var lines = new List<string>();
        lines.Add(string.IsNullOrEmpty(v.intercom) ? "打上 " + v.unit + "……冇人接聽。" : "打上 " + v.unit + "……");
        if (!string.IsNullOrEmpty(v.intercom)) lines.Add(v.intercom);
        lines.Add("仲可以用 " + _ns.IntercomUses + " 次。");

        _panelOpen = true;
        ClearChildren(_panelContent);
        float h = PanelUi.BuildSimple(_panelContent, "第 " + _ns.Data.night + " 晚 · 對講機",
            "打上樓", "對講機", lines.ToArray());
        _panelContent.sizeDelta = new Vector2(DesignW, h);
        BeginScroll(_panelVp, _panelContent, h);
        _panelOverlay.gameObject.SetActive(true);
        RefreshNight();
    }

    void ShowEnding(int mode)
    {
        _endingMode = mode;
        CatPose(mode == 1 ? 11 : 9, 5f);
        ClearChildren(_reportContent);
        RectTransform l, r;
        string[] lines;
        string kicker, title, stamp, left, right;
        Color rc;
        if (mode == 1)
        {
            kicker = "第 " + _ns.Data.night + " 晚 · 天光 6:00am";
            title = "失守"; stamp = "失守";
            lines = new string[] {
                "你開咗閘畀唔應該入嘅人。",
                "大廈嘅安全度跌到零，住客連夜搬走。",
                "**管理處嘅燈，就咁熄咗。**"
            };
            left = "返回標題"; right = "再守一晚";
            rc = new Color(0.20f, 0.38f, 0.26f);
        }
        else
        {
            kicker = "第 3 晚 · 天光 6:00am";
            title = "天光"; stamp = "已交更";
            lines = new string[] {
                "三晚都守得住。大廈靜返少少。",
                "但你開始覺得——",
                "**鐵閘後面，仲有啲嘢未走。**",
                "（測試版完 · 多謝你守到天光）"
            };
            left = "返回標題"; right = "再玩一次";
            rc = new Color(0.20f, 0.38f, 0.26f);
        }
        float h = PanelUi.BuildEnding(_reportContent, kicker, title, stamp, lines, left, right, rc, out l, out r);
        _reportContent.sizeDelta = new Vector2(DesignW, h);
        _reportBack = l; _reportNext = r;
        BeginScroll(_reportVp, _reportContent, h);
        _reportOverlay.gameObject.SetActive(true);
    }

    void ShowReport()
    {
        _endingMode = 0;
        bool allRight = _ns.Events.Count > 0;
        for (int i = 0; i < _ns.Events.Count; i++)
            if (_ns.Events[i].type == "wrong-in" || _ns.Events[i].type == "wrong-out") { allRight = false; break; }
        CatPose(allRight ? 9 : 11, 3f);
        ClearChildren(_reportContent);
        RectTransform back, next;
        float h = PanelUi.BuildReport(_reportContent, _ns, out back, out next);
        _reportContent.sizeDelta = new Vector2(DesignW, h);
        _reportBack = back;
        _reportNext = next;
        BeginScroll(_reportVp, _reportContent, h);
        _reportOverlay.gameObject.SetActive(true);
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
        StartNight(1);
    }

    // ---------- 輸入：用 RectTransformUtility hit-test（Overlay canvas 用 camera=null） ----------
    void Update()
    {
        if (_react > 0f)
        {
            _react -= Time.unscaledDeltaTime;
            if (_react <= 0f) RefreshNight();
            return;
        }

        if (_ns != null && !_ns.Done && _ns.Current != null && !_ns.Current.story
            && !(_panelOpen || (_reportOverlay != null && _reportOverlay.gameObject.activeSelf)))
        {
            _idle += Time.unscaledDeltaTime;
            if (!_urged && Time.unscaledTime >= _urgeAfter && !string.IsNullOrEmpty(_ns.Current.urge))
            {
                _urged = true;
                _dialogue.text = _ns.Current.urge;
                CatPose(12, 2.2f);
                PlayVoice("n" + _ns.Data.night + "_" + _ns.Index + "u");   // 催（真人／電腦聲）
            }
        }

        bool repOpen = _reportOverlay != null && _reportOverlay.gameObject.activeSelf;

        // 面板／報告開住：✕ 收埋、上下拖捲、報告兩粒掣（每一格都要處理）
        if (repOpen || _panelOpen)
        {
            if (Input.GetMouseButtonDown(0))
            {
                var pos = (Vector2)Input.mousePosition;
                var cx = repOpen ? _reportX : _panelX;
                if (cx != null && RectTransformUtility.RectangleContainsScreenPoint(cx, pos, null)) { ClosePanels(); return; }
                if (repOpen)
                {
                    if (_reportBack != null && RectTransformUtility.RectangleContainsScreenPoint(_reportBack, pos, null)) { _endingMode = 0; ClosePanels(); BackToTitle(); return; }
                    if (_reportNext != null && RectTransformUtility.RectangleContainsScreenPoint(_reportNext, pos, null))
                    {
                        if (_endingMode != 0)
                        {
                            int again = _endingMode == 1 ? _nightNum : 1;
                            _endingMode = 0;
                            ClosePanels();
                            StartNight(again);
                            return;
                        }
                        int next = _nightNum + 1;
                        if (_ns.Safety <= 0) { ShowEnding(1); return; }
                        if (Resources.Load<TextAsset>("night" + next) == null) { ShowEnding(2); return; }
                        ClosePanels();
                        StartNight(next);
                        return;
                    }
                }
                _press = true;
                _pressScroll = _scrollY;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_vp, pos, null, out _pressLocal);
                return;
            }
            if (_press && Input.GetMouseButton(0))
            {
                Vector2 lp;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_vp, (Vector2)Input.mousePosition, null, out lp))
                    SetScroll(_pressScroll + (lp.y - _pressLocal.y));
                return;
            }
            if (Input.GetMouseButtonUp(0)) _press = false;
            return;
        }

        if (!Input.GetMouseButtonDown(0)) return;
        var p = (Vector2)Input.mousePosition;

        if (_introOverlay != null && _introOverlay.gameObject.activeSelf)
        {
            if (++_introTaps < _introLines.Count)
            {
                _introLines[_introTaps].gameObject.SetActive(true);
                PlayVoice("intro_" + (_introTaps + 1));
            }
            else
            {
                _introOverlay.gameObject.SetActive(false);
                ShowNight();
            }
            return;
        }

        if (_titleScreen.gameObject.activeSelf)
        {
            if (_startBtn != null && RectTransformUtility.RectangleContainsScreenPoint(_startBtn, p, null))
            {
                if (_introOverlay != null)
                {
                    _introTaps = 0;
                    for (int i = 0; i < _introLines.Count; i++) _introLines[i].gameObject.SetActive(i == 0);
                    _introOverlay.gameObject.SetActive(true);
                    _voice.Stop();
                    var unlock = Resources.Load<AudioClip>("Audio/unlock");
                    if (unlock != null && _voice != null)
                    {
                        _voice.clip = unlock;
                        _voice.Play();           // 同步解鎖 WebAudio（iOS/Chrome 手勢限制）
                    }
                    // 手勢入面 resume() 係 async：遲 0.3 秒先播，唔好同 resume 搶
                    StartCoroutine(PlayAfter(0.3f, "intro_1"));
                }
                else ShowNight();
            }
            return;
        }

        // 劇情（忠伯）：撳畫面逐句
        if (_ns != null && !_ns.Done && _ns.Current != null && _ns.Current.story)
        {
            var sv = _ns.Current;
            _storyIdx++;
            if (_storyIdx < sv.storyLines.Length)
            {
                _dialogue.text = sv.storyLines[_storyIdx];
            }
            else
            {
                _ns.SkipStory();
                RefreshNight();
            }
            return;
        }

        // 靜音掣
        if (_muteBtn != null && RectTransformUtility.RectangleContainsScreenPoint(_muteBtn, p, null))
        {
            _muted = !_muted;
            ApplyMute();
            return;
        }

        // 工具列
        for (int i = 0; i < _toolRects.Count; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(_toolRects[i], p, null)) continue;
            if (i < 2) OpenPanel(i);
            else if (i == 2) OpenTorch();
            else OpenIntercom();
            return;
        }

        if (_ns == null || _ns.Done) return;

        if (_openBtn != null && _openBtn.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(_openBtn, p, null))
            DecideWithReaction(true);
        else if (_denyBtn != null && _denyBtn.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(_denyBtn, p, null))
            DecideWithReaction(false);
    }

    void DecideWithReaction(bool open)
    {
        var v = _ns.Current;
        if (v == null) return;
        string react = open ? v.onOpen : v.onDeny;
        string reactClip = "n" + _ns.Data.night + "_" + _ns.Index + (open ? "o" : "d");
        bool anomalous = !string.IsNullOrEmpty(v.anomaly);
        bool wrong = open ? anomalous : !anomalous;
        CatPose(wrong ? 11 : 4, 1.5f);        // 錯 → 沮喪；啱 → 拍掌
        _ns.Decide(open);
        StopVoice();
        if (!string.IsNullOrEmpty(react))
        {
            _dialogue.text = react;
            PlayVoice(reactClip);              // 開閘 → …o；唔開 → …d
            _react = 1.4f;
            // 真人錄音可能長過 1.4 秒：等句嘢讀完先跳去下一位
            var rc = Resources.Load<AudioClip>("Audio/" + reactClip);
            if (rc != null && rc.length > 0f) _react = Mathf.Max(_react, rc.length + 0.35f);
        }
        else
        {
            RefreshNight();
        }
    }

    void BackToTitle()
    {
        StopVoice();
        if (_reportOverlay != null) _reportOverlay.gameObject.SetActive(false);
        _panelOpen = false;
        if (_panelOverlay != null) _panelOverlay.gameObject.SetActive(false);
        ShowTitle();
    }

    void AdvanceClock()
    {
        if (_timeFill == null) return;
        float w = _timeFill.rectTransform.sizeDelta.x + 180f / 12f;
        _timeFill.rectTransform.sizeDelta = new Vector2(Mathf.Min(180f, w), _timeFill.rectTransform.sizeDelta.y);
    }

    void PlayVoice(string clip)
    {
        if (_voice == null) return;
        var c = Resources.Load<AudioClip>("Audio/" + clip);
        _voice.Stop();
        _voiceToken++;
        if (c == null) { _voice.clip = null; return; }
        _voice.clip = c;
        _voice.Play();                       // 立即播（喺用戶手勢之內，iOS 先會出聲）
        StartCoroutine(PlayWhenReady(c, _voiceToken));   // 未 load 好／被靜音都會補播
    }

    System.Collections.IEnumerator PlayWhenReady(AudioClip c, int token)
    {
        while (c.loadState == AudioDataLoadState.Loading)
        {
            c.LoadAudioData();
            yield return null;
        }
        if (token != _voiceToken) yield break;
        if (_voice == null || c.loadState != AudioDataLoadState.Loaded) yield break;
        _voice.clip = c;
        _voice.Play();
        // 再保險：如果 0.35 秒後仲係冇聲（AudioContext 未 resume 完），重試最多 3 次
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            if (token != _voiceToken || _voice == null) yield break;
            if (_voice.isPlaying) yield break;
            _voice.clip = c;
            _voice.Play();
        }
    }

    /// <summary>等 AudioContext resume 完（WebGL 第一次手勢係 async）先播。</summary>
    System.Collections.IEnumerator PlayAfter(float sec, string clip)
    {
        _voiceToken++;
        int token = _voiceToken;
        yield return new WaitForSecondsRealtime(sec);
        if (token != _voiceToken) yield break;
        PlayVoice(clip);
    }

    void ApplyMute()
    {
        AudioListener.volume = _muted ? 0f : 1f;
        PlayerPrefs.SetInt("tl_muted", _muted ? 1 : 0);
        PlayerPrefs.Save();
        if (_muteBar != null) _muteBar.gameObject.SetActive(_muted);
        if (_muteLabel != null) _muteLabel.text = _muted ? "靜" : "聲";
        if (_muted) StopVoice();
    }

    void StopVoice()
    {
        _voiceToken++;
        if (_voice != null) _voice.Stop();
    }

    void Toast(string msg)
    {
        if (_toast != null) _toast.text = msg;
    }
}
