using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 93：显微镜各 submesh 的世界包围盒 + 对应材质（用于确认"用这个材质"指的是哪一个）
// 94：玻璃修复（透明 + 略微反光），参数读 Temp/glass_tune.json
// 95：渲染玻璃对照截图
public static class Bsl2Glass93
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_glass93.txt";
    const string SCENE = "Assets/Scene/Test/Lab_BSL2.unity";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string Path(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts.ToArray());
    }

    [MenuItem("Tools/Art/BSL2/93 Dump Microscope Submesh Bounds + Materials")]
    public static void DumpSubmesh()
    {
        sb.Length = 0;
        try
        {
            L("== " + DateTime.Now.ToString("s"));
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (r.name != "E36_Microscope" && r.name != "E13_Microscope") continue;
                var mf = r.GetComponent<MeshFilter>();
                var mesh = mf.sharedMesh;
                var mats = r.sharedMaterials;
                L("### " + Path(r.transform) + " subMeshes=" + mesh.subMeshCount + " mats=" + mats.Length);
                var verts = mesh.vertices;
                var l2w = mf.transform.localToWorldMatrix;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var tris = mesh.GetTriangles(s);
                    if (tris.Length == 0) continue;
                    Vector3 mn = new Vector3(1e9f, 1e9f, 1e9f), mx = new Vector3(-1e9f, -1e9f, -1e9f);
                    for (int i = 0; i < tris.Length; i++)
                    {
                        Vector3 w = l2w.MultiplyPoint3x4(verts[tris[i]]);
                        mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w);
                    }
                    Vector3 c = (mn + mx) * 0.5f, sz = mx - mn;
                    L("  sub[" + s + "] mat=" + (s < mats.Length && mats[s] != null ? mats[s].name : "?")
                        + " tris=" + (tris.Length / 3)
                        + " center=" + c.ToString("F3") + " size=" + sz.ToString("F3"));
                }
            }
        }
        catch (Exception e) { L("ERR " + e); }
        try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[Bsl2Glass93] dump written");
    }

    [Serializable]
    public class GlassTune
    {
        public float[] baseColor = { 0.72f, 0.84f, 0.90f };
        public float alpha = 0.10f;
        public float smoothness = 0.92f;
        public float metallic = 0f;
        public int preserveSpecular = 0;
        public int specularHighlights = 0;
        public int envReflections = 1;
        public int cull = 0;          // 0 = Off(both)
        public int zwrite = 0;
        public int queue = 3000;
        // 大窗 4 层叠加，用更低的 alpha 补偿
        public float windowAlpha = 0.035f;
        public string windowMatPath = "Assets/Scene/Test/Generated/M_WindowGlass.mat";
    }

    static GlassTune ReadTune()
    {
        string p = System.IO.Path.Combine(Application.dataPath, "../Temp/glass_tune.json");
        if (File.Exists(p))
        {
            try { return JsonUtility.FromJson<GlassTune>(File.ReadAllText(p)); }
            catch (Exception e) { Debug.LogWarning("[Bsl2Glass93] json parse fail " + e.Message); }
        }
        return new GlassTune();
    }

    static void ApplyGlass(Material m, GlassTune t, float alpha, string tag)
    {
        m.SetFloat("_Surface", 1f);                                   // Transparent
        m.SetFloat("_Blend", 0f);                                     // Alpha
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", t.zwrite);
        m.SetFloat("_Cull", (float)t.cull);
        m.SetFloat("_AlphaClip", 0f);
        m.SetFloat("_AlphaToMask", 0f);
        m.SetFloat("_BlendModePreserveSpecular", t.preserveSpecular);
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_ALPHAMODULATE_ON");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetFloat("_SpecularHighlights", t.specularHighlights);
        if (t.specularHighlights == 0) m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); else m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_EnvironmentReflections", t.envReflections);
        if (t.envReflections == 0) m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); else m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", null);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0, 0, 0, 1));
        m.DisableKeyword("_EMISSION");
        if (m.HasProperty("_NormalMap")) m.SetTexture("_NormalMap", null);
        m.SetColor("_BaseColor", new Color(t.baseColor[0], t.baseColor[1], t.baseColor[2], alpha));
        m.SetColor("_Color", new Color(t.baseColor[0], t.baseColor[1], t.baseColor[2], alpha));
        m.SetFloat("_Metallic", t.metallic);
        m.SetFloat("_Smoothness", t.smoothness);
        m.renderQueue = t.queue;
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        L("  [" + tag + "] " + m.name + " -> alpha=" + alpha + " smooth=" + t.smoothness
            + " preserveSpec=" + t.preserveSpecular + " specHL=" + t.specularHighlights
            + " envRefl=" + t.envReflections + " blend=Alpha(SrcAlpha/OneMinusSrcAlpha) zwrite=" + t.zwrite
            + " cull=" + t.cull + " queue=" + m.renderQueue);
    }

    [MenuItem("Tools/Art/BSL2/94 Fix Glass (Transparent + Slight Reflection)")]
    public static void FixGlass()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE) { L("FATAL 不是 Lab_BSL2: " + scene.path); Flush(); return; }
            var t = ReadTune();
            L("== GlassFix " + DateTime.Now.ToString("s"));
            L("tune: color=" + string.Join(",", t.baseColor) + " alpha=" + t.alpha + " windowAlpha=" + t.windowAlpha
                + " smooth=" + t.smoothness + " preserveSpec=" + t.preserveSpecular + " specHL=" + t.specularHighlights);

            // 1) 主玻璃材质（安全柜视窗 / 冰箱门 / 废料门 / 样本架）
            var seen = new HashSet<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name != "glass_clear_v2_Baked") continue;
                    if (!seen.Add(m.name)) continue;
                    ApplyGlass(m, t, t.alpha, "MAIN");
                }
            }
            L("main glass materials patched=" + seen.Count);

            // 2) 大窗专用材质（4 层四边形叠加 → 更低 alpha）
            var winGo = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_Window_Glass_Clean");
            if (winGo != null)
            {
                var mr = winGo.GetComponent<MeshRenderer>();
                Material wm = AssetDatabase.LoadAssetAtPath<Material>(t.windowMatPath);
                if (wm == null)
                {
                    Directory.CreateDirectory("Assets/Scene/Test/Generated");
                    wm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    wm.name = "M_WindowGlass";
                    AssetDatabase.CreateAsset(wm, t.windowMatPath);
                }
                wm.shader = Shader.Find("Universal Render Pipeline/Lit");
                ApplyGlass(wm, t, t.windowAlpha, "WINDOW");
                mr.sharedMaterial = wm;
                EditorUtility.SetDirty(mr);
                L("window quad material -> " + t.windowMatPath);
            }
            else L("Shell_Window_Glass_Clean NOT FOUND");

            // 3) 玻璃器皿（烧瓶/载玻片/硼硅玻璃）：去掉 sheen 自发光贴图，改成干净透明
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name != "flask_glass_v2_Baked" && m.name != "slide_glass_v2_Baked" &&
                        m.name != "borosilicate_glass_v2_Baked" && m.name != "lid_clear_v2_Baked") continue;
                    if (!seen.Add(m.name)) continue;
                    ApplyGlass(m, t, Mathf.Max(t.alpha, 0.16f), "GLASSWARE");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            L("saved=" + EditorSceneManager.SaveScene(scene));
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
    }

    static void Flush()
    {
        try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[Bsl2Glass93] " + sb);
    }
}
