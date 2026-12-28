using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 方案 B'（规范版重烘）：只提质量、不提能量。
// 规范：31 盏 Spot(118°/7.5m/2.0/Baked) 不动；Directional Light 不动；Custom 近黑探针不动；
//       indirectScale=1 / albedoBoost=1 / bounces=2(min1) / envImportance=true / res 260 / 探针近黑 → 一律保持。
// 只改采样质量：direct 32→48、indirect 256→512、environment 32→48；其余原样。
public static class PointBakeV5
{
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string PROBE_FILE = "Assets/Scene/Test/Lab_BSL2_Reflections/BSL2_ReflectionProbe.exr";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_v5_log.txt";
    const string STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_v5_state.txt";
    const string DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_v5_done.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static object GetProp(object obj, string name)
    {
        if (obj == null) return null;
        var t = obj.GetType();
        var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (p != null) return p.GetValue(obj, null);
        var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (f != null) return f.GetValue(obj);
        return null;
    }

    static bool SetProp(object obj, string name, object val)
    {
        if (obj == null) return false;
        var t = obj.GetType();
        var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (p != null && p.CanWrite)
        {
            object cv = val;
            if (p.PropertyType.IsEnum) cv = Enum.Parse(p.PropertyType, val.ToString(), true);
            else if (p.PropertyType == typeof(float)) cv = Convert.ToSingle(val, System.Globalization.CultureInfo.InvariantCulture);
            else if (p.PropertyType == typeof(int)) cv = Convert.ToInt32(val, System.Globalization.CultureInfo.InvariantCulture);
            else if (p.PropertyType == typeof(bool)) cv = Convert.ToBoolean(val);
            p.SetValue(obj, cv, null);
            return true;
        }
        var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (f != null)
        {
            object cv = val;
            if (f.FieldType.IsEnum) cv = Enum.Parse(f.FieldType, val.ToString(), true);
            else if (f.FieldType == typeof(float)) cv = Convert.ToSingle(val, System.Globalization.CultureInfo.InvariantCulture);
            else if (f.FieldType == typeof(int)) cv = Convert.ToInt32(val, System.Globalization.CultureInfo.InvariantCulture);
            else if (f.FieldType == typeof(bool)) cv = Convert.ToBoolean(val);
            f.SetValue(obj, cv);
            return true;
        }
        return false;
    }

