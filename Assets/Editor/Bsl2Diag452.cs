using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag452
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag452.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Dump(GameObject go, string indent)
    {
        if (go == null) return;
        var mf = go.GetComponent<MeshFilter>();
        var r = go.GetComponent<MeshRenderer>();
        string info = indent + go.name + " active=" + go.activeSelf;
        if (mf != null && mf.sharedMesh != null)
        {
            var b = mf.sharedMesh.bounds;
            info += " mesh=" + mf.sharedMesh.name + " verts=" + mf.sharedMesh.vertexCount
                  + " bounds=" + b.center.ToString("F4") + "/" + b.size.ToString("F4");
        }
        if (r != null)
        {
            info += " mats=" + r.sharedMaterials.Length;
            for (int i = 0; i < r.sharedMaterials.Length; i++)
            {
                var mt = r.sharedMaterials[i];
                if (mt == null) { info += " [null]"; continue; }
                info += " [" + i + "]" + mt.name;
                if (mt.HasProperty("_BaseColor")) info += " bc=" + mt.GetColor("_BaseColor").ToString("F3");
                if (mt.HasProperty("_EmissionColor")) info += " em=" + mt.GetColor("_EmissionColor").ToString("F3");
                if (mt.HasProperty("_Metallic")) info += " met=" + mt.GetFloat("_Metallic").ToString("F2");
                if (mt.HasProperty("_Smoothness")) info += " sm=" + mt.GetFloat("_Smoothness").ToString("F2");
                if (mt.HasProperty("_BaseMap")) { var tx = mt.GetTexture("_BaseMap"); info += " map=" + (tx != null ? tx.name : "-"); }
            }
        }
        L(info);
        for (int i = 0; i < go.transform.childCount; i++) Dump(go.transform.GetChild(i).gameObject, indent + "  ");
    }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam452");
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

    [MenuItem("Tools/Art/BSL2/452 Fly Food Bottle Diagnostic")]
    static void Run()
    {
        sb.Length = 0;
        L("== 452 " + DateTime.Now.ToString("s"));
        var root = GameObject.Find("Group_培养基配制台/原料瓶");
        L("ROOT " + (root != null ? root.name : "NULL"));
        Dump(root, "  ");
        // 查找所有名字含"饲料"的对象
        foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
            if (go.name.Contains("饲料") || go.name.Contains("Medium") || go.name.Contains("Food"))
                L("MATCH " + go.name + " path=" + GetPath(go.transform));
        var med = GameObject.Find("Group_培养基配制台/原料瓶/E50_Medium");
        if (med != null)
        {
            var wp = med.transform.position;
            L("MEDIUM world pos=" + wp.ToString("F4"));
            var mf = med.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                var b = mf.sharedMesh.bounds;
                L("MEDIUM local bounds min=" + b.min.ToString("F4") + " max=" + b.max.ToString("F4"));
                var verts = mf.sharedMesh.vertices;
                float minY = 1e9f, maxY = -1e9f, minR = 1e9f, maxR = -1e9f;
                foreach (var v in verts)
                {
                    var p = med.transform.TransformPoint(v);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                    float r = Mathf.Sqrt((p.x - wp.x) * (p.x - wp.x) + (p.z - wp.z) * (p.z - wp.z));
                    minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r);
                }
                L("MEDIUM world y=" + minY.ToString("F4") + ".." + maxY.ToString("F4") + " radius=" + minR.ToString("F4") + ".." + maxR.ToString("F4"));
            }
            Selection.activeObject = null;
            Shot("flyfood_452_before", wp + new Vector3(0.20f, 0.12f, -0.25f), wp + new Vector3(0f, 0.02f, 0f), 28f);
        }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[452] done -> " + LOG);
    }

    static string GetPath(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
