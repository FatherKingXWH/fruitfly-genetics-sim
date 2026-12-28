using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 客户反馈 7 项修复（已批准）
// 140：材质共用情况核查（只读）
// 141：反射探针盒体投影/混合 OFF + 渲染 BSC/屏幕 A/B 图
// 142：反射探针盒体投影/混合 ON（还原）
// 150：按检索结论批量改材质（物镜黑色阳极氧化 / E53 提亮 / 漏改透明材质统一）
// 160：墙顶修复参数（AO Direct=0、AO 距离 0.3）
// 161：重布洗墙灯（离墙 0.9m、瞄准点抬到天花）
// 162：启动试烘
// 163：渲染客户视角（-Z 长墙）墙顶对照
public static class Bsl2Fix140
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix140.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fix140_20261228";
    const string URP_PATH = "Assets/Settings/URP/URP_Asset.asset";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static string GetPath(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    // ---------- 140 材质共用核查 ----------
    [MenuItem("Tools/Art/BSL2/140 Material Usage Report")]
    public static void UsageReport()
    {
        sb.Length = 0;
        try
        {
            L("== Material usage " + DateTime.Now.ToString("s"));
            string[] names = {
                "M_MicroscopeTurret", "objective_metal__E_North_Baked", "lens_black__E_North_Baked",
                "yellow__moving_Baked", "yellow__E_Island_Baked", "biohazard_orange__E_Island_Baked",
                "absorbent__E_Island_Baked", "print_grey_Baked",
                "flask_clear_v2_Baked", "slide_clear_v2_Baked", "culture_broth_v2_Baked",
                "medium_pink_v2_Baked", "glass_clear_v2_Baked",
                "screen_Baked", "housing_white__E_North_Baked", "housing_grey__E_North_Baked",
                "housing_dark__E_North_Baked",
            };
            var map = new Dictionary<string, List<string>>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (!map.TryGetValue(mats[i].name, out var lst)) { lst = new List<string>(); map[mats[i].name] = lst; }
                    lst.Add(GetPath(r.transform) + " [" + i + "]");
                }
            }
            foreach (var n in names)
            {
                if (!map.TryGetValue(n, out var lst)) { L("  " + n + " : 未使用"); continue; }
                L("  " + n + " : 使用者 " + lst.Count);
                for (int i = 0; i < lst.Count && i < 25; i++) L("      " + lst[i]);
                if (lst.Count > 25) L("      ... 共 " + lst.Count);
            }
            L("-- 所有含 v2_Baked / clear / glass / broth / medium 的材质 --");
            foreach (var kv in map)
            {
                string k = kv.Key;
                if (k.IndexOf("v2_Baked", StringComparison.OrdinalIgnoreCase) >= 0
                    || k.IndexOf("clear", StringComparison.OrdinalIgnoreCase) >= 0
                    || k.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0
                    || k.IndexOf("broth", StringComparison.OrdinalIgnoreCase) >= 0
                    || k.IndexOf("medium", StringComparison.OrdinalIgnoreCase) >= 0)
                    L("  " + k + " x" + kv.Value.Count);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------- 141/142 探针盒体投影 A/B ----------
    static void SetProbe(bool on)
    {
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URP_PATH);
        if (urp == null) { L("NO URP ASSET at " + URP_PATH); return; }
        var so = new SerializedObject(urp);
        foreach (var n in new[] { "m_ReflectionProbeBlending", "m_ReflectionProbeBoxProjection" })
        {
            var p = so.FindProperty(n);
            if (p == null) { L("  prop not found " + n); continue; }
            L("  " + n + " " + p.boolValue + " -> " + on);
            p.boolValue = on;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp); AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Art/BSL2/141 Probe BoxProj OFF and Render AB")]
    public static void ProbeOff()
    {
        sb.Length = 0;
        try
        {
            L("== Probe OFF " + DateTime.Now.ToString("s"));
            SetProbe(false);
            RenderTargets("off");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    [MenuItem("Tools/Art/BSL2/142 Probe BoxProj ON and Render AB")]
    public static void ProbeOn()
    {
        sb.Length = 0;
        try
        {
            L("== Probe ON " + DateTime.Now.ToString("s"));
            SetProbe(true);
            RenderTargets("on");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static void RenderTargets(string tag)
    {
        Directory.CreateDirectory(OUT);
        var bsc = FindMR("E02_BSC_WorkZone");
        if (bsc != null)
        {
            Vector3 c = bsc.bounds.center;
            Shot(tag + "_bsc", c + new Vector3(0f, 0.12f, 1.25f), c, 55f);
        }
        var cc = FindMR("E14_CellCounter");
        if (cc != null)
        {
            Vector3 c = cc.bounds.center;
            Shot(tag + "_cellcounter", c + new Vector3(0f, 0.28f, 0.75f), c, 45f);
        }
        var mic = FindMR("E36_Microscope");
        if (mic != null)
        {
            Vector3 c = mic.bounds.center;
            Shot(tag + "_microscope", c + new Vector3(0.25f, 0.18f, 0.55f), c, 45f);
        }
        var box = FindMR("E53_Box_Body");
        if (box != null)
        {
            Vector3 c = box.bounds.center;
            Shot(tag + "_box", c + new Vector3(0.2f, 0.25f, 0.6f), c, 45f);
        }
    }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w = 1600, int h = 900)
    {
        var go = new GameObject("__f140cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 80f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            if (src != null)
            {
                var sd = src.GetComponent<UniversalAdditionalCameraData>();
                var dd = go.AddComponent<UniversalAdditionalCameraData>();
                if (sd != null)
                {
                    dd.renderPostProcessing = sd.renderPostProcessing;
                    dd.renderShadows = sd.renderShadows;
                    dd.antialiasing = sd.antialiasing;
                    dd.antialiasingQuality = sd.antialiasingQuality;
                }
            }
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  shot " + name);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}
