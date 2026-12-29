using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 380 系列：开启 Progressive Lightmapper 烘焙 AO + 降低间接光过曝，提升整体接触阴影与质感
public static class Bsl2Bake380
{
    const string WORK = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work";
    const string LOG = WORK + "/bsl2_bake380.txt";
    const string OUT = WORK + "/shots/grade_20261229";
    const string LS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";
    const string LP_PATH = "Assets/Settings/BSL2_LightmapParams.lighting";
    const string DONE = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_ao_done.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static bool seenRunning = false;

    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { Directory.CreateDirectory(WORK); File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static void Tick()
    {
        bool run = false; try { run = Lightmapping.isRunning; } catch { }
        if (run) seenRunning = true;
        if (!run && seenRunning)
        {
            EditorApplication.update -= Tick;
            try { File.WriteAllText(DONE, "done " + DateTime.Now.ToString("s")); } catch { }
            Debug.Log("[380] bake finished");
        }
    }

    static void SetParams(bool high)
    {
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LS_PATH);
        if (ls == null) throw new Exception("LightingSettings not found");
        Lightmapping.lightingSettings = ls;
        var so = new SerializedObject(ls);
        void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) { p.floatValue = v; L("  " + n + "=" + v.ToString("F3", CultureInfo.InvariantCulture)); } else L("  (no " + n + ")"); }
        void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) { p.intValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }
        void SetB(string n, bool v) { var p = so.FindProperty(n); if (p != null) { p.boolValue = v; L("  " + n + "=" + v); } else L("  (no " + n + ")"); }

        // 核心：启用烘焙 AO，抑制间接光过度抬亮
        SetB("m_AO", true);
        SetF("m_AOMaxDistance", 0.45f);
        SetF("m_CompAOExponent", 1.25f);
        SetF("m_IndirectOutputScale", 1.00f);
        SetI("m_Padding", 4);

        if (high)
        {
            SetF("m_BakeResolution", 200f);
            SetI("m_LightmapMaxSize", 4096);
            SetI("m_PVRDirectSampleCount", 64);
            SetI("m_PVRSampleCount", 256);
            SetI("m_PVREnvironmentSampleCount", 64);
            SetI("m_PVRBounces", 4);
            var lp = AssetDatabase.LoadAssetAtPath<LightmapParameters>(LP_PATH);
            if (lp != null)
            {
                var s2 = new SerializedObject(lp);
                var p = s2.FindProperty("antiAliasingSamples");
                if (p != null) { p.intValue = 16; s2.ApplyModifiedPropertiesWithoutUndo(); L("  lp.antiAliasingSamples=16"); }
                EditorUtility.SetDirty(lp);
            }
        }
        else
        {
            SetF("m_BakeResolution", 64f);
            SetI("m_LightmapMaxSize", 1024);
            SetI("m_PVRDirectSampleCount", 32);
            SetI("m_PVRSampleCount", 128);
            SetI("m_PVREnvironmentSampleCount", 32);
            SetI("m_PVRBounces", 3);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ls);
        AssetDatabase.SaveAssets();
    }

    static void StartBake(bool high, string label)
    {
        sb.Length = 0;
        L("== " + label + " " + DateTime.Now.ToString("s"));
        try
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity") { L("FATAL scene=" + scene.path); Flush(); return; }
            SetParams(high);
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
            if (File.Exists(DONE)) File.Delete(DONE);
            seenRunning = false;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Lightmapping.Clear();
            Lightmapping.BakeAsync();
            L("  BakeAsync requested (" + (high ? "HIGH" : "LOW") + ")");
        }
        catch (Exception e) { L("ERR " + e); try { File.WriteAllText(DONE, "ERR " + e); } catch { } }
        Flush();
        Debug.Log("[" + label + "] done -> " + LOG);
    }

    [MenuItem("Tools/Art/BSL2/380 LowRes AO Test Bake")]
    static void LowBake() { StartBake(false, "380 low AO test"); }

    [MenuItem("Tools/Art/BSL2/381 HighRes AO Final Bake")]
    static void HighBake() { StartBake(true, "381 high AO final"); }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w, int h)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__f380cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 80f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = true;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  SHOT " + name);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    [MenuItem("Tools/Art/BSL2/382 AO Bake Shots")]
    static void AOShots()
    {
        sb.Length = 0;
        L("== 382 AO bake shots " + DateTime.Now.ToString("s"));
        try
        {
            string tag = "ao";
            string tf = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_ao_tag.txt";
            if (File.Exists(tf)) tag = File.ReadAllText(tf).Trim();
            var sv = SceneView.lastActiveSceneView;
            if (sv != null && sv.camera != null)
            {
                Vector3 p = sv.camera.transform.position;
                Shot(tag + "_main", p, p + sv.camera.transform.forward, sv.camera.fieldOfView, 1600, 1000);
            }
            Shot(tag + "_user", new Vector3(-4.6f, 1.65f, 2.9f), new Vector3(1.5f, 2.1f, -3.95f), 52f, 1600, 1000);
            Shot(tag + "_bench", new Vector3(-0.85f, 1.42f, -1.95f), new Vector3(-0.80f, 0.94f, -0.52f), 55f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[382] done -> " + LOG);
    }

    // 383 客户交付高清渲染图（2560x1600）+ 保存场景
    [MenuItem("Tools/Art/BSL2/383 Client Delivery Shots")]
    static void ClientShots()
    {
        sb.Length = 0;
        L("== 383 client delivery shots " + DateTime.Now.ToString("s"));
        try
        {
            var sv = SceneView.lastActiveSceneView;
            if (sv != null && sv.camera != null)
            {
                Vector3 p = sv.camera.transform.position;
                Shot("client_main", p, p + sv.camera.transform.forward, sv.camera.fieldOfView, 2560, 1600);
            }
            Shot("client_user", new Vector3(-4.6f, 1.65f, 2.9f), new Vector3(1.5f, 2.1f, -3.95f), 52f, 2560, 1600);
            Shot("client_bench", new Vector3(-0.85f, 1.42f, -1.95f), new Vector3(-0.80f, 0.94f, -0.52f), 55f, 2560, 1600);
            Shot("client_bsc", new Vector3(-3.55f, 1.45f, -1.10f), new Vector3(-3.55f, 1.28f, -3.53f), 58f, 2560, 1600);
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sc);
            L("  saved=" + EditorSceneManager.SaveScene(sc));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[383] done -> " + LOG);
    }
}
