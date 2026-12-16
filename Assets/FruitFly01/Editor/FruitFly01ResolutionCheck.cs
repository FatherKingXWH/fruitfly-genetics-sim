using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 多分辨率回归：用与运行时 SKFramework 完全一致的 CanvasScaler(1920x1080 / MatchWidth=0)
/// 渲染主菜单到多种分辨率，验证 16:9 系列下元素归一化位置恒定、对齐 Figma 设计稿。
/// 相机渲染绕开 Play 模式 ScreenCapture 缓存问题。
/// </summary>
public static class FruitFly01ResolutionCheck
{
    const string OUT_DIR = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件";
    const string CANVAS = "FruitFly01_ResCheckCanvas";
    const string CAM = "FruitFly01_ResCheckCamera";

    // 16:9 系列 + 一个超宽，覆盖 skill 要求的多视口
    static readonly int[][] SIZES =
    {
        new[] { 1280, 720 },
        new[] { 1920, 1080 },
        new[] { 2560, 1440 },
        new[] { 3840, 2160 },
        new[] { 2560, 1080 }, // 超宽 21:9：MatchWidth 下逻辑高度会变，观察贴边表现
    };

    [MenuItem("FruitFly01/Verify/Multi-Resolution Captures")]
    public static void Run()
    {
        RunFor("FruitFly01MainMenuView", "res_", "res_check_log.txt");
    }

    [MenuItem("FruitFly01/Verify/Cognitive Multi-Resolution Captures")]
    public static void RunCognitive()
    {
        RunFor("FruitFly01CognitiveView", "cog_res_", "cog_res_check_log.txt");
    }

    [MenuItem("FruitFly01/Verify/Settings Multi-Resolution Captures")]
    public static void RunSettings()
    {
        RunFor("FruitFly01SettingsView", "set_res_", "set_res_check_log.txt");
    }

    static void RunFor(string prefabName, string filePrefix, string logName)
    {
        var canvasGo = BuildTempCanvas(prefabName);
        var cam = BuildTempCamera();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== MULTI-RESOLUTION CHECK " + prefabName + " (CanvasScaler 1920x1080, MatchWidth=0) ===");

        foreach (var sz in SIZES)
        {
            int w = sz[0], h = sz[1];
            Capture(cam, w, h, filePrefix + w + "x" + h + ".png");
            // 逻辑画布尺寸：MatchWidth → scale=w/1920，逻辑高=h/scale=h*1920/w
            float scale = (float)w / 1920f;
            float logicH = h / scale;
            sb.AppendLine(string.Format("{0}x{1}: scale={2:F4} logicCanvas=1920x{3:F0}", w, h, scale, logicH));
        }

        Cleanup();
        File.WriteAllText(Path.Combine(OUT_DIR, logName), sb.ToString());
        Debug.Log("[FruitFly01] multi-res captures done: " + prefabName);
    }

    static GameObject BuildTempCanvas(string prefabName)
    {
        var old = GameObject.Find(CANVAS);
        if (old != null) Object.DestroyImmediate(old);
        var go = new GameObject(CANVAS, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.sortingOrder = 200;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/" + prefabName + ".prefab");
        if (prefab == null) { Debug.LogError("[FruitFly01] missing prefab: " + prefabName); return go; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.transform.SetParent(go.transform, false);
        return go;
    }

    static Camera BuildTempCamera()
    {
        var old = GameObject.Find(CAM);
        if (old != null) Object.DestroyImmediate(old);
        var go = new GameObject(CAM, typeof(Camera));
        go.transform.position = new Vector3(0, 0, -10);
        var cam = go.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.white;
        return cam;
    }

    static void Capture(Camera cam, int w, int h, string file)
    {
        var canvasGo = GameObject.Find(CANVAS);
        var canvas = canvasGo.GetComponent<Canvas>();
        var rt = new RenderTexture(w, h, 24);
        var oldT = cam.targetTexture;
        // Canvas 需绑相机；ScreenSpaceCamera 下planeDistance固定
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OUT_DIR, file), tex.EncodeToPNG());
        cam.targetTexture = oldT;
        RenderTexture.active = null;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
    }

    static void Cleanup()
    {
        var c = GameObject.Find(CANVAS); if (c != null) Object.DestroyImmediate(c);
        var cam = GameObject.Find(CAM); if (cam != null) Object.DestroyImmediate(cam);
    }
}
