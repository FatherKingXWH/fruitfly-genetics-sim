using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>编辑模式下把 UI 用主相机渲染到 PNG（绕过 Play 模式截图缓存）。</summary>
public static class FruitFly01Capture
{
    const string OUT_DIR = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/过程文件";

    [MenuItem("FruitFly01/Capture/Settings")]
    public static void CapSettings() { Capture(1, "v2_settings.png"); }
    [MenuItem("FruitFly01/Capture/Loading")]
    public static void CapLoading() { Capture(2, "v2_loading.png"); }
    [MenuItem("FruitFly01/Capture/Fail")]
    public static void CapFail() { Capture(3, "v2_fail.png"); }
    [MenuItem("FruitFly01/Capture/MainMenu")]
    public static void CapMain() { Capture(0, "v2_main.png"); }
    [MenuItem("FruitFly01/Capture/Cognitive")]
    public static void CapCognitive() { Capture(4, "v2_cognitive.png"); }

    static void Capture(int idx, string file)
    {
        FruitFly01Preview.Show(idx);
        var go = GameObject.Find("FruitFly01_PreviewCanvas");
        if (go == null)
        {
            Debug.LogError("[FruitFly01] no preview canvas; run Preview/Instantiate first");
            return;
        }
        var canvas = go.GetComponent<Canvas>();
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("[FruitFly01] no main camera"); return; }

        var oldMode = canvas.renderMode;
        var oldCam = canvas.worldCamera;
        var oldPlane = canvas.planeDistance;
        var oldTarget = cam.targetTexture;
        var oldClear = cam.clearFlags;
        var oldBg = cam.backgroundColor;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.white;
        cam.targetTexture = null;

        int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        var path = Path.Combine(OUT_DIR, file);
        File.WriteAllBytes(path, tex.EncodeToPNG());

        cam.targetTexture = oldTarget;
        RenderTexture.active = null;
        canvas.renderMode = oldMode;
        canvas.worldCamera = oldCam;
        canvas.planeDistance = oldPlane;
        cam.clearFlags = oldClear;
        cam.backgroundColor = oldBg;
        Object.DestroyImmediate(tex);
        rt.Release();
        Debug.Log("[FruitFly01] captured " + path);
    }
}
