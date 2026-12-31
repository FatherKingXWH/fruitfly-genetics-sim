using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply437
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply437.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    // 顶盘直径 0.054m（瓶身 0.06m / 瓶口 0.047m）；塞高 0.0443m（瓶高 42.6%，与观察台 41% 一致）
    // 局部 z 轴经 Rx(-90) 映射为世界 y，故 z 分量单独拉长至 1.15
    const float SXZ = 0.94f;
    const float SZ  = 1.15f;
    const float POSY = 0.700f;
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov = 48f, bool post = false)
    {
        var go = new GameObject("Diag437Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 100f;
        cam.transform.position = pos; cam.transform.LookAt(look);
        var ucd = go.AddComponent<UniversalAdditionalCameraData>(); ucd.renderPostProcessing = post;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Art/BSL2/437 Culture Plug Final Fit")]
    static void Run()
    {
        sb.Length = 0;
        L("== 437 " + DateTime.Now.ToString("s"));
        try
        {
            var group = GameObject.Find("培养架/CultureRack_Bottles");
            int n = 0;
            foreach (Transform bt in group.GetComponentsInChildren<Transform>(true))
            {
                var mf = bt.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "M_M07_CultureBottle_WithMedium") continue;
                var pt = bt.Find("CottonPlug");
                if (pt == null) continue;
                pt.localPosition = new Vector3(0f, POSY, 0f);
                pt.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                pt.localScale = new Vector3(SXZ, SXZ, SZ);
                float top = pt.position.y + 0.385f * 0.10f * SZ;
                float bottleTop = bt.GetComponent<MeshRenderer>().bounds.max.y;
                L("  " + bt.name + " baseY=" + pt.position.y.ToString("F4") + " plugTop=" + top.ToString("F4")
                  + " expose=" + (top - bottleTop).ToString("F4") + " capDia=" + (0.5747f * 0.10f * SXZ).ToString("F4"));
                n++;
            }
            L("COUNT=" + n);

            Selection.activeObject = null;
            Shot("plug_437_rack_scene", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, false);
            Shot("plug_437_rack_game", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, true);
            Shot("plug_437_close_single", new Vector3(1.55f, 1.27f, 0.50f), new Vector3(1.253f, 1.10f, 0.347f), 34f, false);
            Shot("plug_437_close_top", new Vector3(1.75f, 1.26f, 0.55f), new Vector3(1.253f, 1.08f, 0.25f), 42f, false);
            L("SHOTS OK");

            EditorUtility.SetDirty(group);
            bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            L("SAVED=" + saved);
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply437] done");
    }
}
