using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 诊断 91：当前选中对象（用户"用这个材质"）、天花板/墙面材质、关键物体世界包围盒
public static class Bsl2Diag91
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag91.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string Path(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts.ToArray());
    }

    static void DumpMatShort(Material m, string ind)
    {
        if (m == null) { L(ind + "(null)"); return; }
        L(ind + m.name + " | shader=" + (m.shader != null ? m.shader.name : "null") + " queue=" + m.renderQueue);
        L(ind + "  kw=[" + string.Join(",", m.shaderKeywords) + "]");
        string[] keys = { "_BaseColor", "_BaseMap", "_Metallic", "_Smoothness", "_NormalScale", "_SmoothnessVar",
                          "_EmissionColor", "_EmissionMap", "_GIWeight", "_Surface", "_Blend", "_ZWrite", "_Cull",
                          "_SrcBlend", "_DstBlend", "_BlendModePreserveSpecular", "_SpecularHighlights",
                          "_EnvironmentReflections", "_SpecColor", "_WorkflowMode", "_BaseScale", "_TriSharpness" };
        foreach (var k in keys)
        {
            if (!m.HasProperty(k)) continue;
            var t = m.GetTexture(k);
            if (t != null) { L(ind + "  " + k + " = " + t.name + " (" + AssetDatabase.GetAssetPath(t) + ")"); continue; }
            var c = m.GetColor(k);
            L(ind + "  " + k + " = " + c.ToString("F3"));
        }
    }

    [MenuItem("Tools/Art/BSL2/91 Diag Selection + Ceiling + Bounds")]
    public static void Run()
    {
        sb.Length = 0;
        try
        {
            L("== time=" + DateTime.Now.ToString("s") + " scene=" + SceneManager.GetActiveScene().path);

            // ---- 当前选中 ----
            L("");
            L("########## SELECTION ##########");
            var sel = Selection.objects;
            L("count=" + (sel != null ? sel.Length : 0));
            if (sel != null)
            {
                foreach (var o in sel)
                {
                    if (o == null) continue;
                    L("  selected: " + o.name + " type=" + o.GetType().Name + " asset=" + AssetDatabase.GetAssetPath(o));
                    var go = o as GameObject;
                    if (go != null)
                    {
                        L("    path=" + Path(go.transform));
                        var mr = go.GetComponent<MeshRenderer>();
                        if (mr != null)
                        {
                            var mats = mr.sharedMaterials;
                            for (int i = 0; i < mats.Length; i++)
                            {
                                L("    slot[" + i + "]:");
                                DumpMatShort(mats[i], "      ");
                            }
                        }
                    }
                    var mat = o as Material;
                    if (mat != null) DumpMatShort(mat, "    ");
                }
            }
            if (Selection.activeGameObject != null)
                L("activeGameObject=" + Path(Selection.activeGameObject.transform));

            // ---- 天花/墙 材质 ----
            L("");
            L("########## CEILING / WALL MATERIALS ##########");
            var want = new HashSet<string> { "ceiling__R_Ceiling_Baked", "tbar__R_Ceiling_Baked", "housing_grey__R_Ceiling_Baked",
                "housing_dark__R_Ceiling_Baked", "hepa_grille__R_Ceiling_Baked", "return_grille__R_Ceiling_Baked",
                "wall_panel__R_Walls_Baked", "led_panel_Baked" };
            var done = new HashSet<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !want.Contains(m.name) || !done.Add(m.name)) continue;
                    L("  used by " + Path(r.transform));
                    DumpMatShort(m, "    ");
                }
            }

            // ---- 关键物体世界包围盒 ----
            L("");
            L("########## WORLD BOUNDS ##########");
            string[] keys2 = { "E01_BSC_Sash_Glass", "E02_BSC_Sash_Glass", "Shell_Window_Glass_Clean", "Shell_Walls",
                               "Shell_Ceiling", "Shell_Coves", "Shell_LightPanels", "E36_Microscope", "E13_Microscope",
                               "E64_Door_Leaf_Glass", "Shell_Floor" };
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                foreach (var k in keys2)
                {
                    if (r.name != k) continue;
                    var b = r.bounds;
                    L("  " + Path(r.transform));
                    L("     center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F2")
                        + " min=" + b.min.ToString("F2") + " max=" + b.max.ToString("F2"));
                    break;
                }
            }

            // ---- 主相机 ----
            L("");
            L("########## MAIN CAMERA ##########");
            var cam = Camera.main;
            if (cam != null)
            {
                L("  pos=" + cam.transform.position.ToString("F2") + " euler=" + cam.transform.eulerAngles.ToString("F1")
                    + " fov=" + cam.fieldOfView + " near=" + cam.nearClipPlane + " far=" + cam.farClipPlane);
                var d = cam.GetComponent<UniversalAdditionalCameraData>();
                if (d != null) L("  post=" + d.renderPostProcessing + " aa=" + d.antialiasing + " shadows=" + d.renderShadows);
            }
            else L("  no Camera.main");

            // ---- LightmapParameters / stitch ----
            L("");
            L("########## STITCH / LM PARAMS ##########");
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                string p = Path(r.transform);
                if (p.IndexOf("/Shell/", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var so = new SerializedObject(r);
                var sp = so.FindProperty("m_StitchLightmapSeams");
                var lp = so.FindProperty("m_LightmapParameters");
                L("  " + r.name + " stitch=" + (sp != null ? sp.boolValue.ToString() : "?")
                    + " lmParams=" + (lp != null && lp.objectReferenceValue != null ? lp.objectReferenceValue.name : "none")
                    + " scaleInLM=" + r.scaleInLightmap
                    + " receiveGI=" + r.receiveGI);
            }

            // ---- URP asset ----
            L("");
            L("########## URP ASSET ##########");
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (rp != null)
            {
                L("  asset=" + rp.name);
                L("  hdr=" + rp.supportsHDR + " msaa=" + rp.msaaSampleCount + " renderScale=" + rp.renderScale);
                var so = new SerializedObject(rp);
                var it = so.GetIterator();
                bool enter = true;
                int guard = 0;
                while (it.NextVisible(enter) && guard++ < 400)
                {
                    enter = false;
                    string n = it.propertyPath;
                    if (n.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) < 0 &&
                        n.IndexOf("Light", StringComparison.OrdinalIgnoreCase) < 0 &&
                        n.IndexOf("Probe", StringComparison.OrdinalIgnoreCase) < 0 &&
                        n.IndexOf("Reflection", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (it.propertyType == SerializedPropertyType.Float) L("  " + n + " = " + it.floatValue.ToString("F3"));
                    else if (it.propertyType == SerializedPropertyType.Integer) L("  " + n + " = " + it.intValue);
                    else if (it.propertyType == SerializedPropertyType.Boolean) L("  " + n + " = " + it.boolValue);
                    else if (it.propertyType == SerializedPropertyType.Enum) L("  " + n + " = " + it.enumValueIndex);
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[Bsl2Diag91] written");
    }
}

// 渲染指定机位截图（编辑态，自建相机 + 拷贝主相机后处理设置）
public static class Bsl2Shots92
{
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/diag_20261227";

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov = 55f, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__shotcam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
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
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            string f = Path.Combine(OUT, name + ".png");
            File.WriteAllBytes(f, tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log("[Bsl2Shots92] " + f);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    // 机位由世界包围盒自动推算，避免手写坐标出错
    [MenuItem("Tools/Art/BSL2/92 Render Diag Shots")]
    public static void Run()
    {
        try
        {
            MeshRenderer Find(string n)
            {
                foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                    if (r.name == n) return r;
                return null;
            }
            var sash = Find("E01_BSC_Sash_Glass");
            var win = Find("Shell_Window_Glass_Clean");
            var walls = Find("Shell_Walls");
            var ceil = Find("Shell_Ceiling");

            if (sash != null)
            {
                var b = sash.bounds;
                Vector3 c = b.center;
                // 找最薄轴 = 玻璃法线方向
                Vector3 sz = b.size;
                Vector3 n = Mathf.Abs(sz.x) < Mathf.Abs(sz.y) ? (Mathf.Abs(sz.x) < Mathf.Abs(sz.z) ? Vector3.right : Vector3.forward)
                                                              : (Mathf.Abs(sz.y) < Mathf.Abs(sz.z) ? Vector3.up : Vector3.forward);
                // 朝房间中心方向退
                Vector3 roomC = walls != null ? walls.bounds.center : c;
                if (Vector3.Dot(n, roomC - c) < 0) n = -n;
                n.y = 0; n = n.normalized;
                Vector3 camPos = c + n * 2.6f + Vector3.up * 0.15f;
                Shot("01_bsc_glass", camPos, c);
            }
            if (win != null)
            {
                var b = win.bounds;
                Vector3 c = b.center;
                Vector3 sz = b.size;
                Vector3 n = Mathf.Abs(sz.x) < Mathf.Abs(sz.y) ? (Mathf.Abs(sz.x) < Mathf.Abs(sz.z) ? Vector3.right : Vector3.forward)
                                                              : (Mathf.Abs(sz.y) < Mathf.Abs(sz.z) ? Vector3.up : Vector3.forward);
                Vector3 roomC = walls != null ? walls.bounds.center : c;
                if (Vector3.Dot(n, roomC - c) < 0) n = -n;
                n.y = 0; n = n.normalized;
                Vector3 camPos = c + n * 3.2f + Vector3.up * (-0.1f);
                Shot("02_window_glass", camPos, c);
            }
            if (walls != null && ceil != null)
            {
                var wb = walls.bounds; var cb = ceil.bounds;
                Vector3 roomC = wb.center;
                float topY = cb.min.y;
                // 站在房间中心偏一点，仰视墙顶与天花交界
                Vector3 p = new Vector3(roomC.x, 1.6f, roomC.z);
                Vector3 target = new Vector3(roomC.x + (wb.max.x - roomC.x), topY, roomC.z);
                Shot("03_wall_ceiling_junction_x", p, target, 60f);
                Vector3 target2 = new Vector3(roomC.x, topY, roomC.z + (wb.max.z - roomC.z));
                Shot("04_wall_ceiling_junction_z", p, target2, 60f);
                // 广角全景
                Shot("05_wide", new Vector3(roomC.x, 1.65f, roomC.z), new Vector3(roomC.x + 3f, 1.9f, roomC.z + 2f), 70f);
            }
        }
        catch (Exception e) { Debug.LogError("[Bsl2Shots92] " + e); }
    }
}
