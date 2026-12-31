using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag432
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag432.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static string F(float v) { return v.ToString("F4"); }
    static string V(Vector3 v) { return "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")"; }

    static void Profile(Mesh m, string axis, int bins, string tag)
    {
        var vs = m.vertices;
        float lo = float.MaxValue, hi = float.MinValue;
        for (int i = 0; i < vs.Length; i++)
        {
            float v = axis == "y" ? vs[i].y : vs[i].z;
            if (v < lo) lo = v; if (v > hi) hi = v;
        }
        L("== " + tag + " axis=" + axis + " range=" + F(lo) + ".." + F(hi));
        for (int b = 0; b < bins; b++)
        {
            float a = lo + (hi - lo) * b / bins, c = lo + (hi - lo) * (b + 1) / bins;
            float rmin = float.MaxValue, rmax = 0f; int cnt = 0;
            for (int i = 0; i < vs.Length; i++)
            {
                float v = axis == "y" ? vs[i].y : vs[i].z;
                if (v < a || v >= c) continue;
                float r = Mathf.Sqrt(vs[i].x * vs[i].x + vs[i].y * vs[i].y);
                if (axis == "y") r = Mathf.Sqrt(vs[i].x * vs[i].x + vs[i].z * vs[i].z);
                if (r < rmin) rmin = r; if (r > rmax) rmax = r;
                cnt++;
            }
            if (cnt > 0) L("  [" + F(a) + "," + F(c) + "] n=" + cnt + " r=" + F(rmin) + ".." + F(rmax));
        }
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov = 48f, bool post = false)
    {
        var go = new GameObject("Diag432Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 100f;
        cam.transform.position = pos; cam.transform.LookAt(look);
        var ucd = go.AddComponent<UniversalAdditionalCameraData>(); ucd.renderPostProcessing = post;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Art/BSL2/432 Bottle Neck And Plug Profile")]
    static void Run()
    {
        sb.Length = 0;
        L("== 432 " + DateTime.Now.ToString("s"));
        try
        {
            var bottle = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/Furniture/M_M07_CultureBottle_WithMedium.asset");
            var plug = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Models/SelfMade_Draft/M07_Plug.fbx");
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Scene/Test/Models/SelfMade_Draft/M07_Plug.fbx"))
                if (o is Mesh pm) plug = pm;
            Profile(bottle, "y", 20, "CultureBottle y-axis");
            Profile(plug, "z", 14, "Plug z-axis");
            Selection.activeObject = null;
            Shot("plug_432_rack_before", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, false);
            Shot("plug_432_rack_before_game", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, true);
            L("SHOTS OK");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag432] done");
    }
}
