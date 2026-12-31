using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply422
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply422.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag422Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 48f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 100f;
        cam.transform.position = pos;
        cam.transform.LookAt(look);
        var ucd = go.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = post;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }

    struct Preset
    {
        public string name;
        public Color bc;
        public Color em;
        public float met, sm, gi;
        public Preset(string n, Color b, Color e, float m, float s, float g)
        { name = n; bc = b; em = e; met = m; sm = s; gi = g; }
    }

    static void Apply(Material m, Preset p)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", p.bc);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", p.em);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", p.met);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", p.sm);
        if (m.HasProperty("_GIWeight")) m.SetFloat("_GIWeight", p.gi);
        // 材质 shader 关键字需保证 _EMISSION 存在
        if (p.em.maxColorComponent > 0f) m.EnableKeyword("_EMISSION");
        else m.DisableKeyword("_EMISSION");
    }

    [MenuItem("Tools/Art/BSL2/422 Shelf Steel A-B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 422 " + DateTime.Now.ToString("s"));
        try
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_ShelfPost_Matte.mat");
            if (m == null) { L("MISSING M_ShelfPost_Matte"); return; }
            var origBc = m.GetColor("_BaseColor");
            var origEm = m.GetColor("_EmissionColor");
            var origMet = m.GetFloat("_Metallic");
            var origSm = m.GetFloat("_Smoothness");
            var origGi = m.GetFloat("_GIWeight");
            L("ORIG bc=" + origBc + " em=" + origEm + " met=" + origMet + " sm=" + origSm + " gi=" + origGi + " sh=" + m.shader.name);

            Selection.activeObject = null;
            var presets = new[]
            {
                new Preset("A_orig",      new Color(0.66f,0.68f,0.70f), new Color(0,0,0),       0.25f, 0.22f, 1.00f),
                new Preset("B_gi0",       new Color(0.78f,0.80f,0.82f), new Color(0,0,0),       0.50f, 0.32f, 0.00f),
                new Preset("C_em010",     new Color(0.78f,0.80f,0.82f), new Color(0.10f,0.10f,0.10f,0), 0.50f, 0.32f, 1.00f),
                new Preset("D_em016",     new Color(0.80f,0.82f,0.85f), new Color(0.16f,0.16f,0.16f,0), 0.45f, 0.30f, 1.00f),
                new Preset("E_em022",     new Color(0.80f,0.82f,0.85f), new Color(0.22f,0.22f,0.22f,0), 0.40f, 0.28f, 1.00f),
            };
            foreach (var p in presets)
            {
                Apply(m, p);
                L(p.name + " bc=" + p.bc + " em=" + p.em + " met=" + p.met + " sm=" + p.sm + " gi=" + p.gi);
                Shot("steel_422_" + p.name + "_back", new Vector3(-1.6f, 1.55f, -3.2f), new Vector3(-1.6f, 1.35f, 0.0f), false);
                Shot("steel_422_" + p.name + "_front", new Vector3(-4.8f, 1.55f, 2.6f), new Vector3(-1.6f, 1.35f, 0.0f), false);
                if (p.name == "D_em016")
                    Shot("steel_422_" + p.name + "_game", new Vector3(-1.6f, 1.55f, -3.2f), new Vector3(-1.6f, 1.35f, 0.0f), true);
            }
            // 恢复原始参数，等待定版
            Apply(m, new Preset("restore", origBc, origEm, origMet, origSm, origGi));
            L("RESTORED");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply422] done");
    }
}
