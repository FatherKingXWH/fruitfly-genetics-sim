using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply430
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply430.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag430Cam");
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

    [MenuItem("Tools/Art/BSL2/430 Bench Resin Emission Restore")]
    static void Run()
    {
        sb.Length = 0;
        L("== 430 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            var bench = mats[6];
            var p2 = new Vector3(-4.8f, 1.55f, 2.6f);
            var l2 = new Vector3(-1.6f, 1.35f, 0.0f);
            var p1 = new Vector3(-4.05f, 1.62f, 1.15f);
            var l1 = new Vector3(-1.10f, 1.38f, 0.0f);
            Selection.activeObject = null;
            L("BEFORE lm=" + r.lightmapIndex + " em=" + bench.GetColor("_EmissionColor"));

            // A: 原烘焙自发光
            bench.SetColor("_EmissionColor", new Color(0.127f, 0.137f, 0.141f, 1f));
            Shot("seam_430_A_orig_em_wide", p2, l2, false);
            Shot("seam_430_A_orig_em_game", p2, l2, true);

            // B: +22% 补偿关光图损失
            bench.SetColor("_EmissionColor", new Color(0.155f, 0.167f, 0.172f, 1f));
            Shot("seam_430_B_comp_wide", p2, l2, false);
            Shot("seam_430_B_comp_game", p2, l2, true);
            Shot("seam_430_B_comp_rail", p1, l1, false);

            L("FINAL em=" + bench.GetColor("_EmissionColor") + " lm=" + r.lightmapIndex);
            EditorUtility.SetDirty(go);
            bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            L("SAVED=" + saved);
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply430] done");
    }
}
