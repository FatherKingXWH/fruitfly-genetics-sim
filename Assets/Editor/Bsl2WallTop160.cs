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

// 墙顶暗带修复（客户视角 = -Z 长墙）
// 160：AO 修复（Direct=0、MaxDistance 0.8->0.3）+ 试烘分辨率 res80/2048
// 161：启动试烘（复用 Bsl2PreviewBake 的异步烘焙）
// 162：渲染客户视角（-Z 长墙）墙顶对照 + 四向全景
// 163：重布洗墙灯（离墙 0.9m、瞄准点上抬覆盖天花）
public static class Bsl2WallTop160
{
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_walltop160.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/walltop160_20261228";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static object GetProp(object o, string n)
    {
        var t = o.GetType();
        var p = t.GetProperty(n, BindingFlags.Public | BindingFlags.Instance);
        if (p != null) return p.GetValue(o, null);
        var f = t.GetField(n, BindingFlags.Public | BindingFlags.Instance);
        return f != null ? f.GetValue(o) : null;
    }
    static bool SetProp(object o, string n, object v)
    {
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
        }
        catch (Exception e) { L("  SetProp(" + n + ") ex " + e.Message); }
        return false;
    }

    // 160
    [MenuItem("Tools/Art/BSL2/160 Prepare AO Fix and Preview Res")]
    public static void PrepareAO()
    {
        sb.Length = 0;
        try
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
            if (ls == null) { L("NO LS"); Flush(); return; }
            L("== 160 " + DateTime.Now.ToString("s"));
            L("before: ao=" + GetProp(ls, "ao") + " aoDist=" + GetProp(ls, "aoMaxDistance")
                + " aoExpD=" + GetProp(ls, "aoExponentDirect") + " aoExpI=" + GetProp(ls, "aoExponentIndirect")
                + " res=" + GetProp(ls, "lightmapResolution") + " max=" + GetProp(ls, "lightmapMaxSize"));
            L("aoDirect=0 " + SetProp(ls, "aoExponentDirect", 0f));
            L("aoDist=0.3 " + SetProp(ls, "aoMaxDistance", 0.3f));
            L("res=80 " + SetProp(ls, "lightmapResolution", 80) + " max=2048 " + SetProp(ls, "lightmapMaxSize", 2048));
            L("d=32 " + SetProp(ls, "directSampleCount", 32) + " i=256 " + SetProp(ls, "indirectSampleCount", 256) + " e=32 " + SetProp(ls, "environmentSampleCount", 32));
            L("bounce 2/1 " + SetProp(ls, "maxBounces", 2) + "/" + SetProp(ls, "minBounces", 1) + " indirectScale=1.15 " + SetProp(ls, "indirectScale", 1.15f));
            L("after : ao=" + GetProp(ls, "ao") + " aoDist=" + GetProp(ls, "aoMaxDistance")
                + " aoExpD=" + GetProp(ls, "aoExponentDirect") + " aoExpI=" + GetProp(ls, "aoExponentIndirect"));
            EditorUtility.SetDirty(ls); AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = ls;
            L("prepared");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // 161
    [MenuItem("Tools/Art/BSL2/161 Start Preview Bake")]
    public static void StartBake() { Bsl2PreviewBake.StartBake(); }

    // 163 重布洗墙灯
    [MenuItem("Tools/Art/BSL2/163 Rebuild Washers 0.9m Aim Up")]
    public static void RebuildWashers()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== 163 rebuild washers " + DateTime.Now.ToString("s"));
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL 不是 Lab_BSL2"); Flush(); return; }

            var old = new List<GameObject>();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
                if (l != null && l.name.StartsWith("WallWash_")) old.Add(l.gameObject);
            foreach (var g in old) UnityEngine.Object.DestroyImmediate(g);
            L("removed old washers=" + old.Count);

            var lightsRoot = GameObject.Find("Lights");
            if (lightsRoot == null) { L("FATAL no Lights root"); Flush(); return; }

            // ERCO: 离墙 a ≈ 墙高/3 ≈ 0.9m；墙高 2.69m，天花 y=2.69
            const float OFFSET = 0.9f, Y = 2.45f;
            int n = 0;
            var placed = new List<Vector3>();
            Action<Vector3, Vector3> add = (pos, dir) =>
            {
                foreach (var q in placed) if (Vector3.Distance(q, pos) < 0.9f) return;
                placed.Add(pos);
                var go = new GameObject("WallWash_" + n.ToString("00"));
                go.transform.SetParent(lightsRoot.transform, true);
                go.transform.position = pos;
                // 略微上抬（约 14°）让光束覆盖到天花交界
                Vector3 aim = (dir + Vector3.up * 0.25f).normalized;
                go.transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
                var nl = go.AddComponent<Light>();
                nl.type = LightType.Spot;
                nl.lightmapBakeType = LightmapBakeType.Baked;
                nl.spotAngle = 130f;
                nl.innerSpotAngle = 100f;
                nl.range = 3.6f;
                nl.intensity = 0.55f;
                nl.color = new Color(1f, 0.98f, 0.95f);
                nl.shadows = LightShadows.None;
                EditorUtility.SetDirty(nl);
                n++;
            };

            var dirs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            for (int d = 0; d < 4; d++)
            {
                Vector3 dir = dirs[d];
                for (float t = -5.5f; t <= 5.5f; t += 1.8f)
                {
                    Vector3 origin = (d < 2) ? new Vector3(0f, 2.3f, 1.2f + t) : new Vector3(t, 2.3f, 1.2f);
                    RaycastHit hit;
                    if (!Physics.Raycast(origin, dir, out hit, 20f)) continue;
                    if (hit.collider == null) continue;
                    string cn = hit.collider.name;
                    if (cn.IndexOf("Wall", StringComparison.OrdinalIgnoreCase) < 0 && cn.IndexOf("Shell", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (Vector3.Dot(hit.normal, -dir) < 0.8f) continue;
                    Vector3 p = hit.point - dir * OFFSET; p.y = Y;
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

    // 162 客户视角
    [MenuItem("Tools/Art/BSL2/162 Render Customer View Shots")]
    public static void CustomerShots()
    {
        sb.Length = 0;
        try
        {
            L("== 162 customer view " + DateTime.Now.ToString("s"));
            Directory.CreateDirectory(OUT);
            var walls = FindMR("Shell_Walls");
            if (walls == null) { L("FATAL no Shell_Walls"); Flush(); return; }
            Vector3 c = walls.bounds.center;
            L("room center=" + c.ToString("F2"));
            Vector3 p = new Vector3(c.x, 1.65f, c.z);
            Shot("cust_minusZ", p, p + Vector3.back * 5f, 75f);
            Shot("cust_plusX", p, p + Vector3.right * 5f, 75f);
            Shot("cust_minusX", p, p + Vector3.left * 5f, 75f);
            Shot("cust_plusZ", p, p + Vector3.forward * 5f, 75f);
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
        var go = new GameObject("__w160cam");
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
