using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag450
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag450.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/450 Button Surface Fit")]
    static void Run()
    {
        sb.Length = 0;
        var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
        var m = bal.GetComponent<MeshFilter>().sharedMesh;
        var tr = bal.transform;
        var verts = m.vertices;
        L("MESH " + m.name + " verts=" + m.vertexCount);

        // 1) 收集按钮1区域（不含文字 y>0.96795）朝上三角的顶点，拟合平面 y = a*x + b*z + c
        int n = 0; double sx=0,sz=0,sy=0,sxx=0,sxz=0,szz=0,sxy=0,szy=0;
        var samples = new List<string>();
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var t = m.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var pa = tr.TransformPoint(verts[t[i]]);
                var pb = tr.TransformPoint(verts[t[i + 1]]);
                var pc = tr.TransformPoint(verts[t[i + 2]]);
                var nrm = Vector3.Cross(pb - pa, pc - pa);
                if (nrm.magnitude < 1e-9f) continue;
                nrm.Normalize();
                if (Mathf.Abs(nrm.y) < 0.90f) continue;
                if (pa.y < 0.960f || pa.y > 0.96795f || pb.y < 0.960f || pb.y > 0.96795f || pc.y < 0.960f || pc.y > 0.96795f) continue;
                bool inBtn = false;
                foreach (var p in new[] { pa, pb, pc })
                    if (p.x > -1.534f && p.x < -1.515f && p.z > -0.661f && p.z < -0.648f) inBtn = true;
                if (!inBtn) continue;
                foreach (var p in new[] { pa, pb, pc })
                {
                    n++; sx += p.x; sz += p.z; sy += p.y;
                    sxx += p.x * p.x; sxz += p.x * p.z; szz += p.z * p.z;
                    sxy += p.x * p.y; szy += p.z * p.y;
                }
                if (samples.Count < 20 && nrm.y > 0)
                    samples.Add("sub" + s + " n=" + nrm.ToString("F3") + " y=" + pa.y.ToString("F5") + "/" + pb.y.ToString("F5") + "/" + pc.y.ToString("F5")
                        + " x=" + pa.x.ToString("F5") + "/" + pb.x.ToString("F5") + "/" + pc.x.ToString("F5")
                        + " z=" + pa.z.ToString("F5") + "/" + pb.z.ToString("F5") + "/" + pc.z.ToString("F5"));
            }
        }
        L("FIT SAMPLES n=" + n);
        foreach (var s in samples) L("  " + s);
        if (n > 3)
        {
            double det = sxx * szz - sxz * sxz;
            double a = (sxy * szz - szy * sxz - sy * szz + sx * szy) / det; // 其实下面用正规方程直接解
            double a2 = ((sxy - sx * sy / n) * szz - (szy - sz * sy / n) * sxz) / (sxx - sx * sx / n) * 0; // placeholder
            double d1 = sxx - sx * sx / n, d2 = sxz - sx * sz / n, d3 = szz - sz * sz / n;
            double r1 = sxy - sx * sy / n, r2 = szy - sz * sy / n;
            double dd = d1 * d3 - d2 * d2;
            double A = (r1 * d3 - r2 * d2) / dd;
            double B = (r2 * d1 - r1 * d2) / dd;
            double C = (sy - A * sx - B * sz) / n;
            L("FIT y = " + A.ToString("F5") + " * x + " + B.ToString("F5") + " * z + " + C.ToString("F5"));
            L("  at (-1.5245,-0.6558) y=" + (A * -1.5245 + B * -0.6558 + C).ToString("F5"));
            L("  at (-1.5015,-0.6558) y=" + (A * -1.5015 + B * -0.6558 + C).ToString("F5"));
            L("  at (-1.5245,-0.6500) y=" + (A * -1.5245 + B * -0.6500 + C).ToString("F5"));
            L("  at (-1.5245,-0.6600) y=" + (A * -1.5245 + B * -0.6600 + C).ToString("F5"));
        }

        // 2) 按 y 簇输出真实 x/z 范围（修正 struct 字典陷阱）
        var clusters = new Dictionary<int, Bounds>();
        var counts = new Dictionary<int, int>();
        for (int i = 0; i < verts.Length; i++)
        {
            var p = tr.TransformPoint(verts[i]);
            if (p.x < -1.55f || p.x > -1.47f || p.z < -0.69f || p.z > -0.62f || p.y < 0.960f || p.y > 0.975f) continue;
            int k = Mathf.RoundToInt(p.y * 100000f);
            if (!clusters.ContainsKey(k)) clusters[k] = new Bounds(p, Vector3.zero);
            else { var bb = clusters[k]; bb.Encapsulate(p); clusters[k] = bb; }
            counts[k] = counts.TryGetValue(k, out int v) ? v + 1 : 1;
        }
        var keys = new List<int>(clusters.Keys); keys.Sort();
        foreach (int k in keys)
        {
            if (counts[k] < 2) continue;
            var b = clusters[k];
            L("YCL y=" + (k / 100000f).ToString("F5") + " n=" + counts[k]
              + " x=" + b.min.x.ToString("F5") + ".." + b.max.x.ToString("F5")
              + " z=" + b.min.z.ToString("F5") + ".." + b.max.z.ToString("F5"));
        }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[450] done -> " + LOG);
    }
}
