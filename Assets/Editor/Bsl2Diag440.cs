using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag440
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag440.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post, float fov = 50f)
    {
        var go = new GameObject("Diag440Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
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

    [MenuItem("Tools/Art/BSL2/440 Bench Color And Brightness A-B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 440 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            var bench = mats[6];
            int[] railSubs = { 0, 1, 5, 9 };
            var origEm = new Color[mats.Length];
            var origGi = new float[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (mats[i].HasProperty("_EmissionColor")) origEm[i] = mats[i].GetColor("_EmissionColor");
                if (mats[i].HasProperty("_GIWeight")) origGi[i] = mats[i].GetFloat("_GIWeight");
            }
            Selection.activeObject = null;

            var pMain = new Vector3(-1.75f, 1.62f, 6.75f);
            var lMain = new Vector3(-1.75f, 1.42f, -1.0f);
            var pWide = new Vector3(-4.8f, 1.55f, 2.6f);
            var lWide = new Vector3(-1.6f, 1.35f, 0.0f);
            var pRail = new Vector3(-4.05f, 1.62f, 1.15f);
            var lRail = new Vector3(-1.10f, 1.38f, 0.0f);

            // A: 当前（无光图）
            L("A lm=" + r.lightmapIndex + " em=" + bench.GetColor("_EmissionColor"));
            Shot("col_440_A_main", pMain, lMain, false, 50f);
            Shot("col_440_A_wide", pWide, lWide, false, 50f);
            Shot("col_440_A_rail", pRail, lRail, false, 50f);

            // B: 恢复原光图 + 原自发光
            r.lightmapIndex = 3;
            r.lightmapScaleOffset = new Vector4(0.6350f, 0.6350f, -0.0036f, -0.0036f);
            bench.SetColor("_EmissionColor", new Color(0.127f, 0.137f, 0.141f, 1f));
            L("B lm=" + r.lightmapIndex + " em=" + bench.GetColor("_EmissionColor"));
            Shot("col_440_B_main", pMain, lMain, false, 50f);
            Shot("col_440_B_wide", pWide, lWide, false, 50f);
            Shot("col_440_B_rail", pRail, lRail, false, 50f);
            Shot("col_440_B_main_game", pMain, lMain, true, 50f);

            // C: 恢复光图 + 仅轨道/层板相关材质 GIWeight=0 并用自发光补偿
            foreach (int i in railSubs)
            {
                if (mats[i] == null) continue;
                if (mats[i].HasProperty("_GIWeight")) mats[i].SetFloat("_GIWeight", 0f);
                if (mats[i].HasProperty("_EmissionColor"))
                    mats[i].SetColor("_EmissionColor", new Color(0.20f, 0.205f, 0.21f, 1f));
            }
            L("C railSubs GIWeight=0 em=0.20");
            Shot("col_440_C_main", pMain, lMain, false, 50f);
            Shot("col_440_C_wide", pWide, lWide, false, 50f);
            Shot("col_440_C_rail", pRail, lRail, false, 50f);

            // 恢复为 B 状态（bench_resin 原自发光 + 其余材质回原值；暂不保存，等选定）
            foreach (int i in railSubs)
            {
                if (mats[i] == null) continue;
                if (mats[i].HasProperty("_GIWeight")) mats[i].SetFloat("_GIWeight", origGi[i]);
                if (mats[i].HasProperty("_EmissionColor")) mats[i].SetColor("_EmissionColor", origEm[i]);
            }
            L("TEMP STATE B (not saved)");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag440] done");
    }
}
