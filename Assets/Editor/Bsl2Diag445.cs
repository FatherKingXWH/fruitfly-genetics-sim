using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag445
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag445.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/445 Balance Button Bounds")]
    static void Run()
    {
        sb.Length = 0;
        var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
        if (bal == null) { L("MISSING"); return; }
        var mf = bal.GetComponent<MeshFilter>();
        var m = mf.sharedMesh;
        var tr = bal.transform;
        var verts = m.vertices;
        L("MESH " + m.name + " verts=" + m.vertexCount + " subs=" + m.subMeshCount);
        int textSub = 5;
        var t = m.GetTriangles(textSub);
        L("SUB5 tris=" + t.Length / 3);

        // 统计当前文字三角（顶点索引 >= 11885）
        int textMin = int.MaxValue, textMax = -1, textTri = 0;
        var tb = new Bounds[2]; var th = new bool[2];
        for (int i = 0; i + 2 < t.Length; i += 3)
        {
            int a = t[i], b = t[i + 1], c = t[i + 2];
            if (a >= 11885 || b >= 11885 || c >= 11885)
            {
                textTri++;
                textMin = Mathf.Min(textMin, Mathf.Min(a, Mathf.Min(b, c)));
                textMax = Mathf.Max(textMax, Mathf.Max(a, Mathf.Max(b, c)));
                int wi = tr.TransformPoint(verts[a]).x < -1.513f ? 0 : 1;
                foreach (int vi in new[] { a, b, c })
                {
                    var p = tr.TransformPoint(verts[vi]);
                    if (!th[wi]) { tb[wi] = new Bounds(p, Vector3.zero); th[wi] = true; }
                    else tb[wi].Encapsulate(p);
                }
            }
        }
        L("CURRENT TEXT tris=" + textTri + " idx=" + textMin + ".." + textMax);
        for (int i = 0; i < 2; i++)
            if (th[i]) L("  WORD" + i + " center=" + tb[i].center.ToString("F5") + " size=" + tb[i].size.ToString("F5"));

        // 按钮顶面（y≈0.96775）顶点范围
        var by = new List<float>();
        var pts = new List<Vector3>[2] { new List<Vector3>(), new List<Vector3>() };
        for (int vi = 0; vi < verts.Length; vi++)
        {
            if (vi >= 11885) continue;
            var p = tr.TransformPoint(verts[vi]);
            if (p.x < -1.56f || p.x > -1.46f || p.y < 0.960f || p.y > 0.975f || p.z < -0.69f || p.z > -0.62f) continue;
            int wi = p.x < -1.513f ? 0 : 1;
            pts[wi].Add(p);
            by.Add(p.y);
        }
        by.Sort();
        L("NEARBY Y min=" + (by.Count > 0 ? by[0].ToString("F5") : "-") + " p50=" + (by.Count > 0 ? by[by.Count / 2].ToString("F5") : "-") + " max=" + (by.Count > 0 ? by[by.Count - 1].ToString("F5") : "-"));
        for (int wi = 0; wi < 2; wi++)
        {
            var b = new Bounds(); bool first = true;
            foreach (var p in pts[wi]) { if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); }
            L("  BTN" + wi + " pts=" + pts[wi].Count + " center=" + (first ? "-" : b.center.ToString("F5")) + " size=" + (first ? "-" : b.size.ToString("F5")));
            // 只看 y 在顶面 0.9670..0.9685 的顶点
            var b2 = new Bounds(); bool f2 = true; int n2 = 0;
            foreach (var p in pts[wi])
            {
                if (p.y < 0.9670f || p.y > 0.9685f) continue;
                if (f2) { b2 = new Bounds(p, Vector3.zero); f2 = false; } else b2.Encapsulate(p);
                n2++;
            }
            L("    TOP n=" + n2 + " center=" + (f2 ? "-" : b2.center.ToString("F5")) + " size=" + (f2 ? "-" : b2.size.ToString("F5")));
        }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[445] done -> " + LOG);
    }
}
