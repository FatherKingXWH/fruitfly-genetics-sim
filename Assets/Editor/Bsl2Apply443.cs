using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply443
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply443.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post, float fov = 50f)
    {
        var go = new GameObject("Diag443Cam");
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

    [MenuItem("Tools/Art/BSL2/443 Restore Original Bench Color And Brightness")]
    static void Run()
    {
        sb.Length = 0;
        L("== 443 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            L("BEFORE lm=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F4")
              + " probe=" + r.lightProbeUsage + " bench_em=" + mats[6].GetColor("_EmissionColor"));

            // 恢复原烘焙光图（LM3）与原台面自发光，恢复原来的青灰绿台面与整体敞亮感
            r.lightmapIndex = 3;
            r.lightmapScaleOffset = new Vector4(0.6350f, 0.6350f, -0.0036f, -0.0036f);
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            mats[6].SetColor("_EmissionColor", new Color(0.127f, 0.137f, 0.141f, 1f));
            if (mats[6].HasProperty("_EmissionColor")) mats[6].EnableKeyword("_EMISSION");

            L("AFTER lm=" + r.lightmapIndex + " so=" + r.lightmapScaleOffset.ToString("F4")
              + " probe=" + r.lightProbeUsage + " bench_em=" + mats[6].GetColor("_EmissionColor"));
            L("STEEL SUB5 bc=" + mats[5].GetColor("_BaseColor") + " met=" + mats[5].GetFloat("_Metallic")
              + " sm=" + mats[5].GetFloat("_Smoothness") + " em=" + mats[5].GetColor("_EmissionColor"));

            Selection.activeObject = null;
            Shot("bench_443_final_main", new Vector3(-4.8f, 1.55f, 2.6f), new Vector3(-1.6f, 1.35f, 0.0f), false);
            Shot("bench_443_final_main_game", new Vector3(-4.8f, 1.55f, 2.6f), new Vector3(-1.6f, 1.35f, 0.0f), true);
            Shot("bench_443_final_rail", new Vector3(-4.05f, 1.62f, 1.15f), new Vector3(-1.10f, 1.38f, 0.0f), false);

            EditorUtility.SetDirty(go);
            bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            L("SAVED=" + saved);
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply443] done");
    }
}
