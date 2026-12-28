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

// 墙顶/天花暗带 —— 低分辨率试烘（验证参数方向，不做全量重烘）
// 110：设置试烘参数（res 80 / max 2048 / bounces 4 / AO maxDistance 0.25 / indirectScale 1.3）
// 111：启动异步烘焙（状态写 Temp/bsl2_prev_state.txt，完成写 Temp/bsl2_prev_done.txt）
// 112：渲染墙顶/天花交界对照图
// 113：可选 —— 加洗墙补光（第二轮试烘用）
public static class Bsl2PreviewBake
{
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_prev_log.txt";
    const string STATE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_prev_state.txt";
    const string DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_prev_done.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/prevbake_20261227";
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

    [MenuItem("Tools/Art/BSL2/110 Prepare Preview Bake Params")]
    public static void Prepare()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== PreviewBake prepare " + DateTime.Now.ToString("s") + " scene=" + scene.path);
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL 不是 Lab_BSL2"); Flush(); return; }

            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("NO LS"); Flush(); return; }
            L("before: res=" + GetProp(ls, "lightmapResolution") + " max=" + GetProp(ls, "lightmapMaxSize")
                + " d/i/e=" + GetProp(ls, "directSampleCount") + "/" + GetProp(ls, "indirectSampleCount") + "/" + GetProp(ls, "environmentSampleCount")
                + " bounce=" + GetProp(ls, "maxBounces") + "/" + GetProp(ls, "minBounces")
                + " indirectScale=" + GetProp(ls, "indirectScale")
                + " ao=" + GetProp(ls, "ao") + " aoDist=" + GetProp(ls, "aoMaxDistance"));

            L("set res=80 " + SetProp(ls, "lightmapResolution", 80)
                + " max=2048 " + SetProp(ls, "lightmapMaxSize", 2048)
                + " direct=32 " + SetProp(ls, "directSampleCount", 32)
                + " indirect=256 " + SetProp(ls, "indirectSampleCount", 256)
                + " env=32 " + SetProp(ls, "environmentSampleCount", 32));
            L("set bounce max=4 " + SetProp(ls, "maxBounces", 4) + " min=1 " + SetProp(ls, "minBounces", 1)
                + " indirectScale=1.3 " + SetProp(ls, "indirectScale", 1.3f));
            L("set ao=true " + SetProp(ls, "ao", true) + " aoMaxDistance=0.25 " + SetProp(ls, "aoMaxDistance", 0.25f)
                + " aoExpD=1 " + SetProp(ls, "aoExponentDirect", 1f) + " aoExpI=1 " + SetProp(ls, "aoExponentIndirect", 1f));

            L("after : res=" + GetProp(ls, "lightmapResolution") + " max=" + GetProp(ls, "lightmapMaxSize")
                + " d/i/e=" + GetProp(ls, "directSampleCount") + "/" + GetProp(ls, "indirectSampleCount") + "/" + GetProp(ls, "environmentSampleCount")
                + " bounce=" + GetProp(ls, "maxBounces") + "/" + GetProp(ls, "minBounces")
                + " indirectScale=" + GetProp(ls, "indirectScale")
                + " ao=" + GetProp(ls, "ao") + " aoDist=" + GetProp(ls, "aoMaxDistance"));

            EditorUtility.SetDirty(ls); AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = ls;
            L("prepared");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static bool seenRunning = false;
    static double t0 = 0, lastTick = 0;

    [MenuItem("Tools/Art/BSL2/111 Start Preview Bake (async)")]
    public static void StartBake()
    {
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) return;
            Lightmapping.lightingSettings = ls;
            if (Lightmapping.isRunning) { Debug.Log("[PreviewBake] already running"); return; }
            if (File.Exists(DONE)) File.Delete(DONE);
            seenRunning = false; t0 = EditorApplication.timeSinceStartup; lastTick = 0;
            File.WriteAllText(STATE, "requested " + DateTime.Now.ToString("s"));
            Lightmapping.Clear();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.BakeAsync();
            Debug.Log("[PreviewBake] BakeAsync requested");
        }
        catch (Exception e) { try { File.WriteAllText(DONE, "ERR " + e); } catch { } }
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        bool run = false; try { run = Lightmapping.isRunning; } catch { }
        if (run) seenRunning = true;
        if (now - lastTick > 5.0)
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
            try { var scene = SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(scene); saved = EditorSceneManager.SaveScene(scene); } catch (Exception e) { Debug.Log("[PreviewBake] save ex " + e.Message); }
            string msg = "done=" + DateTime.Now.ToString("s") + " elapsed=" + (now - t0).ToString("F0") + "s saved=" + saved;
            try { File.WriteAllText(DONE, msg); } catch { }
            Debug.Log("[PreviewBake] finished " + msg);
        }
        else if (!seenRunning && !run && (now - t0) > 40.0)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(DONE, "FAILED-TO-START after " + (now - t0).ToString("F0") + "s"); } catch { }
        }
    }

    [MenuItem("Tools/Art/BSL2/119 Cancel Preview Bake")]
    public static void CancelBake() { try { Lightmapping.Cancel(); } catch { } }

    // ---------------- 交界对照图 ----------------
    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov = 60f, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__pbcam");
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

    static MeshRenderer Find(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    [MenuItem("Tools/Art/BSL2/112 Render Junction Shots")]
    public static void JunctionShots()
    {
        sb.Length = 0;
        try
        {
            L("== PreviewBake junction shots " + DateTime.Now.ToString("s"));
            var walls = Find("Shell_Walls");
            var ceil = Find("Shell_Ceiling");
            if (walls == null || ceil == null) { L("FATAL 找不到 Shell_Walls / Shell_Ceiling"); Flush(); return; }
            var wb = walls.bounds; var cb = ceil.bounds;
            Vector3 roomC = wb.center;
            float topY = cb.min.y;
            L("walls center=" + roomC.ToString("F2") + " size=" + wb.size.ToString("F2") + " ceiling minY=" + topY.ToString("F2"));

            Vector3 p = new Vector3(roomC.x, 1.6f, roomC.z);
            Shot("junction_x", p, new Vector3(roomC.x + (wb.max.x - roomC.x), topY, roomC.z));
            Shot("junction_z", p, new Vector3(roomC.x, topY, roomC.z + (wb.max.z - roomC.z)));
            Shot("wide", new Vector3(roomC.x, 1.65f, roomC.z), new Vector3(roomC.x + 3f, 1.9f, roomC.z + 2f), 70f);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }
    // 113：按射线实测墙面位置加洗墙补光（Baked Spot，水平朝墙略下压，y=2.45）
    [MenuItem("Tools/Art/BSL2/113 Add Wall Washers (preview round 2)")]
    public static void AddWashers()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== AddWashers(raycast) " + DateTime.Now.ToString("s"));
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL 不是 Lab_BSL2"); Flush(); return; }

            var old = new List<GameObject>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l != null && l.name.StartsWith("WallWash_")) old.Add(l.gameObject);
            foreach (var g in old) UnityEngine.Object.DestroyImmediate(g);
            L("removed old washers=" + old.Count);

            var lightsRoot = GameObject.Find("Lights");
            if (lightsRoot == null) { L("FATAL 找不到 Lights 根节点"); Flush(); return; }

            const float OFFSET = 0.5f, Y = 2.45f;
            int n = 0;
            var placed = new List<Vector3>();
            Action<Vector3, Vector3> add = (pos, dir) =>
            {
                foreach (var q in placed) if (Vector3.Distance(q, pos) < 0.9f) return;   // 去重
                placed.Add(pos);
                var go = new GameObject("WallWash_" + n.ToString("00"));
                go.transform.SetParent(lightsRoot.transform, true);
                go.transform.position = pos;
                Vector3 aim = (dir + Vector3.down * 0.14f).normalized;
                go.transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
                var nl = go.AddComponent<Light>();
                nl.type = LightType.Spot;
                nl.lightmapBakeType = LightmapBakeType.Baked;
                nl.spotAngle = 130f;
                nl.innerSpotAngle = 100f;
                nl.range = 3.2f;
                nl.intensity = 0.30f;
                nl.color = new Color(1f, 0.98f, 0.95f);
                nl.shadows = LightShadows.None;
                EditorUtility.SetDirty(nl);
                L("  WallWash_" + n.ToString("00") + " pos=" + pos.ToString("F2") + " aim=" + aim.ToString("F2"));
                n++;
            };

            // 沿四个方向，从一组原点发射线，取墙面命中点
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            var dnames = new[] { "+X", "-X", "+Z", "-Z" };
            for (int d = 0; d < 4; d++)
            {
                Vector3 dir = dirs[d];
                // 垂直于方向的那条轴上撒点
                for (float t = -5.5f; t <= 5.5f; t += 1.8f)
                {
                    Vector3 origin = (d < 2) ? new Vector3(0f, 2.3f, 1.2f + t) : new Vector3(t, 2.3f, 1.2f);
                    RaycastHit hit;
                    if (!Physics.Raycast(origin, dir, out hit, 20f)) continue;
                    if (hit.collider == null) continue;
                    string cn = hit.collider.name;
                    if (cn.IndexOf("Wall", StringComparison.OrdinalIgnoreCase) < 0 && cn.IndexOf("Shell", StringComparison.OrdinalIgnoreCase) < 0)
                    { L("  skip " + dnames[d] + " t=" + t.ToString("F1") + " hit=" + cn); continue; }
                    // 只接受正对射线的墙面
                    if (Vector3.Dot(hit.normal, -dir) < 0.8f) { L("  skip(斜面) " + dnames[d] + " t=" + t.ToString("F1") + " n=" + hit.normal.ToString("F2")); continue; }
                    Vector3 p = hit.point - dir * OFFSET; p.y = Y;
                    L("  " + dnames[d] + " t=" + t.ToString("F1") + " wall@" + hit.point.ToString("F2") + " collider=" + cn);
                    add(p, dir);
                }
            }
            L("added washers=" + n);
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }
}
