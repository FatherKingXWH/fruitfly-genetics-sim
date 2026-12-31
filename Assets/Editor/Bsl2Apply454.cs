using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Apply454
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_apply454.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string GEN = "Assets/Scene/Test/Generated";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam454");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.01f; c.farClipPlane = 80f;
        c.allowHDR = true; c.allowMSAA = true;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(1000, 700, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(1000, 700, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1000, 700), 0, 0); tex.Apply();
        RenderTexture.active = null; c.targetTexture = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    static Mesh MakeYeastLayer(float radius, float zBase, float thickness)
    {
        const int seg = 40, rings = 5;
        var verts = new List<Vector3>(); var norms = new List<Vector3>();
        var uvs = new List<Vector2>(); var tris = new List<int>();
        float Wave(float x, float y) => 0.00007f * Mathf.Sin(x * 260f + 0.4f) * Mathf.Cos(y * 230f - 0.3f)
                                     + 0.00004f * Mathf.Sin((x + y) * 410f);
        verts.Add(new Vector3(0f, 0f, zBase + thickness));
        norms.Add(Vector3.forward); uvs.Add(new Vector2(0.5f, 0.5f));
        for (int r = 1; r <= rings; r++)
        {
            float rr = radius * r / rings;
            for (int s = 0; s < seg; s++)
            {
                float a = 2f * Mathf.PI * s / seg;
                float x = rr * Mathf.Cos(a), y = rr * Mathf.Sin(a);
                verts.Add(new Vector3(x, y, zBase + thickness + Wave(x, y)));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2(0.5f + x / (2f * radius), 0.5f + y / (2f * radius)));
            }
        }
        for (int s = 0; s < seg; s++) { tris.Add(0); tris.Add(1 + s); tris.Add(1 + (s + 1) % seg); }
        for (int r = 1; r < rings; r++)
        {
            int b0 = 1 + (r - 1) * seg, b1 = 1 + r * seg;
            for (int s = 0; s < seg; s++)
            {
                int s1 = (s + 1) % seg;
                tris.Add(b0 + s); tris.Add(b1 + s); tris.Add(b1 + s1);
                tris.Add(b0 + s); tris.Add(b1 + s1); tris.Add(b0 + s1);
            }
        }
        int topStart = 1 + (rings - 1) * seg, botStart = verts.Count;
        for (int s = 0; s < seg; s++)
        {
            float a = 2f * Mathf.PI * s / seg;
            verts.Add(new Vector3(radius * Mathf.Cos(a), radius * Mathf.Sin(a), zBase));
            norms.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
            uvs.Add(new Vector2(s / (float)seg, 0f));
        }
        for (int s = 0; s < seg; s++)
        {
            int s1 = (s + 1) % seg;
            tris.Add(topStart + s); tris.Add(botStart + s); tris.Add(botStart + s1);
            tris.Add(topStart + s); tris.Add(botStart + s1); tris.Add(topStart + s1);
        }
        var m = new Mesh();
        m.name = "M_E50_FlyFood_YeastLayer";
        m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0); m.RecalculateBounds();
        return m;
    }

    [MenuItem("Tools/Art/BSL2/454 Fly Food Color And Yeast Fix")]
    static void Run()
    {
        sb.Length = 0;
        L("== 454 " + DateTime.Now.ToString("s"));
        try
        {
            var med = GameObject.Find("Group_培养基配制台/原料瓶/E50_Medium");
            var gelMat = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_E50_CornmealGel.mat");
            gelMat.SetColor("_BaseColor", new Color(0.58f, 0.40f, 0.19f, 1f));
            gelMat.SetColor("_EmissionColor", new Color(0.090f, 0.060f, 0.025f, 1f));
            gelMat.SetFloat("_Smoothness", 0.38f);
            EditorUtility.SetDirty(gelMat);
            var yeastMat = AssetDatabase.LoadAssetAtPath<Material>(GEN + "/M_E50_YeastLayer.mat");
            yeastMat.SetColor("_BaseColor", new Color(0.87f, 0.80f, 0.65f, 1f));
            yeastMat.SetColor("_EmissionColor", new Color(0.13f, 0.115f, 0.09f, 1f));
            yeastMat.SetFloat("_Smoothness", 0.10f);
            EditorUtility.SetDirty(yeastMat);
            L("MAT gel=" + gelMat.GetColor("_BaseColor").ToString("F3") + " yeast=" + yeastMat.GetColor("_BaseColor").ToString("F3"));

            var ygo = med.transform.Find("E50_FlyFood_YeastLayer");
            if (ygo == null) { L("MISSING yeast layer"); return; }
            var ymf = ygo.GetComponent<MeshFilter>();
            var oldYm = ymf.sharedMesh;
            var ymesh = MakeYeastLayer(0.0386f, 0.0300f + 0.00025f, 0.0005f);
            var ypath = GEN + "/M_E50_FlyFood_YeastLayer.asset";
            AssetDatabase.DeleteAsset(ypath);
            AssetDatabase.CreateAsset(ymesh, ypath);
            ymf.sharedMesh = ymesh;
            L("YEAST zBase=0.03025 top=0.03075 (gel top=0.03000)");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            L("SAVED");
            Selection.activeObject = null;
            var wp = med.transform.position;
            Shot("flyfood_454_final", wp + new Vector3(0.20f, 0.12f, -0.25f), wp + new Vector3(0f, 0.02f, 0f), 28f);
            Shot("flyfood_454_close", wp + new Vector3(0.16f, 0.09f, -0.20f), wp + new Vector3(0f, -0.02f, 0f), 24f);
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[454] done -> " + LOG);
    }
}
