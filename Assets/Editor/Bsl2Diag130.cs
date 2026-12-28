using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 客户反馈 7 项问题的只读诊断（不改任何东西）
// 130：dump 指定物体的全部材质（shader / metallic / smoothness / base / emission / 是否丢失）
// 131：查重叠网格（z-fighting 候选）与游离白色面片
// 132：渲染 4 个朝向的全景（复现客户视角的墙顶暗带）
public static class Bsl2Diag130
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag130.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/diag130_20261228";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static readonly string[] TARGETS = {
        "E36_Microscope",
        "E13_Microscope_Inverted_withFlask",
        "E14_CellCounter_Automated",
        "E53_Box",
        "E01_BSC_ClassII_A2_1200",
        "E02_BSC_ClassII_A2_1200",
        "E35_FlasksAndClamps",
        "E38_MediaBottle_500mL",
        "E34_MediaBottle_500mL",
        "E48_PipetteController_with_10mL_P",
        "E39_Stool",
    };

    static float GetF(Material m, string n, float def)
    {
        try { return m.HasProperty(n) ? m.GetFloat(n) : def; } catch { return def; }
    }
    static Color GetC(Material m, string n)
    {
        try { return m.HasProperty(n) ? m.GetColor(n) : Color.magenta; } catch { return Color.magenta; }
    }
    static string MatLine(Material m)
    {
        if (m == null) return "<NULL material>";
        string sh = m.shader != null ? m.shader.name : "!!SHADER MISSING!!";
        var b = GetC(m, "_BaseColor");
        var e = GetC(m, "_EmissionColor");
        return m.name + " | " + sh
            + " | base=(" + b.r.ToString("F2") + "," + b.g.ToString("F2") + "," + b.b.ToString("F2") + ",a" + b.a.ToString("F2") + ")"
            + " metal=" + GetF(m, "_Metallic", -1f).ToString("F2")
            + " smooth=" + GetF(m, "_Smoothness", -1f).ToString("F2")
            + " emis=(" + e.r.ToString("F2") + "," + e.g.ToString("F2") + "," + e.b.ToString("F2") + ")"
            + " surf=" + GetF(m, "_Surface", -1f).ToString("F0")
            + " cull=" + GetF(m, "_Cull", -1f).ToString("F0")
            + (m.HasProperty("_MainTex") || m.HasProperty("_BaseMap") ? " tex=" + (m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "-") : "");
    }

    [MenuItem("Tools/Art/BSL2/130 Dump Target Materials")]
    public static void DumpMaterials()
    {
        sb.Length = 0;
        try
        {
            L("== Diag130 materials " + DateTime.Now.ToString("s"));
            var all = UnityEngine.Object.FindObjectsOfType<Transform>(true);
            foreach (var t in all)
            {
                bool hit = false;
                foreach (var n in TARGETS) if (t.name == n) { hit = true; break; }
                if (!hit) continue;
                L("");
                L("### " + t.name + "  path=" + GetPath(t));
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = r.sharedMaterials;
                    L("  " + GetPath(r.transform) + "  tris~" + (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null ? (mf.sharedMesh.triangles.Length / 3).ToString() : "?")
                        + " active=" + r.gameObject.activeInHierarchy
                        + " lmScale=" + (r.lightmapScaleOffset.x.ToString("F2")));
                    for (int i = 0; i < mats.Length; i++) L("     [" + i + "] " + MatLine(mats[i]));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static string GetPath(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    // 131 重叠网格 / 丢失材质
    [MenuItem("Tools/Art/BSL2/131 Find Overlap and Missing Mats")]
    public static void FindProblems()
    {
        sb.Length = 0;
        try
        {
            L("== Diag131 " + DateTime.Now.ToString("s"));
            var rs = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            L("-- 丢失 shader / 空材质的 renderer --");
            int bad = 0;
            foreach (var r in rs)
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                    { L("  BAD " + GetPath(r.transform) + " mat=" + (m == null ? "null" : m.name)); bad++; }
                }
            }
            L("  total bad = " + bad);

            L("-- 同名重复对象（可能双份网格 z-fighting） --");
            var byName = new Dictionary<string, List<MeshRenderer>>();
            foreach (var r in rs)
            {
                string key = r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name;
                if (!byName.TryGetValue(key, out var lst)) { lst = new List<MeshRenderer>(); byName[key] = lst; }
                lst.Add(r);
            }
            foreach (var kv in byName)
            {
                if (kv.Value.Count < 2) continue;
                // 只报包围盒明显重叠的
                for (int i = 0; i < kv.Value.Count; i++)
                    for (int j = i + 1; j < kv.Value.Count; j++)
                    {
                        var a = kv.Value[i]; var b = kv.Value[j];
                        if (!a.gameObject.activeInHierarchy || !b.gameObject.activeInHierarchy) continue;
                        if (!a.bounds.Intersects(b.bounds)) continue;
                        float vol = BoundsOverlap(a.bounds, b.bounds);
                        if (vol < 0.0005f) continue;
                        L("  OVERLAP " + kv.Key + "  [" + GetPath(a.transform) + "] vs [" + GetPath(b.transform) + "] overlapVol=" + vol.ToString("F5")
                            + " aSize=" + a.bounds.size.ToString("F3") + " bSize=" + b.bounds.size.ToString("F3"));
                    }
            }

            L("-- E13 / E14 子树里的小型白色面片候选 --");
            foreach (var rootName in new[] { "E13_Microscope_Inverted_withFlask", "E14_CellCounter_Automated" })
            {
                foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>(true))
                {
                    if (t.name != rootName) continue;
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var b = r.bounds;
                        var m = r.sharedMaterial;
                        bool white = false;
                        if (m != null) { var c = GetC(m, "_BaseColor"); white = c.r > 0.85f && c.g > 0.85f && c.b > 0.85f; }
                        L("  " + rootName + " :: " + r.name + " size=" + b.size.ToString("F3") + " center=" + b.center.ToString("F2")
                            + " white=" + white + " mat=" + (m == null ? "null" : m.name));
                    }
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static float BoundsOverlap(Bounds a, Bounds b)
    {
        float x = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
        float y = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);
        float z = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
        if (x <= 0 || y <= 0 || z <= 0) return 0f;
        return x * y * z;
    }

    // 132 四向全景
    [MenuItem("Tools/Art/BSL2/132 Render Four Way Panoramas")]
    public static void FourWay()
    {
        sb.Length = 0;
        try
        {
            L("== Diag132 four-way " + DateTime.Now.ToString("s"));
            var walls = FindMR("Shell_Walls");
            if (walls == null) { L("FATAL no Shell_Walls"); Flush(); return; }
            Vector3 c = walls.bounds.center;
            L("room center=" + c.ToString("F2") + " size=" + walls.bounds.size.ToString("F2"));
            Vector3 p = new Vector3(c.x, 1.65f, c.z);
            Shot("dir_plusX", p, p + Vector3.right * 5f, 75f);
            Shot("dir_minusX", p, p + Vector3.left * 5f, 75f);
            Shot("dir_plusZ", p, p + Vector3.forward * 5f, 75f);
            Shot("dir_minusZ", p, p + Vector3.back * 5f, 75f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__d130cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f;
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
