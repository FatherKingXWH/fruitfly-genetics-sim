using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Lab_Fittings 网格连通域分析 —— 定位「悬浮在实验台上方的白色面板」
// 230  Fittings Islands —— 按顶点连通性拆分 Lab_Fittings，输出每个连通域的 bounds/材质/三角数
public static class Bsl2Diag230
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag230.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }

    [MenuItem("Tools/Art/BSL2/230 Fittings Islands")]
    static void Run()
    {
        sb.Length = 0;
        L("== 230 fittings islands " + DateTime.Now.ToString("s"));
        try
        {
            string[] names = { "Lab_Fittings", "Corridor_Fittings", "Anteroom_Fittings", "WasteRoom_Fittings" };
            foreach (var nm in names)
            {
                MeshRenderer mr = null;
                foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                    if (r.name == nm) { mr = r; break; }
                if (mr == null) { L("[SKIP] " + nm + " not found"); continue; }
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) { L("[SKIP] " + nm + " no mesh"); continue; }
                var mesh = mf.sharedMesh;
                var verts = mesh.vertices;
                int subCount = mesh.subMeshCount;
                L("");
                L("[OBJ] " + nm + " verts=" + verts.Length + " tris=" + mesh.triangles.Length / 3 + " subMeshes=" + subCount);
                L("  bounds=" + mr.bounds.ToString("F2"));

                // 并查集（按顶点索引）
                var parent = new int[verts.Length];
                for (int i = 0; i < parent.Length; i++) parent[i] = i;
                Func<int, int> find = null;
                find = (int x) => { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; };
                Action<int, int> unite = (int a, int b) => { int ra = find(a), rb = find(b); if (ra != rb) parent[ra] = rb; };

                var allIdx = new List<int[]>();
                for (int s = 0; s < subCount; s++)
                {
                    var idx = mesh.GetIndices(s);
                    allIdx.Add(idx);
                    for (int i = 0; i < idx.Length; i += 3)
                    {
                        unite(idx[i], idx[i + 1]);
                        unite(idx[i + 1], idx[i + 2]);
                    }
                }

                // 按 root 聚合
                var groups = new Dictionary<int, List<(int sub, int t)>>();
                for (int s = 0; s < subCount; s++)
                {
                    var idx = allIdx[s];
                    for (int t = 0; t < idx.Length / 3; t++)
                    {
                        int root = find(idx[t * 3]);
                        if (!groups.TryGetValue(root, out var lst)) { lst = new List<(int, int)>(); groups[root] = lst; }
                        lst.Add((s, t));
                    }
                }
                L("  连通域数=" + groups.Count);

                var M = mr.transform.localToWorldMatrix;
                var rows = new List<string>();
                foreach (var kv in groups)
                {
                    var lst = kv.Value;
                    var min = new Vector3(1e9f, 1e9f, 1e9f);
                    var max = new Vector3(-1e9f, -1e9f, -1e9f);
                    var matCount = new Dictionary<int, int>();
                    foreach (var (sub, t) in lst)
                    {
                        var idx = allIdx[sub];
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 p = M.MultiplyPoint3x4(verts[idx[t * 3 + k]]);
                            min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                        }
                        matCount.TryGetValue(sub, out int c); matCount[sub] = c + 1;
                    }
                    Vector3 cen = (min + max) * 0.5f, sz = max - min;
                    string mats = "";
                    foreach (var mc in matCount)
                    {
                        var m = mc.Key < mr.sharedMaterials.Length ? mr.sharedMaterials[mc.Key] : null;
                        mats += (m == null ? "null" : m.name) + ":" + mc.Value + " ";
                    }
                    rows.Add("  island tris=" + lst.Count + " center=(" + cen.x.ToString("F2") + "," + cen.y.ToString("F2") + "," + cen.z.ToString("F2") + ")"
                        + " size=(" + sz.x.ToString("F2") + "," + sz.y.ToString("F2") + "," + sz.z.ToString("F2") + ") mats=" + mats.Trim());
                }
                rows.Sort();
                foreach (var r in rows) L(r);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[230] done -> " + LOG);
    }
}
