using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply435
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply435.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov = 48f, bool post = false)
    {
        var go = new GameObject("Diag435Cam");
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

    [MenuItem("Tools/Art/BSL2/435 Culture Plug Transform Fix")]
    static void Run()
    {
        sb.Length = 0;
        L("== 435 " + DateTime.Now.ToString("s"));
        try
        {
            var group = GameObject.Find("培养架/CultureRack_Bottles");
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/Furniture/M_CulturePlug.mat");
            Mesh plugMesh = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Scene/Test/Models/SelfMade_Draft/M07_Plug.fbx"))
                if (o is Mesh pm) { plugMesh = pm; break; }
            L("MAT=" + (mat == null ? "null" : mat.name) + " MESH=" + (plugMesh == null ? "null" : plugMesh.name));

            int n = 0;
            foreach (Transform bt in group.GetComponentsInChildren<Transform>(true))
            {
                if (bt.GetComponent<MeshFilter>() == null) continue;
                var mf = bt.GetComponent<MeshFilter>();
                if (mf.sharedMesh == null || mf.sharedMesh.name != "M_M07_CultureBottle_WithMedium") continue;
                var pt = bt.Find("CottonPlug");
                if (pt == null)
                {
                    var pgo = new GameObject("CottonPlug");
                    pgo.transform.SetParent(bt, false);
                    pt = pgo.transform;
                    pt.gameObject.AddComponent<MeshFilter>();
                    pt.gameObject.AddComponent<MeshRenderer>();
                }
                pt.localPosition = new Vector3(0f, 0.693f, 0f);
                pt.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                pt.localScale = new Vector3(1.11f, 1.11f, 1.11f);
                var pmf = pt.GetComponent<MeshFilter>();
                if (pmf == null) pmf = pt.gameObject.AddComponent<MeshFilter>();
                pmf.sharedMesh = plugMesh;
                var pr = pt.GetComponent<MeshRenderer>();
                if (pr == null) pr = pt.gameObject.AddComponent<MeshRenderer>();
                pr.sharedMaterials = new[] { mat };
                pr.shadowCastingMode = ShadowCastingMode.Off;
                pr.receiveShadows = true;
                pr.lightProbeUsage = LightProbeUsage.BlendProbes;
                pr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                // 显式估算塞顶（Rx(-90) 使 plug +Z -> +Y）
                float top = pt.position.y + 0.385f * pt.lossyScale.y;
                float bottleTop = bt.GetComponent<MeshRenderer>().bounds.max.y;
                L("  " + bt.name + " rot=" + pt.localRotation.eulerAngles + " scale=" + pt.localScale
                  + " lossy=" + pt.lossyScale + " baseY=" + pt.position.y.ToString("F4")
                  + " plugTop=" + top.ToString("F4") + " bottleTop=" + bottleTop.ToString("F4")
                  + " expose=" + (top - bottleTop).ToString("F4"));
                n++;
            }
            L("COUNT=" + n);

            Selection.activeObject = null;
            Shot("plug_435_rack_scene", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, false);
            Shot("plug_435_rack_game", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, true);
            Shot("plug_435_close_single", new Vector3(1.45f, 1.22f, 0.48f), new Vector3(1.253f, 1.08f, 0.347f), 28f, false);
            Shot("plug_435_close_top", new Vector3(1.75f, 1.26f, 0.55f), new Vector3(1.253f, 1.08f, 0.25f), 42f, false);
            L("SHOTS OK");

            EditorUtility.SetDirty(group);
            bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            L("SAVED=" + saved);
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply435] done");
    }
}
