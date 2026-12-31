using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class Bsl2FittingsSplit402
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_fittings_diag402.txt";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/fittings_20261230";
    const string GEN = "Assets/Scene/Test/Generated";
    const string FBX = "Assets/Scene/Test/Models/BSL2_Lab_100m2.fbx";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); }

    static Mesh LoadOrigMesh(string name, int verts)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FBX))
            if (o is Mesh m && m.name == name && m.vertexCount == verts) return m;
        return null;
    }

    static Material[] LoadOrigMats(string name)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
        if (root == null) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
            {
                var r = t.GetComponent<MeshRenderer>();
                if (r != null && r.sharedMaterials != null && r.sharedMaterials.Length > 0) return r.sharedMaterials;
            }
        return null;
    }

    class UF
    {
        public int[] p;
        public UF(int n) { p = new int[n]; for (int i = 0; i < n; i++) p[i] = i; }
        public int Find(int x) { while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; } return x; }
        public void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) p[b] = a; }
    }

    // 按位置量化合并接缝顶点，再按三角形把连通几何聚成物件
    static List<List<int>> ConnectedComponents(Mesh mesh, float quant)
    {
        int n = mesh.vertexCount;
        var vs = mesh.vertices;
        var uf = new UF(n);
        var posMap = new Dictionary<long, int>();
        long Key(Vector3 v)
        {
            long x = (long)Math.Round(v.x / quant), y = (long)Math.Round(v.y / quant), z = (long)Math.Round(v.z / quant);
            return (x * 73856093L) ^ (y * 19349663L) ^ (z * 83492791L);
        }
        for (int i = 0; i < n; i++)
        {
            long k = Key(vs[i]);
            if (posMap.TryGetValue(k, out int first)) uf.Union(i, first);
            else posMap[k] = i;
        }
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i + 2 < tr.Length; i += 3)
            {
                uf.Union(tr[i], tr[i + 1]);
                uf.Union(tr[i + 1], tr[i + 2]);
            }
        }
        var map = new Dictionary<int, List<int>>();
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i + 2 < tr.Length; i += 3)
            {
                int root = uf.Find(tr[i]);
                if (!map.TryGetValue(root, out var list)) { list = new List<int>(); map[root] = list; }
                list.Add(s); list.Add(tr[i]); list.Add(tr[i + 1]); list.Add(tr[i + 2]);
            }
        }
        var res = new List<List<int>>(map.Values);
        res.Sort((a, b) => b.Count.CompareTo(a.Count));
        return res;
    }

    static void CompInfo(Mesh mesh, Transform tr, List<int> data, Material[] mats, string tag)
    {
        var b = new Bounds(); bool init = false;
        var subCounts = new Dictionary<int, int>();
        for (int i = 0; i + 3 < data.Count; i += 4)
        {
            int s = data[i]; subCounts[s] = subCounts.TryGetValue(s, out int c) ? c + 1 : 1;
            for (int k = 1; k <= 3; k++)
            {
                var wp = tr.TransformPoint(mesh.vertices[data[i + k]]);
                if (!init) { b = new Bounds(wp, Vector3.zero); init = true; } else b.Encapsulate(wp);
            }
        }
        var ms = new List<string>();
        foreach (var kv in subCounts)
            ms.Add((kv.Key < mats.Length && mats[kv.Key] != null ? mats[kv.Key].name : "null") + ":" + kv.Value);
        L(string.Format("  {0} tris={1} worldC=({2:F3},{3:F3},{4:F3}) size=({5:F3},{6:F3},{7:F3}) mats=[{8}]",
            tag, data.Count / 4, b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, string.Join(", ", ms)));
    }

    static void DumpMat(string label, Material m)
    {
        if (m == null) { L("    " + label + " = null"); return; }
        string col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-";
        string met = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "-";
        string sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-";
        string tex = "";
        if (m.HasProperty("_BaseMap")) { var t = m.GetTexture("_BaseMap"); if (t != null) tex = t.name; }
        L(string.Format("    {0} = {1} shader={2} base={3} met={4} smooth={5} tex={6}",
            label, m.name, m.shader != null ? m.shader.name : "-", col, met, sm, tex));
    }

    [MenuItem("Tools/Art/BSL2/402 Diagnose Fittings Components")]
    static void Diag()
    {
        sb.Length = 0;
        L("== 402 diagnose " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Lab_BSL2_Model/Visual/Lab/Lab_Fittings");
            var orig = LoadOrigMesh("Lab_Fittings", 66486);
            var mats = LoadOrigMats("Lab_Fittings");
            L("GO=" + (go == null ? "null" : go.name) + " orig=" + (orig == null ? "null" : orig.vertexCount + "v/" + orig.triangles.Length / 3 + "t") + " mats=" + (mats == null ? 0 : mats.Length));
            if (go != null && orig != null)
            {
                var comps = ConnectedComponents(orig, 0.0005f);
                L("COMPONENTS=" + comps.Count + " (quant=0.5mm)");
                for (int i = 0; i < comps.Count; i++)
                    CompInfo(orig, go.transform, comps[i], mats, "C" + i.ToString("D2"));
                // 空间邻近合并预览（扩张 12mm）
                var boxes = new Bounds[comps.Count];
                for (int i = 0; i < comps.Count; i++)
                {
                    var d = comps[i]; var b = new Bounds(); bool ini = false;
                    for (int k = 0; k + 3 < d.Count; k += 4)
                        for (int t = 1; t <= 3; t++)
                        { var wp = go.transform.TransformPoint(orig.vertices[d[k + t]]); if (!ini) { b = new Bounds(wp, Vector3.zero); ini = true; } else b.Encapsulate(wp); }
                    boxes[i] = b;
                }
                var gu = new UF(comps.Count);
                for (int i = 0; i < comps.Count; i++)
                    for (int j = i + 1; j < comps.Count; j++)
                    {
                        var a = boxes[i]; a.Expand(0.012f);
                        var b = boxes[j]; b.Expand(0.012f);
                        if (a.Intersects(b)) gu.Union(i, j);
                    }
                var groups = new Dictionary<int, List<int>>();
                for (int i = 0; i < comps.Count; i++)
                {
                    int r = gu.Find(i);
                    if (!groups.TryGetValue(r, out var list)) { list = new List<int>(); groups[r] = list; }
                    list.Add(i);
                }
                L("MERGED GROUPS=" + groups.Count + " (expand=12mm)");
                int gi = 0;
                foreach (var kv in groups)
                {
                    var b = new Bounds(); bool ini = false; int tris = 0;
                    foreach (int ci in kv.Value)
                    {
                        tris += comps[ci].Count / 4;
                        var bb = boxes[ci];
                        if (!ini) { b = bb; ini = true; } else b.Encapsulate(bb);
                    }
                    var flag = ((b.center.x > -6.3 && b.center.x < -5.9 && b.center.z > -3.3 && b.center.z < -2.7 && b.center.y > 2.2 && b.center.y < 2.6) ? " <== CLOCK"
                        : (b.center.x > -6.3 && b.center.x < -5.9 && b.center.z > -3.3 && b.center.z < -2.7 && b.center.y > 0.4 && b.center.y < 1.2) ? " <== EXTINGUISHER" : "");
                    L(string.Format("  G{0:D3} comps={1} tris={2} c=({3:F3},{4:F3},{5:F3}) s=({6:F3},{7:F3},{8:F3}){9}",
                        gi++, kv.Value.Count, tris, b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, flag));
                }
                // 钟的三角形 x 分布
                var clockComp = comps.FindIndex(d => d.Count / 4 == 572 && Math.Abs(go.transform.TransformPoint(orig.vertices[d[1]]).x + 6.181f) < 0.05f);
                if (clockComp >= 0)
                {
                    var d = comps[clockComp];
                    var xs = new List<float>();
                    for (int k = 0; k + 3 < d.Count; k += 4)
                    {
                        float x = 0;
                        for (int t = 1; t <= 3; t++) x += go.transform.TransformPoint(orig.vertices[d[k + t]]).x;
                        xs.Add(x / 3f);
                    }
                    xs.Sort();
                    L("CLOCK X distribution n=" + xs.Count + " min=" + xs[0].ToString("F4") + " p25=" + xs[xs.Count / 4].ToString("F4") +
                      " med=" + xs[xs.Count / 2].ToString("F4") + " p75=" + xs[xs.Count * 3 / 4].ToString("F4") + " max=" + xs[xs.Count - 1].ToString("F4"));
                    for (int q = 0; q < 10; q++) L("  bin" + q + " x=[" + (xs[0] + (xs[xs.Count - 1] - xs[0]) * q / 10).ToString("F4") +
                        "," + (xs[0] + (xs[xs.Count - 1] - xs[0]) * (q + 1) / 10).ToString("F4") + "] count=" +
                        xs.FindAll(x => x >= xs[0] + (xs[xs.Count - 1] - xs[0]) * q / 10 && x < xs[0] + (xs[xs.Count - 1] - xs[0]) * (q + 1) / 10).Count);
                }
            }
            // 显微镜与天平
            foreach (var name in new[] { "Group_观察台/双目显微镜/E36_Microscope", "Group_培养基配制台/电子天平/E30_PrecisionBalance" })
            {
                var o = GameObject.Find(name);
                if (o == null) { L("MISSING " + name); continue; }
                var r = o.GetComponent<MeshRenderer>();
                var mf = o.GetComponent<MeshFilter>();
                L("== " + name + " mesh=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "null") +
                  " lm=" + (r != null ? r.lightmapIndex.ToString() : "-") + " lmOff=" + (r != null ? r.lightmapScaleOffset.ToString("F3") : "-"));
                if (r == null || mf == null || mf.sharedMesh == null) continue;
                var m = mf.sharedMesh;
                L("  verts=" + m.vertexCount + " subs=" + m.subMeshCount + " uv2=" + (m.uv2 != null ? m.uv2.Length.ToString() : "0"));
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var tr = m.GetTriangles(s);
                    if (tr.Length == 0) continue;
                    var b = new Bounds(); bool init = false;
                    foreach (int vi in tr) { var v = o.transform.TransformPoint(m.vertices[vi]); if (!init) { b = new Bounds(v, Vector3.zero); init = true; } else b.Encapsulate(v); }
                    L("  sub" + s + " tris=" + tr.Length / 3 + " c=" + b.center.ToString("F3") + " s=" + b.size.ToString("F3"));
                    DumpMat("mat", s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null);
                }
            }
            L("DONE");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[402] diag done -> " + LOG);
    }
}
