using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>《唐樓管理員》一鍵建場景 + headless WebGL build（流程同 CatTaro 一樣）。</summary>
public static class ProjectSetup
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    public static void Setup()
    {
        PlayerSettings.companyName = "HoiHoi";
        PlayerSettings.productName = "唐樓管理員";
        PlayerSettings.bundleVersion = System.Environment.GetEnvironmentVariable("TL_VERSION") ?? "0.19.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.hoihoi.tonglau");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.hoihoi.tonglau");

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("MainCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.09f, 0.11f);
        cam.orthographic = true;
        cam.orthographicSize = 9.6f;
        camGo.AddComponent<AudioListener>();
        camGo.tag = "MainCamera";

        var appGo = new GameObject("App");
        appGo.AddComponent<TongLauApp>();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();

        Debug.Log("SETUP_OK scene=" + ScenePath);
        EditorApplication.Exit(0);
    }

    public static void BuildWebGL()
    {
        PlayerSettings.productName = "唐樓管理員";
        PlayerSettings.bundleVersion = System.Environment.GetEnvironmentVariable("TL_VERSION") ?? "0.19.2";
        PlayerSettings.companyName = "HoiHoi";
        PlayerSettings.defaultWebScreenWidth = 720;
        PlayerSettings.defaultWebScreenHeight = 1280;

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
        PlayerSettings.WebGL.linkerTarget = WebGLLinkerTarget.Wasm;
        PlayerSettings.WebGL.template = "PROJECT:TongLau";

        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.Medium);
        PlayerSettings.stripEngineCode = true;

        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;

        Directory.CreateDirectory("Builds/web");

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/web",
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        var s = report.summary;

        Debug.Log("WEBGL_RESULT=" + s.result + " errors=" + s.totalErrors + " size=" + s.totalSize);

        EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
    }
}
