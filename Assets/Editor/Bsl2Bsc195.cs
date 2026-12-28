using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// BSC 柜内条纹第二轮验证
// 上一轮结论：新 1024² 探针 + 修正盒体后条纹只减轻 14%，说明根因不是分辨率/盒体失真，
//            而是「房间中心的探针内容被反射到柜内壁」——柜内壁本该是亚光喷塑，不该有强反射。
// 195  BSC Inner Smoothness A/B —— 给 E02_BSC_WorkZone 建独占低光滑度材质副本，渲染对比（测试后恢复）
public static class Bsl2Bsc195
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_bsc195.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/bsc195_20261228";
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
        var go = new GameObject("__b195cam");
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

    static void RenderBsc(string tag)
    {
        var bsc = FindMR("E02_BSC_WorkZone");
        if (bsc == null) { L("  ERR E02_BSC_WorkZone not found"); return; }
        Vector3 c = bsc.bounds.center;
        Shot(tag + "_bsc", c + new Vector3(0f, 0.12f, 1.25f), c, 55f);
        // 侧面贴近看柜内壁
        Shot(tag + "_bscside", c + new Vector3(0.35f, 0.10f, 0.85f), c + new Vector3(-0.2f, 0.05f, 0f), 50f);
    }

    [MenuItem("Tools/Art/BSL2/195 BSC Inner Smoothness AB")]
    static void Run()
    {
        sb.Length = 0;
        L("== 195 BSC inner smoothness A/B " + DateTime.Now.ToString("s"));
        try
        {
            var bsc = FindMR("E02_BSC_WorkZone");
            if (bsc == null) { L("ERR E02_BSC_WorkZone not found"); Flush(); return; }
            var orig = bsc.sharedMaterials;
            L("  slots=" + orig.Length);
            for (int i = 0; i < orig.Length; i++)
            {
                var m = orig[i];
                if (m == null) { L("   [" + i + "] null"); continue; }
                L("   [" + i + "] " + m.name + " smooth=" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F3") : "n/a")
                    + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F3") : "n/a")
                    + " shader=" + m.shader.name);
            }

            // A：当前
            RenderBsc("A_orig");

            // B：独占低光滑度副本
            var replaced = new Material[orig.Length];
            for (int i = 0; i < orig.Length; i++)
            {
                var m = orig[i];
                if (m == null) { replaced[i] = null; continue; }
                string path = GEN + "/M_BscInner_" + i + ".mat";
                var dup = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (dup == null)
                {
                    dup = new Material(m);
                    AssetDatabase.CreateAsset(dup, path);
                }
                else { dup.CopyPropertiesFromMaterial(m); }
                if (dup.HasProperty("_Smoothness")) dup.SetFloat("_Smoothness", 0.12f);
                if (dup.HasProperty("_Glossiness")) dup.SetFloat("_Glossiness", 0.12f);
                if (dup.HasProperty("_Metallic")) dup.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(dup);
                replaced[i] = dup;
                L("   dup[" + i + "] " + dup.name + " smooth=" + (dup.HasProperty("_Smoothness") ? dup.GetFloat("_Smoothness").ToString("F3") : "n/a"));
            }
            bsc.sharedMaterials = replaced;
            RenderBsc("B_matte");

            // 恢复（测试用，不保存场景）
            bsc.sharedMaterials = orig;
            L("  restored original materials (scene NOT saved)");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[195] done -> " + LOG);
    }
}
