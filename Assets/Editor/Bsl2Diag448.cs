using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag448
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag448.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/448 Balance Button Surface Exact")]
    static void Run()
    {
        sb.Length = 0;
        var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
        var mf = bal.GetComponent<MeshFilter>();
        var m = mf.sharedMesh;
        var tr = bal.transform;
        var verts = m.vertices;
        L("MESH " + m.name + " verts=" + m.vertexCount);

        // 统计按钮附近所有三角形的法线、面积、包围盒，定位按钮顶面（朝 +Y、面积小、y 稳定）
        var subTris = new List<int>[m.subMeshCount];
        var topTris = new List<(int sub, Bounds b, float y, float area)>();
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var t = m.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                var pa = tr.TransformPoint(verts[a]);
                var pb = tr.TransformPoint(verts[b]);
                var pc = tr.TransformPoint(verts[c]);
                if (pa.x < -1.55f || pa.x > -1.47f || pa.z < -0.69f || pa.z > -0.62f || pa.y < 0.95f || pa.y > 0.98f) continue;
                var n = Vector3.Cross(pb - pa, pc - pa);
                float area = n.magnitude * 0.5f;
                if (area < 1e-9f) continue;
                n /= (area * 2f);
                if (n.y < 0.98f) continue;
                var bd = new Bounds(pa, Vector3.zero); bd.Encapsulate(pb); bd.Encapsulate(pc);
                topTris.Add((s, bd, (pa.y + pb.y + pc.y) / 3f, area));
            }
        }
        L("UP-FACING TRIS near buttons=" + topTris.Count);
        // 按 y 分桶
        var ybuckets = new Dictionary<int, int>();
        foreach (var q in topTris)
        {
            int k = Mathf.RoundToInt(q.y * 100000f);
            ybuckets[k] = ybuckets.TryGetValue(k, out int v) ? v + 1 : 1;
        }
        var sorted = new List<KeyValuePair<int, int>>(ybuckets);
        sorted.Sort((a, b) => b.Value.CompareTo(a.Value));
        foreach (var kv in sorted.GetRange(0, Mathf.Min(12, sorted.Count)))
            L("  y=" + (kv.Key / 100000f).ToString("F5") + " tris=" + kv.Value);

        // 按 y≈0.96775 的朝上三角聚类到两按钮
        for (int wi = 0; wi < 2; wi++)
        {
            var bb = new Bounds(); bool first = true; int cnt = 0; float areaSum = 0f;
            foreach (var q in topTris)
            {
                if (Mathf.Abs(q.y - 0.96775f) > 0.00035f) continue;
                float cx = q.b.center.x;
                if (wi == 0 && cx > -1.513f) continue;
                if (wi == 1 && cx < -1.513f) continue;
                if (first) { bb = q.b; first = false; } else bb.Encapsulate(q.b);
                cnt++; areaSum += q.area;
            }
            L("BTN" + wi + " top(y~0.96775) tris=" + cnt + " area=" + areaSum.ToString("F7")
              + (first ? "" : " center=" + bb.center.ToString("F5") + " size=" + bb.size.ToString("F5")
                 + " x=" + bb.min.x.ToString("F5") + ".." + bb.max.x.ToString("F5")
                 + " z=" + bb.min.z.ToString("F5") + ".." + bb.max.z.ToString("F5")));
        }

        // 当前文字三角
        var t5 = m.GetTriangles(5);
        var tb = new Bounds[2]; var th = new bool[2]; int textTris = 0;
        float minY = 1e9f, maxY = -1e9f;
        for (int i = 0; i + 2 < t5.Length; i += 3)
        {
            int a = t5[i], b = t5[i + 1], c = t5[i + 2];
            var pa = tr.TransformPoint(verts[a]);
            if (pa.y < 0.96795f || pa.y > 0.96860f) continue;
            textTris++;
            minY = Mathf.Min(minY, pa.y); maxY = Mathf.Max(maxY, pa.y);
            int wi = pa.x < -1.513f ? 0 : 1;
            foreach (var vi in new[] { a, b, c })
            {
                var p = tr.TransformPoint(verts[vi]);
                if (!th[wi]) { tb[wi] = new Bounds(p, Vector3.zero); th[wi] = true; }
                else tb[wi].Encapsulate(p);
            }
        }
        L("TEXT tris=" + textTris + " y=" + minY.ToString("F5") + ".." + maxY.ToString("F5"));
        for (int wi = 0; wi < 2; wi++)
            if (th[wi]) L("  TEXT" + wi + " center=" + tb[wi].center.ToString("F5") + " size=" + tb[wi].size.ToString("F5"));

        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[448] done -> " + LOG);
    }
}
