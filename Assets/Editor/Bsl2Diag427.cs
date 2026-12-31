using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag427
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag427.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name)
    {
        var go = new GameObject("Diag427Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
        cam.transform.position = new Vector3(-4.05f, 1.62f, 1.15f);
        cam.transform.LookAt(new Vector3(-1.10f, 1.38f, 0.0f));
        var ucd = go.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = false;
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

    [MenuItem("Tools/Art/BSL2/427 Shelf Seam A-B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 427 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            int lm0 = r.lightmapIndex;
            var so0 = r.lightmapScaleOffset;
            L("lm=" + lm0 + " so=" + so0.ToString("F4") + " probe=" + r.lightProbeUsage);

            // 贴图信息
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || seen.Contains(m.GetInstanceID())) continue;
                seen.Add(m.GetInstanceID());
                L("MAT SUB" + i + " " + m.name + " sh=" + m.shader.name
                  + " bc=" + m.GetColor("_BaseColor") + " met=" + m.GetFloat("_Metallic") + " sm=" + m.GetFloat("_Smoothness")
                  + " baseScale=" + (m.HasProperty("_BaseScale") ? m.GetFloat("_BaseScale").ToString("F3") : "-")
                  + " normalScale=" + (m.HasProperty("_NormalScale") ? m.GetFloat("_NormalScale").ToString("F3") : "-")
                  + " giWeight=" + (m.HasProperty("_GIWeight") ? m.GetFloat("_GIWeight").ToString("F3") : "-"));
                foreach (var pn in new[] { "_BaseMap", "_MainTex", "_NormalMap", "_SmoothnessMap" })
                    if (m.HasProperty(pn))
                    {
                        var t = m.GetTexture(pn);
                        if (t != null && !seen.Contains(t.GetInstanceID()))
                        {
                            seen.Add(t.GetInstanceID());
                            L("  TEX " + pn + "=" + t.name + " " + t.width + "x" + t.height
                              + " filter=" + t.filterMode + " wrap=" + t.wrapMode
                              + " aniso=" + t.anisoLevel + " path=" + AssetDatabase.GetAssetPath(t));
                        }
                    }
            }

            // 光图信息
            var ldata = LightmapSettings.lightmaps;
            L("lightmapCount=" + ldata.Length);
            for (int i = 0; i < ldata.Length; i++)
                if (ldata[i].lightmapColor != null)
                    L("  LM" + i + " " + ldata[i].lightmapColor.name + " " + ldata[i].lightmapColor.width + "x" + ldata[i].lightmapColor.height
                      + " filter=" + ldata[i].lightmapColor.filterMode);

            Selection.activeObject = null;
            Shot("seam_427_A_orig");

            // B: 关光图
            r.lightmapIndex = -1;
            Shot("seam_427_B_no_lightmap");
            r.lightmapIndex = lm0;
            r.lightmapScaleOffset = so0;

            // C: 关基础贴图（_BaseMap = null），保留光图
            var savedMaps = new Texture[mats.Length];
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].HasProperty("_BaseMap"))
                {
                    savedMaps[i] = mats[i].GetTexture("_BaseMap");
                    mats[i].SetTexture("_BaseMap", null);
                }
            Shot("seam_427_C_no_basemap");
            for (int i = 0; i < mats.Length; i++)
                if (savedMaps[i] != null && mats[i] != null && mats[i].HasProperty("_BaseMap"))
                    mats[i].SetTexture("_BaseMap", savedMaps[i]);

            // D: 关光图 + 关基础贴图
            r.lightmapIndex = -1;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].HasProperty("_BaseMap")) mats[i].SetTexture("_BaseMap", null);
            Shot("seam_427_D_neither");
            r.lightmapIndex = lm0;
            r.lightmapScaleOffset = so0;
            for (int i = 0; i < mats.Length; i++)
                if (savedMaps[i] != null && mats[i] != null && mats[i].HasProperty("_BaseMap"))
                    mats[i].SetTexture("_BaseMap", savedMaps[i]);

            L("RESTORED");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag427] done");
    }
}
