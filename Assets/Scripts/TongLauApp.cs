using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 《唐樓管理員》app 層（phase 0 骨架）：一個 Scene + 程式砌 UI。
/// 玩法邏輯將放喺 Assets/Core（零引擎依賴，可 headless 測）。
/// </summary>
public class TongLauApp : MonoBehaviour
{
    public const float DesignW = 1080f;
    public const float DesignH = 1920f;

    Canvas _canvas;
    RectTransform _root;
    float _canvasW = DesignW, _canvasH = DesignH;

    RectTransform _titleScreen, _nightScreen;
    Text _toast;

    static readonly Color Ink = new Color(0.09f, 0.09f, 0.11f);
    static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);
    static readonly Color Blood = new Color(0.62f, 0.13f, 0.10f);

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

        UIKit.Rect(_root, 0, 0, DesignW, DesignH, Ink, "BG");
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
        UIKit.Label(btn.transform, 0, 0, 700, 150, "開 始 夜 更", 56, Ink).fontStyle = FontStyle.Bold;
        UIKit.Label(_titleScreen, 0, 1330, DesignW, 60, "v0.1 · 骨架階段", 30, new Color(0.45f, 0.42f, 0.38f));
    }

    // ---------- 夜更畫面（暫時係殼） ----------
    void BuildNightShell()
    {
        _nightScreen = UIKit.Place(_root, 0, 0, DesignW, DesignH, "NightScreen");

        UIKit.Label(_nightScreen, 0, 60, DesignW, 70, "第 1 晚 · 11:00pm", 44, Paper).fontStyle = FontStyle.Bold;

        // 鐵閘框
        UIKit.Rect(_nightScreen, 90, 170, DesignW - 180, 760, new Color(0.15f, 0.15f, 0.17f), "GateFrame");
        UIKit.Rect(_nightScreen, 120, 200, DesignW - 240, 700, new Color(0.22f, 0.22f, 0.25f), "Gate");
        UIKit.Label(_nightScreen, 120, 500, DesignW - 240, 80, "（訪客立繪之後放呢度）", 36, new Color(0.55f, 0.55f, 0.58f));

        // 對白框
        UIKit.Rect(_nightScreen, 90, 980, DesignW - 180, 220, Paper, "DialogueBox");
        UIKit.Label(_nightScreen, 120, 1010, DesignW - 240, 160,
            "「我係 5B 梁太，開門啦。」", 46, Ink).fontStyle = FontStyle.Bold;

        // 兩個大掣
        var open = UIKit.Rect(_nightScreen, 90, 1290, 430, 200, new Color(0.25f, 0.45f, 0.28f), "OpenBtn");
        UIKit.Label(open.transform, 0, 0, 430, 200, "開 閘", 64, Paper).fontStyle = FontStyle.Bold;
        var deny = UIKit.Rect(_nightScreen, 560, 1290, 430, 200, Blood, "DenyBtn");
        UIKit.Label(deny.transform, 0, 0, 430, 200, "唔 開", 64, Paper).fontStyle = FontStyle.Bold;

        // 工具列
        var tools = new[] { "登記簿", "守則", "手電筒", "對講機" };
        for (int i = 0; i < tools.Length; i++)
        {
            var t = UIKit.Rect(_nightScreen, 90 + i * 232, 1590, 204, 150, new Color(0.20f, 0.19f, 0.18f), "Tool" + i);
            UIKit.Label(t.transform, 0, 0, 204, 150, tools[i], 34, Paper);
        }

        _toast = UIKit.Label(_nightScreen, 0, 1770, DesignW, 70, "", 38, new Color(0.95f, 0.80f, 0.42f));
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

    // ---------- 輸入（簡單 hit-test，同 CatTaro 一樣唔用 EventSystem） ----------
    void Update()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        Vector2 p;
        var cam = Camera.main;
        if (cam == null) return;
        p = cam.ScreenToWorldPoint(Input.mousePosition) - new Vector3(_root.position.x, _root.position.y, 0f);
        // 轉去 1080×1920 設計座標（由左上角計）
        float sx = p.x / _root.localScale.x + DesignW * 0.5f;
        float sy = DesignH * 0.5f - p.y / _root.localScale.y;
        Tap(sx, sy);
    }

    void Tap(float x, float y)
    {
        if (_titleScreen.gameObject.activeSelf)
        {
            if (x >= 190 && x <= 890 && y >= 1130 && y <= 1280) ShowNight();
            return;
        }

        if (y >= 1290 && y <= 1490)
        {
            if (x >= 90 && x <= 520) Toast("（骨架）開閘 · 之後接 Core 判定");
            else if (x >= 560 && x <= 990) Toast("（骨架）唔開 · 之後接 Core 判定");
        }
    }

    void Toast(string msg)
    {
        if (_toast != null) _toast.text = msg;
    }
}
