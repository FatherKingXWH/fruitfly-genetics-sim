using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 闪烁 / 条纹 根因验证（按检索到的 URP 排查顺序，逐项 A/B，不混变量）
// 180  Probe Tex A/B (bright cube vs near-black) —— 验证 LabProbe_v6_cube 是否为条纹/闪烁元凶
// 181  Probe Intensity 0 A/B                      —— 完全去掉探针反射的基线
// 182  Screen Material Per Search                 —— 屏幕材质按官方建议改（低 smoothness/关环境反射/单面）
// 183  Camera Near Far Fix                        —— FirstPersonCharacter near 0.01->0.05, far 1000->80
// 184  Render All Verify                          —— 统一渲染对照图
public static class Bsl2Fix180
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix180.txt";
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fix180_20261228";
    const string PROBE_DIR = "Assets/Scene/Test/Lab_BSL2_Reflections";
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

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w = 1600, int h = 900)
    {
        var go = new GameObject("__f180cam");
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

    static void RenderSet(string tag)
    {
        Directory.CreateDirectory(OUT);
        var bsc = FindMR("E02_BSC_WorkZone");
        if (bsc != null) { Vector3 c = bsc.bounds.center; Shot(tag + "_bsc", c + new Vector3(0f, 0.12f, 1.25f), c, 55f); }
        var cc = FindMR("E14_CellCounter");
        if (cc != null) { Vector3 c = cc.bounds.center; Shot(tag + "_cellcounter", c + new Vector3(0f, 0.28f, 0.75f), c, 45f); }
        var mic = FindMR("E36_Microscope");
        if (mic != null) { Vector3 c = mic.bounds.center; Shot(tag + "_microscope", c + new Vector3(0.25f, 0.18f, 0.55f), c, 45f); }
        var bt = FindMR("E38_MediaBottle_500mL");
        if (bt != null) { Vector3 c = bt.bounds.center; Shot(tag + "_bottle", c + new Vector3(0f, 0.10f, 0.35f), c, 40f); }
    }

    // ================= 180 探针贴图 A/B =================
    [MenuItem("Tools/Art/BSL2/180 Probe Tex A B (bright vs nearblack)")]
    static void ProbeTexAB()
    {
        sb.Length = 0;
        L("== 180 probe tex A/B " + DateTime.Now.ToString("s"));
        try
        {
            var p = GetProbe();
            if (p == null) { L("ERR probe not found"); Flush(); return; }
            var bright = AssetDatabase.LoadAssetAtPath<Cubemap>(PROBE_DIR + "/LabProbe_v6_cube.asset");
            var darkExr = AssetDatabase.LoadAssetAtPath<Texture>(PROBE_DIR + "/BSL2_ReflectionProbe.exr");
            var darkCube = AssetDatabase.LoadAssetAtPath<Cubemap>(PROBE_DIR + "/BSL2_ReflectionProbe.exr");
            L("  bright cubemap = " + (bright == null ? "NULL" : bright.name + " " + bright.width + " fmt=" + bright.format + " mips=" + bright.mipmapCount));
            L("  dark as Cubemap = " + (darkCube == null ? "NULL" : darkCube.name + " " + darkCube.width));
            L("  dark as Texture = " + (darkExr == null ? "NULL" : darkExr.name));
            L("  current mode=" + p.mode + " intensity=" + p.intensity.ToString("F2") + " boxProj=" + p.boxProjection
                + " tex=" + (p.customBakedTexture == null ? "null" : p.customBakedTexture.name));

            // A：当前（亮 cubemap）
            RenderSet("A_bright");
            L("  [A] rendered with current texture");

            // B：换近黑占位
            if (darkCube != null)
            {
                p.customBakedTexture = darkCube;
                L("  [B] bound dark cubemap " + darkCube.name);
                RenderSet("B_dark");
            }
            else
            {
                // 退而求其次：intensity 归零，等价于反射项几乎消失
                L("  [B] dark cubemap 不可用，改用 intensity=0");
                float old = p.intensity; p.intensity = 0f;
                RenderSet("B_int0");
                p.intensity = old;
            }

            // 恢复
            if (bright != null) p.customBakedTexture = bright;
            L("  restored -> " + (p.customBakedTexture == null ? "null" : p.customBakedTexture.name));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[180] done -> " + LOG);
    }

    // ================= 181 探针强度 0 A/B =================
    [MenuItem("Tools/Art/BSL2/181 Probe Intensity Zero AB")]
    static void ProbeZeroAB()
    {
        sb.Length = 0;
        L("== 181 probe intensity 0 " + DateTime.Now.ToString("s"));
        try
        {
            var p = GetProbe();
            if (p == null) { L("ERR probe not found"); Flush(); return; }
            float old = p.intensity;
            L("  old intensity=" + old.ToString("F2"));
            RenderSet("A_int" + old.ToString("F0"));
            p.intensity = 0f;
            RenderSet("B_int0");
            p.intensity = old;
            L("  restored intensity=" + p.intensity.ToString("F2"));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[181] done -> " + LOG);
    }

    // ================= 182 屏幕材质 =================
    [MenuItem("Tools/Art/BSL2/182 Screen Material Per Search")]
    static void ScreenMat()
    {
        sb.Length = 0;
        L("== 182 screen material " + DateTime.Now.ToString("s"));
        try
        {
            Material m = null;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                foreach (var x in r.sharedMaterials)
                    if (x != null && x.name == "screen_Baked") { m = x; break; }
            if (m == null) { L("ERR screen_Baked not found"); Flush(); return; }
            L("  BEFORE " + m.name + " shader=" + m.shader.name);
            DumpMat(m, "  before ");
            RenderSet("A_screenBefore");

            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            // 关闭环境反射（URP Lit: _EnvironmentReflections 关键字）
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            // 单面
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 2f);
            EditorUtility.SetDirty(m);
            DumpMat(m, "  after  ");
            RenderSet("B_screenAfter");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[182] done -> " + LOG);
    }

    static void DumpMat(Material m, string pre)
    {
        string G(string pn) { return m.HasProperty(pn) ? (m.GetFloat(pn).ToString("F3")) : "n/a"; }
        string C(string pn) { if (!m.HasProperty(pn)) return "n/a"; var c = m.GetColor(pn); return "(" + c.r.ToString("F3") + "," + c.g.ToString("F3") + "," + c.b.ToString("F3") + ",a" + c.a.ToString("F3") + ")"; }
        L(pre + "_BaseColor=" + C("_BaseColor") + " _Metallic=" + G("_Metallic") + " _Smoothness=" + G("_Smoothness")
            + " _Cull=" + G("_Cull") + " _Surface=" + G("_Surface") + " _ZWrite=" + G("_ZWrite")
            + " _EmissionColor=" + C("_EmissionColor") + " _EmissionMap=" + (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null ? m.GetTexture("_EmissionMap").name : "none")
            + " _BumpMap=" + (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null ? m.GetTexture("_BumpMap").name : "none")
            + " keywords=[" + string.Join(",", m.shaderKeywords) + "]");
    }

    // ================= 183 相机 near/far =================
    [MenuItem("Tools/Art/BSL2/183 Camera Near Far Report")]
    static void CamReport()
    {
        sb.Length = 0;
        L("== 183 camera " + DateTime.Now.ToString("s"));
        try
        {
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>(true))
            {
                L("  " + c.name + " near=" + c.nearClipPlane.ToString("F4") + " far=" + c.farClipPlane.ToString("F1")
                    + " depthTextureMode=" + c.depthTextureMode + " allowMSAA=" + c.allowMSAA + " allowHDR=" + c.allowHDR);
            }
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) L("  URP msaa=" + urp.msaaSampleCount + " supportsHDR=" + urp.supportsHDR);
            L("  [note] near=0.01 + far=1000 在 16 位深度下 z 分辨率约 ~6mm，WebGL 需重点验证");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[183] done -> " + LOG);
    }

    // ================= 184 统一渲染 =================
    [MenuItem("Tools/Art/BSL2/184 Render All Verify")]
    static void RenderAll()
    {
        sb.Length = 0;
        L("== 184 render all " + DateTime.Now.ToString("s"));
        try { RenderSet("cur"); }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[184] done -> " + LOG);
    }
}
