using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Apply433
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply433.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string MAT_PATH = "Assets/Scene/Test/Generated/Furniture/M_CulturePlug.mat";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static string F(float v) { return v.ToString("F4"); }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov = 48f, bool post = false)
    {
        var go = new GameObject("Diag433Cam");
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
        RenderTexture.active = null;
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Art/BSL2/433 Add Culture Bottle Plugs")]
    static void Run()
    {
        sb.Length = 0;
        L("== 433 " + DateTime.Now.ToString("s"));
        try
        {
            var group = GameObject.Find("培养架/CultureRack_Bottles");
            if (group == null) { L("MISSING CultureRack_Bottles"); return; }

            // 从 M07_Plug.fbx 取配套瓶塞网格（与观察台 Obs_CottonPlug 同一 mesh）
            Mesh plugMesh = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Scene/Test/Models/SelfMade_Draft/M07_Plug.fbx"))
                if (o is Mesh pm) { plugMesh = pm; break; }
            if (plugMesh == null) { L("MISSING Plug mesh"); return; }
            L("PLUG MESH=" + plugMesh.name + " tris=" + plugMesh.triangles.Length / 3 + " bounds=" + plugMesh.bounds);

            // 独占材质，避免与用户手调的观察台 Obs_CottonPlug 共享
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene/Test/Generated/M_Obs_CottonPlug.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT_PATH);
            if (mat == null)
            {
                mat = new Material(src != null ? src.shader : Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, MAT_PATH);
            }
            if (src != null)
            {
                mat.shader = src.shader;
                mat.shaderKeywords = src.shaderKeywords;
                foreach (var pn in new[] { "_BaseColor", "_Color", "_EmissionColor" })
                    if (src.HasProperty(pn)) mat.SetColor(pn, src.GetColor(pn));
                foreach (var pn in new[] { "_Metallic", "_Smoothness", "_GIWeight" })
                    if (src.HasProperty(pn)) mat.SetFloat(pn, src.GetFloat(pn));
            }
            EditorUtility.SetDirty(mat);
            L("MAT=" + mat.name + " bc=" + mat.GetColor("_BaseColor") + " em=" + mat.GetColor("_EmissionColor")
              + " sm=" + mat.GetFloat("_Smoothness") + " keywords=" + string.Join(",", mat.shaderKeywords));

            // 与观察台棉塞同比例：瓶高 1.04，塞底 y=0.693、塞高 0.385*1.11=0.427，塞顶 1.120（瓶口上方 0.080）
            // 旋转 Rx(-90) 将 Plug 的 +Z 轴转到 +Y
            int created = 0, reused = 0;
            foreach (Transform bt in group.GetComponentsInChildren<Transform>(true))
            {
                if (bt == group.transform || bt.GetComponent<MeshFilter>() == null) continue;
                var mf = bt.GetComponent<MeshFilter>();
                if (mf.sharedMesh == null || mf.sharedMesh.name != "M_M07_CultureBottle_WithMedium") continue;

                Transform pt = bt.Find("CottonPlug");
                if (pt == null)
                {
                    var pgo = new GameObject("CottonPlug");
                    pgo.transform.SetParent(bt, false);
                    pt = pgo.transform;
                    created++;
                }
                else reused++;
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
                L("  " + bt.name + " plug world=" + pt.position.ToString("F4") + " boundsTop=" + F(pr.bounds.max.y)
                  + " bottleTop=" + F(bt.GetComponent<MeshRenderer>().bounds.max.y));
            }
            L("CREATED=" + created + " REUSED=" + reused);

            Selection.activeObject = null;
            Shot("plug_433_rack_scene", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, false);
            Shot("plug_433_rack_game", new Vector3(2.45f, 1.25f, 1.15f), new Vector3(1.253f, 0.80f, -0.10f), 50f, true);
            Shot("plug_433_close_top", new Vector3(1.75f, 1.26f, 0.55f), new Vector3(1.253f, 1.08f, 0.25f), 42f, false);
            Shot("plug_433_close_mid", new Vector3(1.75f, 0.82f, 0.55f), new Vector3(1.253f, 0.63f, 0.25f), 42f, false);
            Shot("plug_433_close_single", new Vector3(1.55f, 1.24f, 0.44f), new Vector3(1.253f, 1.10f, 0.347f), 32f, false);
            L("SHOTS OK");

            EditorUtility.SetDirty(group);
            AssetDatabase.SaveAssets();
            bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            L("SAVED=" + saved);
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Apply433] done");
    }
}
