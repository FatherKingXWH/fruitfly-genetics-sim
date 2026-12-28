using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// V7 正规重烘（2026-12-27 21:30，响应客户“重新打光烘焙而不是让墙板发光”）：
// - 墙/天花恢复正常吃烘焙光（材质侧菜单 70 已恢复 _GIWeight=1 / emission=0，由本脚本复核）
// - 灯：31 盏 Spot 保持 V6 的 170°/内锥150°（墙面无波浪），强度 1.78→1.55（降低直射硬对比，让反弹更柔和）
// - 烘焙：开 AO（maxDistance 0.8），indirectScale 1.0→1.15 让高处/角落更柔；其余同 V6（direct64/indirect512/env64, bounces2, res260, max4096, OIDN）
public static class PointBakeV7
{
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_v7_log.txt";
    const string STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_v7_state.txt";
    const string DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_v7_done.txt";
    const float NEW_OUTER = 170f, NEW_INNER = 150f, NEW_INTENSITY = 1.55f;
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
        catch { }
        return false;
    }

    [MenuItem("Tools/RebakeB/20 Verify + Prepare V7 (rebake proper, AO on)")]
    public static void VerifyAndPrepare()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== scene: " + scene.path + "  time=" + DateTime.Now.ToString("s"));
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL: 不是 Lab_BSL2 场景"); Flush(); return; }

            int n = 0, bad = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (l == null) continue;
                if (l.name.StartsWith("BSL2_PanelLight_"))
                {
                    if (l.type != LightType.Spot || l.lightmapBakeType != LightmapBakeType.Baked) { bad++; L("  BAD " + l.name + " type=" + l.type + " bake=" + l.lightmapBakeType); continue; }
                    l.spotAngle = NEW_OUTER; l.innerSpotAngle = NEW_INNER; l.intensity = NEW_INTENSITY;
                    EditorUtility.SetDirty(l); n++;
                }
                else L("  其它灯（未动）: " + l.name + " type=" + l.type + " I=" + l.intensity + " range=" + l.range + " angle=" + l.spotAngle);
            }
            L("[1] PanelLight set: count=" + n + " bad=" + bad + " -> Spot " + NEW_OUTER + "/" + NEW_INNER + " I=" + NEW_INTENSITY + " " + (n == 31 && bad == 0 ? "PASS" : "FAIL"));

            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("NO LS"); Flush(); return; }
            L("[2] LS before: res=" + GetProp(ls, "lightmapResolution") + " max=" + GetProp(ls, "lightmapMaxSize") + " d/i/e=" + GetProp(ls, "directSampleCount") + "/" + GetProp(ls, "indirectSampleCount") + "/" + GetProp(ls, "environmentSampleCount")
                + " bounce=" + GetProp(ls, "maxBounces") + "/" + GetProp(ls, "minBounces") + " indirectScale=" + GetProp(ls, "indirectScale") + " ao=" + GetProp(ls, "ao") + " aoDist=" + GetProp(ls, "aoMaxDistance")
                + " aoExpD=" + GetProp(ls, "aoExponentDirect") + " aoExpI=" + GetProp(ls, "aoExponentIndirect") + " denoise=" + GetProp(ls, "denoiserTypeDirect") + "/" + GetProp(ls, "denoiserTypeIndirect"));
            L("    set: direct=64 " + SetProp(ls, "directSampleCount", 64) + " indirect=512 " + SetProp(ls, "indirectSampleCount", 512) + " env=64 " + SetProp(ls, "environmentSampleCount", 64));
            L("    set: res=260 " + SetProp(ls, "lightmapResolution", 260) + " max=4096 " + SetProp(ls, "lightmapMaxSize", 4096) + " bounces=2 " + SetProp(ls, "maxBounces", 2) + " min=1 " + SetProp(ls, "minBounces", 1));
            L("    set: indirectScale=1.15 " + SetProp(ls, "indirectScale", 1.15f) + " albedoBoost=1 " + SetProp(ls, "albedoBoost", 1f) + " envImp=true " + SetProp(ls, "environmentImportanceSampling", true));
            L("    set: ao=true " + SetProp(ls, "ao", true) + " aoMaxDistance=0.8 " + SetProp(ls, "aoMaxDistance", 0.8f)
                + " aoExponentDirect=1.0 " + SetProp(ls, "aoExponentDirect", 1.0f) + " aoExponentIndirect=1.0 " + SetProp(ls, "aoExponentIndirect", 1.0f)
                + " compAOExponent=1.0 " + SetProp(ls, "compAOExponent", 1.0f) + " compAOExponentDirect=1.0 " + SetProp(ls, "compAOExponentDirect", 1.0f));
            L("    after: ao=" + GetProp(ls, "ao") + " aoDist=" + GetProp(ls, "aoMaxDistance") + " aoExpD=" + GetProp(ls, "aoExponentDirect") + " aoExpI=" + GetProp(ls, "aoExponentIndirect")
                + " indirectScale=" + GetProp(ls, "indirectScale") + " d/i/e=" + GetProp(ls, "directSampleCount") + "/" + GetProp(ls, "indirectSampleCount") + "/" + GetProp(ls, "environmentSampleCount"));
            EditorUtility.SetDirty(ls); AssetDatabase.SaveAssets(); Lightmapping.lightingSettings = ls;

            // 复核墙/天花材质已不是平铺发光
            foreach (var nm in new[] { "wall_panel__R_Walls_Baked", "ceiling__R_Ceiling_Baked" })
            {
                foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                {
                    if (r == null) continue;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || m.name != nm) continue;
                        L("[3] " + nm + ": GIWeight=" + (m.HasProperty("_GIWeight") ? m.GetFloat("_GIWeight").ToString() : "n/a") + " emission=" + (m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString() : "n/a"));
                        break;
                    }
                    break;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            L("[4] 保存场景 saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static bool seenRunning = false;
    static double t0 = 0, lastTick = 0;

    [MenuItem("Tools/RebakeB/21 Start Bake Async V7")]
    public static void StartBake()
    {
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) return;
            Lightmapping.lightingSettings = ls;
            if (Lightmapping.isRunning) { Debug.Log("[PointBakeV7] already running"); return; }
            if (File.Exists(DONE)) File.Delete(DONE);
            seenRunning = false; t0 = EditorApplication.timeSinceStartup; lastTick = 0;
            File.WriteAllText(STATE, "requested " + DateTime.Now.ToString("s"));
            Lightmapping.Clear();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.BakeAsync();
            Debug.Log("[PointBakeV7] BakeAsync requested");
        }
        catch (Exception e) { try { File.WriteAllText(DONE, "ERR " + e); } catch { } }
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        bool run = false; try { run = Lightmapping.isRunning; } catch { }
        if (run) seenRunning = true;
        if (now - lastTick > 3.0)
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
            try { var scene = SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(scene); saved = EditorSceneManager.SaveScene(scene); } catch (Exception e) { Debug.Log("[PointBakeV7] save ex " + e.Message); }
            string msg = "done=" + DateTime.Now.ToString("s") + " elapsed=" + (now - t0).ToString("F0") + "s saved=" + saved;
            try { File.WriteAllText(DONE, msg); } catch { }
            Debug.Log("[PointBakeV7] bake finished " + msg);
        }
        else if (!seenRunning && !run && (now - t0) > 30.0)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(DONE, "FAILED-TO-START after " + (now - t0).ToString("F0") + "s"); } catch { }
        }
    }

    [MenuItem("Tools/RebakeB/29 Cancel Bake V7")]
    public static void CancelBake() { try { Lightmapping.Cancel(); } catch { } }
}
