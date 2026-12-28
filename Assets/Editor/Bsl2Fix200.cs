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

// 客户批准：屏幕闪烁三项一起改 + BSC 低光滑度修复（出图确认）
// 200  Apply BSC Matte       —— E02_BSC_WorkZone 4 个 TriplanarLit 槽位换独占低光滑度副本并保存
// 201  Screen Flicker Fix    —— 相机 near/far、URP MSAA、screen_Baked 材质
// 202  Render Verify Shots   —— 渲染对比图
// 203  Save Scene
public static class Bsl2Fix200
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix200.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fix200_20261228";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static MeshRenderer FindMR(string n)
    {
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            if (r.name == n) return r;
        return null;
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w = 1600, int h = 900)
    {
        var go = new GameObject("__f200cam");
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
        var e25 = FindMR("E25_Spectrophotometer");
        if (e25 != null) { Vector3 c = e25.bounds.center; Shot(tag + "_spec", c + new Vector3(0f, 0.25f, 0.70f), c, 45f); }
        var e23 = FindMR("E23_ThermalCycler");
        if (e23 != null) { Vector3 c = e23.bounds.center; Shot(tag + "_cycler", c + new Vector3(0f, 0.25f, 0.70f), c, 45f); }
        var mic = FindMR("E36_Microscope");
        if (mic != null) { Vector3 c = mic.bounds.center; Shot(tag + "_microscope", c + new Vector3(0.25f, 0.18f, 0.55f), c, 45f); }
    }

    // ================= 200 应用 BSC 亚光 =================
    [MenuItem("Tools/Art/BSL2/200 Apply BSC Matte")]
    static void ApplyBsc()
    {
        sb.Length = 0;
        L("== 200 apply BSC matte " + DateTime.Now.ToString("s"));
        try
        {
            var bsc = FindMR("E02_BSC_WorkZone");
            if (bsc == null) { L("ERR E02_BSC_WorkZone not found"); Flush(); return; }
            var mats = bsc.sharedMaterials;
            // 只处理 TriplanarLit 的 4 个槽位（0/1/2/4），灯带与指示灯保持原样
            int[] targets = { 0, 1, 2, 4 };
            var replaced = (Material[])mats.Clone();
            foreach (int i in targets)
            {
                if (i >= mats.Length || mats[i] == null) continue;
                var m = mats[i];
                if (m.shader.name != "BSL2/TriplanarLit") { L("  skip[" + i + "] " + m.name + " shader=" + m.shader.name); continue; }
                string path = GEN + "/M_BscInner_" + i + ".mat";
                var dup = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (dup == null)
                {
                    dup = new Material(m);
                    AssetDatabase.CreateAsset(dup, path);
                    L("  created " + path);
                }
                else { dup.CopyPropertiesFromMaterial(m); }
                if (dup.HasProperty("_Smoothness")) dup.SetFloat("_Smoothness", 0.12f);
                if (dup.HasProperty("_Glossiness")) dup.SetFloat("_Glossiness", 0.12f);
                if (dup.HasProperty("_Metallic")) dup.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(dup);
                replaced[i] = dup;
                L("  [" + i + "] " + m.name + " -> " + dup.name + " smooth=0.12 metal=0");
            }
            bsc.sharedMaterials = replaced;
            EditorUtility.SetDirty(bsc);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[200] done -> " + LOG);
    }

    // ================= 201 屏幕闪烁三项 =================
    [MenuItem("Tools/Art/BSL2/201 Screen Flicker Fix")]
    static void ScreenFix()
    {
        sb.Length = 0;
        L("== 201 screen flicker fix " + DateTime.Now.ToString("s"));
        try
        {
            // 1) 相机 near/far
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>(true))
            {
                float on = c.nearClipPlane, of = c.farClipPlane;
                if (c.nearClipPlane < 0.04f) c.nearClipPlane = 0.05f;
                if (c.farClipPlane > 120f) c.farClipPlane = 80f;
                L("  camera " + c.name + " near " + on.ToString("F3") + "->" + c.nearClipPlane.ToString("F3")
                    + "  far " + of.ToString("F1") + "->" + c.farClipPlane.ToString("F1"));
                EditorUtility.SetDirty(c);
            }

            // 2) URP MSAA
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                int old = urp.msaaSampleCount;
                urp.msaaSampleCount = 4;
                EditorUtility.SetDirty(urp);
                L("  URP msaa " + old + " -> " + urp.msaaSampleCount);
            }
            else L("  WARN URP asset not found");

            // 3) screen_Baked 材质（21 个对象共用）
            Material sm = null;
            int users = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                foreach (var x in r.sharedMaterials)
                    if (x != null && x.name == "screen_Baked") { if (sm == null) sm = x; users++; }
            if (sm == null) { L("  ERR screen_Baked not found"); }
            else
            {
                L("  screen_Baked users=" + users + " shader=" + sm.shader.name);
                L("    before smooth=" + (sm.HasProperty("_Smoothness") ? sm.GetFloat("_Smoothness").ToString("F3") : "n/a")
                    + " metal=" + (sm.HasProperty("_Metallic") ? sm.GetFloat("_Metallic").ToString("F3") : "n/a")
                    + " keywords=[" + string.Join(",", sm.shaderKeywords) + "]");
                if (sm.HasProperty("_Smoothness")) sm.SetFloat("_Smoothness", 0.15f);
                if (sm.HasProperty("_Glossiness")) sm.SetFloat("_Glossiness", 0.15f);
                if (sm.HasProperty("_Metallic")) sm.SetFloat("_Metallic", 0f);
                if (sm.HasProperty("_EnvironmentReflections")) sm.SetFloat("_EnvironmentReflections", 0f);
                sm.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                if (sm.HasProperty("_Cull")) sm.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(sm);
                L("    after  smooth=" + (sm.HasProperty("_Smoothness") ? sm.GetFloat("_Smoothness").ToString("F3") : "n/a")
                    + " keywords=[" + string.Join(",", sm.shaderKeywords) + "]");
            }

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[201] done -> " + LOG);
    }

    // ================= 202 渲染验证 =================
    [MenuItem("Tools/Art/BSL2/202 Render Verify Shots")]
    static void RenderVerify()
    {
        sb.Length = 0;
        L("== 202 render verify " + DateTime.Now.ToString("s"));
        try { RenderSet("fix"); }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[202] done -> " + LOG);
    }

    // ================= 203 保存 =================
    [MenuItem("Tools/Art/BSL2/203 Save Scene")]
    static void Save()
    {
        sb.Length = 0;
        L("== 203 save " + DateTime.Now.ToString("s"));
        try
        {
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("  saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[203] done -> " + LOG);
    }
}
