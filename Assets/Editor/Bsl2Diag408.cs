using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag408
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag408.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";

    [MenuItem("Tools/Art/BSL2/408 Diagnose Furniture Layout")]
    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("== 408 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Furniture/Furniture_Benches");
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            var tr = go.transform;
            var vs = m.vertices;
            var ns = m.normals;
            var uf = new int[vs.Length];
            for (int i = 0; i < vs.Length; i++) uf[i] = i;
            int Find(int x) { while (uf[x] != x) { uf[x] = uf[uf[x]]; x = uf[x]; } return x; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) uf[b] = a; }
            var q = new Dictionary<long, int>();
            long Key(Vector3 v) => (((long)Math.Round(v.x * 2000)) * 73856093L) ^ (((long)Math.Round(v.y * 2000)) * 19349663L) ^ (((long)Math.Round(v.z * 2000)) * 83492791L);
            for (int i = 0; i < vs.Length; i++)
            {
                long k = Key(vs[i]);
                if (q.TryGetValue(k, out int f)) Union(i, f); else q[k] = i;
            }
            var tops = new List<int[]>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                if (s != 0 && s != 6 && s != 7) continue;
                var t = m.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    var n = (tr.TransformDirection(ns[a]) + tr.TransformDirection(ns[b]) + tr.TransformDirection(ns[c])).normalized;
                    if (n.y < 0.7f) continue;
                    var pa = tr.TransformPoint(vs[a]);
                    if (pa.y < 0.85f || pa.y > 1.00f) continue;
                    Union(a, b); Union(b, c);
                    tops.Add(new[] { s, a, b, c });
                }
            }
            var comps = new Dictionary<int, List<int[]>>();
            foreach (var tt in tops)
            {
                int r = Find(tt[1]);
                if (!comps.TryGetValue(r, out var list)) { list = new List<int[]>(); comps[r] = list; }
                list.Add(tt);
            }
            sb.AppendLine("TOP COMPS=" + comps.Count + " tris=" + tops.Count);
            int idx = 0;
            foreach (var kv in comps)
            {
                var b = new Bounds(); bool first = true;
                foreach (var tt in kv.Value)
                    for (int k = 1; k <= 3; k++)
                    {
                        var p = tr.TransformPoint(vs[tt[k]]);
                        if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                    }
                if (b.size.x * b.size.z > 0.03f)
                    sb.AppendLine("  TOP" + idx.ToString("D2") + " tris=" + kv.Value.Count + " sub=" + kv.Value[0][0] +
                        " c=(" + b.center.x.ToString("F3") + "," + b.center.y.ToString("F3") + "," + b.center.z.ToString("F3") + ")" +
                        " s=(" + b.size.x.ToString("F3") + "," + b.size.y.ToString("F3") + "," + b.size.z.ToString("F3") + ")");
                idx++;
            }

            // 正交俯视图：cam(-1.5,8,0), Euler(90,0,0), orthoSize=5, aspect=1 -> x[-6.5,3.5], z[-5,5]
            Directory.CreateDirectory(OUT);
            var camGo = new GameObject("_TopCam408");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
            cam.allowHDR = true; cam.allowMSAA = true;
            camGo.transform.position = new Vector3(-1.5f, 2.60f, 0f);
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            int w = 1000, h = 1000;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
            cam.targetTexture = rt; cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OUT, "top_408.png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
            sb.AppendLine("SHOT top_408");
            sb.AppendLine("DONE");
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[408] done -> " + LOG);
    }
}
