using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class Bsl2Shot414
{
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 42f)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam414");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(1000, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(1000, 800, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1000, 800), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }
    [MenuItem("Tools/Art/BSL2/414 Verify Sign And Clock")]
    static void Run()
    {
        Shot("sign_414", new Vector3(-3.58f, 2.45f, -2.55f), new Vector3(-3.58f, 2.45f, -3.949f), 45f);
        Shot("clock_414", new Vector3(-6.10f, 2.42f, -2.20f), new Vector3(-6.10f, 2.42f, -3.00f), 45f);
        Debug.Log("[414] done");
    }
}
