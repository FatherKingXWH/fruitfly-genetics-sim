using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Bsl2Diag407
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag407.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 42f, int w = 1200, int h = 800)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam407");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        c.allowHDR = true; c.allowMSAA = true;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4; c.targetTexture = rt; c.Render();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    static void DumpRenderer(string path)
    {
        var go = GameObject.Find(path);
        if (go == null) { L("MISSING " + path); return; }
        var r = go.GetComponent<MeshRenderer>();
        var mf = go.GetComponent<MeshFilter>();
        if (r == null || mf == null) { L("NO RENDERER " + path); return; }
        var m = mf.sharedMesh;
        L("== " + path + " mesh=" + (m == null ? "null" : m.name) + " verts=" + (m == null ? 0 : m.vertexCount) +
          " subs=" + (m == null ? 0 : m.subMeshCount) + " lm=" + r.lightmapIndex + " off=" + r.lightmapScaleOffset.ToString("F3") +
          " pos=" + go.transform.position.ToString("F3") + " rot=" + go.transform.rotation.eulerAngles.ToString("F1") + " scale=" + go.transform.lossyScale.ToString("F3"));
        if (m == null) return;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var t = m.GetTriangles(s);
            var b = new Bounds(); bool first = true;
            for (int i = 0; i < t.Length; i++)
            {
                var p = go.transform.TransformPoint(m.vertices[t[i]]);
                if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
            }
            var mat = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
            string col = "?", tex = "?", shader = "?";
            if (mat != null)
            {
                shader = mat.shader != null ? mat.shader.name : "null";
                if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor").ToString("F3");
                if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) tex = mat.GetTexture("_BaseMap").name;
                if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null) tex = mat.GetTexture("_MainTex").name;
            }
            L("  sub" + s + " tris=" + t.Length / 3 + " mat=" + (mat == null ? "null" : mat.name) +
              " shader=" + shader + " col=" + col + " tex=" + tex +
              " c=" + b.center.ToString("F4") + " s=" + b.size.ToString("F4"));
        }
    }

    [MenuItem("Tools/Art/BSL2/407 Diagnose Balance Microscope Furniture")]
    static void Run()
    {
        sb.Length = 0;
        L("== 407 " + DateTime.Now.ToString("s"));
        try
        {
            DumpRenderer("Group_培养基配制台/电子天平/E30_PrecisionBalance");
            DumpRenderer("Group_观察台/双目显微镜/E36_Microscope");
            DumpRenderer("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            DumpRenderer("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandShelf");

            // 显微镜 A/B：关光图 vs 当前
            var mic = GameObject.Find("Group_观察台/双目显微镜/E36_Microscope");
            if (mic != null)
            {
                var r = mic.GetComponent<MeshRenderer>();
                int old = r.lightmapIndex;
                Shot("mic_current", new Vector3(-5.00f, 1.27f, -0.65f), new Vector3(-5.76f, 1.10f, -1.24f), 34f, 1000, 800);
                r.lightmapIndex = -1;
                Shot("mic_nolm", new Vector3(-5.00f, 1.27f, -0.65f), new Vector3(-5.76f, 1.10f, -1.24f), 34f, 1000, 800);
                r.lightmapIndex = old;
            }

            // 天平：打印按钮附近三角形所属 submesh 与材质
            var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
            if (bal != null)
            {
                var m = bal.GetComponent<MeshFilter>().sharedMesh;
                var r = bal.GetComponent<MeshRenderer>();
                var btns = new[] { new Vector3(-1.5240f, 0.9685f, -0.6550f), new Vector3(-1.5020f, 0.9685f, -0.6550f) };
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s);
                    int cnt = 0;
                    var b = new Bounds(); bool first = true;
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        var p = (bal.transform.TransformPoint(m.vertices[t[i]]) + bal.transform.TransformPoint(m.vertices[t[i + 1]]) + bal.transform.TransformPoint(m.vertices[t[i + 2]])) / 3f;
                        if (Vector3.Distance(p, btns[0]) < 0.030f || Vector3.Distance(p, btns[1]) < 0.030f)
                        {
                            cnt++;
                            if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                        }
                    }
                    if (cnt > 0) L("  BAL_NEAR sub" + s + " tris=" + cnt + " mat=" + (r.sharedMaterials[s] == null ? "null" : r.sharedMaterials[s].name) + " b=" + b.center.ToString("F4") + " s=" + b.size.ToString("F4"));
                }
            }

            // Furniture_Benches 按 submesh 统计世界包围盒 + 按大块切分（x/z 网格）
            var fb = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            if (fb != null)
            {
                var m = fb.GetComponent<MeshFilter>().sharedMesh;
                var r = fb.GetComponent<MeshRenderer>();
                L("FURNITURE TOTAL verts=" + m.vertexCount + " tris=" + m.triangles.Length / 3 + " subs=" + m.subMeshCount + " lm=" + r.lightmapIndex + " off=" + r.lightmapScaleOffset.ToString("F3"));
                // 世界坐标按 0.5m 网格聚合三角形统计（定位中央岛台）
                var grid = new Dictionary<string, int>();
                var gbox = new Dictionary<string, Bounds>();
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        var p = (fb.transform.TransformPoint(m.vertices[t[i]]) + fb.transform.TransformPoint(m.vertices[t[i + 1]]) + fb.transform.TransformPoint(m.vertices[t[i + 2]])) / 3f;
                        string k = Math.Floor(p.x * 2).ToString() + "_" + Math.Floor(p.z * 2).ToString();
                        grid[k] = grid.TryGetValue(k, out int c) ? c + 1 : 1;
                        if (!gbox.TryGetValue(k, out var bb)) { bb = new Bounds(p, Vector3.zero); gbox[k] = bb; }
                        else bb.Encapsulate(p);
                    }
                }
                foreach (var kv in grid) if (kv.Value > 30) L("  GRID " + kv.Key + " tris=" + kv.Value + " y=[" + gbox[kv.Key].min.y.ToString("F2") + "," + gbox[kv.Key].max.y.ToString("F2") + "]");
            }
            L("DONE");
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[407] done -> " + LOG);
    }
}
