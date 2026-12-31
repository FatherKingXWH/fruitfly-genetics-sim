using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag449
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag449.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/449 Button Y Clusters")]
    static void Run()
    {
        sb.Length = 0;
        var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
        var m = bal.GetComponent<MeshFilter>().sharedMesh;
        var tr = bal.transform;
        var verts = m.vertices;
        var clusters = new Dictionary<int, Bounds>();
        var counts = new Dictionary<int, int>();
        for (int i = 0; i < verts.Length; i++)
        {
            var p = tr.TransformPoint(verts[i]);
            if (p.x < -1.55f || p.x > -1.47f || p.z < -0.69f || p.z > -0.62f || p.y < 0.960f || p.y > 0.975f) continue;
            int k = Mathf.RoundToInt(p.y * 100000f);
            if (!clusters.ContainsKey(k)) clusters[k] = new Bounds(p, Vector3.zero);
            else clusters[k].Encapsulate(p);
            counts[k] = counts.TryGetValue(k, out int v) ? v + 1 : 1;
        }
        var keys = new List<int>(clusters.Keys); keys.Sort();
        foreach (int k in keys)
        {
            var b = clusters[k];
            L("y=" + (k / 100000f).ToString("F5") + " n=" + counts[k]
              + " x=" + b.min.x.ToString("F5") + ".." + b.max.x.ToString("F5")
              + " z=" + b.min.z.ToString("F5") + ".." + b.max.z.ToString("F5"));
        }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[449] done -> " + LOG);
    }
}
