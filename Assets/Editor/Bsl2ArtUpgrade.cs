using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

public static class Bsl2ArtUpgrade
{
    const string LOG = "Temp/bsl2_art_log.txt";
    const string TEXDIR = "Assets/Scene/Test/Textures/BSL2_PBR/";
    static StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }

    static string TexName(Texture t) { return t == null ? "(null)" : t.name + "(" + t.width + "x" + t.height + ")"; }

    [MenuItem("Tools/Art/BSL2/0 Dump Material UV Info")]
    public static void DumpInfo()
    {
        sb.Length = 0;
        var root = GameObject.Find("Lab_BSL2_Model");
        if (root == null) { L("root not found"); Flush(); return; }
        var rends = root.GetComponentsInChildren<MeshRenderer>(false);
        L("active mesh renderers: " + rends.Length);
        var matUse = new Dictionary<string, List<string>>();
        foreach (var r in rends)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            string matNames = "";
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                string mn = mat == null ? "(null)" : mat.name;
                if (i > 0) matNames += ",";
                matNames += mn;
                if (mat != null)
                {
                    if (!matUse.ContainsKey(mn)) matUse[mn] = new List<string>();
                    if (!matUse[mn].Contains(r.name)) matUse[mn].Add(r.name);
                }
            }
            L("OBJ " + r.name + " | mats=[" + matNames + "]");
        }
        L("--- MATERIAL SUMMARY (" + matUse.Count + ") ---");
        foreach (var kv in matUse)
        {
            var mat = FindSceneMaterial(kv.Key);
            if (mat == null) { L(kv.Key + " | not found | objs=" + kv.Value.Count); continue; }
            Color bc = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            float sm = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : -1f;
            float mt = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : -1f;
            var bmap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            Color em = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
            L(string.Format("MAT {0} | shader={1} | bc=({2:F3},{3:F3},{4:F3}) | smooth={5:F2} metal={6:F2} | base={7} | objs={8} [{9}]",
                kv.Key, mat.shader ? mat.shader.name : "?", bc.r, bc.g, bc.b, sm, mt, TexName(bmap), kv.Value.Count, string.Join(",", kv.Value.ToArray())));
        }
        Flush();
        Debug.Log("Bsl2ArtUpgrade dump written " + LOG);
    }

    static Material FindSceneMaterial(string name)
    {
        var root = GameObject.Find("Lab_BSL2_Model");
        if (root == null) return null;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name == name) return m;
        return null;
    }

    // ------------------------------------------------------------------ textures
    [MenuItem("Tools/Art/BSL2/1 Setup PBR Texture Import Settings")]
    public static void SetupTextures()
    {
        sb.Length = 0;
        AssetDatabase.Refresh();
        string[] files = Directory.GetFiles(TEXDIR, "T_*.png");
        foreach (var f in files)
        {
            string path = f.Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { L("no importer: " + path); continue; }
            bool isNormal = name.EndsWith("_Normal");
            bool isBase = name.EndsWith("_Base");
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = isBase;
            imp.alphaSource = TextureImporterAlphaSource.None;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
            L("imported " + name + " normal=" + isNormal + " sRGB=" + isBase);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Flush();
        Debug.Log("Bsl2ArtUpgrade textures configured");
    }

    static Texture2D T(string file)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXDIR + file);
        if (t == null) Debug.LogError("Bsl2ArtUpgrade missing texture " + file);
        return t;
    }

    static void ApplyTri(Material m, string set, Color color, float tilesPerMeter, float normalScale, float metallic, float smoothness, float smoothVar, float sharp = 8f)
    {
        var sh = Shader.Find("BSL2/TriplanarLit");
        if (sh == null) { L("SHADER NOT FOUND BSL2/TriplanarLit"); return; }
        m.shader = sh;
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", T(set + "_Base.png"));
        m.SetTexture("_NormalMap", T(set + "_Normal.png"));
        m.SetTexture("_SmoothnessMap", T(set + "_Smooth.png"));
        m.SetFloat("_BaseScale", tilesPerMeter);
        m.SetFloat("_NormalScale", normalScale);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_SmoothnessVar", smoothVar);
        m.SetFloat("_Occlusion", 1f);
        m.SetFloat("_TriSharpness", sharp);
        m.renderQueue = 2000;
        EditorUtility.SetDirty(m);
    }

    static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }
    static Color S(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f).linear; }

    [MenuItem("Tools/Art/BSL2/2 Apply PBR Art Pass v1")]
    public static void ApplyArtPassV1()
    {
        sb.Length = 0;
        var root = GameObject.Find("Lab_BSL2_Model");
        if (root == null) { L("root not found"); Flush(); return; }
        var done = new HashSet<Material>();
        int changed = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || done.Contains(m)) continue;
                done.Add(m);
                string n = m.name;
                bool hit = true;
                if (n.StartsWith("wall_panel__")) ApplyTri(m, "T_WallPaint", Color.white, 1f / 1.5f, 0.75f, 0f, 0.20f, 0.6f, 8f);
                else if (n.StartsWith("ceiling__")) ApplyTri(m, "T_CeilingTile", Color.white, 1f / 0.6f, 0.90f, 0f, 0.06f, 0.5f, 8f);
                else if (n.StartsWith("tbar__")) ApplyTri(m, "T_Paint", C(0.82f, 0.83f, 0.80f), 0.8f, 0.45f, 0.45f, 0.32f, 0.5f, 8f);
                else if (n.StartsWith("floor_vinyl_lab")) ApplyTri(m, "T_VinylFloor", C(1.00f, 1.00f, 1.00f), 0.5f, 0.65f, 0f, 0.42f, 0.8f, 8f);
                else if (n.StartsWith("floor_vinyl_ante")) ApplyTri(m, "T_VinylFloor", C(1.03f, 1.02f, 0.99f), 0.5f, 0.65f, 0f, 0.42f, 0.8f, 8f);
                else if (n.StartsWith("floor_corridor")) ApplyTri(m, "T_VinylFloor", C(0.78f, 0.80f, 0.84f), 0.5f, 0.65f, 0f, 0.38f, 0.8f, 8f);
                else if (n.StartsWith("bench_resin__")) ApplyTri(m, "T_SolidSurface", Color.white, 1.0f, 0.50f, 0f, 0.38f, 0.7f, 8f);
                else if (n.StartsWith("stainless_steel__")) ApplyTri(m, "T_BrushedSteel", C(0.98f, 0.99f, 1.00f), 2.0f, 0.55f, 0.82f, 0.60f, 0.7f, 8f);
                else if (n.StartsWith("steel_brushed__")) ApplyTri(m, "T_BrushedSteel", C(0.66f, 0.68f, 0.69f), 2.0f, 0.50f, 0.85f, 0.55f, 0.7f, 8f);
                else if (n.StartsWith("steel__")) ApplyTri(m, "T_BrushedSteel", C(0.45f, 0.47f, 0.48f), 2.0f, 0.50f, 0.80f, 0.48f, 0.7f, 8f);
                else if (n.StartsWith("cab_white__")) ApplyTri(m, "T_Paint", C(0.86f, 0.86f, 0.83f), 1.0f, 0.50f, 0f, 0.30f, 0.5f, 8f);
                else if (n.StartsWith("door_leaf__")) ApplyTri(m, "T_Paint", C(0.50f, 0.59f, 0.62f), 1.0f, 0.50f, 0f, 0.34f, 0.5f, 8f);
                else if (n.StartsWith("plinth__")) ApplyTri(m, "T_Paint", C(0.10f, 0.125f, 0.155f), 1.0f, 0.45f, 0f, 0.30f, 0.5f, 8f);
                else hit = false;
                if (hit) { changed++; L("UPGRADED " + n); }
            }
        }
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        bool ok = EditorSceneManager.SaveScene(scene);
        L("changed materials=" + changed + " saved=" + ok);
        Flush();
        Debug.Log("Bsl2ArtUpgrade applied " + changed + " materials, saved=" + ok);
    }

    [MenuItem("Tools/Art/BSL2/3 Disable Legacy Ambient Emission (All Materials)")]
    public static void DisableLegacyEmission()
    {
        sb.Length = 0;
        var root = GameObject.Find("Lab_BSL2_Model");
        if (root == null) { L("root not found"); Flush(); return; }
        var done = new HashSet<Material>();
        int changed = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || done.Contains(m)) continue;
                done.Add(m);
                if (!m.HasProperty("_EmissionColor")) continue;
                if (!m.IsKeywordEnabled("_EMISSION")) continue;
                if (m.name.StartsWith("led_panel") || m.name.StartsWith("led_") || m.name.StartsWith("lamp_") || m.name.StartsWith("screen") || m.name.StartsWith("ui_") || m.name.StartsWith("display_") || m.name.StartsWith("status_") || m.name.StartsWith("exit_green"))
                {
                    L("KEEP EMISSIVE " + m.name);
                    continue;
                }
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(m);
                changed++;
                L("EMISSION OFF " + m.name);
            }
        }
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        bool ok = EditorSceneManager.SaveScene(scene);
        L("emission disabled on " + changed + " materials, saved=" + ok);
        Flush();
        Debug.Log("Bsl2ArtUpgrade emission off: " + changed + " saved=" + ok);
    }

    [MenuItem("Tools/Art/BSL2/4 Apply Triplanar Paint To Housing Materials")]
    public static void ApplyHousing()
    {
        sb.Length = 0;
        var root = GameObject.Find("Lab_BSL2_Model");
        if (root == null) { L("root not found"); Flush(); return; }
        var done = new HashSet<Material>();
        int changed = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || done.Contains(m)) continue;
                done.Add(m);
                string n = m.name;
                if (!n.StartsWith("housing_")) continue;
                if (m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") continue;
                Color oc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                float k = 0.90f / 0.945f;
                Color c = new Color(Mathf.Min(1f, oc.r * k), Mathf.Min(1f, oc.g * k), Mathf.Min(1f, oc.b * k), 1f);
                float smooth = n.StartsWith("housing_dark") ? 0.42f : 0.34f;
                ApplyTri(m, "T_Paint", c, 1.0f, 0.35f, 0f, smooth, 0.5f, 8f);
                changed++;
                L("HOUSING -> T_Paint " + n + " orig=(" + oc.r.ToString("F3") + "," + oc.g.ToString("F3") + "," + oc.b.ToString("F3") + ")");
            }
        }
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        bool ok = EditorSceneManager.SaveScene(scene);
        L("housing changed=" + changed + " saved=" + ok);
        Flush();
        Debug.Log("Bsl2ArtUpgrade housing " + changed + " saved=" + ok);
    }
}
