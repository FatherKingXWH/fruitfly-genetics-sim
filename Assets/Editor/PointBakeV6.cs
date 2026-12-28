using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 重烘 B 变体（2026-12-27）：
// 目的：消除靠墙灯 118°/65° Spot 锥边在墙面上形成的「扇贝/拱形」波浪 + 照亮 2.2m 以上原来没照到的上部墙带。
// 改动只有三处（31 盏 BSL2_PanelLight_*）：SpotAngle 118→170、InnerSpotAngle 65→150、Intensity 2.0→1.78。
// 灯位/朝向/范围/颜色/剔除层/探针/后处理/光图参数/采样质量（LS 现值 direct64/indirect512/env64）一律不动。
public static class PointBakeV6
{
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_v6_log.txt";
    const string STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_v6_state.txt";
    const string DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_v6_done.txt";
    const float NEW_OUTER = 170f;
    const float NEW_INNER = 150f;
    const float NEW_INTENSITY = 1.78f;
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    [MenuItem("Tools/RebakeB/10 Verify + Prepare V6 (cone 170/150, I 1.78)")]
    public static void VerifyAndPrepare()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== scene: " + scene.path + "  time=" + DateTime.Now.ToString("s"));
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL: 不是 Lab_BSL2 场景"); Flush(); return; }

            int ok31 = 0, already = 0, bad = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (l == null) continue;
                if (l.name.StartsWith("BSL2_PanelLight_"))
                {
                    if (l.type != LightType.Spot || l.lightmapBakeType != LightmapBakeType.Baked) { bad++; L("  BAD " + l.name + " type=" + l.type + " bake=" + l.lightmapBakeType); continue; }
                    bool isBase = Mathf.Abs(l.spotAngle - 118f) < 0.1f && Mathf.Abs(l.innerSpotAngle - 65f) < 0.1f && Mathf.Abs(l.intensity - 2.0f) < 0.01f;
                    bool isNew = Mathf.Abs(l.spotAngle - NEW_OUTER) < 0.1f && Mathf.Abs(l.innerSpotAngle - NEW_INNER) < 0.1f && Mathf.Abs(l.intensity - NEW_INTENSITY) < 0.01f;
                    if (isBase) ok31++; else if (isNew) already++; else { bad++; L("  UNEXPECTED " + l.name + " angle=" + l.spotAngle + " inner=" + l.innerSpotAngle + " I=" + l.intensity); }
                    // 改动
                    l.spotAngle = NEW_OUTER;
                    l.innerSpotAngle = NEW_INNER;
                    l.intensity = NEW_INTENSITY;
                    EditorUtility.SetDirty(l);
                }
                else
                {
                    L("  其它灯（未动）: " + l.name + " type=" + l.type + " bake=" + l.lightmapBakeType + " I=" + l.intensity + " range=" + l.range + " angle=" + l.spotAngle + " shadow=" + l.shadows);
                }
            }
            L("[1] PanelLight 计数: 基线118/65/2.0=" + ok31 + " 已是新值=" + already + " 异常=" + bad + " （应合计 31）");
            if (ok31 + already != 31 || bad != 0) { L("FAIL: 灯状态不符合预期，未保存"); Flush(); return; }

            // 复核
            int v31 = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l != null && l.name.StartsWith("BSL2_PanelLight_") && Mathf.Abs(l.spotAngle - NEW_OUTER) < 0.1f && Mathf.Abs(l.innerSpotAngle - NEW_INNER) < 0.1f && Mathf.Abs(l.intensity - NEW_INTENSITY) < 0.01f) v31++;
            L("[2] 复核: 31 盏均为 SpotAngle=" + NEW_OUTER + " / InnerSpotAngle=" + NEW_INNER + " / Intensity=" + NEW_INTENSITY + " → " + v31 + "/31 " + (v31 == 31 ? "PASS" : "FAIL"));

            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            L("[3] LightingSettings（本步不改）: " + (ls != null ? ("res=" + ls.lightmapResolution + " maxSize=" + ls.lightmapMaxSize + " direct=" + ls.directSampleCount + " indirect=" + ls.indirectSampleCount + " env=" + ls.environmentSampleCount + " bounces=" + ls.maxBounces + " indirectScale=" + ls.indirectScale) : "null"));

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            L("[4] 保存场景 saved=" + saved);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[PointBakeV6] prepare done");
    }

    static bool seenRunning = false;
    static double t0 = 0, lastTick = 0;

    [MenuItem("Tools/RebakeB/11 Start Bake Async V6")]
    public static void StartBake()
    {
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { Debug.Log("[PointBakeV6] no ls"); return; }
            Lightmapping.lightingSettings = ls;
            if (Lightmapping.isRunning) { Debug.Log("[PointBakeV6] already running"); return; }
            if (File.Exists(DONE)) File.Delete(DONE);
            seenRunning = false; t0 = EditorApplication.timeSinceStartup; lastTick = 0;
            File.WriteAllText(STATE, "requested " + DateTime.Now.ToString("s"));
            Lightmapping.Clear();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.BakeAsync();
            Debug.Log("[PointBakeV6] BakeAsync requested");
        }
        catch (Exception e) { try { File.WriteAllText(DONE, "ERR " + e); } catch { } }
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        bool run = false;
        try { run = Lightmapping.isRunning; } catch { }
        if (run) seenRunning = true;
        if (now - lastTick > 3.0)
        {
            lastTick = now;
            float prog = -1f;
            try
            {
                var p = typeof(Lightmapping).GetProperty("buildProgress", BindingFlags.Public | BindingFlags.Static);
                if (p != null) prog = Convert.ToSingle(p.GetValue(null, null));
            }
            catch { }
            try { File.WriteAllText(STATE, (run ? "running" : "idle") + " seen=" + seenRunning + " elapsed=" + (now - t0).ToString("F0") + " progress=" + prog.ToString("F3") + " t=" + DateTime.Now.ToString("HH:mm:ss")); } catch { }
        }
        if (seenRunning && !run)
        {
            EditorApplication.update -= Tick;
            bool saved = false;
            try
            {
                var scene = SceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                saved = EditorSceneManager.SaveScene(scene);
            }
            catch (Exception e) { Debug.Log("[PointBakeV6] save ex " + e.Message); }
            string msg = "done=" + DateTime.Now.ToString("s") + " elapsed=" + (now - t0).ToString("F0") + "s saved=" + saved;
            try { File.WriteAllText(DONE, msg); } catch { }
            Debug.Log("[PointBakeV6] bake finished " + msg);
        }
        else if (!seenRunning && !run && (now - t0) > 30.0)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(DONE, "FAILED-TO-START after " + (now - t0).ToString("F0") + "s"); } catch { }
        }
    }

    [MenuItem("Tools/RebakeB/12 Log Status V6")]
    public static void LogStatus()
    {
        sb.Length = 0;
        L("isRunning=" + Lightmapping.isRunning);
        L("state=" + (File.Exists(STATE) ? File.ReadAllText(STATE) : "(no state)"));
        L("done=" + (File.Exists(DONE) ? File.ReadAllText(DONE) : "(no done)"));
        Flush();
    }

    [MenuItem("Tools/RebakeB/19 Cancel Bake V6")]
    public static void CancelBake()
    {
        try { Lightmapping.Cancel(); } catch { }
    }
}
