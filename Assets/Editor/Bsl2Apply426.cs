using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply426
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply426.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag426Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 48f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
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

    static void Apply(Material m, Color bc, Color em, float met, float sm, float gi)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", bc);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", em);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
        if (m.HasProperty("_GIWeight")) m.SetFloat("_GIWeight", gi);
        if (em.maxColorComponent > 0f) m.EnableKeyword("_EMISSION");
    }

    [MenuItem("Tools/Art/BSL2/426 Bench Steel Final Apply")]
    static void Run()
    {
        sb.Length = 0;
        L("== 426 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var mats = go.GetComponent<MeshRenderer>().sharedMaterials;
            var brushed = mats[5]; // steel_brushed__R_Furniture_Baked
            var steel = mats[9];   // steel__R_Furniture_Baked
            L("BEFORE brushed=" + brushed.name + " bc=" + brushed.GetColor("_BaseColor") + " em=" + brushed.GetColor("_EmissionColor")
              + " met=" + brushed.GetFloat("_Metallic") + " sm=" + brushed.GetFloat("_Smoothness"));
            L("BEFORE steel=" + steel.name + " bc=" + steel.GetColor("_BaseColor") + " em=" + steel.GetColor("_EmissionColor")
              + " met=" + steel.GetFloat("_Metallic") + " sm=" + steel.GetFloat("_Smoothness"));

            // 定版 E 档：拉丝不锈钢（降金属/光滑消黑条，提反照率+微自发光抬暗面）
            var em = new Color(0.14f, 0.14f, 0.14f, 0f);
            Apply(brushed, new Color(0.82f, 0.84f, 0.86f), em, 0.28f, 0.30f, 1.00f);
            Apply(steel, new Color(0.74f, 0.76f, 0.78f), em * 0.85f, 0.26f, 0.27f, 1.00f);

            L("AFTER brushed bc=" + brushed.GetColor("_BaseColor") + " em=" + brushed.GetColor("_EmissionColor")
              + " met=" + brushed.GetFloat("_Metallic") + " sm=" + brushed.GetFloat("_Smoothness"));
            L("AFTER steel bc=" + steel.GetColor("_BaseColor") + " em=" + steel.GetColor("_EmissionColor")
              + " met=" + steel.GetFloat("_Metallic") + " sm=" + steel.GetFloat("_Smoothness"));

            Selection.activeObject = null;
            var backPos = new Vector3(-1.6f, 1.55f, -3.2f);
            var backLook = new Vector3(-1.6f, 1.35f, 0.0f);
            var frontPos = new Vector3(-4.8f, 1.55f, 2.6f);
            var frontLook = new Vector3(-1.6f, 1.35f, 0.0f);
            Shot("steel_426_final_back_scene", backPos, backLook, false);
            Shot("steel_426_final_back_game", backPos, backLook, true);
            Shot("steel_426_final_front_scene", frontPos, frontLook, false);
            Shot("steel_426_final_front_game", frontPos, frontLook, true);
            Shot("steel_426_final_close", new Vector3(-2.6f, 1.50f, -1.60f), new Vector3(-2.0f, 1.45f, 0.0f), false);

            EditorUtility.SetDirty(go);
            bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            L("SAVED=" + saved);
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply426] done");
    }
}
