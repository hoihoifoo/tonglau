using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>離屏截圖：標題畫面 + 夜更畫面殼。輸出 /tmp/tonglau_title.png、/tmp/tonglau_night.png</summary>
public static class Shot
{
    const int W = 1080;
    static int H = 1920;

    public static void Run()
    {
        int hEnv;
        if (int.TryParse(System.Environment.GetEnvironmentVariable("TL_H"), out hEnv) && hEnv > 0) H = hEnv;

        var appGo = new GameObject("ShotApp");
        var app = appGo.AddComponent<TongLauApp>();
        var start = typeof(TongLauApp).GetMethod("Start", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        start.Invoke(app, null);

        Shoot("/tmp/tonglau_title" + (H == 1920 ? "" : "_tall") + ".png");

        var night = typeof(TongLauApp).GetMethod("ShowNight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        night.Invoke(app, null);
        Shoot("/tmp/tonglau_night" + (H == 1920 ? "" : "_tall") + ".png");

        Debug.Log("SHOT_OK");
    }

    static void Shoot(string path)
    {
        Canvas.ForceUpdateCanvases();
        var cam = Object.FindFirstObjectByType<Camera>();
        if (cam == null) cam = new GameObject("ShotCam").AddComponent<Camera>();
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
        Debug.Log("SHOT " + path);
    }
}
