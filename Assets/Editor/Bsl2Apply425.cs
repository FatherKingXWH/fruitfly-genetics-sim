using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply425
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply425.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag425Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 48f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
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

    static readonly Vector3 BACK_POS = new Vector3(-1.6f, 1.55f, -3.2f);
    static readonly Vector3 BACK_LOOK = new Vector3(-1.6f, 1.35f, 0.0f);
    static readonly Vector3 FRONT_POS = new Vector3(-4.8f, 1.55f, 2.6f);
    static readonly Vector3 FRONT_LOOK = new Vector3(-1.6f, 1.35f, 0.0f);

    static Material Flat(string name, Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.name = name;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        return m;
    }

    struct Preset
    {
        public string name;
        public Color brushedBc, steelBc;
        public Color em;
        public float met, sm, gi;
        public Preset(string n, Color bbc, Color sbc, Color e, float m, float s, float g)
        { name = n; brushedBc = bbc; steelBc = sbc; em = e; met = m; sm = s; gi = g; }
    }

    static void Apply(Material m, Color bc, Color em, float met, float sm, float gi)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", bc);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", em);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
        if (m.HasProperty("_GIWeight")) m.SetFloat("_GIWeight", gi);
    }

    [MenuItem("Tools/Art/BSL2/425 Bench Steel Locate And A-B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 425 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            var orig = r.sharedMaterials;
            Selection.activeObject = null;

            // 1. 各 submesh 涂色定位
            var colors = new[] {
                new Color(1,0,0), new Color(0,1,0), new Color(0,0,1), new Color(0,0,0),
                new Color(1,0,1), new Color(1,0.5f,0), new Color(0,1,1), new Color(1,1,0),
                new Color(0.5f,0,1), new Color(1,1,1)
            };
            var tags = new Material[orig.Length];
            for (int i = 0; i < orig.Length; i++) tags[i] = Flat("TAG425_" + i, colors[i % colors.Length]);
            r.sharedMaterials = tags;
            Shot("bench_425_color_tags", BACK_POS, BACK_LOOK, false);
            r.sharedMaterials = orig;
            foreach (var t in tags) UnityEngine.Object.DestroyImmediate(t);

            for (int s = 0; s < orig.Length; s++)
            {
                var tr = mesh.GetTriangles(s);
                if (tr.Length == 0) continue;
                int vertical = 0;
                float minX = 1e9f, maxX = -1e9f, minY = 1e9f, maxY = -1e9f, minZ = 1e9f, maxZ = -1e9f;
                for (int k = 0; k < tr.Length; k++)
                {
                    var w = go.transform.TransformPoint(mesh.vertices[tr[k]]);
                    minX = Mathf.Min(minX, w.x); maxX = Mathf.Max(maxX, w.x);
                    minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y);
                    minZ = Mathf.Min(minZ, w.z); maxZ = Mathf.Max(maxZ, w.z);
                    if (k % 3 == 2)
                    {
                        var a = go.transform.TransformPoint(mesh.vertices[tr[k-2]]);
                        var b = go.transform.TransformPoint(mesh.vertices[tr[k-1]]);
                        float dy = Mathf.Max(Mathf.Abs(a.y - b.y), Mathf.Max(Mathf.Abs(b.y - w.y), Mathf.Abs(a.y - w.y)));
                        if (dy > 0.4f) vertical++;
                    }
                }
                L("SUB" + s + " color=" + colors[s % colors.Length] + " tris=" + tr.Length / 3
                  + " longVerticalTris=" + vertical
                  + " X[" + minX.ToString("F2") + "," + maxX.ToString("F2") + "]"
                  + " Y[" + minY.ToString("F2") + "," + maxY.ToString("F2") + "]"
                  + " Z[" + minZ.ToString("F2") + "," + maxZ.ToString("F2") + "]"
                  + " mat=" + orig[s].name + "#" + orig[s].GetInstanceID());
            }

            // 2. 不锈钢材质 A/B
            var brushed = orig[5]; // steel_brushed__R_Furniture_Baked
            var steel = orig[9];   // steel__R_Furniture_Baked
            L("TARGET brushed=" + brushed.name + " steel=" + steel.name);
            var oBc = brushed.GetColor("_BaseColor"); var oEm = brushed.GetColor("_EmissionColor");
            var oMet = brushed.GetFloat("_Metallic"); var oSm = brushed.GetFloat("_Smoothness"); var oGi = brushed.GetFloat("_GIWeight");
            var sBc = steel.GetColor("_BaseColor"); var sEm = steel.GetColor("_EmissionColor");
            var sMet = steel.GetFloat("_Metallic"); var sSm = steel.GetFloat("_Smoothness"); var sGi = steel.GetFloat("_GIWeight");
            L("ORIG brushed bc=" + oBc + " em=" + oEm + " met=" + oMet + " sm=" + oSm + " gi=" + oGi);
            L("ORIG steel bc=" + sBc + " em=" + sEm + " met=" + sMet + " sm=" + sSm + " gi=" + sGi);

            var presets = new[]
            {
                new Preset("A_orig",  new Color(0.76f,0.78f,0.80f), new Color(0.66f,0.68f,0.70f), new Color(0,0,0), 0.72f, 0.58f, 1.00f),
                new Preset("B_lowmet",new Color(0.80f,0.82f,0.84f), new Color(0.72f,0.74f,0.76f), new Color(0,0,0), 0.35f, 0.35f, 1.00f),
                new Preset("C_em006", new Color(0.80f,0.82f,0.84f), new Color(0.72f,0.74f,0.76f), new Color(0.06f,0.06f,0.06f,0), 0.35f, 0.35f, 1.00f),
                new Preset("D_em010", new Color(0.80f,0.82f,0.84f), new Color(0.72f,0.74f,0.76f), new Color(0.10f,0.10f,0.10f,0), 0.30f, 0.32f, 1.00f),
                new Preset("E_em014", new Color(0.82f,0.84f,0.86f), new Color(0.74f,0.76f,0.78f), new Color(0.14f,0.14f,0.14f,0), 0.28f, 0.30f, 1.00f),
            };
            foreach (var p in presets)
            {
                Apply(brushed, p.brushedBc, p.em, p.met, p.sm, p.gi);
                Apply(steel, p.steelBc, p.em * 0.85f, p.met * 0.94f, p.sm * 0.90f, p.gi);
                L(p.name + " brushed=" + p.brushedBc + " em=" + p.em + " met=" + p.met + " sm=" + p.sm);
                Shot("steel_425_" + p.name + "_back", BACK_POS, BACK_LOOK, false);
                Shot("steel_425_" + p.name + "_front", FRONT_POS, FRONT_LOOK, false);
                if (p.name == "D_em010") Shot("steel_425_" + p.name + "_game", BACK_POS, BACK_LOOK, true);
            }
            Apply(brushed, oBc, oEm, oMet, oSm, oGi);
            Apply(steel, sBc, sEm, sMet, sSm, sGi);
            L("RESTORED");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply425] done");
    }
}
