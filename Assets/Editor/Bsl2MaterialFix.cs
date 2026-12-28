using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 材质修正（③不锈钢条纹 / ④椅子坐垫 / ⑤暗屏与挂钟发黑）：
// 只改材质参数与贴图引用，不动模型/光图/灯光/后处理。
// 40 Setup Fix Textures Import：T_CushionPU 新增 + T_BrushedSteel v2 的导入设置
// 41 Apply Material Fix Pass：应用全部材质改动并保存场景
public static class Bsl2MaterialFix
{
    const string TEXDIR = "Assets/Scene/Test/Textures/BSL2_PBR/";
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_materialfix_log.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); sb.Length = 0; }

    static Texture2D T(string file)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXDIR + file);
        if (t == null) sb.AppendLine("  MISSING TEX " + file);
        return t;
    }

    [MenuItem("Tools/Art/BSL2/40 Setup Fix Textures Import")]
    public static void SetupImport()
    {
        try
        {
            AssetDatabase.Refresh();
            string[] names = { "T_CushionPU_Base", "T_CushionPU_Normal", "T_CushionPU_Smooth",
                               "T_BrushedSteel_Base", "T_BrushedSteel_Normal", "T_BrushedSteel_Smooth",
                               "T_SatinSteel_Base", "T_SatinSteel_Normal", "T_SatinSteel_Smooth" };
            foreach (var name in names)
            {
                string path = TEXDIR + name + ".png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) { sb.AppendLine("no importer " + path); continue; }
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
                sb.AppendLine("imported " + name + " normal=" + isNormal + " sRGB=" + isBase);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        catch (Exception e) { sb.AppendLine("ERROR " + e); }
        Flush();
    }

    static void ApplyTri(Material m, string set, Color color, float tiles, float nscale, float metallic, float smooth, float svar, float sharp = 8f)
    {
        var sh = Shader.Find("BSL2/TriplanarLit");
        if (sh == null) { sb.AppendLine("  SHADER MISSING"); return; }
        m.shader = sh;
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", T(set + "_Base.png"));
        m.SetTexture("_NormalMap", T(set + "_Normal.png"));
        m.SetTexture("_SmoothnessMap", T(set + "_Smooth.png"));
        m.SetFloat("_BaseScale", tiles);
        m.SetFloat("_NormalScale", nscale);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_SmoothnessVar", svar);
        m.SetFloat("_Occlusion", 1f);
        m.SetFloat("_TriSharpness", sharp);
        m.renderQueue = 2000;
        EditorUtility.SetDirty(m);
    }

    static void Emit(Material m, Color e)
    {
        m.SetColor("_EmissionColor", e);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
    }

    [MenuItem("Tools/Art/BSL2/41 Apply Material Fix Pass")]
    public static void Apply()
    {
        try
        {
            var mats = new Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (r == null) continue;
                // 跳过 Colliders 用的材质
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || mats.ContainsKey(m.name)) continue;
                    mats[m.name] = m;
                }
            }
            sb.AppendLine("materials in scene=" + mats.Count);

            // ---- ③ 不锈钢：细淡拉丝 ----
            foreach (var kv in mats)
            {
                string n = kv.Key; var m = kv.Value;
                Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                if (n.StartsWith("stainless_steel__")) { ApplyTri(m, "T_SatinSteel", c, 2.0f, 0.08f, 0.35f, 0.68f, 0.20f); sb.AppendLine("STEEL  " + n); }
                else if (n.StartsWith("steel_brushed__")) { ApplyTri(m, "T_SatinSteel", new Color(0.82f, 0.83f, 0.85f, 1f), 2.0f, 0.08f, 0.35f, 0.66f, 0.20f); sb.AppendLine("STEELB " + n); }
                else if (n.StartsWith("steel__")) { ApplyTri(m, "T_SatinSteel", new Color(0.62f, 0.63f, 0.65f, 1f), 2.0f, 0.08f, 0.38f, 0.60f, 0.20f); sb.AppendLine("STEEL  " + n); }
            }

            // ---- ④ 坐垫：PU 仿皮 ----
            foreach (var kv in mats)
            {
                string n = kv.Key; var m = kv.Value;
                if (!n.StartsWith("seat_grey__")) continue;
                ApplyTri(m, "T_CushionPU", Color.white, 8.0f, 0.55f, 0f, 0.30f, 0.5f);
                sb.AppendLine("CUSHION " + n);
            }

            // ---- ⑤ 暗屏 / 告示板 / 挂钟 ----
            foreach (var kv in mats)
            {
                string n = kv.Key; var m = kv.Value;
                if (n == "screen_Baked" && m.HasProperty("_BaseColor"))
                {
                    m.SetColor("_BaseColor", new Color(0.10f, 0.13f, 0.16f, 1f));
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.82f);
                    Emit(m, new Color(0.085f, 0.105f, 0.125f, 1f));
                    sb.AppendLine("SCREEN " + n + " -> base(0.10,0.13,0.16) emis(0.085,0.105,0.125)");
                }
                else if (n == "sign_white__R_Fit_Baked")
                {
                    Color b = m.GetColor("_BaseColor");
                    Emit(m, new Color(b.r * 0.33f, b.g * 0.33f, b.b * 0.33f, 1f));
                    sb.AppendLine("SIGNWHITE " + n + " emis=" + (b * 0.33f));
                }
                else if (n == "grade_blue__R_Fit_Baked")
                {
                    Color b = m.GetColor("_BaseColor");
                    Emit(m, new Color(b.r * 0.45f, b.g * 0.45f, b.b * 0.45f, 1f));
                    sb.AppendLine("GRADEBLUE " + n + " emis=" + (b * 0.45f));
                }
                else if (n == "housing_dark__R_Fit_Baked" && m.HasProperty("_BaseColor"))
                {
                    // 挂钟表体/暗色五金（TRI T_Paint）：base 0.032 太黑，抬到可读的炭灰
                    m.SetColor("_BaseColor", new Color(0.42f, 0.43f, 0.45f, 1f));
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.36f);
                    if (m.HasProperty("_NormalScale")) m.SetFloat("_NormalScale", 0.30f);
                    EditorUtility.SetDirty(m);
                    sb.AppendLine("HOUSINGDARK " + n + " -> base(0.42,0.43,0.45) smooth 0.36");
                }
            }

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            bool ok = EditorSceneManager.SaveScene(scene);
            sb.AppendLine("scene saved=" + ok);
        }
        catch (Exception e) { sb.AppendLine("ERROR " + e); }
        Flush();
    }
}
