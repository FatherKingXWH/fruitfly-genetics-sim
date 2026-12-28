using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 第一批材质修复（客户已批准「全部按检索结论改」，本批只动独占材质 + 明确白板）
// 150：显微镜物镜转盘/物镜 -> 黑色阳极氧化哑光
// 151：E53 医疗废物箱黄色提亮
// 152：漏改的透明/液体材质 -> BSL2/Glass（玻璃器皿 + 液体系列）
// 153：渲染修复后对比图
public static class Bsl2Fix150
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix150.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fix150_20261228";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static Material FindMat(string name)
    {
        foreach (var m in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            foreach (var x in m.sharedMaterials)
                if (x != null && x.name == name) return x;
        return null;
    }

    static void SetLit(Material m, Color baseCol, float metallic, float smooth)
    {
        if (m == null) { L("  SKIP null material"); return; }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        L("  " + m.name + " -> base=(" + baseCol.r.ToString("F3") + "," + baseCol.g.ToString("F3") + "," + baseCol.b.ToString("F3") + ") metal=" + metallic + " smooth=" + smooth);
    }

    // BSL2/Glass 材质
    static Material EnsureGlass(string assetName, Color tint, float alpha, float edge, float f0, float fresPow, float smooth, float refl, float cull)
    {
        string path = GEN + "/" + assetName + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("BSL2/Glass");
            if (sh == null) { L("  FATAL Shader.Find(BSL2/Glass) = null"); return null; }
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
            L("  created " + path);
        }
        m.SetColor("_Tint", new Color(tint.r, tint.g, tint.b, alpha));
        m.SetFloat("_TintBrightness", 1f);
        m.SetFloat("_EdgeOpacity", edge);
        m.SetFloat("_ReflectionStrength", refl);
        m.SetFloat("_F0", f0);
        m.SetFloat("_FresnelPower", fresPow);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Cull", cull);
        m.SetFloat("_ZWrite", 0f);
        EditorUtility.SetDirty(m);
        L("  " + assetName + " tint=(" + tint.r.ToString("F2") + "," + tint.g.ToString("F2") + "," + tint.b.ToString("F2") + ") alpha=" + alpha + " edge=" + edge + " refl=" + refl);
        return m;
    }

    // 把渲染器上名为 oldName 的材质替换成 newMat
    static int ReplaceMat(string oldName, Material newMat)
    {
        if (newMat == null) return 0;
        int n = 0;
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            bool ch = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].name == oldName) { mats[i] = newMat; ch = true; n++; }
            if (ch) { r.sharedMaterials = mats; EditorUtility.SetDirty(r); }
        }
        L("  replace " + oldName + " -> " + newMat.name + "  slots=" + n);
        return n;
    }

    // ---------- 150 显微镜：黑色阳极氧化 ----------
    [MenuItem("Tools/Art/BSL2/150 Microscope Black Anodized")]
    public static void MicroscopeBlack()
    {
        sb.Length = 0;
        try
        {
            L("== 150 microscope black anodized " + DateTime.Now.ToString("s"));
            // 物镜转盘（E36 slot3 独占材质）
            SetLit(FindMat("M_MicroscopeTurret"), new Color(0.055f, 0.057f, 0.062f), 0.35f, 0.35f);
            // 倒置显微镜物镜（E13 slot6 独占材质）—— 上一轮被我错改成金属 1.0
            SetLit(FindMat("objective_metal__E_North_Baked"), new Color(0.055f, 0.057f, 0.062f), 0.35f, 0.35f);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------- 151 E53 提亮 ----------
    [MenuItem("Tools/Art/BSL2/151 Biohazard Box Brighten")]
    public static void BoxBrighten()
    {
        sb.Length = 0;
        try
        {
            L("== 151 biohazard box " + DateTime.Now.ToString("s"));
            // 医疗废物箱橙黄（线性空间）
            Color yellow = new Color(0.72f, 0.42f, 0.03f);
            SetLit(FindMat("yellow__moving_Baked"), yellow, 0f, 0.25f);
            SetLit(FindMat("yellow__E_Island_Baked"), yellow, 0f, 0.25f);
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------- 152 漏改的透明/液体材质 ----------
    [MenuItem("Tools/Art/BSL2/152 Fix Missed Glass and Liquid Mats")]
    public static void FixMissed()
    {
        sb.Length = 0;
        try
        {
            L("== 152 missed glass/liquid " + DateTime.Now.ToString("s"));
            var glass = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_Bsl2Glassware.mat");
            if (glass == null) { L("FATAL no M_Bsl2Glassware"); Flush(); return; }

            // 玻璃/透明塑料外壳 -> 复用器皿玻璃
            foreach (var n in new[] { "flask_clear_v2_Baked", "slide_clear_v2_Baked", "window_clear_v2_Baked",
                                      "polystyrene_clear_v2_Baked", "lens_pc_v2_Baked",
                                      "glass_electrode__E_East_Baked",
                                      "smoked_glass_tint__E_South_Baked", "smoked_glass_tint__moving_Baked" })
                ReplaceMat(n, glass);

            // 液体系列：新建带色半透明材质
            var liqPink = EnsureGlass("M_Bsl2LiquidPink", new Color(0.90f, 0.30f, 0.42f), 0.55f, 0.20f, 0.03f, 4f, 0.90f, 0.55f, 2f);
            var liqBroth = EnsureGlass("M_Bsl2LiquidBroth", new Color(0.90f, 0.72f, 0.28f), 0.50f, 0.20f, 0.03f, 4f, 0.90f, 0.55f, 2f);
            var liqSerum = EnsureGlass("M_Bsl2LiquidSerum", new Color(0.92f, 0.80f, 0.40f), 0.40f, 0.18f, 0.03f, 4f, 0.90f, 0.55f, 2f);
            var liqClear = EnsureGlass("M_Bsl2LiquidClear", new Color(0.90f, 0.95f, 0.98f), 0.18f, 0.15f, 0.03f, 4f, 0.92f, 0.60f, 2f);

            ReplaceMat("medium_pink_v2_Baked", liqPink);
            ReplaceMat("culture_broth_v2_Baked", liqBroth);
            ReplaceMat("serum_v2_Baked", liqSerum);
            ReplaceMat("water_v2_Baked", liqClear);
            ReplaceMat("buffer_liquid_v2_Baked", liqClear);

            // 96 孔板样品（有色）
            var sBlue = EnsureGlass("M_Bsl2SampleBlue", new Color(0.20f, 0.42f, 0.88f), 0.60f, 0.15f, 0.03f, 4f, 0.88f, 0.50f, 2f);
            var sPink = EnsureGlass("M_Bsl2SamplePink", new Color(0.88f, 0.30f, 0.55f), 0.60f, 0.15f, 0.03f, 4f, 0.88f, 0.50f, 2f);
            var sYellow = EnsureGlass("M_Bsl2SampleYellow", new Color(0.90f, 0.75f, 0.15f), 0.60f, 0.15f, 0.03f, 4f, 0.88f, 0.50f, 2f);
            var sGreen = EnsureGlass("M_Bsl2SampleGreen", new Color(0.25f, 0.72f, 0.35f), 0.60f, 0.15f, 0.03f, 4f, 0.88f, 0.50f, 2f);
            var sRed = EnsureGlass("M_Bsl2SampleRed", new Color(0.85f, 0.20f, 0.18f), 0.60f, 0.15f, 0.03f, 4f, 0.88f, 0.50f, 2f);
            ReplaceMat("sample_blue_v2_Baked", sBlue);
            ReplaceMat("sample_pink_v2_Baked", sPink);
            ReplaceMat("sample_yellow_v2_Baked", sYellow);
            ReplaceMat("sample_green_v2_Baked", sGreen);
            ReplaceMat("sample_red_v2_Baked", sRed);
            ReplaceMat("sample_clear_v2_Baked", liqClear);
            ReplaceMat("sample_blank_v2_Baked", liqClear);

            AssetDatabase.SaveAssets();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            L("scene saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    // ---------- 153 渲染对比 ----------
    [MenuItem("Tools/Art/BSL2/153 Render Fix150 Shots")]
    public static void Shots()
    {
        sb.Length = 0;
        try
        {
            L("== 153 shots " + DateTime.Now.ToString("s"));
            Directory.CreateDirectory(OUT);
            var bsc = FindMR("E02_BSC_WorkZone");
            if (bsc != null) { var c = bsc.bounds.center; Shot("bsc", c + new Vector3(0f, 0.12f, 1.25f), c, 55f); }
            var cc = FindMR("E14_CellCounter");
            if (cc != null) { var c = cc.bounds.center; Shot("cellcounter", c + new Vector3(0f, 0.28f, 0.75f), c, 45f); }
            var mic = FindMR("E36_Microscope");
            if (mic != null) { var c = mic.bounds.center; Shot("microscope", c + new Vector3(0.25f, 0.18f, 0.55f), c, 45f); }
            var box = FindMR("E53_Box_Body");
            if (box != null) { var c = box.bounds.center; Shot("box", c + new Vector3(0.2f, 0.25f, 0.6f), c, 45f); }
            var inv = FindMR("E13_Microscope");
            if (inv != null) { var c = inv.bounds.center; Shot("inverted", c + new Vector3(0.25f, 0.20f, 0.60f), c, 45f); }
            var bot = FindMR("E50_Medium");
            if (bot != null) { var c = bot.bounds.center; Shot("bottle", c + new Vector3(0.05f, 0.12f, 0.35f), c, 40f); }
            var fl = FindMR("E35_FlasksAndClamps_Glass");
            if (fl != null) { var c = fl.bounds.center; Shot("flasks", c + new Vector3(0.1f, 0.15f, 0.45f), c, 45f); }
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

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w = 1600, int h = 900)
    {
        var go = new GameObject("__f150cam");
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
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  shot " + name);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}
