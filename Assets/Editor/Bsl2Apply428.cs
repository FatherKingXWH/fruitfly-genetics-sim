using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply428
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply428.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag428Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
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

    static readonly Vector3 P1 = new Vector3(-4.05f, 1.62f, 1.15f);
    static readonly Vector3 L1 = new Vector3(-1.10f, 1.38f, 0.0f);
    static readonly Vector3 P2 = new Vector3(-4.8f, 1.55f, 2.6f);
    static readonly Vector3 L2 = new Vector3(-1.6f, 1.35f, 0.0f);

    [MenuItem("Tools/Art/BSL2/428 Shelf Lightmap Replacement A-B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 428 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            int lm0 = r.lightmapIndex;
            var so0 = r.lightmapScaleOffset;
            float[] gi0 = new float[mats.Length];
            Color[] em0 = new Color[mats.Length];
            bool[] hasGi = new bool[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                hasGi[i] = mats[i].HasProperty("_GIWeight");
                if (hasGi[i]) gi0[i] = mats[i].GetFloat("_GIWeight");
                if (mats[i].HasProperty("_EmissionColor")) em0[i] = mats[i].GetColor("_EmissionColor");
            }
            Selection.activeObject = null;

            // A: 原状
            Shot("seam_428_A_orig_rail", P1, L1, false);
            Shot("seam_428_A_orig_wide", P2, L2, false);

            // B: 关光图，GIWeight=1
            r.lightmapIndex = -1;
            Shot("seam_428_B_nolm_gi1_rail", P1, L1, false);
            Shot("seam_428_B_nolm_gi1_wide", P2, L2, false);

            // C: 关光图，GIWeight=1.35
            for (int i = 0; i < mats.Length; i++) if (hasGi[i]) mats[i].SetFloat("_GIWeight", gi0[i] * 1.35f);
            Shot("seam_428_C_nolm_gi135_rail", P1, L1, false);
            Shot("seam_428_C_nolm_gi135_wide", P2, L2, false);

            // D: 关光图，GIWeight=1.7，台面+柜体微自发光
            for (int i = 0; i < mats.Length; i++) if (hasGi[i]) mats[i].SetFloat("_GIWeight", gi0[i] * 1.70f);
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].HasProperty("_EmissionColor") && (i == 6 || i == 7))
                    mats[i].SetColor("_EmissionColor", new Color(0.035f, 0.035f, 0.035f, 0f));
            Shot("seam_428_D_nolm_gi170_rail", P1, L1, false);
            Shot("seam_428_D_nolm_gi170_wide", P2, L2, false);
            Shot("seam_428_D_nolm_gi170_game", P2, L2, true);

            // E: 保留光图，仅轨道相关材质 GIWeight=0
            r.lightmapIndex = lm0;
            r.lightmapScaleOffset = so0;
            for (int i = 0; i < mats.Length; i++) if (hasGi[i]) mats[i].SetFloat("_GIWeight", gi0[i]);
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].HasProperty("_EmissionColor")) mats[i].SetColor("_EmissionColor", em0[i]);
            for (int i = 0; i < mats.Length; i++) if (hasGi[i] && (i == 0 || i == 1 || i == 5 || i == 9)) mats[i].SetFloat("_GIWeight", 0f);
            Shot("seam_428_E_lm_gi0_rail", P1, L1, false);

            // 恢复
            for (int i = 0; i < mats.Length; i++) if (hasGi[i]) mats[i].SetFloat("_GIWeight", gi0[i]);
            L("RESTORED lm=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F4"));
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply428] done");
    }
}
