using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag405
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag405.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    [MenuItem("Tools/Art/BSL2/405 Diagnose Clock And Balance")]
    static void Run()
    {
        sb.Length = 0;
        L("== 405 " + DateTime.Now.ToString("s"));
        try
        {
            var root = GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings");
            var src = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Scene/Test/Generated/Fittings/M_Lab_Fittings_Orig.asset");
            var tr = root.transform;
            var center = new Vector3(-6.180f, 2.400f, -3.200f);
            var clockTris = new List<int[]>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    var c = tr.TransformPoint((src.vertices[t[i]] + src.vertices[t[i + 1]] + src.vertices[t[i + 2]]) / 3f);
                    if (Vector3.Distance(c, center) < 0.18f) clockTris.Add(new[] { s, t[i], t[i + 1], t[i + 2] });
                }
            }
            var uf = new int[src.vertexCount];
            for (int i = 0; i < src.vertexCount; i++) uf[i] = i;
            int Find(int x) { while (uf[x] != x) { uf[x] = uf[uf[x]]; x = uf[x]; } return x; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) uf[b] = a; }
            var q = new Dictionary<long, int>();
            long Key(Vector3 v) => (((long)Math.Round(v.x * 2000)) * 73856093L) ^ (((long)Math.Round(v.y * 2000)) * 19349663L) ^ (((long)Math.Round(v.z * 2000)) * 83492791L);
            for (int i = 0; i < src.vertexCount; i++)
            {
                long k = Key(src.vertices[i]);
                if (q.TryGetValue(k, out int f)) Union(i, f); else q[k] = i;
            }
            foreach (var tt in clockTris) { Union(tt[1], tt[2]); Union(tt[2], tt[3]); }
            var groups = new Dictionary<int, List<int[]>>();
            foreach (var tt in clockTris)
            {
                int r = Find(tt[1]);
                if (!groups.TryGetValue(r, out var list)) { list = new List<int[]>(); groups[r] = list; }
                list.Add(tt);
            }
            L("CLOCK GROUPS=" + groups.Count);
            foreach (var kv in groups)
            {
                var b = new Bounds(); bool ini = false;
                var mats = new HashSet<int>();
                var nsum = Vector3.zero;
                foreach (var tt in kv.Value)
                {
                    mats.Add(tt[0]);
                    for (int k = 1; k <= 3; k++)
                    { var wp = tr.TransformPoint(src.vertices[tt[k]]); if (!ini) { b = new Bounds(wp, Vector3.zero); ini = true; } else b.Encapsulate(wp); }
                    var n = (tr.TransformDirection(src.normals[tt[1]]) + tr.TransformDirection(src.normals[tt[2]]) + tr.TransformDirection(src.normals[tt[3]])).normalized;
                    nsum += n;
                }
                L(string.Format("  comp tris={0} mats=[{1}] c=({2:F4},{3:F4},{4:F4}) s=({5:F4},{6:F4},{7:F4}) avgN=({8:F2},{9:F2},{10:F2})",
                    kv.Value.Count, string.Join(",", mats), b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z,
                    nsum.x / kv.Value.Count, nsum.y / kv.Value.Count, nsum.z / kv.Value.Count));
            }
            // 天平：输出世界法线朝上的三角形包围盒（按 sub6 和 sub5）
            var bal = GameObject.Find("Group_培养基配制台/电子天平/E30_PrecisionBalance");
            var bm = bal.GetComponent<MeshFilter>().sharedMesh;
            var bt = bal.transform;
            for (int s = 0; s < bm.subMeshCount; s++)
            {
                var trs = bm.GetTriangles(s);
                var up = new List<Bounds>();
                for (int i = 0; i + 2 < trs.Length; i += 3)
                {
                    int a = trs[i], b2 = trs[i + 1], c = trs[i + 2];
                    var n = (bt.TransformDirection(bm.normals[a]) + bt.TransformDirection(bm.normals[b2]) + bt.TransformDirection(bm.normals[c])).normalized;
                    if (n.y < 0.85f) continue;
                    var bb = new Bounds(bt.TransformPoint(bm.vertices[a]), Vector3.zero);
                    bb.Encapsulate(bt.TransformPoint(bm.vertices[b2]));
                    bb.Encapsulate(bt.TransformPoint(bm.vertices[c]));
                    up.Add(bb);
                }
                L("BAL sub" + s + " upTris=" + up.Count);
                if (up.Count > 0)
                {
                    var all = new Bounds(); bool ini = false;
                    foreach (var b3 in up) { if (!ini) { all = b3; ini = true; } else all.Encapsulate(b3); }
                    L("  upBounds c=" + all.center.ToString("F4") + " s=" + all.size.ToString("F4"));
                    for (int i = 0; i < Math.Min(5, up.Count); i++)
                        L("  tri" + i + " c=" + up[i].center.ToString("F4") + " s=" + up[i].size.ToString("F4"));
                }
            }
            L("DONE");
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[405] done -> " + LOG);
    }
}
