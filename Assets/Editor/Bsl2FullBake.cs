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

// 墙顶暗带定版：洗墙灯强度微调 + 全量重烘（res260/4096 + 光图压缩 + 非方向光图）
// 120：按 Temp/washer_tune.txt 设置全部 WallWash_* 强度并保存场景
// 121：恢复试烘参数（res80/2048，与上一轮试烘完全一致，只让洗墙灯强度成为唯一变量）
// 122：启动试烘（复用 Bsl2PreviewBake 的异步烘焙与状态文件）
// 123：设置全量烘焙参数（定版 + 压缩 + 非方向）
// 124：启动全量烘焙（异步，状态 Temp/bsl2_full_state.txt，完成 Temp/bsl2_full_done.txt）
// 125：取消全量烘焙
// 126：渲染验证图（wide / junction / 玻璃 / 物镜）
public static class Bsl2FullBake
{
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_full_log.txt";
    const string STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_full_state.txt";
    const string DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_full_done.txt";
    const string TUNE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/washer_tune.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fullbake_20261228";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static object GetProp(object o, string n)
    {
        if (o == null) return null;
        var t = o.GetType();
        var p = t.GetProperty(n, BindingFlags.Public | BindingFlags.Instance);
        if (p != null) return p.GetValue(o, null);
        var f = t.GetField(n, BindingFlags.Public | BindingFlags.Instance);
        return f != null ? f.GetValue(o) : null;
    }
    static bool SetProp(object o, string n, object v)
    {
        if (o == null) return false;
        var t = o.GetType();
        try
        {
            var p = t.GetProperty(n, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite)
            {
                object cv = v;
                if (p.PropertyType.IsEnum) cv = Enum.Parse(p.PropertyType, v.ToString(), true);
                else if (p.PropertyType == typeof(float)) cv = Convert.ToSingle(v, System.Globalization.CultureInfo.InvariantCulture);
                else if (p.PropertyType == typeof(int)) cv = Convert.ToInt32(v, System.Globalization.CultureInfo.InvariantCulture);
                else if (p.PropertyType == typeof(bool)) cv = Convert.ToBoolean(v);
                p.SetValue(o, cv, null); return true;
            }
            var f = t.GetField(n, BindingFlags.Public | BindingFlags.Instance);
            if (f != null)
            {
                object cv = v;
                if (f.FieldType.IsEnum) cv = Enum.Parse(f.FieldType, v.ToString(), true);
                else if (f.FieldType == typeof(float)) cv = Convert.ToSingle(v, System.Globalization.CultureInfo.InvariantCulture);
                else if (f.FieldType == typeof(int)) cv = Convert.ToInt32(v, System.Globalization.CultureInfo.InvariantCulture);
                else if (f.FieldType == typeof(bool)) cv = Convert.ToBoolean(v);
                f.SetValue(o, cv); return true;
            }
        }
        catch (Exception e) { L("  SetProp(" + n + ") ex " + e.Message); }
        return false;
    }

    static void Dump(LightingSettings ls, string tag)
    {
        L(tag + ": res=" + GetProp(ls, "lightmapResolution") + " max=" + GetProp(ls, "lightmapMaxSize")
            + " d/i/e=" + GetProp(ls, "directSampleCount") + "/" + GetProp(ls, "indirectSampleCount") + "/" + GetProp(ls, "environmentSampleCount")
            + " bounce=" + GetProp(ls, "maxBounces") + "/" + GetProp(ls, "minBounces")
            + " indirectScale=" + GetProp(ls, "indirectScale")
            + " ao=" + GetProp(ls, "ao") + " aoDist=" + GetProp(ls, "aoMaxDistance")
            + " compress=" + GetProp(ls, "compressLightmaps") + "/" + GetProp(ls, "lightmapCompression")
            + " dirMode=" + GetProp(ls, "directionalityMode"));
    }

