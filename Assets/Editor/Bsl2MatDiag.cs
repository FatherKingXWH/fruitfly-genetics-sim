using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 材质/渲染器诊断：输出全部材质参数 + 关键渲染器光照贴图状态，供排查过曝/死黑/玻璃/金属问题
public static class Bsl2MatDiag
{
    const string OUT = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_matdiag.txt";

    static string F(Material m, string p)
    {
        if (m == null || !m.HasProperty(p)) return "-";
        return m.GetFloat(p).ToString("0.###");
    }

    static string Col(Material m)
    {
        if (m == null) return "-";
        Color c = Color.clear; bool has = false;
        if (m.HasProperty("_BaseColor")) { c = m.GetColor("_BaseColor"); has = true; }
        else if (m.HasProperty("_Color")) { c = m.GetColor("_Color"); has = true; }
        if (!has) return "-";
        return string.Format("lin({0:0.###},{1:0.###},{2:0.###}) srgb({3},{4},{5}) a={6:0.##}",
            c.r, c.g, c.b, Mathf.RoundToInt(Mathf.LinearToGammaSpace(c.r) * 255), Mathf.RoundToInt(Mathf.LinearToGammaSpace(c.g) * 255), Mathf.RoundToInt(Mathf.LinearToGammaSpace(c.b) * 255), c.a);
    }

    static string Emis(Material m)
    {
        if (m == null || !m.HasProperty("_EmissionColor")) return "noEmisProp";
        Color e = m.GetColor("_EmissionColor");
        bool kw = m.IsKeywordEnabled("_EMISSION");
        return string.Format("kw={0} ({1:0.##},{2:0.##},{3:0.##})", kw, e.r, e.g, e.b);
    }

    static string Tex(Material m, string p)
    {
        if (m == null || !m.HasProperty(p)) return "-";
        var t = m.GetTexture(p);
        return t == null ? "null" : t.name;
    }

    static string Shade(Material m)
    {
        if (m == null || m.shader == null) return "null";
        string n = m.shader.name;
        if (n.Contains("Triplanar")) return "TRI";
        if (n.Contains("Universal Render Pipeline/Lit")) return "LIT";
        if (n.Contains("Unlit")) return "UNLIT";
        return n;
    }

    static string Surf(Material m)
    {
        if (m == null) return "-";
        string s = "";
        if (m.HasProperty("_Surface")) s += "surf=" + m.GetFloat("_Surface") + " ";
        if (m.HasProperty("_Blend")) s += "blend=" + m.GetFloat("_Blend") + " ";
        if (m.HasProperty("_SrcBlend")) s += "src=" + m.GetFloat("_SrcBlend") + " dst=" + m.GetFloat("_DstBlend") + " ";
        if (m.HasProperty("_ZWrite")) s += "zw=" + m.GetFloat("_ZWrite") + " ";
        if (m.HasProperty("_Cull")) s += "cull=" + m.GetFloat("_Cull") + " ";
        if (m.HasProperty("_Alpha")) s += "alpha=" + m.GetFloat("_Alpha") + " ";
        if (m.HasProperty("_MetallicGlossMap")) s += "mgmap=" + Tex(m, "_MetallicGlossMap") + " ";
        return s;
    }

