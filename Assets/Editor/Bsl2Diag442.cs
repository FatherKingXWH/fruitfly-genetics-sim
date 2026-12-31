using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag442
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag442.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag442Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
        cam.transform.position = pos; cam.transform.LookAt(look);
        var ucd = go.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = post;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Art/BSL2/442 Lightmap Filter A-B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 442 " + DateTime.Now.ToString("s"));
        try
        {
            Selection.activeObject = null;
            var pRail = new Vector3(-4.05f, 1.62f, 1.15f);
            var lRail = new Vector3(-1.10f, 1.38f, 0.0f);
            var pWide = new Vector3(-4.8f, 1.55f, 2.6f);
            var lWide = new Vector3(-1.6f, 1.35f, 0.0f);

            var path = "Assets/Scene/Test/Lab_BSL2/Lightmap-3_comp_light.exr";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            var t = AssetDatabase.LoadAssetAtPath<Texture>(path);
            L("BEFORE filter=" + t.filterMode + " aniso=" + t.anisoLevel);
            Shot("lm_442_B_baseline_rail", pRail, lRail, false);
            Shot("lm_442_B_baseline_wide", pWide, lWide, false);

            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            var def = imp.GetPlatformTextureSettings("DefaultTexturePlatform");
            L("BEFORE default max=" + def.maxTextureSize + " comp=" + def.textureCompression);
            def.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SetPlatformTextureSettings(def);
            imp.SaveAndReimport();
            t = AssetDatabase.LoadAssetAtPath<Texture>(path);
            L("AFTER filter=" + t.filterMode + " aniso=" + t.anisoLevel);
            Shot("lm_442_D_hq_rail", pRail, lRail, false);
            Shot("lm_442_D_hq_wide", pWide, lWide, false);

            // 恢复 importer（本轮只做 A/B，不保存 importer 改动）
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 3;
            var def0 = imp.GetPlatformTextureSettings("DefaultTexturePlatform");
            def0.textureCompression = TextureImporterCompression.Compressed;
            imp.SetPlatformTextureSettings(def0);
            imp.SaveAndReimport();
            L("RESTORED importer");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag442] done");
    }
}
