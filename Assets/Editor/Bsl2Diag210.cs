using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 新一轮客户反馈诊断
// 210  Dump New Issues —— 确认 200/201 是否生效 + 诊断摇床托盘/天平秤盘/墙面面板/BSC 彩斑
public static class Bsl2Diag210
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag210.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    static void DumpMat(Material m, string pre)
    {
        if (m == null) { L(pre + "null"); return; }
        string G(string pn) { return m.HasProperty(pn) ? m.GetFloat(pn).ToString("F3") : "n/a"; }
        string C(string pn) { if (!m.HasProperty(pn)) return "n/a"; var c = m.GetColor(pn); return "(" + c.r.ToString("F3") + "," + c.g.ToString("F3") + "," + c.b.ToString("F3") + ",a" + c.a.ToString("F3") + ")"; }
        string T(string pn) { return m.HasProperty(pn) && m.GetTexture(pn) != null ? m.GetTexture(pn).name : "-"; }
        L(pre + m.name + " shader=" + m.shader.name
            + " base=" + C("_BaseColor") + " metal=" + G("_Metallic") + " smooth=" + G("_Smoothness")
            + " rough=" + G("_Roughness") + " spec=" + C("_SpecColor")
            + " envRefl=" + G("_EnvironmentReflections")
            + " emiss=" + C("_EmissionColor") + " emMap=" + T("_EmissionMap")
            + " baseMap=" + T("_BaseMap") + " metalMap=" + T("_MetallicGlossMap") + " bump=" + T("_BumpMap")
            + " surface=" + G("_Surface") + " cull=" + G("_Cull")
            + " kw=[" + string.Join(",", m.shaderKeywords) + "]");
    }

    static void DumpObj(string name, bool allChildren = true)
    {
        var list = new List<MeshRenderer>();
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (r.name == name) list.Add(r);
            else if (allChildren && r.name.StartsWith(name + "_")) list.Add(r);
        }
        if (list.Count == 0) { L("[OBJ] " + name + " NOT FOUND"); return; }
        L("[OBJ] " + name + " renderers=" + list.Count);
        foreach (var r in list)
        {
            var b = r.bounds;
            L("  " + r.name + " active=" + r.gameObject.activeInHierarchy
                + " center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F2")
                + " static=" + r.gameObject.isStatic
                + " lightmapIdx=" + r.lightmapIndex + " lmScale=" + r.lightmapScaleOffset.ToString("F3"));
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) DumpMat(mats[i], "    [" + i + "] ");
        }
    }

    [MenuItem("Tools/Art/BSL2/210 Dump New Issues")]
    static void Run()
    {
        sb.Length = 0;
        L("== 210 dump new issues " + DateTime.Now.ToString("s"));
        try
        {
            // ---- 确认 200/201 是否生效 ----
            L("[VERIFY 200/201]");
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>(true))
                L("  camera " + c.name + " near=" + c.nearClipPlane.ToString("F3") + " far=" + c.farClipPlane.ToString("F1"));
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) L("  URP msaa=" + urp.msaaSampleCount + " hdr=" + urp.supportsHDR);
            var bsc = GameObject.Find("E02_BSC_WorkZone");
            if (bsc != null)
            {
                var mr = bsc.GetComponent<MeshRenderer>();
                for (int i = 0; i < mr.sharedMaterials.Length; i++)
                    L("  BSC slot[" + i + "] = " + (mr.sharedMaterials[i] == null ? "null" : mr.sharedMaterials[i].name));
            }
            Material sm = null;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                foreach (var x in r.sharedMaterials)
                    if (x != null && x.name == "screen_Baked") { sm = x; break; }
            if (sm != null) DumpMat(sm, "  screen_Baked ");

            // ---- 新问题对象 ----
            L("");
            DumpObj("E35_OrbitalShaker");
            L("");
            DumpObj("E30_PrecisionBalance");
            L("");
            DumpObj("E30_Balance_Precision_0.01g");
            L("");
            DumpObj("E02_BSC_Body", false);
            L("");
            // 墙面面板：找带 switch/socket/panel 的对象
            L("[WALL PANEL CANDIDATES]");
            int n = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                string nm = r.name;
                if (nm.IndexOf("Switch", StringComparison.OrdinalIgnoreCase) < 0
                    && nm.IndexOf("Socket", StringComparison.OrdinalIgnoreCase) < 0
                    && nm.IndexOf("Outlet", StringComparison.OrdinalIgnoreCase) < 0
                    && nm.IndexOf("Panel", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (n++ > 25) break;
                L("  " + nm + " center=" + r.bounds.center.ToString("F2") + " size=" + r.bounds.size.ToString("F2"));
                for (int i = 0; i < r.sharedMaterials.Length; i++) DumpMat(r.sharedMaterials[i], "    [" + i + "] ");
            }

            // ---- 高光滑材质全表（找"像镜子"的元凶）----
            L("");
            L("[ALL MATERIALS smooth>=0.6]");
            var seen = new HashSet<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || seen.Contains(m.name)) continue;
                    if (!m.HasProperty("_Smoothness")) continue;
                    float s = m.GetFloat("_Smoothness");
                    if (s < 0.6f) continue;
                    seen.Add(m.name);
                    L("  " + m.name + " smooth=" + s.ToString("F3") + " metal=" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F3") : "n/a")
                        + " shader=" + m.shader.name + " base=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F2") : "n/a"));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[210] done -> " + LOG);
    }
}
