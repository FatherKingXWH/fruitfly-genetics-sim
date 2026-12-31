using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag423
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag423.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name)
    {
        var go = new GameObject("Diag423Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 48f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
        cam.transform.position = new Vector3(-1.6f, 1.55f, -3.2f);
        cam.transform.LookAt(new Vector3(-1.6f, 1.35f, 0.0f));
        var ucd = go.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = false;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }

    static Material Flat(string name, Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(sh);
        m.name = name;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        return m;
    }

    [MenuItem("Tools/Art/BSL2/423 Shelf Submesh Color Tag")]
    static void Run()
    {
        sb.Length = 0;
        L("== 423 " + DateTime.Now.ToString("s"));
        try
        {
            var shelf = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_IslandShelf");
            var r = shelf.GetComponent<MeshRenderer>();
            var orig = r.sharedMaterials;
            var mesh = shelf.GetComponent<MeshFilter>().sharedMesh;
            var colors = new[] {
                new Color(1,0,0), new Color(0,1,0), new Color(0,0,1), new Color(0,0,0),
                new Color(1,0,1), new Color(1,0.5f,0), new Color(0,1,1), new Color(1,1,0),
                new Color(0.5f,0,1), new Color(1,1,1)
            };
            // 逐个 submesh 标记：仅该 submesh 红色，其它临时隐藏不了，因此用纯色区分
            var tags = new Material[orig.Length];
            for (int i = 0; i < orig.Length; i++)
                tags[i] = Flat("TAG_" + i, colors[i % colors.Length]);
            Selection.activeObject = null;
            r.sharedMaterials = tags;
            Shot("shelf_423_color_tags");
            for (int s = 0; s < orig.Length; s++)
            {
                var tr = mesh.GetTriangles(s);
                if (tr.Length == 0) continue;
                // 输出竖直细长面：y 跨度 > 0.5 的三角面数量与 x 范围
                int vertical = 0;
                float minX = 1e9f, maxX = -1e9f, minY = 1e9f, maxY = -1e9f, minZ = 1e9f, maxZ = -1e9f;
                for (int k = 0; k < tr.Length; k++)
                {
                    var v = mesh.vertices[tr[k]];
                    var w = shelf.transform.TransformPoint(v);
                    minX = Mathf.Min(minX, w.x); maxX = Mathf.Max(maxX, w.x);
                    minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y);
                    minZ = Mathf.Min(minZ, w.z); maxZ = Mathf.Max(maxZ, w.z);
                    if (k % 3 == 2)
                    {
                        var a = shelf.transform.TransformPoint(mesh.vertices[tr[k-2]]);
                        var b = shelf.transform.TransformPoint(mesh.vertices[tr[k-1]]);
                        float dy = Mathf.Max(Mathf.Abs(a.y - b.y), Mathf.Max(Mathf.Abs(b.y - w.y), Mathf.Abs(a.y - w.y)));
                        if (dy > 0.4f) vertical++;
                    }
                }
                L("SUB" + s + " color=" + colors[s % colors.Length] + " tris=" + tr.Length/3
                  + " longVerticalTris=" + vertical
                  + " X[" + minX.ToString("F2") + "," + maxX.ToString("F2") + "]"
                  + " Y[" + minY.ToString("F2") + "," + maxY.ToString("F2") + "]"
                  + " Z[" + minZ.ToString("F2") + "," + maxZ.ToString("F2") + "]"
                  + " mat=" + orig[s].name);
            }
            r.sharedMaterials = orig;
            foreach (var t in tags) UnityEngine.Object.DestroyImmediate(t);
            L("RESTORED");
        }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Debug.Log("[Bsl2Diag423] done");
    }
}
