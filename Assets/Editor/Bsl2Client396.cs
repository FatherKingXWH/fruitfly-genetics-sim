using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Client396
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client396.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fly_20261229";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static Bounds UnionBounds(Transform t)
    {
        Bounds b = new Bounds(); bool init = false;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            if (r.gameObject.activeInHierarchy)
            {
                if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
            }
        return b;
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam396");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 100f;
            cam.allowHDR = true; cam.allowMSAA = true;
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt; cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        L("  SHOT " + name);
    }

    [MenuItem("Tools/Art/BSL2/396 Scale Up And Tune Decimated Flies")]
    static void Run()
    {
        sb.Length = 0;
        L("== 396 tune decimated flies " + DateTime.Now.ToString("s"));
        try
        {
            var root = GameObject.Find("Group_观察台/Obs_DecimatedFlies");
            if (root == null) { L("NO Obs_DecimatedFlies"); return; }
            float k = 1.75f;
            foreach (Transform t in root.transform)
            {
                var b0 = UnionBounds(t);
                t.localScale = t.localScale * k;
                var b1 = UnionBounds(t);
                t.position += b0.center - b1.center; // keep visual center
                var b2 = UnionBounds(t);
                L("  " + t.name + " scale=" + t.localScale.ToString("F5") + " c=" + b2.center.ToString("F4") + " s=" + b2.size.ToString("F4"));
            }

            // 体色加深，提高玻璃瓶内的可读性
            Tint("M_FlyDec_BodyTan", new Color(0.40f, 0.25f, 0.12f, 1f));
            Tint("M_FlyDec_Lower", new Color(0.33f, 0.21f, 0.12f, 1f));
            Tint("M_FlyDec_Brown", new Color(0.26f, 0.15f, 0.08f, 1f));
            Tint("M_FlyDec_EyeRed", new Color(0.66f, 0.05f, 0.04f, 1f));

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Shot("fly_decimated_close2", new Vector3(-5.15f, 1.20f, -1.25f), new Vector3(-5.95f, 0.98f, -0.65f), 36f, 1600, 1000);
            Shot("fly_decimated_bottle", new Vector3(-5.62f, 1.00f, -1.42f), new Vector3(-5.95f, 0.97f, -0.97f), 30f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[396] done");
    }

    static void Tint(string name, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/" + name + ".mat");
        if (m == null) { L("  mat missing " + name); return; }
        m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        EditorUtility.SetDirty(m);
        L("  tint " + name);
    }
}
