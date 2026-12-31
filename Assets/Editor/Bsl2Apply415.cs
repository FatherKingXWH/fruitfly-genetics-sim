using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2Apply415
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply415.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated/Fittings";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov, bool post, int w = 1200, int h = 800)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam415");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        var ucd = c.GetUniversalAdditionalCameraData();
        ucd.renderPostProcessing = post;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name + " post=" + post);
    }

    static Material[] LoadMicSet()
    {
        var res = new Material[12];
        for (int i = 0; i < 12; i++)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_Mic_Final_S" + i.ToString("D2") + ".mat");
            if (m == null) { L("ERR MISSING S" + i); continue; }
            res[i] = m;
        }
        return res;
    }

    static void ApplyK(Material[] mats, float k)
    {
        foreach (var m in mats)
        {
            if (m == null || !m.HasProperty("_EmissionColor")) continue;
            var bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            if (m.shader.name.Contains("Triplanar"))
                m.SetColor("_EmissionColor", new Color(k, k, k, 1f));
            else
                m.SetColor("_EmissionColor", new Color(bc.r * k, bc.g * k, bc.b * k, 1f));
        }
    }

    [MenuItem("Tools/Art/BSL2/415 Microscope Emission Balance")]
    static void Run()
    {
        sb.Length = 0;
        L("== 415 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Group_观察台/双目显微镜/E36_Microscope");
            if (go == null) { L("ERR MISSING microscope"); }
            else
            {
                var r = go.GetComponent<MeshRenderer>();
                var mats = LoadMicSet();

                // 用户截图对应宽视角；post=false 模拟 Scene View（无后处理），post=true 模拟 Game View
                Vector3 cam = new Vector3(-3.20f, 1.62f, 1.35f);
                Vector3 look = new Vector3(-5.55f, 1.12f, -1.15f);
                float fov = 48f;

                foreach (float k in new[] { 0.24f, 0.32f, 0.40f })
                {
                    ApplyK(mats, k);
                    Shot("mic_415_k" + k.ToString("F2") + "_scene", cam, look, fov, false);
                }

                // 定版采用 0.32：机身亮度介于原 125 与过曝 232 之间，深色件仍保留对比
                ApplyK(mats, 0.32f);
                Shot("mic_415_final_scene", cam, look, fov, false);
                Shot("mic_415_final_game", cam, look, fov, true);
                Shot("mic_415_final_close", new Vector3(-4.92f, 1.32f, -0.58f), new Vector3(-5.79f, 1.10f, -1.24f), 38f, true);

                EditorUtility.SetDirty(go);
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                L("SAVED k=0.32");
            }
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[415] done -> " + LOG);
    }
}
