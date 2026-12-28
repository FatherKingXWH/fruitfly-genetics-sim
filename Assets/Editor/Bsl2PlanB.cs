using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 方案 B（隔离副本）：用原包 GLB 自带的 2K Cycles 光图（emissive 通道）重建材质，走 unlit/emissive 主导显示
// 只在 Assets/Scene/Test/Lab_BSL2_PlanB.unity + Assets/Scene/Test/PlanB/ 内操作，不改 Lab_BSL2 原场景
public static class Bsl2PlanB
{
    const string SCENE = "Assets/Scene/Test/Lab_BSL2_PlanB.unity";
    const string DIR = "Assets/Scene/Test/PlanB/";
    const string TEX = DIR + "Textures/";
    const string MATDIR = DIR + "Materials/";
    const string TSV = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/planb_materials.tsv";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_planb_log.txt";

    class Row
    {
        public float[] bf = new float[4]; public float[] ef = new float[3];
        public float strength = 1f; public string baseTex = "-", emisTex = "-", alpha = "OPAQUE";
    }

    static void SetupTexImport()
    {
        foreach (var f in Directory.GetFiles(TEX, "*.png"))
        {
            string p = f.Replace('\\', '/');
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Art/PlanB/1 Build PlanB Scene (Original 2K LM Unlit)")]
    public static void Build()
    {
        var sb = new StringBuilder();
        try
        {
            Directory.CreateDirectory(MATDIR);
            AssetDatabase.Refresh();
            SetupTexImport();

            var rows = new Dictionary<string, Row>();
            foreach (var ln in File.ReadAllLines(TSV, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(ln)) continue;
                var c = ln.Split('\t');
                if (c.Length < 12) continue;
                var r = new Row();
                for (int i = 0; i < 4; i++) r.bf[i] = float.Parse(c[1 + i], CultureInfo.InvariantCulture);
                for (int i = 0; i < 3; i++) r.ef[i] = float.Parse(c[5 + i], CultureInfo.InvariantCulture);
                r.strength = float.Parse(c[8], CultureInfo.InvariantCulture);
                r.baseTex = c[9]; r.emisTex = c[10]; r.alpha = c[11];
                rows[c[0]] = r;
            }
            sb.AppendLine("glb material rows=" + rows.Count);

            var scene = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);

            var shLM = Shader.Find("BSL2/PlanBLightmap");
            var shFlat = Shader.Find("BSL2/PlanBFlat");
            var shGlass = Shader.Find("BSL2/PlanBGlass");
            if (shLM == null || shFlat == null || shGlass == null) { sb.AppendLine("SHADER MISSING LM=" + (shLM != null) + " Flat=" + (shFlat != null) + " Glass=" + (shGlass != null)); Flush(sb); return; }

            Texture2D Tex(string n)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX + n + ".png");
                if (t == null) sb.AppendLine("MISSING TEX " + n);
                return t;
            }

            var cache = new Dictionary<string, Material>();
            int nLM = 0, nFlat = 0, nGlass = 0, nMiss = 0;
            var rends = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            foreach (var r in rends)
            {
                if (r == null) continue;
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    var m = src[i];
                    if (m == null) { dst[i] = null; continue; }
                    if (cache.TryGetValue(m.name, out var pm)) { dst[i] = pm; continue; }

                    string gn = m.name;
                    if (gn.EndsWith("_Baked")) gn = gn.Substring(0, gn.Length - 6);
                    Row row = null; rows.TryGetValue(gn, out row);

                    Material nm;
                    if (row != null && row.baseTex.StartsWith("LM_") && row.emisTex.StartsWith("LM_"))
                    {
                        nm = new Material(shLM);
                        nm.SetTexture("_MainTex", Tex(row.baseTex));
                        nm.SetColor("_BaseColor", Color.white);
                        nm.SetFloat("_Gain", Mathf.Clamp(row.bf[0] + row.ef[0], 0.8f, 1.6f));
                        nLM++;
                    }
                    else if (row != null && (row.baseTex == "glass_tint" || row.emisTex == "glass_sheen"))
                    {
                        nm = new Material(shGlass);
                        nm.SetTexture("_Tint", Tex("glass_tint"));
                        nm.SetTexture("_Sheen", Tex("glass_sheen"));
                        nm.SetColor("_BaseColor", new Color(row.bf[0], row.bf[1], row.bf[2], Mathf.Max(0.2f, row.bf[3])));
                        nm.SetColor("_Emis", new Color(row.ef[0], row.ef[1], row.ef[2], 1f));
                        nm.renderQueue = 3000;
                        nGlass++;
                    }
                    else
                    {
                        nm = new Material(shFlat);
                        Color col;
                        if (row != null)
                        {
                            float k = 0.55f * row.strength * 0.0f + 1f;
                            col = new Color(
                                Mathf.Clamp01(row.bf[0] * 0.55f + row.ef[0] * row.strength * 0.75f),
                                Mathf.Clamp01(row.bf[1] * 0.55f + row.ef[1] * row.strength * 0.75f),
                                Mathf.Clamp01(row.bf[2] * 0.55f + row.ef[2] * row.strength * 0.75f), 1f);
                        }
                        else { col = new Color(0.5f, 0.5f, 0.5f, 1f); nMiss++; sb.AppendLine("NO ROW: " + m.name); }
                        nm.SetColor("_Color", col);
                        nFlat++;
                    }
                    nm.name = "PlanB_" + m.name;
                    string path = MATDIR + "PlanB_" + m.name.Replace('/', '_') + ".mat";
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(nm, path);
                    cache[m.name] = nm;
                    dst[i] = nm;
                }
                r.sharedMaterials = dst;
            }
            sb.AppendLine("materials replaced: LM=" + nLM + " flat=" + nFlat + " glass=" + nGlass + " missingRows=" + nMiss + " unique=" + cache.Count);

            // 关闭后处理 Volume 与运行时守卫（PlanB 是 unlit 原版光图，不应再叠加 v1 调色/重建 Volume）
            foreach (var v in UnityEngine.Object.FindObjectsOfType<UnityEngine.Rendering.Volume>(true))
            {
                v.gameObject.SetActive(false);
                sb.AppendLine("disabled volume: " + v.name);
            }
            foreach (var g in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true))
            {
                if (g == null) continue;
                if (g.GetType().Name == "LabStartupGuard") { g.enabled = false; sb.AppendLine("disabled LabStartupGuard on " + g.name); }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            bool ok = EditorSceneManager.SaveScene(scene);
            sb.AppendLine("scene saved=" + ok);
        }
        catch (Exception e) { sb.AppendLine("ERROR " + e); }
        Flush(sb);
    }

    [MenuItem("Tools/Art/PlanB/0 Open Current Lab_BSL2 (back)")]
    public static void OpenCurrent()
    {
        EditorSceneManager.OpenScene("Assets/Scene/Test/Lab_BSL2.unity", OpenSceneMode.Single);
    }

    static void Flush(StringBuilder sb) { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }
}
