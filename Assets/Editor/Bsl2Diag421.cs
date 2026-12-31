using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag421
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag421.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string F(float v) { return v.ToString("F3"); }
    static string Col(Color c) { return "(" + F(c.r) + "," + F(c.g) + "," + F(c.b) + ")"; }

    static void MatDump(Material m, string tag)
    {
        if (m == null) { L(tag + " null"); return; }
        string p = AssetDatabase.GetAssetPath(m);
        L(tag + " name=" + m.name + " id=" + m.GetInstanceID() + " path=" + (p == "" ? "inMemory" : p)
          + " shader=" + m.shader.name);
        foreach (string pn in new[] { "_BaseColor", "_EmissionColor", "_Color" })
            if (m.HasProperty(pn)) L("    " + pn + "=" + Col(m.GetColor(pn)));
        foreach (string pn in new[] { "_Metallic", "_Smoothness", "_Glossiness", "_BaseScale", "_TriSharpness", "_NormalScale", "_Occlusion", "_GIWeight", "_SmoothnessVar" })
            if (m.HasProperty(pn)) L("    " + pn + "=" + F(m.GetFloat(pn)));
        foreach (string pn in new[] { "_BaseMap", "_MainTex", "_SmoothnessMap", "_NormalMap" })
            if (m.HasProperty(pn)) { var t = m.GetTexture(pn); L("    " + pn + "=" + (t == null ? "none" : t.name)); }
        L("    keywords=[" + string.Join(",", m.shaderKeywords) + "]");
    }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag421Cam");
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

    [MenuItem("Tools/Art/BSL2/421 Shelf Steel Diagnostic")]
    static void Run()
    {
        sb.Length = 0;
        L("== 421 " + DateTime.Now.ToString("s"));
        try
        {
            var shelf = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandShelf");
            if (shelf == null) { L("MISSING shelf"); return; }
            var r = shelf.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            L("SHELF lm=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F4")
              + " probe=" + r.lightProbeUsage);
            for (int i = 0; i < mats.Length; i++)
            {
                var tr = shelf.GetComponent<MeshFilter>().sharedMesh.GetTriangles(i);
                if (tr.Length == 0) continue;
                L("--- SUB" + i + " tris=" + tr.Length / 3);
                MatDump(mats[i], "  ");
            }
            L("");
            L("== REFERENCE MATERIALS");
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var rr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var ms = rr.sharedMaterials;
                    foreach (var mm in ms)
                        if (mm != null && (mm.name.StartsWith("stainless_steel") || mm.name.StartsWith("M_ShelfPost") || mm.name.StartsWith("M_Mic_Final")))
                        {
                            string key = mm.name + "@" + mm.GetInstanceID();
                            if (!seen.Contains(key)) { seen.Add(key); MatDump(mm, "[REF " + rr.name + "] "); }
                        }
                }

            L("");
            L("== REFLECTION PROBES");
            foreach (var rp in UnityEngine.Object.FindObjectsOfType<ReflectionProbe>(true))
            {
                L("  " + rp.name + " mode=" + rp.mode + " intensity=" + F(rp.intensity) + " size=" + rp.size.ToString("F2")
                  + " cubemap=" + (rp.customBakedTexture != null ? rp.customBakedTexture.name : "none")
                  + " timeSlicing=" + rp.timeSlicingMode + " refresh=" + rp.refreshMode);
            }
            L("== ENV / LIGHTING");
            L("  envMode=" + RenderSettings.reflectionIntensity + " sky=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none")
              + " ambientMode=" + RenderSettings.ambientMode + " ambientIntensity=" + F(RenderSettings.ambientIntensity));
            var vol = UnityEngine.Object.FindObjectOfType<Volume>();
            while (vol != null) { L("  VOL " + vol.name + " weight=" + F(vol.weight)); break; }

            // 无橙色选中框近景（环绕 4 视角）
            Selection.activeObject = null;
            Shot("shelf_421_scene", new Vector3(-4.8f, 1.55f, 2.6f), new Vector3(-1.6f, 1.35f, 0.0f), false);
            Shot("shelf_421_game", new Vector3(-4.8f, 1.55f, 2.6f), new Vector3(-1.6f, 1.35f, 0.0f), true);
            Shot("shelf_421_viewA", new Vector3(-1.6f, 1.55f, 3.2f), new Vector3(-1.6f, 1.35f, 0.0f), false);
            Shot("shelf_421_viewB", new Vector3(-1.6f, 1.55f, -3.2f), new Vector3(-1.6f, 1.35f, 0.0f), false);
            Shot("shelf_421_viewC", new Vector3(2.2f, 1.55f, 0.0f), new Vector3(-1.6f, 1.35f, 0.0f), false);
            Shot("shelf_421_viewD", new Vector3(-5.4f, 1.55f, 0.0f), new Vector3(-1.6f, 1.35f, 0.0f), false);
            L("SHOTS OK");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag421] done");
    }
    static readonly System.Collections.Generic.HashSet<string> seen = new System.Collections.Generic.HashSet<string>();
}
