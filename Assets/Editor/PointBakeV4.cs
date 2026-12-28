using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plan A re-bake: keep v1 materials, convert ceiling panel lights to Point (v3-proven on ProgressiveGPU),
// increase bounces / samples / indirect intensity, exclude only ceiling shell from direct light (avoid hot ring),
// keep walls & covedirect so v1 warm-wall character remains. Async bake with file-based progress for AiBridge.
public static class PointBakeV4
{
    const int CEIL_LAYER = 30;
    const string LIGHTING_SETTINGS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LOG = "Temp/bsl2_v4_log.txt";
    const string STATE = "Temp/bsl2_v4_state.txt";
    const string DONE = "Temp/bsl2_v4_done.txt";
    static StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }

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

    [MenuItem("Tools/Rollback/A0 Prepare ReBake A")]
    public static void Prepare()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("scene=" + scene.name + " path=" + scene.path);

            // 1) ceiling shell -> layer 30 (no direct from point panel lights; still GI contributor)
            int ceilLayerCount = 0;
            Transform ceilRoot = null;
            var cg = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_Ceiling");
            if (cg != null) ceilRoot = cg.transform;
            if (ceilRoot == null)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsOfType<Transform>(true))
                    if (tr.name == "Shell_Ceiling") { ceilRoot = tr; break; }
            }
            if (ceilRoot != null)
            {
                foreach (var tr in ceilRoot.GetComponentsInChildren<Transform>(true))
                {
                    tr.gameObject.layer = CEIL_LAYER;
                    ceilLayerCount++;
                }
                L("Shell_Ceiling -> layer " + CEIL_LAYER + " transforms=" + ceilLayerCount);
            }
            else L("WARN Shell_Ceiling not found");

            // 2) lights
            int pts = 0, otherOff = 0, dirKept = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (l == null) continue;
                    bool panel = l.name.StartsWith("BSL2_PanelLight_") || l.name.StartsWith("BSL2_CeilingLight_");
                    if (panel)
                    {
                        Vector3 p = l.transform.position;
                        bool alreadyPoint = l.type == LightType.Point && Mathf.Abs(l.range - 10.5f) < 0.01f;
                        l.type = LightType.Point;
                        l.transform.rotation = Quaternion.identity;
                        if (!alreadyPoint) l.transform.position = new Vector3(p.x, p.y - 0.08f, p.z);
                        l.intensity = 1.75f;
                        l.range = 10.5f;
                        l.color = new Color(0.97f, 0.98f, 1.0f);
                        l.shadows = LightShadows.Soft;
                        l.shadowAngle = 20f;
                        l.lightmapBakeType = LightmapBakeType.Baked;
                        l.cullingMask = ~(1 << CEIL_LAYER);
                        l.bounceIntensity = 1f;
                        l.enabled = true;
                        pts++;
                    }
                    else if (l.type == LightType.Directional)
                    {
                        l.lightmapBakeType = LightmapBakeType.Baked;
                        l.shadows = LightShadows.Soft;
                        dirKept++;
                        L("directional kept: " + l.name + " int=" + l.intensity + " enabled=" + l.enabled);
                    }
                    else
                    {
                        l.enabled = false;
                        otherOff++;
                    }
                }
            }
            L("panel point lights=" + pts + " dirKept=" + dirKept + " otherDisabled=" + otherOff);

            // 3) LED panel visual emission only (do not contribute GI -> known GPU emissive bake failure)
            int led = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        if (m.name.StartsWith("led_panel"))
                        {
                            m.SetColor("_EmissionColor", new Color(2.6f, 2.7f, 2.85f, 1f));
                            m.EnableKeyword("_EMISSION");
                            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                            EditorUtility.SetDirty(m);
                            led++;
                        }
                    }
            L("led panels kept visual emission=" + led);

            // 4) lighting settings
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LIGHTING_SETTINGS_PATH);
            if (ls == null) { L("ERR no lighting settings asset"); Flush(); return; }
            var kvs = new (string, object)[]
            {
                ("lightmapper", "ProgressiveGPU"),
                ("lightmapResolution", 260f),
                ("lightmapMaxSize", 4096),
                ("lightmapPadding", 4),
                ("bakedGI", true),
                ("realtimeGI", false),
                ("directSampleCount", 24),
                ("indirectSampleCount", 256),
                ("environmentSampleCount", 48),
                ("maxBounces", 3),
                ("minBounces", 1),
                ("indirectScale", 1.4f),
                ("environmentImportanceSampling", true),
                ("albedoBoost", 1f),
                ("ao", false),
                ("filteringMode", "Auto"),
                ("denoiserTypeDirect", "OpenImage"),
                ("denoiserTypeIndirect", "OpenImage"),
                ("denoiserTypeAO", "OpenImage"),
                ("lightmapCompression", "None")
            };
            foreach (var kv in kvs)
            {
                bool ok = SetProp(ls, kv.Item1, kv.Item2);
                L("  ls." + kv.Item1 + "=" + kv.Item2 + " -> " + (ok ? "ok" : "UNSUPPORTED"));
            }
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = ls;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.545f, 0.58f, 1f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;

            try { Lightmapping.Clear(); L("Lightmapping.Clear ok"); }
            catch (Exception ex) { L("Clear ex: " + ex.Message); }

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            L("saved=" + saved);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[PointBakeV4] prepared " + LOG);
    }

    static bool seenRunning = false;
    static double t0 = 0, lastTick = 0;

    [MenuItem("Tools/Rollback/A1 Start ReBake A Async")]
    public static void StartBake()
    {
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LIGHTING_SETTINGS_PATH);
        if (ls == null) { Debug.Log("[PointBakeV4] no lighting settings"); return; }
        Lightmapping.lightingSettings = ls;
        if (Lightmapping.isRunning) { Debug.Log("[PointBakeV4] already running"); return; }
        try { if (File.Exists(DONE)) File.Delete(DONE); } catch { }
        seenRunning = false;
        t0 = EditorApplication.timeSinceStartup;
        lastTick = 0;
        File.WriteAllText(STATE, "requested " + DateTime.Now.ToString("s"));
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Lightmapping.BakeAsync();
        Debug.Log("[PointBakeV4] BakeAsync requested");
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        bool run = false;
        try { run = Lightmapping.isRunning; } catch { }
        if (run) seenRunning = true;
        if (now - lastTick > 2.0)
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
            catch (Exception e) { Debug.Log("[PointBakeV4] save ex " + e.Message); }
            string msg = "done=" + DateTime.Now.ToString("s") + " elapsed=" + (now - t0).ToString("F0") + "s saved=" + saved;
            try { File.WriteAllText(DONE, msg); } catch { }
            Debug.Log("[PointBakeV4] bake finished " + msg);
        }
        else if (!seenRunning && !run && (now - t0) > 25.0)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(DONE, "FAILED-TO-START after " + (now - t0).ToString("F0") + "s"); } catch { }
            Debug.Log("[PointBakeV4] bake failed to start (isRunning never true)");
        }
    }

    [MenuItem("Tools/Rollback/A2 Log ReBake A Status")]
    public static void LogStatus()
    {
        sb.Length = 0;
        L("isRunning=" + Lightmapping.isRunning);
        L("state=" + (File.Exists(STATE) ? File.ReadAllText(STATE) : "(no state)"));
        L("done=" + (File.Exists(DONE) ? File.ReadAllText(DONE) : "(no done)"));
        L("lightmaps=" + LightmapSettings.lightmaps.Length);
        Flush();
    }

    [MenuItem("Tools/Rollback/A9 Cancel ReBake A")]
    public static void CancelBake()
    {
        try { Lightmapping.Cancel(); Debug.Log("[PointBakeV4] Cancel requested"); }
        catch (Exception e) { Debug.Log("[PointBakeV4] Cancel ex " + e.Message); }
        sb.Length = 0;
        L("cancel requested isRunning=" + Lightmapping.isRunning);
        Flush();
    }
}
