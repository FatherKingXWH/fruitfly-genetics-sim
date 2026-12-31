using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2FittingsFix406
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fix406.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fittings_20261230";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";

    [MenuItem("Tools/Art/BSL2/406 Fix Balance Button Labels")]
    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("== 406 " + DateTime.Now.ToString("s"));
        try
        {
            string[] names = { "Fit_Balance_Qupi", "Fit_Balance_Jiaozhun" };
            // sub1(housing_grey) 才是两枚按钮：c=(-1.513,0.964,-0.655) size=(0.044,0.008,0.014)
            Vector3[] centers = {
                new Vector3(-1.5240f, 0.9685f, -0.6550f),
                new Vector3(-1.5020f, 0.9685f, -0.6550f)
            };
            for (int i = 0; i < 2; i++)
            {
                var go = GameObject.Find("Group_培养基配制台/电子天平/" + names[i]);
                if (go == null) { sb.AppendLine("MISSING " + names[i]); continue; }
                var r = go.GetComponent<MeshRenderer>();
                var mat = r.sharedMaterial;
                mat.SetFloat("_Cull", 0f); // 双面，避免 Quad 法线朝下被剔除
                mat.SetTextureScale("_BaseMap", new Vector2(1f, -1f));
                mat.SetTextureOffset("_BaseMap", new Vector2(0f, 1f));
                EditorUtility.SetDirty(mat);
                go.transform.position = centers[i];
                go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                go.transform.localScale = new Vector3(0.0175f, 0.0100f, 1f);
                sb.AppendLine("  " + names[i] + " c=" + go.transform.position.ToString("F4") + " cull=" + mat.GetFloat("_Cull"));
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            sb.AppendLine("SAVED");
            // 按钮特写
            Directory.CreateDirectory(OUT);
            var camGo = new GameObject("_ShotCam406");
            var c = camGo.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
            c.fieldOfView = 24f; c.nearClipPlane = 0.01f; c.farClipPlane = 40f;
            c.allowHDR = true; c.allowMSAA = true;
            camGo.transform.position = new Vector3(-1.560f, 1.12f, -0.80f);
            camGo.transform.LookAt(new Vector3(-1.560f, 0.963f, -0.655f));
            int w = 1000, h = 600;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
            c.targetTexture = rt; c.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OUT, "balance_buttons_406.png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
            sb.AppendLine("SHOT balance_buttons_406");
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[406] done -> " + LOG);
    }
}