    // ---------------- 120 洗墙灯强度 ----------------
    [MenuItem("Tools/Art/BSL2/120 Set Washer Intensity")]
    public static void SetWasherIntensity()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== SetWasherIntensity " + DateTime.Now.ToString("s"));
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL 不是 Lab_BSL2"); Flush(); return; }
            if (!File.Exists(TUNE)) { L("NO TUNE FILE " + TUNE); Flush(); return; }
            float v = 0.3f;
            if (!float.TryParse(File.ReadAllText(TUNE).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v))
            { L("BAD TUNE VALUE"); Flush(); return; }
            int n = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (l == null || !l.name.StartsWith("WallWash_")) continue;
                l.intensity = v; EditorUtility.SetDirty(l); n++;
            }
            L("set intensity=" + v + " on " + n + " washers");
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------------- 121 试烘参数（与上一轮一致） ----------------
    [MenuItem("Tools/Art/BSL2/121 Prepare Preview Params (res80)")]
    public static void PreparePreview()
    {
        sb.Length = 0;
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("NO LS"); Flush(); return; }
            Dump(ls, "before");
            L("res=80 " + SetProp(ls, "lightmapResolution", 80) + " max=2048 " + SetProp(ls, "lightmapMaxSize", 2048)
                + " d=32 " + SetProp(ls, "directSampleCount", 32)
                + " i=256 " + SetProp(ls, "indirectSampleCount", 256)
                + " e=32 " + SetProp(ls, "environmentSampleCount", 32));
            L("bounce 4/1 " + SetProp(ls, "maxBounces", 4) + "/" + SetProp(ls, "minBounces", 1)
                + " indirectScale=1.3 " + SetProp(ls, "indirectScale", 1.3f));
            L("ao=true " + SetProp(ls, "ao", true) + " aoDist=0.25 " + SetProp(ls, "aoMaxDistance", 0.25f));
            Dump(ls, "after ");
            EditorUtility.SetDirty(ls); AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = ls;
            L("prepared(preview)");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------------- 122 启动试烘 ----------------
    [MenuItem("Tools/Art/BSL2/122 Start Preview Bake (async)")]
    public static void StartPreview() { Bsl2PreviewBake.StartBake(); }

    // ---------------- 127 LightingSettings 属性/枚举诊断 ----------------
    [MenuItem("Tools/Art/BSL2/127 Dump LightingSettings Props")]
    public static void DumpProps()
    {
        sb.Length = 0;
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("NO LS"); Flush(); return; }
            var t = ls.GetType();
            L("== type=" + t.FullName);
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.Name.IndexOf("ightmap", StringComparison.OrdinalIgnoreCase) < 0
                    && p.Name.IndexOf("ake", StringComparison.OrdinalIgnoreCase) < 0
                    && p.Name.IndexOf("irect", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string en = p.PropertyType.IsEnum ? " enum[" + string.Join("|", Enum.GetNames(p.PropertyType)) + "]" : "";
                object v = null; try { v = p.GetValue(ls, null); } catch { }
                L("  P " + p.Name + " : " + p.PropertyType.Name + en + " = " + v + (p.CanWrite ? "" : " (readonly)"));
            }
            var so = new SerializedObject(ls);
            var it = so.GetIterator();
            while (it.NextVisible(true))
            {
                if (it.name.IndexOf("Lightmap", StringComparison.OrdinalIgnoreCase) < 0
                    && it.name.IndexOf("Bake", StringComparison.OrdinalIgnoreCase) < 0) continue;
                L("  S " + it.name + " (" + it.propertyType + ") = " + (it.propertyType == SerializedPropertyType.Enum ? it.enumValueIndex + ":" + it.enumDisplayNames[it.enumValueIndex] : it.displayName));
            }
            var les = typeof(LightmapEditorSettings);
            L("== LightmapEditorSettings static:");
            foreach (var p in les.GetProperties(BindingFlags.Public | BindingFlags.Static))
            {
                if (p.Name.IndexOf("ake", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string en = p.PropertyType.IsEnum ? " enum[" + string.Join("|", Enum.GetNames(p.PropertyType)) + "]" : "";
                object v = null; try { v = p.GetValue(null, null); } catch { }
                L("  " + p.Name + " : " + p.PropertyType.Name + en + " = " + v);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------------- 123 全量烘焙参数 ----------------
    [MenuItem("Tools/Art/BSL2/123 Prepare Full Bake Params")]
    public static void PrepareFull()
    {
        sb.Length = 0;
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("NO LS"); Flush(); return; }
            Dump(ls, "before");

            var pc = ls.GetType().GetProperty("lightmapCompression", BindingFlags.Public | BindingFlags.Instance);
            var pb = ls.GetType().GetProperty("lightmapsBakeMode", BindingFlags.Public | BindingFlags.Instance);
            if (pc != null) L("compression enum = " + string.Join(",", Enum.GetNames(pc.PropertyType)));
            if (pb != null) L("bakeMode enum = " + string.Join(",", Enum.GetNames(pb.PropertyType)));

            L("res=260 " + SetProp(ls, "lightmapResolution", 260) + " max=4096 " + SetProp(ls, "lightmapMaxSize", 4096)
                + " d=64 " + SetProp(ls, "directSampleCount", 64)
                + " i=512 " + SetProp(ls, "indirectSampleCount", 512)
                + " e=64 " + SetProp(ls, "environmentSampleCount", 64));
            L("bounce 2/1 " + SetProp(ls, "maxBounces", 2) + "/" + SetProp(ls, "minBounces", 1)
                + " indirectScale=1.15 " + SetProp(ls, "indirectScale", 1.15f));
            L("ao=true " + SetProp(ls, "ao", true) + " aoDist=0.8 " + SetProp(ls, "aoMaxDistance", 0.8f)
                + " aoExpD=1 " + SetProp(ls, "aoExponentDirect", 1f) + " aoExpI=1 " + SetProp(ls, "aoExponentIndirect", 1f));
            // 压缩：总开关 compressLightmaps + 质量档 lightmapCompression，两者都要设
            L("compressLightmaps=true " + SetProp(ls, "compressLightmaps", true)
                + " compression=NormalQuality " + SetProp(ls, "lightmapCompression", "NormalQuality"));
            // 非方向光图：属性名是 directionalityMode
            L("directionalityMode=NonDirectional " + SetProp(ls, "directionalityMode", "NonDirectional"));
            Dump(ls, "after ");

            var so = new SerializedObject(ls);
            foreach (var n in new[] { "m_LightmapsBakeMode", "m_LightmapCompression" })
            {
                var sp = so.FindProperty(n);
                if (sp != null) L("  serialized " + n + " = " + sp.intValue);
            }

            EditorUtility.SetDirty(ls); AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = ls;
            L("prepared(full)");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------------- 124 启动全量烘焙 ----------------
    static bool seenRunning = false;
    static double t0 = 0, lastTick = 0;

    [MenuItem("Tools/Art/BSL2/124 Start Full Bake (async)")]
    public static void StartFull()
    {
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) return;
            Lightmapping.lightingSettings = ls;
            if (Lightmapping.isRunning) { Debug.Log("[FullBake] already running"); return; }
            if (File.Exists(DONE)) File.Delete(DONE);
            seenRunning = false; t0 = EditorApplication.timeSinceStartup; lastTick = 0;
            File.WriteAllText(STATE, "requested " + DateTime.Now.ToString("s"));
            Lightmapping.Clear();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.BakeAsync();
            Debug.Log("[FullBake] BakeAsync requested");
        }
        catch (Exception e) { try { File.WriteAllText(DONE, "ERR " + e); } catch { } }
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        bool run = false; try { run = Lightmapping.isRunning; } catch { }
        if (run) seenRunning = true;
        if (now - lastTick > 10.0)
        {
            lastTick = now;
            float prog = -1f;
            try { var p = typeof(Lightmapping).GetProperty("buildProgress", BindingFlags.Public | BindingFlags.Static); if (p != null) prog = Convert.ToSingle(p.GetValue(null, null)); } catch { }
            try { File.WriteAllText(STATE, (run ? "running" : "idle") + " seen=" + seenRunning + " elapsed=" + (now - t0).ToString("F0") + " progress=" + prog.ToString("F3") + " t=" + DateTime.Now.ToString("HH:mm:ss")); } catch { }
        }
        if (seenRunning && !run)
        {
            EditorApplication.update -= Tick;
            bool saved = false;
            try { var scene = SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(scene); saved = EditorSceneManager.SaveScene(scene); } catch (Exception e) { Debug.Log("[FullBake] save ex " + e.Message); }
            string msg = "done=" + DateTime.Now.ToString("s") + " elapsed=" + (now - t0).ToString("F0") + "s saved=" + saved;
            try { File.WriteAllText(DONE, msg); } catch { }
            Debug.Log("[FullBake] finished " + msg);
        }
        else if (!seenRunning && !run && (now - t0) > 60.0)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(DONE, "FAILED-TO-START after " + (now - t0).ToString("F0") + "s"); } catch { }
        }
    }

    [MenuItem("Tools/Art/BSL2/125 Cancel Full Bake")]
    public static void CancelFull() { try { Lightmapping.Cancel(); } catch { } }

    // ---------------- 129 保存场景 ----------------
    [MenuItem("Tools/Art/BSL2/129 Save Scene")]
    public static void SaveSceneNow()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== SaveScene " + DateTime.Now.ToString("s") + " dirty=" + scene.isDirty);
            EditorSceneManager.MarkSceneDirty(scene);
            L("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------------- 128 光图运行时信息 ----------------
    [MenuItem("Tools/Art/BSL2/128 Dump Lightmap Runtime Info")]
    public static void DumpLightmaps()
    {
        sb.Length = 0;
        try
        {
            L("== lightmaps " + DateTime.Now.ToString("s"));
            var arr = LightmapSettings.lightmaps;
            L("count=" + (arr == null ? 0 : arr.Length));
            long totalBytes = 0;
            if (arr != null)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    var lm = arr[i];
                    var c = lm.lightmapColor;
                    var d = lm.lightmapDir;
                    if (c == null) { L("  [" + i + "] color=null"); continue; }
                    long b = (long)c.width * c.height * 4;
                    totalBytes += b;
                    L("  [" + i + "] color " + c.name + " " + c.width + "x" + c.height + " fmt=" + c.format
                        + " mips=" + c.mipmapCount + " dir=" + (d == null ? "none" : d.name + " " + d.width + "x" + d.height + " fmt=" + d.format));
                }
            }
            L("approx RGBA32 total = " + (totalBytes / 1024 / 1024) + " MB (未计 mip)");
            L("lightmapsMode=" + LightmapSettings.lightmapsMode);
            var ls = Lightmapping.lightingSettings;
            if (ls != null) Dump(ls, "LS");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------------- 126 验证图 ----------------
    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov = 60f, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__fbcam");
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

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    [MenuItem("Tools/Art/BSL2/126 Render Verify Shots")]
    public static void VerifyShots()
    {
        sb.Length = 0;
        try
        {
            L("== FullBake verify shots " + DateTime.Now.ToString("s"));
            var walls = FindMR("Shell_Walls");
            var ceil = FindMR("Shell_Ceiling");
            if (walls == null || ceil == null) { L("FATAL 找不到 Shell_Walls / Shell_Ceiling"); Flush(); return; }
            var wb = walls.bounds; var cb = ceil.bounds;
            Vector3 c = wb.center; float topY = cb.min.y;
            L("room center=" + c.ToString("F2") + " ceiling minY=" + topY.ToString("F2"));
            Shot("junction_x", new Vector3(c.x, 1.6f, c.z), new Vector3(wb.max.x, topY, c.z));
            Shot("junction_z", new Vector3(c.x, 1.6f, c.z), new Vector3(c.x, topY, wb.max.z));
            Shot("wide", new Vector3(c.x, 1.65f, c.z), new Vector3(c.x + 3f, 1.9f, c.z + 2f), 70f);
            Shot("wide2", new Vector3(c.x - 2.5f, 1.65f, c.z - 2f), new Vector3(c.x + 2f, 1.5f, c.z + 2.5f), 70f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }
}
