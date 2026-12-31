using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply429
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply429.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag429Cam");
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

    [MenuItem("Tools/Art/BSL2/429 Shelf Seam Final Apply")]
    static void Run()
    {
        sb.Length = 0;
        L("== 429 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            L("BEFORE lm=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F4")
              + " probe=" + r.lightProbeUsage + " bench_resin_em=" + mats[6].GetColor("_EmissionColor"));

            // 禁用大合并网格的低质量光图 UV2，改用已烘焙光照探针（BlendProbes）
            r.lightmapIndex = -1;
            r.lightmapScaleOffset = new Vector4(1, 1, 0, 0);
            // 台面微补偿（仅 SUB6 bench_resin，避免关光图后台面偏暗）
            mats[6].SetColor("_EmissionColor", new Color(0.025f, 0.025f, 0.025f, 0f));
            if (mats[6].HasProperty("_EmissionColor")) mats[6].EnableKeyword("_EMISSION");

            L("AFTER lm=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F4")
              + " probe=" + r.lightProbeUsage + " bench_resin_em=" + mats[6].GetColor("_EmissionColor"));

            Selection.activeObject = null;
            var p1 = new Vector3(-4.05f, 1.62f, 1.15f);
            var l1 = new Vector3(-1.10f, 1.38f, 0.0f);
            var p2 = new Vector3(-4.8f, 1.55f, 2.6f);
            var l2 = new Vector3(-1.6f, 1.35f, 0.0f);
            Shot("seam_429_final_rail_scene", p1, l1, false);
            Shot("seam_429_final_rail_game", p1, l1, true);
            Shot("seam_429_final_wide_scene", p2, l2, false);
            Shot("seam_429_final_wide_game", p2, l2, true);

            EditorUtility.SetDirty(go);
            bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            L("SAVED=" + saved);
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply429] done");
    }
}
