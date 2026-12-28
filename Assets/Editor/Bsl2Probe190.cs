using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 反射探针重烘（客户批准「重烘高质量探针」）
// 背景：LabProbe_v6_cube 是 512² 亮 cubemap（mean 0.97/max 5.05），盒体 14x3.29x10.6 远大于
//       房间实测 9.2x2.69x7.9 —— 盒体投影把 cubemap 拉伸成横向条纹（BSC 柜内最明显）。
// 190  Measure Room       —— 射线实测房间内墙面，输出建议的 probe position/size
// 191  Prep Probe (Edit)  —— 按实测值设置 position/size/boxOffset/intensity
// 192  Capture Cube (Play)—— 1024² RenderToCubemap，保存为 Cubemap 资产
// 193  Bind + AB (Edit)   —— 绑定新 cubemap，渲染 A/B/C 对比（新 / 旧512 / 近黑）
public static class Bsl2Probe190
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_probe190.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/probe190_20261228";
    const string PROBE_DIR = "Assets/Scene/Test/Lab_BSL2_Reflections";
    const string CUBE_PATH = PROBE_DIR + "/LabProbe_v7_cube.asset";
    const int SIZE = 1024;
    const float INTENSITY = 0.35f;

    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static ReflectionProbe GetProbe()
    {
        var go = GameObject.Find("BSL2_ReflectionProbe");
        return go == null ? null : go.GetComponent<ReflectionProbe>();
    }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    // ================= 190 实测房间 =================
    [MenuItem("Tools/Art/BSL2/190 Measure Room")]
    static void Measure()
    {
        sb.Length = 0;
        L("== 190 measure room " + DateTime.Now.ToString("s"));
        try
        {
            // 房间外包：所有 Shell_* / Lab_* 大件的 bounds 并集（排除走廊）
            var min = new Vector3(1e9f, 1e9f, 1e9f);
            var max = new Vector3(-1e9f, -1e9f, -1e9f);
            int cnt = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                string n = r.name;
                if (!n.StartsWith("Shell_") && !n.StartsWith("Lab_")) continue;
                if (n.IndexOf("Corridor", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                min = Vector3.Min(min, b.min); max = Vector3.Max(max, b.max); cnt++;
            }
            L("  [Shell/Lab bounds union] objects=" + cnt
                + " min=(" + min.x.ToString("F2") + "," + min.y.ToString("F2") + "," + min.z.ToString("F2") + ")"
                + " max=(" + max.x.ToString("F2") + "," + max.y.ToString("F2") + "," + max.z.ToString("F2") + ")");
            Vector3 cen = (min + max) * 0.5f;
            Vector3 sz = max - min;
            L("  [suggest] center=(" + cen.x.ToString("F3") + "," + cen.y.ToString("F3") + "," + cen.z.ToString("F3") + ")"
                + " size=(" + sz.x.ToString("F3") + "," + sz.y.ToString("F3") + "," + sz.z.ToString("F3") + ")");

            // 射线复核（用 Physics，碰撞体已精简，仅作参考）
            Vector3 origin = new Vector3(cen.x, 1.5f, cen.z);
            L("  [raycast from " + origin.ToString("F2") + "]");
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up, Vector3.down };
            string[] names = { "+X", "-X", "+Z", "-Z", "+Y", "-Y" };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (Physics.Raycast(origin, dirs[i], out RaycastHit hit, 50f))
                    L("    " + names[i] + " hit=" + hit.distance.ToString("F3") + "m  point=" + hit.point.ToString("F2") + "  obj=" + hit.collider.name);
                else
                    L("    " + names[i] + " no hit");
            }

            var p = GetProbe();
            if (p != null)
                L("  [probe now] pos=" + p.transform.position.ToString("F3")
                    + " size=(" + p.size.x.ToString("F2") + "," + p.size.y.ToString("F2") + "," + p.size.z.ToString("F2") + ")"
                    + " boxOffset=" + p.center.ToString("F3")
                    + " intensity=" + p.intensity.ToString("F2") + " boxProj=" + p.boxProjection
                    + " blendDist=" + p.blendDistance.ToString("F3"));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[190] done -> " + LOG);
    }

    // ================= 191 准备探针参数 =================
    [MenuItem("Tools/Art/BSL2/191 Prep Probe (Edit)")]
    static void Prep()
    {
        sb.Length = 0;
        L("== 191 prep probe " + DateTime.Now.ToString("s"));
        try
        {
            var p = GetProbe();
            if (p == null) { L("ERR probe not found"); Flush(); return; }

            // 房间实测内墙面（190 射线）：x -6.2..6.2, z -3.95..3.95, 净高 2.89（灯盘底）
            Vector3 roomMin = new Vector3(-6.2f, 0f, -3.95f);
            Vector3 roomMax = new Vector3(6.2f, 2.89f, 3.95f);
            Vector3 cen = (roomMin + roomMax) * 0.5f;
            Vector3 sz = roomMax - roomMin;

            L("  before pos=" + p.transform.position.ToString("F3") + " size=" + p.size.ToString("F2") + " center=" + p.center.ToString("F3"));
            p.transform.position = cen;
            p.size = sz;
            p.center = Vector3.zero;
            p.boxProjection = true;
            p.blendDistance = 0.5f;
            p.importance = 2;
            p.resolution = SIZE;
            p.hdr = true;
            p.clearFlags = ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = Color.black;
            p.cullingMask = ~0;
            var so = new SerializedObject(p);
            var sp = so.FindProperty("m_IntensityMultiplier"); if (sp != null) { sp.floatValue = INTENSITY; so.ApplyModifiedPropertiesWithoutUndo(); }
            p.intensity = INTENSITY;
            EditorUtility.SetDirty(p);
            L("  after  pos=" + p.transform.position.ToString("F3") + " size=" + p.size.ToString("F2") + " center=" + p.center.ToString("F3")
                + " intensity=" + p.intensity.ToString("F2") + " res=" + p.resolution);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[191] done -> " + LOG);
    }

    // ================= 192 捕获立方体（Play 模式） =================
    [MenuItem("Tools/Art/BSL2/192 Capture Cube (Play)")]
    static void Capture()
    {
        sb.Length = 0;
        L("== 192 capture cube " + DateTime.Now.ToString("s"));
        try
        {
            if (!EditorApplication.isPlaying) { L("NOT PLAYING — 先执行 play op"); Flush(); return; }
            var p = GetProbe();
            if (p == null) { L("ERR probe not found"); Flush(); return; }
            Vector3 pos = p.transform.position;
            L("  capture pos=" + pos.ToString("F3") + " size=" + SIZE);

            var go = new GameObject("__probeCam190");
            var cam = go.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.identity;
            cam.fieldOfView = 90f; cam.aspect = 1f;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f;
            cam.allowHDR = true; cam.allowMSAA = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = ~0;
            cam.enabled = false;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;

            var rt = new RenderTexture(SIZE, SIZE, 24, RenderTextureFormat.ARGBHalf);
            rt.dimension = TextureDimension.Cube;
            rt.useMipMap = true;
            rt.autoGenerateMips = false;
            rt.Create();
            bool ok = cam.RenderToCubemap(rt);
            L("  RenderToCubemap=" + ok);

            var tex = new Texture2D(SIZE, SIZE, TextureFormat.RGBAHalf, false, true);
            var faces = new Color[6][];
            for (int f = 0; f < 6; f++)
            {
                Graphics.SetRenderTarget(rt, 0, (CubemapFace)f);
                tex.ReadPixels(new Rect(0, 0, SIZE, SIZE), 0, 0, false);
                tex.Apply(false);
                var px = tex.GetPixels();
                faces[f] = px;
                double sm = 0, mx = 0; int n = 0;
                for (int i = 0; i < px.Length; i += 53) { double v = (px[i].r + px[i].g + px[i].b) / 3.0; sm += v; if (v > mx) mx = v; n++; }
                L("    face " + f + " mean=" + (sm / Math.Max(1, n)).ToString("F4") + " max=" + mx.ToString("F3"));
            }
            Graphics.SetRenderTarget(null);
            UnityEngine.Object.Destroy(tex);
            UnityEngine.Object.Destroy(go);
            rt.Release();

            // 写资产
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(CUBE_PATH) != null) AssetDatabase.DeleteAsset(CUBE_PATH);
            var cube = new Cubemap(SIZE, TextureFormat.RGBAHalf, true);
            for (int f = 0; f < 6; f++) cube.SetPixels(faces[f], (CubemapFace)f);
            cube.Apply(true);
            AssetDatabase.CreateAsset(cube, CUBE_PATH);
            AssetDatabase.SaveAssets();
            L("  cube asset saved " + CUBE_PATH + " " + cube.width + "x" + cube.height + " fmt=" + cube.format + " mips=" + cube.mipmapCount);

            // 运行时绑定
            p.enabled = false;
            p.mode = ReflectionProbeMode.Custom;
            p.customBakedTexture = cube;
            p.enabled = true;
            L("  bound at runtime");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[192] done -> " + LOG);
    }

    // ================= 193 绑定 + A/B/C =================
    [MenuItem("Tools/Art/BSL2/193 Bind New Cube and Render ABC")]
    static void BindAndAB()
    {
        sb.Length = 0;
        L("== 193 bind + ABC " + DateTime.Now.ToString("s"));
        try
        {
            var p = GetProbe();
            if (p == null) { L("ERR probe not found"); Flush(); return; }
            var newCube = AssetDatabase.LoadAssetAtPath<Cubemap>(CUBE_PATH);
            var oldCube = AssetDatabase.LoadAssetAtPath<Cubemap>(PROBE_DIR + "/LabProbe_v6_cube.asset");
            var darkCube = AssetDatabase.LoadAssetAtPath<Cubemap>(PROBE_DIR + "/BSL2_ReflectionProbe.exr");
            L("  new=" + (newCube == null ? "NULL" : newCube.width + " fmt=" + newCube.format)
                + " old=" + (oldCube == null ? "NULL" : oldCube.width + " fmt=" + oldCube.format)
                + " dark=" + (darkCube == null ? "NULL" : darkCube.width + ""));

            if (newCube != null)
            {
                p.mode = ReflectionProbeMode.Custom;
                p.customBakedTexture = newCube;
                p.intensity = INTENSITY;
                EditorUtility.SetDirty(p);
                L("  bound NEW cube, intensity=" + p.intensity.ToString("F2") + " size=" + p.size.ToString("F2") + " pos=" + p.transform.position.ToString("F2"));
                RenderSet("C_new1024");
            }
            if (oldCube != null) { p.customBakedTexture = oldCube; p.intensity = 0.8f; RenderSet("A_old512"); }
            if (darkCube != null) { p.customBakedTexture = darkCube; p.intensity = 0.8f; RenderSet("B_dark128"); }

            // 恢复为新探针
            if (newCube != null) { p.customBakedTexture = newCube; p.intensity = INTENSITY; EditorUtility.SetDirty(p); }
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene) + " final tex=" + (p.customBakedTexture == null ? "null" : p.customBakedTexture.name));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[193] done -> " + LOG);
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w = 1600, int h = 900)
    {
        var go = new GameObject("__p190cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 80f;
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
            Directory.CreateDirectory(OUT);
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  shot " + name);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    static void RenderSet(string tag)
    {
        var bsc = FindMR("E02_BSC_WorkZone");
        if (bsc != null) { Vector3 c = bsc.bounds.center; Shot(tag + "_bsc", c + new Vector3(0f, 0.12f, 1.25f), c, 55f); }
        var cc = FindMR("E14_CellCounter");
        if (cc != null) { Vector3 c = cc.bounds.center; Shot(tag + "_cellcounter", c + new Vector3(0f, 0.28f, 0.75f), c, 45f); }
        var mic = FindMR("E36_Microscope");
        if (mic != null) { Vector3 c = mic.bounds.center; Shot(tag + "_microscope", c + new Vector3(0.25f, 0.18f, 0.55f), c, 45f); }
        // 全景：确认没有全局发灰
        Shot(tag + "_wide", new Vector3(-1.6f, 1.6f, 3.2f), new Vector3(-1.6f, 1.5f, -3.9f), 60f);
    }
}