    [MenuItem("Tools/Art/BSL2/20 Diag Materials Dump")]
    public static void Dump()
    {
        var sb = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            var rends = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            var mats = new Dictionary<string, Material>();
            foreach (var r in rends)
                foreach (var m in r.sharedMaterials)
                    if (m != null && !mats.ContainsKey(m.name)) mats[m.name] = m;

            sb.AppendLine("### SCENE " + scene.name + " renderers=" + rends.Length + " materials=" + mats.Count);

            sb.AppendLine("\n### KEY RENDERERS");
            string[] keys = { "E01_BSC_Sash_Glass", "E02_BSC_Sash_Glass", "Shell_Window_Glass", "Shell_Glass", "E58_Stool", "E57_Stool", "E56_Stool", "E55_Stool", "E60_Sink_Basin", "E60_Sink_Elbow_Lever", "E60_Sink_Water_Stream", "E64_Door_Leaf_Glass", "E35_FlasksAndClamps_Glass", "E01_BSC_UV", "E02_BSC_UV", "Clock", "clock", "Wall", "BSL2plus_Sign", "Shell_Ceiling", "Shell_Walls", "Shell_LightPanels" };
            foreach (var r in rends.OrderBy(x => x.name))
            {
                bool hit = false;
                foreach (var k in keys) if (r.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { hit = true; break; }
                if (!hit) continue;
                var b = r.bounds;
                sb.AppendLine(string.Format("{0} | lm={1} rlm={2} | mats=[{3}] | sh=[{4}] | center=({5:0.###},{6:0.###},{7:0.###}) size=({8:0.###},{9:0.###},{10:0.###}) | active={11}",
                    PathOf(r.transform), r.lightmapIndex, r.realtimeLightmapIndex, string.Join(",", r.sharedMaterials.Select(x => x == null ? "null" : x.name)), string.Join(",", r.sharedMaterials.Select(x => Shade(x))),
                    b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, r.gameObject.activeInHierarchy));
            }

            sb.AppendLine("\n### SHELL CHILDREN");
            var shell = GameObject.Find("Shell");
            if (shell != null)
            {
                foreach (var t in shell.GetComponentsInChildren<Transform>(true))
                {
                    if (t == shell.transform) continue;
                    var r = t.GetComponent<MeshRenderer>();
                    if (r == null) { sb.AppendLine("  [G] " + PathOf(t)); continue; }
                    sb.AppendLine(string.Format("  {0} | lm={1} rlm={2} | mats=[{3}] | sh=[{4}]", PathOf(t), r.lightmapIndex, r.realtimeLightmapIndex, string.Join(",", r.sharedMaterials.Select(x => x == null ? "null" : x.name)), string.Join(",", r.sharedMaterials.Select(x => Shade(x)))));
                }
            }

            sb.AppendLine("\n### ALL MATERIALS");
            foreach (var kv in mats.OrderBy(k => k.Key))
            {
                var m = kv.Value;
                sb.AppendLine(string.Format("{0} | {1} | q={2} | {3} | metal={4} smooth={5} svar={6} bscale={7} nscale={8} | {9} | base={10} nrm={11} sm={12} | kw[{13}]",
                    m.name, Shade(m), m.renderQueue, Col(m), F(m, "_Metallic"), F(m, "_Smoothness"), F(m, "_SmoothnessVar"), F(m, "_BaseScale"), F(m, "_NormalScale"),
                    Surf(m), Tex(m, "_BaseMap"), Tex(m, "_NormalMap"), Tex(m, "_SmoothnessMap"),
                    string.Join(",", m.shaderKeywords)));
            }

            sb.AppendLine("\n### RENDERERS NOT LIGHTMAPPED (lm<0)");
            foreach (var r in rends.Where(x => x.lightmapIndex < 0).OrderBy(x => x.name))
            {
                sb.AppendLine(string.Format("{0} | mats=[{1}] | sh=[{2}] | active={3}", PathOf(r.transform), string.Join(",", r.sharedMaterials.Select(x => x == null ? "null" : x.name)), string.Join(",", r.sharedMaterials.Select(x => Shade(x))), r.gameObject.activeInHierarchy));
            }

            sb.AppendLine("\n### ALL RENDERERS");
            foreach (var r in rends.OrderBy(x => x.name))
            {
                sb.AppendLine(string.Format("{0} | lm={1} rlm={2} | [{3}] | [{4}]", PathOf(r.transform), r.lightmapIndex, r.realtimeLightmapIndex, string.Join(",", r.sharedMaterials.Select(x => x == null ? "null" : x.name)), string.Join(",", r.sharedMaterials.Select(x => Shade(x)))));
            }

            File.WriteAllText(OUT, sb.ToString(), new UTF8Encoding(false));
            Debug.Log("[Bsl2MatDiag] written " + OUT + " lines=" + sb.Length);
        }
        catch (Exception e)
        {
            File.WriteAllText(OUT, sb.ToString() + "\nERROR: " + e);
            Debug.LogError("[Bsl2MatDiag] " + e);
        }
    }

    static string PathOf(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Add(t.name); t = t.parent; }
        parts.Reverse();
        return string.Join("/", parts);
    }
}
