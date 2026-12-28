using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 96：玻璃 A/B 对照渲染（编辑态，临时材质，不保存场景）
//   目的：用图像证据定位"玻璃变白板"的根因（探针反射 / 保留镜面 / 混合模式 / F0）
// 97：把选定方案正式写入 glass_clear_v2_Baked 并保存（参数读 Temp/glass_tune.json）
public static class Bsl2Glass96
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_glass96.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/glass_ab_20261227";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Flush()
    {
        try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[Bsl2Glass96] done");
    }

    // ---------------- 材质配置工具 ----------------
    static void SetTransparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAMODULATE_ON");
        m.SetFloat("_AlphaClip", 0f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", (float)CullMode.Off);
        m.renderQueue = 3000;
    }

    // premul=true：预乘混合 + 保留镜面（反射不被 alpha 衰减）
    // premul=false：普通 alpha 混合（反射也被 alpha 衰减）
    static void SetBlend(Material m, bool premul)
    {
        SetTransparent(m);
        if (premul)
        {
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_BlendModePreserveSpecular", 1f);
        }
        else
        {
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_BlendModePreserveSpecular", 0f);
        }
    }

    static void SetSpecularWorkflow(Material m, float f0)
    {
        m.SetFloat("_WorkflowMode", 1f);
        m.EnableKeyword("_SPECULAR_SETUP");
        m.SetColor("_SpecColor", new Color(f0, f0, f0, 1f));
        m.SetFloat("_Metallic", 0f);
    }

    static void SetSpecHL(Material m, bool on)
    {
        m.SetFloat("_SpecularHighlights", on ? 1f : 0f);
        if (on) m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF"); else m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
    }

    static void SetEnvRefl(Material m, bool on)
    {
        m.SetFloat("_EnvironmentReflections", on ? 1f : 0f);
        if (on) m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); else m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
    }

    static void SetColorAlpha(Material m, Color c)
    {
        m.SetColor("_BaseColor", c);
        m.SetColor("_Color", c);
    }

    static void CleanMaps(Material m)
    {
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", null);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0, 0, 0, 1));
        m.DisableKeyword("_EMISSION");
        if (m.HasProperty("_NormalMap")) m.SetTexture("_NormalMap", null);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
    }

    // ---------------- 渲染 ----------------
    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov = 55f, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__abcam");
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
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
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

    // ---------------- 探针亮度测量 ----------------
    static void ProbeStats()
    {
        L("---- reflection probe ----");
        foreach (var p in UnityEngine.Object.FindObjectsOfType<ReflectionProbe>(true))
        {
            L("  " + p.name + " mode=" + p.mode + " intensity=" + p.intensity + " boxProj=" + p.boxProjection
                + " res=" + p.resolution + " hdr=" + p.hdr + " size=" + p.size.ToString("F1"));
            var cube = p.customBakedTexture as Cubemap;
            if (cube == null) { L("    customBakedTexture 不是 Cubemap: " + (p.customBakedTexture != null ? p.customBakedTexture.GetType().Name : "null")); continue; }
            L("    cube=" + cube.name + " " + cube.width + "x" + cube.height + " fmt=" + cube.format);
            // 方法 1：直接 GetPixel（可读时可用）
            try
            {
                double sum = 0; float mx = 0; int n = 0;
                for (int f = 0; f < 6; f++)
                    for (int y = 0; y < cube.height; y += 4)
                        for (int x = 0; x < cube.width; x += 4)
                        {
                            var c = cube.GetPixel((CubemapFace)f, x, y);
                            sum += (c.r + c.g + c.b) / 3.0; mx = Mathf.Max(mx, Mathf.Max(c.r, Mathf.Max(c.g, c.b))); n++;
                        }
                L("    [GetPixel] mean=" + (sum / n).ToString("F4") + " max=" + mx.ToString("F3") + " samples=" + n);
                continue;
            }
            catch (Exception e) { L("    [GetPixel] fail: " + e.Message); }
            // 方法 2：GPU 拷贝到 RT 再读
            try
            {
                var rt = new RenderTexture(cube.width, cube.height, 0, RenderTextureFormat.ARGBHalf);
                rt.dimension = TextureDimension.Tex2D;
                rt.Create();
                var tex = new Texture2D(cube.width, cube.height, TextureFormat.RGBAFloat, false);
                for (int f = 0; f < 6; f++)
                {
                    Graphics.CopyTexture(cube, f, 0, rt, 0, 0);
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, cube.width, cube.height), 0, 0);
                    tex.Apply();
                    double sum = 0; float mx = 0; int n = 0;
                    var px = tex.GetPixels();
                    for (int i = 0; i < px.Length; i += 7)
                    {
                        sum += (px[i].r + px[i].g + px[i].b) / 3.0; mx = Mathf.Max(mx, Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b))); n++;
                    }
                    L("    [CopyTex face " + f + "] mean=" + (sum / n).ToString("F4") + " max=" + mx.ToString("F3"));
                }
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
            }
            catch (Exception e) { L("    [CopyTex] fail: " + e.Message); }
        }
    }

    // ---------------- 主流程 ----------------
    [MenuItem("Tools/Art/BSL2/96 Glass A/B Test (6 variants)")]
    public static void RunAB()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== GlassAB " + DateTime.Now.ToString("s") + " scene=" + scene.path);
            ProbeStats();

            // 收集所有用 glass_clear_v2_Baked 的 (renderer, slot)
            var slots = new List<KeyValuePair<MeshRenderer, int>>();
            Material orig = null;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name == "glass_clear_v2_Baked")
                    {
                        slots.Add(new KeyValuePair<MeshRenderer, int>(r, i));
                        if (orig == null) orig = mats[i];
                    }
                }
            }
            L("slots(glass_clear_v2_Baked)=" + slots.Count + " origMat=" + (orig != null ? orig.name : "null"));
            if (orig == null) { L("FATAL 找不到 glass_clear_v2_Baked"); Flush(); return; }

            // 记录原材质，测试后恢复
            var saved = new List<KeyValuePair<MeshRenderer, Material[]>>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                saved.Add(new KeyValuePair<MeshRenderer, Material[]>(r, r.sharedMaterials));

            // 机位
            var sash = Find("E01_BSC_Sash_Glass");
            var win = Find("Shell_Window_Glass_Clean");
            var walls = Find("Shell_Walls");
            Vector3 sashPos = Vector3.zero, sashC = Vector3.zero, winPos = Vector3.zero, winC = Vector3.zero;
            bool hasSash = false, hasWin = false;
            if (sash != null)
            {
                var b = sash.bounds; sashC = b.center; var sz = b.size;
                Vector3 n = Mathf.Abs(sz.x) < Mathf.Abs(sz.y) ? (Mathf.Abs(sz.x) < Mathf.Abs(sz.z) ? Vector3.right : Vector3.forward)
                                                              : (Mathf.Abs(sz.y) < Mathf.Abs(sz.z) ? Vector3.up : Vector3.forward);
                Vector3 roomC = walls != null ? walls.bounds.center : sashC;
                if (Vector3.Dot(n, roomC - sashC) < 0) n = -n;
                n.y = 0; n = n.normalized;
                sashPos = sashC + n * 2.6f + Vector3.up * 0.15f; hasSash = true;
            }
            if (win != null)
            {
                var b = win.bounds; winC = b.center; var sz = b.size;
                Vector3 n = Mathf.Abs(sz.x) < Mathf.Abs(sz.y) ? (Mathf.Abs(sz.x) < Mathf.Abs(sz.z) ? Vector3.right : Vector3.forward)
                                                              : (Mathf.Abs(sz.y) < Mathf.Abs(sz.z) ? Vector3.up : Vector3.forward);
                Vector3 roomC = walls != null ? walls.bounds.center : winC;
                if (Vector3.Dot(n, roomC - winC) < 0) n = -n;
                n.y = 0; n = n.normalized;
                winPos = winC + n * 3.2f + Vector3.up * (-0.1f); hasWin = true;
            }

            var temps = new List<Material>();
            bool prevAsync = EditorSettings.asyncShaderCompilation;
            EditorSettings.asyncShaderCompilation = false;   // 关键：避免新变体异步编译时渲染出占位白
            L("asyncShaderCompilation=" + prevAsync + " -> false");
            try
            {
                Action<Material> apply = (m) =>
                {
                    int n = 0;
                    foreach (var kv in slots)
                    {
                        var mats = kv.Key.sharedMaterials;
                        if (kv.Value < mats.Length) { mats[kv.Value] = m; kv.Key.sharedMaterials = mats; n++; }
                    }
                    L("    applied to " + n + " slots | kw=[" + string.Join(",", m.shaderKeywords) + "]"
                      + " f0/spec=" + (m.HasProperty("_SpecColor") ? m.GetColor("_SpecColor").r.ToString("F3") : "?")
                      + " a=" + m.GetColor("_BaseColor").a.ToString("F3")
                      + " smooth=" + m.GetFloat("_Smoothness").ToString("F2")
                      + " src=" + m.GetFloat("_SrcBlend").ToString("F0") + " dst=" + m.GetFloat("_DstBlend").ToString("F0")
                      + " preserveSpec=" + m.GetFloat("_BlendModePreserveSpecular").ToString("F0"));
                };
                Action<string> shoot = (tag) =>
                {
                    if (hasSash) Shot(tag + "_bsc", sashPos, sashC);
                    if (hasWin) Shot(tag + "_win", winPos, winC);
                };
                Func<Material> mk = () => { var m = new Material(orig); temps.Add(m); return m; };

                // V0：原样（不换材质）
                L("V0 baseline (original material)");
                shoot("V0_baseline");

                // V1：原样但关环境反射（透明基准）
                var v1 = mk(); v1.name = "AB_V1"; SetEnvRefl(v1, false);
                apply(v1); L("V1 premul+preserveSpec envRefl OFF"); shoot("V1_noEnvRefl");

                // V2：普通 alpha 混合（不保留镜面）
                var v2 = mk(); v2.name = "AB_V2"; SetBlend(v2, false); SetEnvRefl(v2, true);
                apply(v2); L("V2 alphaBlend envRefl ON"); shoot("V2_alphaBlend");

                // V12（诊断）：预乘+保留镜面+反射开，但 albedo 全黑 → 若仍白，说明白板来自漫反射而非反射
                var v12 = mk(); v12.name = "AB_V12"; CleanMaps(v12); SetBlend(v12, true); SetEnvRefl(v12, true);
                SetSpecHL(v12, false); SetColorAlpha(v12, new Color(0f, 0f, 0f, 0.08f)); v12.SetFloat("_Smoothness", 0.92f);
                apply(v12); L("V12 DIAG premul+preserveSpec envRefl ON albedo=BLACK"); shoot("V12_diagBlack_premul");

                // V13（诊断）：alpha 混合 + albedo 全黑 + 反射开
                var v13 = mk(); v13.name = "AB_V13"; CleanMaps(v13); SetBlend(v13, false); SetEnvRefl(v13, true);
                SetSpecHL(v13, false); SetColorAlpha(v13, new Color(0f, 0f, 0f, 0.08f)); v13.SetFloat("_Smoothness", 0.92f);
                apply(v13); L("V13 DIAG alphaBlend envRefl ON albedo=BLACK"); shoot("V13_diagBlack_alpha");

                // V8：alpha 混合 + F0=0.5 + alpha0.12（反光被 alpha 上限约束）
                var v8 = mk(); v8.name = "AB_V8"; CleanMaps(v8); SetBlend(v8, false); SetSpecularWorkflow(v8, 0.5f);
                SetSpecHL(v8, false); SetEnvRefl(v8, true);
                SetColorAlpha(v8, new Color(0.72f, 0.84f, 0.90f, 0.12f)); v8.SetFloat("_Smoothness", 0.92f);
                apply(v8); L("V8 alphaBlend F0=0.5 alpha0.12"); shoot("V8_ab_f05_a012");

                // V9：alpha 混合 + F0=0.5 + alpha0.20
                var v9 = mk(); v9.name = "AB_V9"; CleanMaps(v9); SetBlend(v9, false); SetSpecularWorkflow(v9, 0.5f);
                SetSpecHL(v9, false); SetEnvRefl(v9, true);
                SetColorAlpha(v9, new Color(0.72f, 0.84f, 0.90f, 0.20f)); v9.SetFloat("_Smoothness", 0.92f);
                apply(v9); L("V9 alphaBlend F0=0.5 alpha0.20"); shoot("V9_ab_f05_a020");

                // V10：alpha 混合 + F0=1.0 + alpha0.20（强反射但被 alpha 封顶）
                var v10 = mk(); v10.name = "AB_V10"; CleanMaps(v10); SetBlend(v10, false); SetSpecularWorkflow(v10, 1.0f);
                SetSpecHL(v10, false); SetEnvRefl(v10, true);
                SetColorAlpha(v10, new Color(0.72f, 0.84f, 0.90f, 0.20f)); v10.SetFloat("_Smoothness", 0.92f);
                apply(v10); L("V10 alphaBlend F0=1.0 alpha0.20"); shoot("V10_ab_f10_a020");

                // V11：alpha 混合 + F0=1.0 + alpha0.08（很通透 + 仍有反光）
                var v11 = mk(); v11.name = "AB_V11"; CleanMaps(v11); SetBlend(v11, false); SetSpecularWorkflow(v11, 1.0f);
                SetSpecHL(v11, false); SetEnvRefl(v11, true);
                SetColorAlpha(v11, new Color(0.80f, 0.90f, 0.94f, 0.08f)); v11.SetFloat("_Smoothness", 0.92f);
                apply(v11); L("V11 alphaBlend F0=1.0 alpha0.08"); shoot("V11_ab_f10_a008");
            }
            finally
            {
                // 恢复原材质
                foreach (var kv in saved) kv.Key.sharedMaterials = kv.Value;
                foreach (var t in temps) UnityEngine.Object.DestroyImmediate(t);
                EditorSettings.asyncShaderCompilation = prevAsync;
                L("restored original materials (scene NOT saved), asyncShaderCompilation restored=" + prevAsync);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }
}
