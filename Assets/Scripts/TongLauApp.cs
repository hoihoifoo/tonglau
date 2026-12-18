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
    void BuildTitle()
    {
        _titleScreen = UIKit.Place(_root, 0, 0, DesignW, _H, "TitleScreen");
        float dy = (_H - DesignH) * 0.5f;      // 高機（19.5:9）內容垂直置中

        var hall = UIKit.Rect(_titleScreen, 0, 0, DesignW, _H + 1200f, Color.white, "TitleBg");
        hall.preserveAspect = false;
        var hallSpr = LoadSprite("theme/bg_gate");
        if (hallSpr != null) { hall.sprite = hallSpr; hall.color = new Color(0.55f, 0.55f, 0.55f); }
        else hall.color = new Color(0.07f, 0.06f, 0.05f);

        var veil = UIKit.Rect(_titleScreen, 0, 0, DesignW, _H, new Color(0.03f, 0.03f, 0.04f, 0.58f), "Veil");

        UIKit.Label(_titleScreen, 0, 470 + dy, DesignW, 160, "唐樓管理員", 116, Paper).fontStyle = FontStyle.Bold;
        UIKit.Label(_titleScreen, 0, 650 + dy, DesignW, 60, "TONG LAU KEEPER", 34, new Color(0.78f, 0.72f, 0.60f));

        UIKit.Label(_titleScreen, 80, 800 + dy, DesignW - 160, 150,
            "油麻地忠安樓 · 夜更 11:00pm – 5:00am\n有人撳門鐘，你要決定：佢真係住喺度？", 36,
            new Color(0.86f, 0.82f, 0.74f));

        var btn = UIKit.Rect(_titleScreen, 190, 1150 + dy, 700, 190, Paper, "StartBtn");
        _startBtn = btn.rectTransform;
        btn.sprite = StyleKit.Round(42); btn.type = Image.Type.Sliced;
        UIKit.Label(btn.transform, 0, 0, 700, 190, "開 始 夜 更", 72, Ink).fontStyle = FontStyle.Bold;
        UIKit.Label(_titleScreen, 0, 1400 + dy, DesignW, 60, "v0.8 · 測試版", 30, new Color(0.62f, 0.58f, 0.50f));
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
        var bgSpr = LoadSprite("theme/bg_gate");
        if (bgSpr != null) { bg.sprite = bgSpr; bg.color = Color.white; }

        // 2) 訪客立繪（喺鐵閘後面）；位置跟場景高比例
        float vk = _sceneH / 1210f;
        var vis = UIKit.Rect(_scene, 400, 240 * vk, 420, 1000 * vk, new Color(1f, 1f, 1f, 0f), "Visitor");
        var visSpr = LoadSprite("theme/visitor_test");
        if (visSpr != null) { vis.sprite = visSpr; vis.color = Color.white; vis.preserveAspect = true; }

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

        // 4) 木枱面（新圖：枱＋暖水壺＋電話＋簿夾一齊；白底已轉透明）
        var cSpr = LoadSprite("theme/counter");
        float cH = DesignW * (cSpr != null ? cSpr.rect.height / cSpr.rect.width : 0.4234f);
        var counter = UIKit.Rect(_nightScreen, 0, _counterY + CounterH - cH, DesignW, cH, Color.white, "Counter");
        if (cSpr != null) { counter.sprite = cSpr; counter.color = Color.white; }
        else counter.color = new Color(0.20f, 0.13f, 0.08f);

        // 木枱面以下：深木底（用同一塊木紋壓暗）
        var panel = UIKit.Rect(_nightScreen, 0, _panelY, DesignW, _H - _panelY, new Color(0.10f, 0.07f, 0.05f), "WoodPanel");
        var wSpr = LoadSprite("theme/wood_dark");
        if (wSpr != null) { panel.sprite = wSpr; panel.color = new Color(0.55f, 0.50f, 0.45f); }

        // 對白（浮喺場景底部、枱面上方）
        var box = UIKit.Rect(_nightScreen, 210, _counterY - 250f, DesignW - 250, 110, new Color(0.04f, 0.04f, 0.05f, 0.62f), "DialogueBox");
        box.sprite = StyleKit.Round(22); box.type = Image.Type.Sliced;
        _dialogue = UIKit.Label(box.transform, 26, 0, DesignW - 300, 110, "", 42, Paper, TextAnchor.MiddleLeft);
        _dialogue.fontStyle = FontStyle.Bold;
        _visitorLabel = UIKit.Label(_nightScreen, 214, _counterY - 310f, DesignW - 260, 56, "", 34, Amber, TextAnchor.MiddleLeft);
        _visitorLabel.fontStyle = FontStyle.Bold;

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

    void ClosePanels()
    {
        _panelOpen = false;
        _press = false;
        if (_panelOverlay != null) _panelOverlay.gameObject.SetActive(false);
        if (_reportOverlay != null) _reportOverlay.gameObject.SetActive(false);
    }

    // ---------- Core 接駁 ----------
    void StartNight()
    {
        var ta = Resources.Load<TextAsset>("night1");
        if (ta == null) { Toast("搵唔到 night1.json"); return; }
        var data = JsonUtility.FromJson<NightData>(ta.text);
        _ns = new NightState(data);
        _panelOpen = false;
        if (_panelOverlay != null) _panelOverlay.gameObject.SetActive(false);
        if (_reportOverlay != null) _reportOverlay.gameObject.SetActive(false);
        RefreshNight();
    }

    void RefreshNight()
    {
        if (_ns == null) return;
        _nightLabel.text = "第 " + _ns.Data.night + " 晚";

        for (int i = 0; i < _shields.Count; i++)
            _shields[i].color = i < _ns.Safety ? new Color(0.72f, 0.14f, 0.12f) : new Color(0.24f, 0.23f, 0.24f);

        // 工具解鎖：登記簿、守則 第 1 晚；手電筒 第 2 晚；對講機 第 3 晚
        for (int i = 0; i < _toolTiles.Count; i++)
            _toolTiles[i].color = i < 2 ? Color.white : new Color(1f, 1f, 1f, 0.25f);

        var v = _ns.Current;
        if (v == null)
        {
            _dialogue.text = "";
            _visitorLabel.text = "";
            _timeFill.rectTransform.sizeDelta = new Vector2(180f, 26f);
            ShowReport();
            return;
        }

        _clockLabel.text = v.hour;
        _dialogue.text = "「" + v.line + "」";
        _visitorLabel.text = v.name + "　·　" + v.unit;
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

    void ShowReport()
    {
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
        StartNight();
    }

    // ---------- 輸入：用 RectTransformUtility hit-test（Overlay canvas 用 camera=null） ----------
    void Update()
    {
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
                    if (_reportBack != null && RectTransformUtility.RectangleContainsScreenPoint(_reportBack, pos, null)) { ClosePanels(); BackToTitle(); return; }
                    if (_reportNext != null && RectTransformUtility.RectangleContainsScreenPoint(_reportNext, pos, null)) { Toast("第 2 晚「落雨夜」快將開放"); return; }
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

        if (_titleScreen.gameObject.activeSelf)
        {
            if (_startBtn != null && RectTransformUtility.RectangleContainsScreenPoint(_startBtn, p, null))
                ShowNight();
            return;
        }

        // 工具列
        for (int i = 0; i < _toolRects.Count; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(_toolRects[i], p, null)) continue;
            if (i < 2) OpenPanel(i);
            else Toast(i == 2 ? "手電筒：第 2 晚先有" : "對講機：第 3 晚先有");
            return;
        }

        if (_ns == null || _ns.Done) return;

        if (_openBtn != null && RectTransformUtility.RectangleContainsScreenPoint(_openBtn, p, null))
        {
            _ns.Decide(true);
            RefreshNight();
        }
        else if (_denyBtn != null && RectTransformUtility.RectangleContainsScreenPoint(_denyBtn, p, null))
        {
            _ns.Decide(false);
            RefreshNight();
        }
    }

    void BackToTitle()
    {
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

    void Toast(string msg)
    {
        if (_toast != null) _toast.text = msg;
    }
}
