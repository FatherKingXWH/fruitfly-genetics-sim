using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 462：高精度烘焙（保持当前敞亮感与材质感）
// 只提高 texel 密度 / 采样 / 压缩 / 探针采样；不改灯光、AO、indirectScale、bounce、材质、后处理
public static class Bsl2Apply464
{
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LP_PATH = "Assets/Settings/BSL2_LightmapParams.lighting";
    const string WORK = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work";
    const string STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_highbake464_state.txt";
    const string DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_highbake464_done.txt";
    const string LOG = WORK + "/bsl2_apply464.txt";

    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { Directory.CreateDirectory(WORK); File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static void SetF(SerializedObject so, string n, float v)
    {
        var p = so.FindProperty(n);
        if (p != null) { p.floatValue = v; L("  " + n + "=" + v.ToString("F3", CultureInfo.InvariantCulture)); }
        else L("  (missing " + n + ")");
    }
    static void SetI(SerializedObject so, string n, int v)
    {
        var p = so.FindProperty(n);
        if (p != null) { p.intValue = v; L("  " + n + "=" + v); }
        else L("  (missing " + n + ")");
    }

    [MenuItem("Tools/Art/BSL2/464 High Precision Bake (Keep Look)")]
    public static void Run()
    {
        sb.Length = 0;
        try
        {
            var sc = SceneManager.GetActiveScene();
            L("== 464 High Precision Bake " + DateTime.Now.ToString("s") + " scene=" + sc.path);
            if (sc.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL wrong scene"); Flush(); return; }
            if (Application.isPlaying) { L("FATAL in play mode"); Flush(); return; }
            if (Lightmapping.isRunning) { L("FATAL bake already running"); Flush(); return; }

            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("FATAL no LightingSettings"); Flush(); return; }
            Lightmapping.lightingSettings = ls;

            var so = new SerializedObject(ls);
            L("-- precision up (lighting/tones unchanged) --");
            SetF(so, "m_BakeResolution", 260f);                 // 200 -> 260 (+30% texel density)
            SetI(so, "m_LightmapMaxSize", 4096);                // WebGL-safe cap
            SetI(so, "m_Padding", 6);                           // 4 -> 6 (avoid atlas bleed at higher density)
            SetI(so, "m_PVRDirectSampleCount", 128);            // 64 -> 128
            SetI(so, "m_PVRSampleCount", 512);                  // 256 -> 512
            SetI(so, "m_PVREnvironmentSampleCount", 128);       // 64 -> 128
            SetI(so, "m_LightProbeSampleCountMultiplier", 8);   // 4 -> 8
            SetI(so, "m_LightmapCompression", 3);               // 2 NormalQuality -> 3 HighQuality
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ls);

            var lp = AssetDatabase.LoadAssetAtPath<LightmapParameters>(LP_PATH);
            if (lp != null)
            {
                var s2 = new SerializedObject(lp);
                var p = s2.FindProperty("antiAliasingSamples");
                if (p != null) { p.intValue = 32; s2.ApplyModifiedPropertiesWithoutUndo(); L("  lp.antiAliasingSamples=32"); }
                EditorUtility.SetDirty(lp);
            }
            AssetDatabase.SaveAssets();

            L("-- look preserved --");
            L("  AO=" + ls.ao + " aoDist=" + ls.aoMaxDistance + " aoExpIndirect=" + ls.aoExponentIndirect
                + " aoExpDirect=" + ls.aoExponentDirect + " indirectScale=" + ls.indirectScale
                + " bounces=" + ls.maxBounces + "/" + ls.minBounces + " albedoBoost=" + ls.albedoBoost);

            if (File.Exists(DONE)) File.Delete(DONE);
            File.WriteAllText(STATE, "requested " + DateTime.Now.ToString("s"), Encoding.UTF8);

            seenRunning = false; t0 = EditorApplication.timeSinceStartup; lastTick = 0;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.BakeAsync();
            L("BakeAsync requested");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(DONE, "ERR " + e); } catch { } }
        Flush();
    }

    static bool seenRunning = false;
    static double t0 = 0, lastTick = 0;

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
            try { File.WriteAllText(STATE, (run ? "running" : "idle") + " seen=" + seenRunning + " elapsed=" + (now - t0).ToString("F0") + " progress=" + prog.ToString("F3") + " t=" + DateTime.Now.ToString("HH:mm:ss"), Encoding.UTF8); } catch { }
        }
        if (seenRunning && !run)
        {
            EditorApplication.update -= Tick;
            bool saved = false;
            try { var sc = SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); saved = EditorSceneManager.SaveScene(sc); } catch (Exception e) { L("save ex " + e.Message); }
            int count = LightmapSettings.lightmaps != null ? LightmapSettings.lightmaps.Length : -1;
            string msg = "done=" + DateTime.Now.ToString("s") + " elapsed=" + (now - t0).ToString("F0") + "s saved=" + saved + " lightmaps=" + count;
            L(msg); Flush();
            try { File.WriteAllText(DONE, msg, Encoding.UTF8); } catch { }
            Debug.Log("[Bsl2Apply464] " + msg);
        }
        else if (!seenRunning && !run && (now - t0) > 90.0)
        {
            EditorApplication.update -= Tick;
            L("FAILED-TO-START after " + (now - t0).ToString("F0") + "s"); Flush();
            try { File.WriteAllText(DONE, "FAILED-TO-START", Encoding.UTF8); } catch { }
        }
    }
}
