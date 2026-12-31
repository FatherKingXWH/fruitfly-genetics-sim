using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag444
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag444.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, bool post)
    {
        var go = new GameObject("Diag444Cam");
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

    [MenuItem("Tools/Art/BSL2/444 Rail Mosaic Local Fix A-B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 444 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var r = go.GetComponent<MeshRenderer>();
            var mats = r.sharedMaterials;
            Selection.activeObject = null;
            var p1 = new Vector3(-4.05f, 1.62f, 1.15f);
            var l1 = new Vector3(-1.10f, 1.38f, 0.0f);
            var p2 = new Vector3(-4.8f, 1.55f, 2.6f);
            var l2 = new Vector3(-1.6f, 1.35f, 0.0f);

            float gi0 = mats[0].GetFloat("_GIWeight"), gi1 = mats[1].GetFloat("_GIWeight");
            Color em0 = mats[0].GetColor("_EmissionColor"), em1 = mats[1].GetColor("_EmissionColor");
            L("ORIG gi0=" + gi0 + " gi1=" + gi1 + " em0=" + em0 + " em1=" + em1);

            Shot("rail_444_A_rail", p1, l1, false);
            Shot("rail_444_A_main", p2, l2, false);

            // D: 仅 SUB0/SUB1（白/灰横杆层板）不吃光图，自发光补偿；SUB6 台面、SUB5/9 立柱保留光图
            mats[0].SetFloat("_GIWeight", 0f);
            mats[1].SetFloat("_GIWeight", 0f);
            mats[0].SetColor("_EmissionColor", new Color(0.20f, 0.20f, 0.20f, 1f));
            mats[1].SetColor("_EmissionColor", new Color(0.20f, 0.20f, 0.20f, 1f));
            Shot("rail_444_D_rail", p1, l1, false);
            Shot("rail_444_D_main", p2, l2, false);

            // 恢复
            mats[0].SetFloat("_GIWeight", gi0); mats[1].SetFloat("_GIWeight", gi1);
            mats[0].SetColor("_EmissionColor", em0); mats[1].SetColor("_EmissionColor", em1);
            L("RESTORED (not saved)");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag444] done");
    }
}