    static string F(object o) { return o == null ? "(null)" : Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture); }

    [MenuItem("Tools/RebakeB/0 Verify + Prepare (quality only)")]
    public static void VerifyAndPrepare()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== scene: " + scene.path + "  time=" + DateTime.Now.ToString("s"));
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL: 不是 Lab_BSL2 场景"); Flush(); return; }
            bool pass = true;

            // 1) lights baseline check
            int spotOk = 0, spotBad = 0, otherActiveLights = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (l == null) continue;
                if (l.type == LightType.Spot && l.lightmapBakeType == LightmapBakeType.Baked)
                {
                    bool ok = Mathf.Abs(l.intensity - 2f) < 0.01f && Mathf.Abs(l.range - 7.5f) < 0.01f && Mathf.Abs(l.spotAngle - 118f) < 0.1f
                              && Mathf.Abs(l.color.r - 0.96f) < 0.01f && Mathf.Abs(l.color.g - 0.98f) < 0.01f && Mathf.Abs(l.color.b - 1.0f) < 0.01f;
                    if (ok) spotOk++; else { spotBad++; L("  SPOT 偏离基线: " + l.name + " I=" + l.intensity + " range=" + l.range + " angle=" + l.spotAngle + " col=" + l.color); }
                }
                else
                {
                    otherActiveLights++;
                    L("  其它灯: " + l.name + " type=" + l.type + " bake=" + l.lightmapBakeType + " I=" + l.intensity + " shadow=" + l.shadows + " enabled=" + l.enabled + " active=" + l.gameObject.activeInHierarchy);
                }
            }
            L("[1] Spot 118°/7.5m/2.0/Baked: ok=" + spotOk + " bad=" + spotBad + " （应为 31/0）→ " + ((spotOk == 31 && spotBad == 0) ? "PASS" : "FAIL"));
            if (!(spotOk == 31 && spotBad == 0)) pass = false;

            // 2) probe check（Custom + 近黑占位 3001 字节）
            var probeGo = GameObject.Find("BSL2_ReflectionProbe");
            var probe = probeGo != null ? probeGo.GetComponent<ReflectionProbe>() : null;
            long psize = File.Exists(PROBE_FILE) ? new FileInfo(PROBE_FILE).Length : -1;
            bool probeOk = probe != null && probe.mode == ReflectionProbeMode.Custom && probe.customBakedTexture != null && psize == 3001;
            L("[2] Probe: mode=" + (probe != null ? probe.mode.ToString() : "null") + " customTex=" + (probe != null && probe.customBakedTexture != null) + " exrBytes=" + psize + " （应 Custom + 3001）→ " + (probeOk ? "PASS" : "FAIL"));
            if (!probeOk) pass = false;

            // 3) lighting settings baseline
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("FATAL: no " + LS_PATH); Flush(); return; }
            string cur = "indirectScale=" + F(GetProp(ls, "indirectScale")) + " albedoBoost=" + F(GetProp(ls, "albedoBoost")) + " bounces=" + F(GetProp(ls, "maxBounces")) + "/" + F(GetProp(ls, "minBounces"))
                + " envImp=" + F(GetProp(ls, "environmentImportanceSampling")) + " res=" + F(GetProp(ls, "lightmapResolution")) + " maxSize=" + F(GetProp(ls, "lightmapMaxSize"))
                + " direct=" + F(GetProp(ls, "directSampleCount")) + " indirect=" + F(GetProp(ls, "indirectSampleCount")) + " env=" + F(GetProp(ls, "environmentSampleCount"))
                + " denoise=" + F(GetProp(ls, "denoiserTypeDirect")) + "/" + F(GetProp(ls, "denoiserTypeIndirect")) + "/" + F(GetProp(ls, "denoiserTypeAO")) + " filtering=" + F(GetProp(ls, "filteringMode"))
                + " lightmapper=" + F(GetProp(ls, "lightmapper")) + " compression=" + F(GetProp(ls, "lightmapCompression"));
            L("[3] LightingSettings 现值: " + cur);
            bool baseOk = Math.Abs(Convert.ToSingle(GetProp(ls, "indirectScale")) - 1f) < 0.001f
                && Math.Abs(Convert.ToSingle(GetProp(ls, "albedoBoost")) - 1f) < 0.001f
                && Convert.ToInt32(GetProp(ls, "maxBounces")) == 2 && Convert.ToInt32(GetProp(ls, "minBounces")) == 1
                && Convert.ToBoolean(GetProp(ls, "environmentImportanceSampling")) == true
                && Math.Abs(Convert.ToSingle(GetProp(ls, "lightmapResolution")) - 260f) < 0.01f
                && Convert.ToInt32(GetProp(ls, "directSampleCount")) == 32 && Convert.ToInt32(GetProp(ls, "indirectSampleCount")) == 256 && Convert.ToInt32(GetProp(ls, "environmentSampleCount")) == 32;
            L("    基线比对（v1: indirectScale 1 / albedoBoost 1 / bounces 2-1 / envImp true / res 260 / 32-256-32）→ " + (baseOk ? "PASS" : "FAIL"));
            if (!baseOk) pass = false;

            L("SPEC VERDICT: " + (pass ? "PASS —— 符合『只提质量不提能量』规范，可以开始" : "FAIL —— 不符合规范，别烘"));
            if (!pass) { Flush(); return; }

            // 4) apply quality-only changes
            L("[4] 只改采样质量（幂等）:");
            var changes = new (string k, object v)[] { ("directSampleCount", 48), ("indirectSampleCount", 512), ("environmentSampleCount", 48) };
            foreach (var c in changes)
            {
                object before = GetProp(ls, c.k);
                bool ok = SetProp(ls, c.k, c.v);
                object after = GetProp(ls, c.k);
                L("    " + c.k + ": " + F(before) + " -> " + F(after) + " " + (ok ? "ok" : "FAIL"));
            }
            // 断言其它敏感项未被改动
            string after2 = "indirectScale=" + F(GetProp(ls, "indirectScale")) + " albedoBoost=" + F(GetProp(ls, "albedoBoost")) + " bounces=" + F(GetProp(ls, "maxBounces")) + "/" + F(GetProp(ls, "minBounces")) + " res=" + F(GetProp(ls, "lightmapResolution"));
            L("    复核敏感项未动: " + after2);
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = ls;
            L("[5] 灯/物体/探针/后处理：本步骤全部未改动");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[PointBakeV5] verify+prepare done");
    }

    static bool seenRunning = false;
    static double t0 = 0, lastTick = 0;

    [MenuItem("Tools/RebakeB/1 Start Bake Async")]
    public static void StartBake()
    {
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { Debug.Log("[PointBakeV5] no ls"); return; }
            Lightmapping.lightingSettings = ls;
            if (Lightmapping.isRunning) { Debug.Log("[PointBakeV5] already running"); return; }
            if (File.Exists(DONE)) File.Delete(DONE);
            seenRunning = false; t0 = EditorApplication.timeSinceStartup; lastTick = 0;
            File.WriteAllText(STATE, "requested " + DateTime.Now.ToString("s"));
            Lightmapping.Clear();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.BakeAsync();
            Debug.Log("[PointBakeV5] BakeAsync requested");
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
            catch (Exception e) { Debug.Log("[PointBakeV5] save ex " + e.Message); }
            string msg = "done=" + DateTime.Now.ToString("s") + " elapsed=" + (now - t0).ToString("F0") + "s saved=" + saved;
            try { File.WriteAllText(DONE, msg); } catch { }
            Debug.Log("[PointBakeV5] bake finished " + msg);
        }
        else if (!seenRunning && !run && (now - t0) > 30.0)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(DONE, "FAILED-TO-START after " + (now - t0).ToString("F0") + "s"); } catch { }
        }
    }

    [MenuItem("Tools/RebakeB/2 Log Status")]
    public static void LogStatus()
    {
        sb.Length = 0;
        L("isRunning=" + Lightmapping.isRunning);
        L("state=" + (File.Exists(STATE) ? File.ReadAllText(STATE) : "(no state)"));
        L("done=" + (File.Exists(DONE) ? File.ReadAllText(DONE) : "(no done)"));
        L("lightmaps=" + LightmapSettings.lightmaps.Length);
        Flush();
    }

    [MenuItem("Tools/RebakeB/9 Cancel Bake")]
    public static void CancelBake()
    {
        try { Lightmapping.Cancel(); } catch { }
    }
}
