using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply439
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply439.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const float SIZE = 0.85f;
    const float LOCAL_Y = 0.789f;
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov = 48f, bool post = false)
    {
        var go = new GameObject("Diag439Cam");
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

    [MenuItem("Tools/Art/BSL2/439 Culture Plug User Size 0.85")]
    static void Run()
    {
        sb.Length = 0;
        L("== 439 " + DateTime.Now.ToString("s") + " user spec: size=" + SIZE + " localY=" + LOCAL_Y);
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
                pt.localPosition = new Vector3(0f, LOCAL_Y, 0f);
                pt.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                pt.localScale = new Vector3(SIZE, SIZE, SIZE);
                if (n == 0)
                {
                    float top = pt.position.y + 0.385f * pt.lossyScale.y;
                    float bottleTop = bt.GetComponent<MeshRenderer>().bounds.max.y;
                    L("  sample " + bt.name + " localPos=" + pt.localPosition + " localScale=" + pt.localScale
                      + " lossy=" + pt.lossyScale + " worldY=" + pt.position.y.ToString("F4")
                      + " plugTop=" + top.ToString("F4") + " bottleTop=" + bottleTop.ToString("F4")
                      + " capDia=" + (0.5747f * pt.lossyScale.x).ToString("F4"));
                }
                n++;
            }
            L("COUNT=" + n);
            Selection.activeObject = null;
            Shot("plug_439_close_single", new Vector3(1.55f, 1.27f, 0.50f), new Vector3(1.253f, 1.10f, 0.347f), 34f, false);
            Shot("plug_439_rack_scene", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, false);
            Shot("plug_439_rack_game", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, true);
            L("SHOTS OK");
            EditorUtility.SetDirty(group);
            L("SAVED=" + EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()));
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply439] done");
    }
}
