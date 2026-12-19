using System.IO;
using System.Reflection;
using TongLau.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>第 1 晚 Core 驗證 + 截圖。</summary>
public static class NightCheck
{
    static readonly BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    const int W = 1080;
    static int H = 1920;

    public static void Run()
    {
        int hEnv;
        if (int.TryParse(System.Environment.GetEnvironmentVariable("TL_H"), out hEnv) && hEnv > 0) H = hEnv;
        string suf = H == 1920 ? "" : "_tall";

        // ---- 1) Core 邏輯 ----
        var ta = Resources.Load<TextAsset>("night1");
        var data = JsonUtility.FromJson<NightData>(ta.text);
        bool ok = data != null && data.visitors.Length == 6 && data.rules.Length == 4;

        var correct = new NightState(data);
        while (!correct.Done) correct.Decide(correct.Current.open);
        bool correctOk = correct.Safety == 3 && correct.Trust == 100 && correct.Events.Count == 6;

        var allOpen = new NightState(data);
        while (!allOpen.Done) allOpen.Decide(true);
        bool openOk = allOpen.Safety == 1 && allOpen.Trust == 100;

        var allDeny = new NightState(data);
        while (!allDeny.Done) allDeny.Decide(false);
        bool denyOk = allDeny.Trust == 40 && allDeny.Safety == 3;

        // 第 2、3 晚：全部答對應該安全 3、信任 100
        bool n23 = true;
        for (int nn = 2; nn <= 3; nn++)
        {
            var ta2 = Resources.Load<TextAsset>("night" + nn);
            if (ta2 == null) { n23 = false; continue; }
            var d2 = JsonUtility.FromJson<NightData>(ta2.text);
            var st2 = new NightState(d2);
            while (!st2.Done)
            {
                if (st2.Current.story) { st2.SkipStory(); continue; }
                st2.Decide(st2.Current.open);
            }
            if (nn == 3 && d2.visitors[9].story) Debug.Log("NIGHTCHECK story last=" + d2.visitors[9].story + " lines=" + d2.visitors[9].storyLines.Length);
            Debug.Log($"NIGHTCHECK night{nn} visitors={d2.visitors.Length} rules={d2.rules.Length} safety={st2.Safety} trust={st2.Trust} events={st2.Events.Count}");
            if (st2.Safety != 3 || st2.Trust != 100) n23 = false;
        }

        Debug.Log($"NIGHTCHECK visitors={data.visitors.Length} rules={data.rules.Length} correct={correctOk} allOpen=({allOpen.Safety},{allOpen.Trust}) allDeny=({allDeny.Safety},{allDeny.Trust})");

        // ---- 2) App 接駁 + 截圖 ----
        var appGo = new GameObject("NCApp");
        var app = appGo.AddComponent<TongLauApp>();
        typeof(TongLauApp).GetMethod("Start", F).Invoke(app, null);
        typeof(TongLauApp).GetMethod("ShowNight", F).Invoke(app, null);
        Shoot("/tmp/tonglau_n1" + suf + ".png");
        var intro = (RectTransform)typeof(TongLauApp).GetField("_introOverlay", F).GetValue(app);
        if (intro != null)
        {
            intro.gameObject.SetActive(true);
            Shoot("/tmp/tonglau_intro" + suf + ".png");
            intro.gameObject.SetActive(false);
        }

        Debug.Log("N1 dialogue=" + ((Text)typeof(TongLauApp).GetField("_dialogue", F).GetValue(app)).text
                  + " clock=" + ((Text)typeof(TongLauApp).GetField("_clockLabel", F).GetValue(app)).text);

        typeof(TongLauApp).GetMethod("OpenPanel", F).Invoke(app, new object[] { 0 });
        Canvas.ForceUpdateCanvases();
        Shoot("/tmp/tonglau_panel_book" + suf + ".png");
        typeof(TongLauApp).GetMethod("OpenPanel", F).Invoke(app, new object[] { 1 });
        Shoot("/tmp/tonglau_panel_rules" + suf + ".png");

        var nsField = typeof(TongLauApp).GetField("_ns", F);
        var ns = (NightState)nsField.GetValue(app);
        while (!ns.Done) ns.Decide(ns.Current.open);
        typeof(TongLauApp).GetMethod("RefreshNight", F).Invoke(app, null);
        Shoot("/tmp/tonglau_report" + suf + ".png");

        // 第 2 晚（落雨）＋手電筒；第 3 晚＋對講機
        typeof(TongLauApp).GetMethod("StartNight", F).Invoke(app, new object[] { 2 });
        Shoot("/tmp/tonglau_n2" + suf + ".png");
        typeof(TongLauApp).GetMethod("OpenTorch", F).Invoke(app, null);
        Shoot("/tmp/tonglau_torch" + suf + ".png");
        typeof(TongLauApp).GetMethod("ClosePanels", F).Invoke(app, null);
        typeof(TongLauApp).GetMethod("StartNight", F).Invoke(app, new object[] { 3 });
        Shoot("/tmp/tonglau_n3" + suf + ".png");
        var rr = (RectTransform)typeof(TongLauApp).GetField("_rainRoot", F).GetValue(app);
        Debug.Log("NIGHTCHECK rain3=" + (rr != null && rr.gameObject.activeSelf));
        typeof(TongLauApp).GetMethod("OpenIntercom", F).Invoke(app, null);
        Shoot("/tmp/tonglau_intercom" + suf + ".png");
        typeof(TongLauApp).GetMethod("ClosePanels", F).Invoke(app, null);
        typeof(TongLauApp).GetMethod("ShowEnding", F).Invoke(app, new object[] { 1 });
        Shoot("/tmp/tonglau_lose" + suf + ".png");
        typeof(TongLauApp).GetMethod("ShowEnding", F).Invoke(app, new object[] { 2 });
        Shoot("/tmp/tonglau_win" + suf + ".png");

        var clip1 = Resources.Load<AudioClip>("Audio/n1_0");
        var clipi = Resources.Load<AudioClip>("Audio/intro_1");
        Debug.Log("NIGHTCHECK voice n1_0=" + (clip1 != null) + " intro_1=" + (clipi != null)
                  + " count=" + Resources.LoadAll<AudioClip>("Audio").Length);

        Debug.Log("NIGHTCHECK=" + (ok && correctOk && openOk && denyOk && n23 ? "OK" : "FAIL"));
    }

    static void Shoot(string path)
    {
        Canvas.ForceUpdateCanvases();
        var cam = Object.FindFirstObjectByType<Camera>();
        if (cam == null) cam = new GameObject("NCam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        cam.orthographicSize = H * 0.5f;
        cam.transform.position = new Vector3(W * 0.5f, H * 0.5f, -100f);
        cam.farClipPlane = 500f;

        var cv = Object.FindFirstObjectByType<Canvas>();
        var scaler = cv.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;
        cv.renderMode = RenderMode.ScreenSpaceCamera;
        cv.worldCamera = cam;
        cv.planeDistance = 10f;
        Canvas.ForceUpdateCanvases();

        var rtx = new RenderTexture(W, H, 24);
        rtx.Create();
        cam.targetTexture = rtx;
        cam.Render();
        RenderTexture.active = rtx;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }
}
